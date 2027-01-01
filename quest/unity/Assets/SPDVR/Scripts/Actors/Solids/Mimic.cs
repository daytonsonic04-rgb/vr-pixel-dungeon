// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid mimic = new MimicBody();
	static readonly Moves mimicMoves = new MimicMoves(false);
	static readonly Solid mimicHidden = new MimicChest();
	static readonly Moves mimicHiding = new MimicMoves(true);

	/// The first two frames of each row pretend to be a chest and must stay exactly like one: frame 0 (a stealthy mimic) is the raised picture of
	/// the chest and never moves. Frames 1 and 2 share one body, a shut chest with moving parts: once in six seconds, as in the original, the lid
	/// lifts and the tongue comes out. Both have the same solid, motion and RestX, so going from one to the other changes nothing.
	/// Without its Solid, Extrude still describes the ordinary chest to the last corner.
	static partial void Sheet_mimic(string key, int fx, int fy, ref CharLook l) {
		if (key == "mimic" && fx >= 3 * 16) {
			Give(ref l, mimic);
			if (fx < 10 * 16) { l.Moves = mimicMoves; l.RestX = MimicBody.Rest * 16; } // not while it falls apart
		}
		else if (key == "mimic" && fx >= 16) { l.Extrude.Solid = mimicHidden; l.Moves = mimicHiding; l.RestX = 16; }
	}
}

/// What the original does; the four rows (wooden, golden, crystal, ebony) move exactly alike, so they share these motions.
/// Hidden (columns 1 1 1 1 1 2, one a second): a chest whose lid lifts for a second every six: "hide". Column 0 is a stealthy one: no motion there, ever.
/// Idle (3 3 3 4 4, 5 a second: one second): a slow gape. For 0.6 s the lid is a little open with a short tongue over the rim; then for 0.4 s
/// lid, bands and lock ride 1 px higher, the dark gap is twice as wide and the tongue hangs 1 px lower. The box itself stands still.
/// Attack (3 7 8 9, 10 a second): 0.1 s at rest; 0.1 s with the lid lifting, two pale teeth showing at the ends of the gap; 0.1 s wide open, the tongue
/// swung up and out to the side; 0.1 s slammed shut, the tongue gone, only the tips of two teeth over the lower rim. The bite lands when that ends, at 0.4 s.
/// Run (3 4 5 6 6 5 4, 10 a second): one hop of 2 px every 0.7 s, the lid wide from just before it until just after: see MimicRun.
/// It only ever bites, and only what stands next to it: the surprise bite out of hiding, and the crystal one's that steals or teleports, use the same frames.
sealed class MimicMoves : Moves {
	readonly bool hidden;
	/// The hop, a loop that takes the idle's place; not in All(), whose motions the tool films as attacks.
	readonly Motion run;
	/// hidden: those of the chest that it pretends to be. There the peep is the idle, so that it loops and never starts anew as an act of its own.
	public MimicMoves(bool hidden) { this.hidden = hidden; if (hidden) Idle = new MimicHide(); else { Idle = new MimicIdle(); Attack = new MimicAttack(); run = new MimicRun(); } }
	public override Motion For(Act a, int column, bool far) =>
		hidden ? column == 1 || column == 2 ? Idle : null : column < 3 || column > 9 ? null : a == Act.Run ? run : base.For(a, column, far);
	public override System.Collections.Generic.IEnumerable<(string name, Motion m)> All() {
		if (hidden) yield return ("hide", Idle); else foreach (var m in base.All()) yield return m;
	}
}

/// By the user's wish (1 January 2027): exactly the game's own square chest, only alive. Both halves are those of MimicChest, cut from the picture of the
/// shut chest and raised like every chest in the dungeon; to that come a hollow mouth, teeth and the tongue that hangs out beside the lock.
/// It has no legs, it hops. Rows: wooden, golden, crystal, ebony.
/// Frames: 2 peeps out of its disguise, 3 4 idle, 5 6 in the air while hopping, 7 rears up, 8 lunges with a gaping mouth, 9 snaps shut, 10-12 falls apart.
///
/// Moving parts (at rest: frame 9, the lid shut; MimicIdle holds it open by 17 degrees). Each is inside the one it is indented under.
///   body       the whole chest, round the middle of its floor: jumps, slides, turns left and right, squashes and stretches
///     rear     the whole chest round its lower BACK edge: negative pitch rears it up, the back edge stays on the floor (positive would sink it)
///       box    the whole chest round its lower FRONT edge: positive pitch tips it forwards over that edge (negative would sink it). Its own shapes are
///              the floor, the four walls, the hinges and the lower teeth; what follows is in it
///         lid        on its hinges: NEGATIVE pitch opens it further (-45 is as wide as the lunge), +17 shuts it, +14 is the original's snap
///           lock     hangs from the rim of the lid: negative pitch swings it out forwards
///           fangs    the two long front fangs; pivot at their roots: Size y makes them longer (the short upper teeth belong to the lid)
///         tongue1 > tongue2 > ... > tongue6   from the throat (1, 2), over the front rim (3, 4), hanging down in front (5, 6 the tip). In each z runs along the
///                    tongue: pitch > 0 curls it down, negative up, yaw > 0 to +x, Move z pulls it out (up to 1 px per link without a gap).
///                    tongue1.Show = 0 draws all of it back into the throat; do that before the lid shuts.
/// So few parts on purpose: every part is drawn a hair larger than the one before, and with more of them the chest looked different at rest.
sealed class MimicBody : Solid {
	/// The frame whose body is moved: shut, so that the lid is raised as straight and smooth as on the real chest. The motions open it by Open degrees, and
	/// show teeth, fangs and tongue, which are built open and hidden here.
	internal const int Rest = 9; internal const float Open = 17;
	const float Hinge = 5, Back = -5.5f, Front = 5.5f; // from the floor of the chest, which is 1 px above the edge of the frame

	internal struct Pose {
		/// Degrees the lid is open; the whole body: px up and forwards, degrees it bows (negative: rears).
		public float Open, Up, Ahead, Bow;
		/// How far the tongue sticks out over the lip and how low its tip hangs (height above the floor of the chest), px.
		public float Reach, Tip;
		/// Falling apart, 0 to 1: the walls give way and the lid comes off.
		public float Broken;
		public Pose(float open, float up, float ahead, float bow, float reach, float tip, float broken = 0) {
			Open = open; Up = up; Ahead = ahead; Bow = bow; Reach = reach; Tip = tip; Broken = broken;
		}
	}

	/// How far it opens when it peeps out of its disguise.
	internal static readonly Pose Peep = new Pose(13, 0, 0, 0, 1.3f, 3.2f);

	static readonly Pose[] poses = {
		Peep,                                     // 2 peeps (shown only as a still; see MimicChest)
		new Pose(17, 0, 0, 0, 1.8f, 2.6f),        // 3 idle
		new Pose(25, 0, 0, 0, 2, 1.4f),           // 4 idle, wider
		new Pose(24, 1.5f, 0, -5, 2.6f, 2.6f),    // 5 hops up
		new Pose(30, 3, 0, 5, 3.2f, 3.6f),        // 6 highest
		new Pose(42, 0, -1.5f, -16, 2, 3.5f),     // 7 rears up
		new Pose(62, 1.5f, 4, 12, 5.5f, 4.5f),    // 8 lunges
		new Pose(3, 0, 5.5f, 9, 0, 0),            // 9 snaps shut
		new Pose(5, 0, 0, 0, 1.6f, 1.2f),         // 10 dead
		new Pose(4, 0, 0, 0, 1.6f, 0.9f, 0.4f),   // 11 comes apart
		new Pose(0, 0, 0, 0, 1.6f, 0.7f, 1),      // 12 a heap
	};

	/// Colours of the frame: bright as in life, or those of the dying frames, each darker than the one before.
	internal struct Inks { public Ink Iron, IronDark, IronLight, IronBright, Wood, Plank, Pale, Shine, Mouth, Key, Tongue, TongueDark, Tooth; }

	internal static Inks Colours(Sculptor s, int f) {
		if (f < 10) {
			Ink P(int x, int y) => s.At(3 * 16 + x, y);
			return new Inks { Iron = P(2, 7), IronDark = P(0, 7), IronLight = P(2, 3), IronBright = P(2, 4), Wood = P(1, 4), Plank = P(6, 3), Pale = P(4, 3),
				Shine = P(4, 4), Mouth = P(3, 9), Key = P(8, 9), Tongue = P(12, 10), TongueDark = P(12, 9), Tooth = s.At(8 * 16 + 4, 7) };
		}
		Ink D(int x, int y) => s.At(f * 16 + x, y);
		int y0 = f == 10 ? 4 : f == 11 ? 7 : 8;
		var bright = f == 10 ? D(2, 5) : f == 11 ? D(2, 6) : D(4, 6); var pale = f == 10 ? D(4, 5) : f == 11 ? D(4, 6) : D(6, 6); var plank = D(4, f == 10 ? 4 : 7);
		return new Inks { Iron = D(2, y0), IronDark = D(0, y0), IronLight = bright, IronBright = bright, Wood = D(1, y0), Plank = plank, Pale = plank,
			Shine = pale, Mouth = D(1, y0), Key = D(f == 10 ? 8 : 9, 10), Tongue = D(12, f == 10 ? 11 : 12), TongueDark = D(12, 10), Tooth = bright };
	}

	public override void Build(Sculptor s) {
		int f = Math.Max(2, Math.Min(12, s.Column));
		bool rest = f == Rest; var p = rest ? new Pose(0, 0, 0, 0, 1.8f, 2.6f) : poses[f - 2]; var c = Colours(s, f);

		var chest = new MimicChest.Prism(s, f < 10 ? 1 : 10);
		if (chest.Glass && p.Open > 40) p.Bow = 0; // the crystal one's gaping stills, which the motions replace: tilted they had too many triangles
		s.Move(0, 1, 0); // as high as the chest stood
		s.Move(0, 0, Back); s.Bone("rear"); s.Move(0, 0, Front - Back); s.Bone("box"); s.Move(0, 0, -Front);

		s.Move(0, p.Up, p.Ahead);
		float edge = p.Bow < 0 ? Back : Front; // it tips over its lower edge
		s.Move(0, 0, edge); s.Turn(0, p.Bow); s.Move(0, 0, -edge);

		s.Push(); s.Move(0, -1, 0); MimicChest.Half(s, chest, c, 1, MimicChest.Seam, 2); s.Pop();
		if (p.Broken > 0) Holes(s, c, -1.5f, 3.5f, p.Broken);
		s.Push(); s.Bone("teeth", rest);
		foreach (float x in new[] { -3.6f, -1.2f, 1.1f }) Fang(s, c, x, Hinge - 0.5f, 3.4f, 2.2f, 1);
		foreach (int k in new[] { -1, 1 }) Fang(s, c, k * 4.9f, Hinge - 0.5f, -0.4f, 1.7f, 0.9f);
		s.End(); s.Pop();

		// broken, the lid has come off its hinges and lies askew in the box
		s.Push();
		s.Move(p.Broken * 0.6f, Hinge - p.Broken * 2.4f, Back + p.Broken * 1.2f);
		s.Turn(p.Broken * 9, -p.Open + p.Broken * 5, -p.Broken * 11);
		s.Bone("lid");
		s.Push(); s.Move(0, -MimicChest.Seam, -Back); MimicChest.Half(s, chest, c, MimicChest.Seam, 13, 11); s.Pop();
		if (p.Broken > 0) Holes(s, c, 3.2f, 5.5f, p.Broken);
		s.Push(); s.Move(0, 2, 10.5f); s.Bone("lock"); s.Move(0, -MimicChest.Seam - 2, -5); chest.Fill(s, -2, 2, 5, 8, 4.5f, 5.5f); s.End(); s.Pop();
		if (p.Broken < 0.9f) {
			s.Push(); s.Move(0, 0.5f, 8.9f); s.Bone("fangs", rest);
			foreach (int k in new[] { -1, 1 }) {
				Fang(s, c, k * 4.6f, 0, 0, -2.9f, 1.1f); Fang(s, c, k * 2.4f, 0, 0, -1.7f, 0.9f); Fang(s, c, k * 4.9f, 0, -2.6f, -1.9f, 0.9f);
			}
			s.End(); s.Pop();
		}
		s.End();
		s.Pop();

		if (p.Reach > 0) Tongue(s, c, p, rest);
		s.End(); s.End();
	}

	/// For the motions: teeth and fangs there, the tongue as much as told.
	internal static void Alive(Poser p, float tongue) {
		p["teeth"].Show = p["fangs"].Show = 1;
		for (int i = 1; i < Links.Length; i++) p[tongues[i - 1]].Show = i == 1 ? tongue : 1;
	}

	/// Knocked through the front, in the dying frames.
	static void Holes(Sculptor s, Inks c, float x, float y, float broken) {
		s.Carving = true;
		s.Ball(x, y, 11, 1 + broken, 1 + broken, 7, c.Mouth); s.Ball(-x * 1.3f, y - 1, 5, 1 + broken, c.Mouth);
		s.Carving = false;
	}

	// ------------------------------------------------------------------ teeth and tongue

	/// A tooth from its root to its point, this long (negative: downwards).
	internal static void Fang(Sculptor s, Inks c, float x, float y, float z, float length, float thick) =>
		s.Drum(x, y + length / 2, z, Math.Abs(length), length > 0 ? thick : 0.4f, length > 0 ? 0.4f : thick, c.Tooth);

	const int N = 36;

	/// From the throat over the lip beside the lock, then down in front: the middle of the tongue at i of N.
	static (float x, float y, float z) Along(in Pose p, int i) {
		float lip = 6.1f + 0.35f * p.Broken, high = Hinge + 0.9f - p.Broken * 1.5f, x0 = 1.5f, x1 = 3.6f;
		float t = i / (float)N, u = 1 - t, a = u * u * u, b = 3 * u * u * t, d = 3 * u * t * t, e = t * t * t;
		return (x0 + (x1 - x0) * Math.Min(1, t * 2), a * 2.5f + b * (high - 0.2f) + d * (high + 1.3f) + e * p.Tip, a * -2 + b * 2.5f + d * (lip + p.Reach) + e * (Front + 1.1f + p.Reach * 0.5f));
	}
	static float Down((float x, float y, float z) a, (float x, float y, float z) b) => (float)(Math.Atan2(a.y - b.y, b.z - a.z) * 180 / Math.PI);

	/// The tongue as it peeps out of the chest. For MimicHide, for each of its six links: how steeply it points down, in degrees, and how far its
	/// middle is from the throat along the tongue, in px.
	internal static (float[] angle, float[] at) PeepLinks() {
		var angle = new float[6]; var at = new float[6]; float l = 0;
		for (int k = 0; k < 6; k++) {
			var a = Along(Peep, Links[k]); var b = Along(Peep, Links[k + 1]);
			float d = (float)Math.Sqrt((b.y - a.y) * (b.y - a.y) + (b.z - a.z) * (b.z - a.z));
			angle[k] = Down(a, b); at[k] = l + d / 2; l += d;
		}
		return (angle, at);
	}

	internal static void Tongue(Sculptor s, Inks c, Pose p, bool hidden = false) {
		// six links, each inside the one before; they overlap, so that it can bend without a gap
		for (int k = 0; k < Links.Length - 1; k++) {
			int from = Links[k], to = Links[k + 1];
			var (px, py, pz) = Along(p, from);
			float down = Down(Along(p, from), Along(p, to)); // along the tongue
			s.Push(); s.Move(px, py, pz); s.Turn(0, down); s.Bone("tongue" + (k + 1), hidden); s.Turn(0, -down); s.Move(-px, -py, -pz);
			for (int i = Math.Max(0, from - 2); i <= Math.Min(N, to + 2); i++) {
				var (xx, yy, zz) = Along(p, i); float t = i / (float)N, w = t > 0.85f ? 1.5f - (t - 0.85f) * 3 : 1.5f;
				s.Ball(xx, yy, zz, w, 0.7f, 0.7f, (q, r, v) => q > 0.75f || t < 0.5f && Math.Abs(q) < 0.3f ? c.TongueDark : c.Tongue);
			}
		}
		for (int k = 1; k < Links.Length; k++) { s.End(); s.Pop(); }
	}
	static readonly string[] tongues = { "tongue1", "tongue2", "tongue3", "tongue4", "tongue5", "tongue6" };
	static readonly int[] Links = { 0, 8, 15, 21, 26, 31, 36 };
}

/// The disguise: an ordinary shut chest, in voxels what SpriteExtruder makes of the frame: a box of 14 x 12 x 11 px that stands 1 px above the edge of
/// the frame, its back boarded up. At rest it is in one piece ("shut"): two halves would show a seam, as every part is shaded as a body of its own, and
/// one could look into the crystal one. To open, a motion shows the two hollow halves in its place and lets it shrink away inside them.
///
/// Moving parts. What is marked * is not there until a motion shows it; each needs its own Show.
///   shut       the whole chest, round its middle
///   low *      the lower half, round the middle of the floor
///   lid *      the upper half on its hinges, the lower back edge: NEGATIVE pitch opens it
///     lock *   hangs from the lid in front of both halves: negative pitch swings it out
///     fangs *  the upper teeth; pivot at their roots
///   teeth *    the lower teeth; pivot at their roots
///   tongue1 * > ... > tongue6 *   as in MimicBody, here 1 px higher; as built it hangs out over the rim
sealed class MimicChest : Solid {
	internal const float Seam = 6; const float Back = -5.5f;
	static readonly Solid peep = new MimicBody();

	public override void Build(Sculptor s) {
		if (s.Column == 2) { peep.Build(s); return; } // the approved still of the peep, where no motion plays
		var prism = new Prism(s); var c = MimicBody.Colours(s, 3);

		s.Push(); s.Move(0, 7, 0); s.Bone("shut"); s.Move(0, -7, 0);
		prism.Fill(s, -7, 7, 1, 13, -5.5f, 5.5f);
		s.End(); s.Pop();

		s.Bone("low", true); Half(s, prism, c, 1, Seam, 2); s.End();

		s.Push(); s.Move(0, Seam, Back); s.Bone("lid", true); s.Move(0, -Seam, -Back);
		Half(s, prism, c, Seam, 13, 11);
		s.Push(); s.Move(0, 8, 5); s.Bone("lock", true); s.Move(0, -8, -5);
		prism.Fill(s, -2, 2, 5, 8, 4.5f, 5.5f);
		s.End(); s.Pop();
		s.Push(); s.Move(0, Seam + 0.5f, 3.4f); s.Bone("fangs", true);
		foreach (int k in new[] { -1, 1 }) {
			MimicBody.Fang(s, c, k * 4.6f, 0, 0, -2.9f, 1.1f); MimicBody.Fang(s, c, k * 2.4f, 0, 0, -1.7f, 0.9f);
			MimicBody.Fang(s, c, k * 4.9f, 0, -2.6f, -1.9f, 0.9f);
		}
		s.End(); s.Pop();
		s.End(); s.Pop();

		s.Push(); s.Move(0, Seam - 0.5f, 3.4f); s.Bone("teeth", true);
		foreach (float x in new[] { -3.6f, -1.2f, 1.1f }) MimicBody.Fang(s, c, x, 0, 0, 2.2f, 1);
		foreach (int k in new[] { -1, 1 }) MimicBody.Fang(s, c, k * 4.9f, 0, -3.8f, 1.7f, 0.9f);
		s.End(); s.Pop();
		s.Push(); s.Move(0, 1, 0); MimicBody.Tongue(s, c, MimicBody.Peep, true); s.Pop();
	}

	/// The part of the chest between two heights, hollow from the seam to this height, and with a notch in front for the lock.
	internal static void Half(Sculptor s, Prism prism, MimicBody.Inks c, float low, float high, float deep) {
		prism.Fill(s, -7, 7, low, high, -5.5f, 5.5f);
		float mid = (Seam + deep) / 2, h = Math.Abs(Seam - deep);
		s.Carving = true;
		s.Box(0, mid, 0, 11, h, 8, c.Mouth);
		s.Box(0, 6.5f, 5, 4, 3, 1, c.Mouth);
		s.Carving = false;
		s.Painting = true;
		// the picture goes right through the wood, so the lock with its black hole stood on the inside of the back too, where one sees it through the glass
		if (prism.Glass) s.Box(0, 6.5f, -4.5f, 4, 3, 1, (x, y, z) => prism.Backing(y + 6.5f));
		// gums along the rim; the glass of the crystal one stays clear
		s.Box(0, mid, 0, 12, h, 9, (x, y, z) => Math.Abs(y + mid - Seam) < 0.5f ? c.TongueDark : prism.Glass ? Ink.None : c.Mouth);
		s.Box(0, 6.5f, 4.25f, 4, 3, 0.5f, c.Iron);
		s.Painting = false;
	}

	/// The shown frame as SpriteExtruder raises it with Profile Box, BackFill Boards, DropOutline and BackOnFarSide; the same rules, for voxels.
	internal sealed class Prism {
		const int W = 16;
		readonly Ink[] own = new Ink[W * W], wide = new Ink[W * W], tall = new Ink[W * W]; readonly int[] back = new int[W * W];
		public readonly bool Glass;

		/// column: whose picture, if it is not the frame that is shown.
		public Prism(Sculptor s, int column = -1) {
			bool crystal = s.FrameY / s.FrameH == 2;
			for (int i = 0; i < W * W; i++) {
				var k = column < 0 ? s.Here(i % W, i / W) : Of(s, column, crystal, i % W, i / W); back[i] = -1;
				bool outline = i % W == 0 || i % W == W - 1 || i / W < 3 || i / W > 14, hole = k.Kind == 2 && i / W == 5 && (i % W > 2 && i % W < 6 || i % W > 9 && i % W < 13);
				own[i] = outline || hole ? Ink.None : k; // what DropOutline leaves out: the soft edge, and the clear panes of the crystal one
				Glass |= own[i].Kind == 2;
			}
			for (int y = 0; y < W; y++) {
				int x = 3; while (x > 1 && own[y * W + x].Kind != 1) x--;
				if (own[y * W + x].Kind == 1) for (int q = x + 1; q < 14; q++) if (own[y * W + q].Kind == 1) back[y * W + q] = y * W + x;
			}
			for (int i = 0; i < W * W; i++) { wide[i] = Strip(i, 1, W); tall[i] = Strip(i, W, 1); }
		}

		/// A pixel of the shut chest in this column of the row. Only the shown frame can be asked for its alpha, so the clear parts of the crystal one are
		/// written down here. Of the dying chest (column 10) the tongue and the ragged top edge are left out.
		static Ink Of(Sculptor s, int column, bool crystal, int x, int y) {
			if (x < 1 || x > 14 || y < 3 || y > 14) return Ink.None;
			bool pane = y < 9 && x != 1 && x != 14 && x != 7 && x != 8 && !(y == 8 && x > 5 && x < 10) || y > 10 && y < 14 && x > 1 && x < 14;
			int px = x, py = y;
			if (column == 10) { if (px > 10 && px < 14 && py > 8 && py < 13) px = 15 - px; if (py == 3) py = 4; }
			var k = s.At(column * 16 + px, py);
			return crystal && pane ? Sculptor.Glass(k) : k;
		}

		bool Open(int i, int step) { int j = i + step; return own[i].Kind != 0 && ((uint)j >= W * W || own[j].Kind == 0 || own[j].Kind == 2 && own[i].Kind == 1); }

		/// Between its front and back frame a side shows the material 2 px further in, if all of the run along that side has it.
		Ink Strip(int i, int step, int along) {
			int d = Open(i, step) ? step : Open(i, -step) ? -step : 0;
			if (d == 0) return own[i];
			int from = i, to = i, at = i;
			bool Like(int j) => (uint)j < W * W && own[j].Kind == own[i].Kind && (back[j] < 0) == (back[i] < 0) && Open(j, d);
			while (Like(from - along)) from -= along; while (Like(to + along)) to += along;
			for (int k = 1; k <= 2; k++) {
				for (int j = from; j <= to; j += along) if ((uint)(j - d * k) >= W * W || own[j - d * k].Kind != own[i].Kind) return own[at];
				at = i - d * k;
			}
			return own[at];
		}

		Ink Colour(float x, float y, float z) {
			int i = (int)Math.Floor(16 - y) * W + (int)Math.Floor(x + 8);
			if (own[i].Kind == 0 || z > 4.5f) return own[i];
			bool upper = y - Math.Floor(y) > 0.5f, right = x - Math.Floor(x) > 0.5f, ends = Open(i, upper ? -W : W), side = Open(i, right ? 1 : -1);
			if (z < -4.5f) return z < -5 && back[i] >= 0 && !ends ? own[back[i]] : own[i];
			return ends ? tall[i] : side ? wide[i] : own[i]; // on an edge of two sides that differ the top counts: one looks down on a chest
		}

		/// What the back is boarded up with at this height, behind the lock.
		public Ink Backing(float y) { int i = (int)Math.Floor(16 - y) * W + 7; return back[i] < 0 ? own[i] : own[back[i]]; }

		public void Fill(Sculptor s, float x0, float x1, float y0, float y1, float z0, float z1) {
			float mx = (x0 + x1) / 2, my = (y0 + y1) / 2, mz = (z0 + z1) / 2;
			s.Box(mx, my, mz, x1 - x0, y1 - y0, z1 - z0, (x, y, z) => Colour(x + mx, y + my, z + mz));
		}
	}
}
}
