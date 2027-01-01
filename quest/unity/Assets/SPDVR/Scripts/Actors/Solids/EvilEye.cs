// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid evilEye = new EvilEyeBody();
	static readonly Moves evilEyeMoves = new EvilEyeMoves();

	static partial void Sheet_eye(string key, int fx, int fy, ref CharLook l) {
		if (key != "eye") return;
		Give(ref l, evilEye);
		int f = fx / 16;
		if (f < 7) { l.Moves = evilEyeMoves; l.RestX = 0; }
		if (f == 8) l.Lift *= 0.5f; else if (f >= 9) l.Lift = 0; // it drops to the floor
	}
}

/// Original (EyeSprite): always in the air. Idle 0 1 2 at 8 fps: the ball hangs still and stares, only the tentacles wriggle; in frame 1 its tips go up and out,
/// in 2 back, a quick restless waving all round. Charging 3 4 at 12 fps, as long as the charged eye waits (a turn or more): the eye swells and flickers
/// between white-pink and orange with a pale halo over half the ball, while sparks of magic are sucked into it. Shot (zap) 4 3 at 8 fps: the eye blazes orange, then
/// whitens, and after 0.25 s the death ray leaves its middle; the game draws the ray itself. Attack: the same two frames 4 3 at 8 fps, without a ray: while the
/// beam recovers (4-6 turns) the eye hits only what is next to it; the body tells that as a lunge and a bite with the glaring eye wide open.
sealed class EvilEyeMoves : Moves {
	public readonly Motion Charge = new EvilEyeCharge();
	public EvilEyeMoves() { Idle = new EvilEyeIdle(); Attack = new EvilEyeAttack(); Zap = new EvilEyeZap(); }
	/// "Attack" is always the bite, also if the game's nearest foe seems far; the charging has an animation of its own, which repeats while the eye waits.
	public override Motion For(Act a, int column, bool far) => a == Act.Attack ? Attack : a == Act.Other ? column == 3 || column == 4 ? Charge : Idle : base.For(a, column, far);
	public override IEnumerable<(string name, Motion m)> All() { foreach (var m in base.All()) yield return m; yield return ("charge", Charge); }
}

/// The thirteen tentacles at once, for the motions. The links count from 0, at the ball, to 1 or 2, with the bulb; call these for each, or with link -1 for all.
static class EyeTentacles {
	static readonly string[] names = Names();
	public const int Count = 13;
	static string[] Names() { var n = new string[Count * 3]; for (int i = 0; i < n.Length; i++) n[i] = i % 3 < EvilEyeBody.Links(i / 3) ? EvilEyeBody.TentacleNames[i / 3] + (i % 3 + 1) : null; return n; }
	/// The name of a link, for example "topR1": tentacle 0..12 in the order of EvilEyeBody.TentacleNames, link 0..2; null if it has no such link.
	public static string Link(int tentacle, int link) => names[tentacle * 3 + link];

	/// The waving that never stops: each in its own rhythm, the tips later and wider. By p.Time, so idle and attack go on in the same swing:
	/// the idle adds 1, an attack what Calm takes away from it (1 - Calm), more for wild thrashing.
	public static void Wave(Poser p, float amount) {
		for (int i = 0; i < Count; i++) for (int k = 0; k < EvilEyeBody.Links(i); k++) {
			float speed = 0.34f + (i * 5 % 7) * 0.035f, shift = i * 0.37f - k * 0.17f;
			p[names[i * 3 + k]].Turn(Wave2(p.Time, speed * 0.7f, shift + 0.3f) * amount * (5 + 3 * k), Wave2(p.Time, speed, shift) * amount * (6 + 5 * k));
		}
	}
	static float Wave2(float time, float perSecond, float shift) => SPDVR.Actors.Wave.Free(time, perSecond, shift);

	/// Curls them up tighter (degrees per link), negative: stretches them out.
	public static void Curl(Poser p, int link, float degrees) {
		for (int i = 0; i < Count; i++) for (int k = 0; k < EvilEyeBody.Links(i); k++) if (link < 0 || link == k) p[names[i * 3 + k]].Pitch -= degrees;
	}

	/// Bends them towards a direction of the body, (0, 0, -30): 30 degrees back, as if dragged behind. Take the later links from an earlier moment of the curve, so that they trail.
	public static void Lean(Poser p, int link, float x, float y, float z) {
		for (int i = 0; i < Count; i++) for (int k = 0; k < EvilEyeBody.Links(i); k++) if (link < 0 || link == k) {
			int b = p.Rig.Find(names[i * 3 + k]); if (b < 0) { p.Missing = names[i * 3 + k]; return; }
			ref var j = ref p.Joints[b]; ref var r = ref p.Rig.Bones[b].Rest;
			j.Yaw += r.A * x + r.D * y + r.G * z; j.Pitch -= r.B * x + r.E * y + r.H * z;
		}
	}
}

/// A floating ball of purple flesh that is nearly all eye: two lids and a mouth full of ivory teeth under it. All its limbs are the same:
/// thin curling tentacles with a white bulb at the tip, here and there all round the ball. No arms, legs, tail or spines.
/// Frames: 0-2 idle, 3 4 charging (4 3 is the shot), 5 6 flying, 7-9 dying.
///
/// Parts (44):
///   ball      the whole creature, turns round its middle: hovering, lunging, recoil, bowing, squashing
///   jaw       chin and lower teeth, hinged deep inside the ball: pitch > 0 opens the mouth (28 is wide), down to -6 clenches it
///   eye       the eyeball with its iris: yaw and pitch (negative: up) look round, up to about 25; Size up to 1.3 swells it
///   lidUp     upper lid: pitch > 0 comes down (75 and lidLow -30: shut), negative opens wide. Give both lids the eye's Size when that swells
///   lidLow    lower lid: pitch NEGATIVE comes up
///   blaze     hidden, on the eye: the burning iris, orange round a white-hot pupil; Show 0..1 spreads it from the pupil
///   flash     hidden, before the blaze: a white-hot disc over the whole iris; Show 0..1 spreads it from the pupil, the moment before the shot
///   sparks    hidden: a ring of eight motes before the eye; Size 2 to 0.2 draws them in, Roll whirls them, Show fades
///   motes     hidden: eight small motes far out round the eye, for the magic that is drawn in from all sides; Size 1 to 0.1
///   halo      hidden: a pale lilac shell round the lids, over half the ball; built small: needs Size(1.6); comes out of the lids at a Show of about 0.9 times the eye's Size
///   ray       hidden: the first 11 px of the ray, out of the pupil along z; turns with the eye, Size(w, w, length)
///   tentacles, link 1 at the ball, the last one with the white bulb: topR topL sideR sideL lowR lowL + 1 2 3; chinR chinL tailR backR backL rearR rearL + 1 2
///             pitch < 0 curls a link up further, > 0 stretches it, yaw swings it sideways. All at once: EyeTentacles.Wave, Curl and Lean.
sealed class EvilEyeBody : Solid {
	struct Pose {
		/// Height of the middle, forwards, bow of the whole (negative: looks up), flattening.
		public float Up, Ahead, Bow, Flat;
		/// Radius of the eyeball, how far the lids are open above and below its middle, where it looks (degrees up).
		public float Eye, Upper, Lower, LookUp;
		/// Opening of the mouth, 0 to 1.
		public float Mouth;
		/// Tentacles: to the side, backwards, spread out; 0 or 1: the beat of the small differences.
		public float Sway, Trail, Spread;
		/// 0 dark red iris, 1 glowing, 2 blazing, -1 fading.
		public int Heat;
		public bool Floor;
	}

	static Pose PoseOf(int f) {
		var p = new Pose { Up = 12, Flat = 1, Eye = 3.7f, Upper = 2.3f, Lower = 2.7f, Mouth = 0.6f };
		switch (f) {
			case 1: p.Up = 12.5f; p.Sway = 1; p.Mouth = 0.75f; break;
			case 2: p.Sway = -1; break;
			case 3: p.Ahead = -1; p.Bow = -5; p.Eye = 4.2f; p.Upper = 3.1f; p.Lower = 3.3f; p.Mouth = 0.2f; p.Spread = 1.2f; p.Heat = 1; break;
			case 4: p.Ahead = 2; p.Bow = 4; p.Eye = 4.8f; p.Upper = 3.9f; p.Lower = 3.9f; p.Mouth = 0.2f; p.Spread = 2.2f; p.Trail = 1.5f; p.Heat = 2; break;
			case 5: p.Bow = 12; p.Trail = 3; p.Sway = 0.8f; break;
			case 6: p.Up = 12.5f; p.Bow = 14; p.Trail = 4; p.Sway = -0.8f; p.Mouth = 0.75f; break;
			case 7: p.Up = 11; p.Ahead = -1; p.Bow = -14; p.LookUp = 16; p.Upper = 2; p.Lower = 2.3f; p.Mouth = 0.9f; p.Spread = 1; break;
			case 8: p.Up = 9.5f; p.Ahead = -1; p.Bow = -20; p.LookUp = 24; p.Upper = 2; p.Lower = 1.9f; p.Heat = -1; p.Mouth = 0.9f; p.Sway = 1; break;
			case 9: p.Up = 5.4f; p.Bow = -14; p.Flat = 0.8f; p.LookUp = 30; p.Upper = 1.9f; p.Lower = 1.9f; p.Heat = -1; p.Mouth = 0.5f; p.Floor = true; break;
		}
		return p;
	}

	static readonly (float x, float y, float z, float r)[] warts = { (4, 4.3f, -3.5f, 1.3f), (4.6f, 1.2f, -4.8f, 1.6f), (2.8f, -2, -5.9f, 1.2f), (6.2f, 2.8f, -0.8f, 1.1f), (2.3f, 5.6f, -3, 0.9f) };
	const float R = 6.8f;
	internal static readonly string[] TentacleNames = { "topR", "topL", "sideR", "sideL", "lowR", "lowL", "chinR", "chinL", "tailR", "backR", "backL", "rearR", "rearL" };
	/// The six in sight have three links, those underneath and behind two.
	internal static int Links(int tentacle) => tentacle < 6 ? 3 : 2;

	public override void Build(Sculptor s) {
		var p = PoseOf(s.Column);
		Ink white = s.At(8, 5), rim = s.At(6, 2), light = s.At(7, 4), lilac = s.At(7, 5), skin = s.At(5, 9), shade = s.At(5, 11), dark = s.At(7, 13),
			cream = s.At(8, 8), red = s.At(9, 6), tooth = s.At(6, 10), glow = s.At(4 * 16 + 8, 7), halo = s.At(3 * 16 + 6, 4),
			faded = s.At(9 * 16 + 8, 9);

		s.Size(0.9f);
		s.Push();
		s.Move(0, p.Up, p.Ahead);
		s.Bone("ball");
		s.Push();
		s.Turn(0, p.Bow);
		s.Size(1 + (1 - p.Flat) * 0.6f, p.Flat, 1 + (1 - p.Flat) * 0.4f);

		float low = -3.3f - (p.Eye - 3.7f) * 0.7f, gape = 0.7f + p.Mouth;
		Func<float, float> grin = x => x * x * 0.06f;
		Func<float, float> half = x => gape * Math.Max(0, 1 - x * x / 26);
		const float Hinge = -1.5f;
		Func<float, float, float, bool> chin = (x, y, z) => z > Hinge - (y - low) * 0.8f && y - low < grin(x) - half(x);
		// ---- the ball, lit from above as in the original
		Skin flesh = (x, y, z) => {
			if (z < 1) foreach (var w in warts) { // dark blotches on the back and the sides
				float a = Math.Abs(x) - w.x, b = y - w.y, c = z - w.z;
				if (a * a + b * b + c * c < w.r * w.r) return y > 2.8f ? rim : shade;
			}
			return y > 2.8f ? light : y > -4.9f ? skin : y > -6.1f ? shade : dark;
		};
		s.Ball(0, 0, 0, R, R, R, (x, y, z) => chin(x, y, z) ? Ink.None : flesh(x, y, z));
		// ---- the mouth: a wide grin cut in below the eye, with two rows of teeth
		s.Carving = true;
		s.Fill(0, low, 5.5f, 4.6f, 3.5f, 3, (x, y, z) => Math.Abs(y - grin(x)) < gape * (1 - x * x / 26), (x, y, z) => dark);
		s.Carving = false;
		s.Box(0, -1.6f, 0.7f, 6, 3.4f, 4.6f, dark); // the throat; plain, as it is never seen but dark
		s.Carving = true; s.Box(0, 2.2f, 5.5f, 4.2f, 4.2f, 3, dark); s.Carving = false; // filled by the eyeball; saves the unseen faces
		Teeth(0);
		// ---- the jaw: the lower front of the ball, a thick shell
		s.Push(); s.Move(0, low + 1, Hinge); s.Bone("jaw"); s.Move(0, -low - 1, -Hinge);
		s.Ball(0, 0, 0, R, R, R, (x, y, z) => {
			float r = x * x + y * y + z * z;
			if (r < (R - 1.7f) * (R - 1.7f)) return z > 0 && y < low + 1 ? dark : Ink.None; // the floor of the mouth, a little higher inside the cheeks; unseen while shut
			return !chin(x, y, z) ? Ink.None : r < (R - 0.9f) * (R - 0.9f) ? dark : flesh(x, y, z);
		});
		Teeth(1);
		s.End(); s.Pop();
		void Teeth(int odd) {
			for (int i = -5; i <= 5; i++) { // upper and lower teeth by turns, the last upper ones are fangs
				if ((i & 1) != odd) continue;
				float x = i * 0.75f, y = low + grin(x), open = gape * (1 - x * x / 26), z = (float)Math.Sqrt(Math.Max(1, (R - 0.7f) * (R - 0.7f) - x * x - y * y));
				bool upper = odd == 0;
				float h = upper ? Math.Abs(i) == 4 ? open * 1.9f : open * 1.4f : open * 1.1f;
				s.Box(x, upper ? y + open - h / 2 + 0.2f : y - open + h / 2 - 0.2f, z, 0.9f, h, 1.2f, upper ? cream : tooth);
			}
		}

		// ---- the eye
		s.Push();
		s.Move(0, 2.2f, 7.6f - p.Eye * 0.9f);
		float e = p.Eye, lid = e + 0.7f;
		s.Bone("eye");
		s.Turn(0, -p.LookUp);
		float iris = p.Heat == 2 ? 2.6f : 2.1f, pupil = p.Heat == 2 ? 1.3f : 1;
		s.Ball(0, 0, 0, e, e, e, (x, y, z) => {
			if (z < -1.5f) return Ink.None; // deep in the ball
			if (z > 0) {
				float r = (float)Math.Sqrt(x * x + y * y);
				if (r < pupil) return p.Heat == 2 ? white : p.Heat == 1 ? glow : dark;
				if (r < iris) return p.Heat == 2 ? glow : p.Heat < 0 ? faded : red;
				if (p.Heat > 0 && r < iris + 0.6f) return cream;
			}
			return y < -e * 0.55f ? cream : white;
		});
		if (p.Heat == 0) { s.Painting = true; s.Box(0.85f, 0.85f, e - 0.5f, 1, 1, 3, white); s.Painting = false; } // a glint
		s.Move(0, 0, e + 0.5f); s.Bone("blaze", true); s.Move(0, 0, -e);
		s.Ball(0, 0, 0, e, e, e, (x, y, z) => { float r = x * x + y * y; return z < 1.6f || r > 3.1f * 3.1f ? Ink.None : r < 1.3f * 1.3f ? white : r < 2.6f * 2.6f ? glow : cream; });
		s.End();
		s.Bone("flash", true);
		s.Fill(0, 0, 0.1f, 2.5f, 2.5f, 0.5f, (x, y, z) => x * x + y * y < 2.5f * 2.5f, (x, y, z) => white);
		s.End();
		s.Bone("ray", true);
		s.Limb(0, 0, 0, 0, 0, 10.5f, 1.5f, 0.8f, (x, y, z) => z < 4 ? glow : z < 7 ? cream : white);
		s.End();
		s.End();
		// the lids: shells round the eyeball, the upper one drawn down in the middle to a scowl
		Ink edge = p.Heat > 0 ? halo : lilac;
		for (int part = 0; part < 2; part++) { bool top = part == 0; s.Bone(top ? "lidUp" : "lidLow"); s.Ball(0, 0, -0.3f, lid, lid, lid, (x, y, z) => {
			if (y > 0 != top || z < (top ? -3.4f : -2.5f)) return Ink.None;
			float up = y - (p.Upper + Math.Abs(x) * 0.2f - 0.3f - z * 0.05f), down = -y - p.Lower + x * x * 0.03f;
			if (z > -0.5f && up < 0 && down < 0) return Ink.None;
			return z > 0 && up >= 0 && up < 0.6f || z > 0 && down >= 0 && down < 0.6f ? edge : up >= 0 ? rim : skin;
		}); s.End(); }
		s.Bone("halo", true); s.Size(1 / 1.6f); // built small, so that it is made of fewer, larger cubes
		s.Ball(0, 0, 0, 4.85f, 4.85f, 4.85f, (x, y, z) => z < -0.9f || y < -3.3f || x * x + y * y < 3.7f * 3.7f && z > 0 ? Ink.None : z < 0.6f ? lilac : halo);
		s.End();
		s.Move(0, 0, e + 1); s.Bone("motes", true);
		for (int i = 0; i < 8; i++) { float a = i * 45 + i * 7 % 5 * 5, far = 8.5f + i * 5 % 7 * 0.55f, w = 0.8f + i % 3 * 0.25f; s.Box(far * Sculptor.Cos(a), far * Sculptor.Sin(a), i * 5 % 4 * 1.2f, w, w, w, i % 3 == 0 ? glow : (i & 1) == 0 ? halo : white); }
		s.End();
		s.Bone("sparks", true);
		for (int i = 0; i < 8; i++) { float w = (i & 1) == 0 ? 1.4f : 1; s.Box(5.2f * Sculptor.Cos(i * 45 + 10), 5.2f * Sculptor.Sin(i * 45 + 10), i % 3 * 0.8f, w, w, w, (i & 1) == 0 ? halo : white); }
		s.End();
		s.Pop();

		s.Pop();

		// ---- the tentacles, laid out from the floor
		s.Push(); s.Move(0, -p.Up, -p.Ahead);
		for (int i = 0; i < tentacles.Length; i++) Tentacle(s, p, i, rim, white);
		s.Pop();

		s.End();
		s.Pop();
	}

	/// Where each tentacle grows (degrees: round from the front to +x, up), its length, the way it bends (degrees round its own axis, 0 up),
	/// how far it curls up at the end and how strongly it winds, in degrees.
	static readonly (float round, float up, float length, float way, float curl, float wind)[] tentacles = {
		(72, 58, 10.5f, 170, 95, -50), (-76, 56, 9.5f, -170, 75, -60), // the two on top
		(84, 14, 10, 5, 165, -45), (-86, 22, 9.5f, 175, -45, 75), (74, -26, 9, 172, -85, 60), (-72, -16, 10.5f, -8, 190, -50), // the sides
		(24, -66, 6.5f, -75, 160, -45), (-58, -52, 9, -95, 165, 40), (165, -58, 7.5f, -80, 150, 50), // underneath
		(140, 38, 9, 25, 110, -60), (-140, 26, 9.5f, -120, 160, -50), (158, 2, 8.5f, 150, 150, 55), (-150, -24, 9, 20, 120, -60), // the back
	};

	/// One tentacle: it leaves the ball straight out, winds to and fro and curls up at the end.
	static void Tentacle(Sculptor s, in Pose p, int i, Ink ink, Ink bulb) {
		var d = tentacles[i];
		float cu = Sculptor.Cos(d.up), su = Sculptor.Sin(d.up), cr = Sculptor.Cos(d.round), sr = Sculptor.Sin(d.round), cw = Sculptor.Cos(d.way), sw = Sculptor.Sin(d.way);
		// out: away from the ball; to: square to it, the way it bends
		float ox = cu * sr, oy = su, oz = cu * cr, tx = -su * sr * cw + cr * sw, ty = cu * cw, tz = -su * cr * cw - sr * sw;
		float c = Sculptor.Cos(p.Bow), b = Sculptor.Sin(p.Bow), h = oy; // turned with the ball
		oy = h * c - oz * b; oz = h * b + oz * c; h = ty; ty = h * c - tz * b; tz = h * b + tz * c;
		float wide = 1 + (1 - p.Flat) * 0.5f, x = ox * (R - 0.8f) * wide, y = p.Up + oy * (R - 0.8f) * p.Flat, z = p.Ahead + oz * (R - 0.8f) * wide;
		const int N = 12; int links = Links(i);
		const float Thick = 1, Thin = 0.6f;
		float step = d.length * (1 + p.Spread * 0.08f) / N, r = Thick, beat = p.Sway * ((i & 1) == 0 ? 22 : -22), curl = d.curl * (1 - p.Spread * 0.2f);
		for (int n = 1; n <= N; n++) {
			float t = n / (float)N, a = d.wind * Sculptor.Sin(t * 330) + curl * t * t + beat * t, ca = Sculptor.Cos(a), sa = Sculptor.Sin(a);
			if ((n - 1) % (N / links) == 0) { // the next link: z along it, y to the side to which it curls
				float k0 = d.curl < 0 ? -1 : 1;
				s.Push(); Along(s, x, y, z, ox * ca + tx * sa, oy * ca + ty * sa, oz * ca + tz * sa, (tx * ca - ox * sa) * k0, (ty * ca - oy * sa) * k0, (tz * ca - oz * sa) * k0, TentacleNames[i] + ((n - 1) / (N / links) + 1));
			}
			float dx = ox * ca + tx * sa, dy = oy * ca + ty * sa, dz = oz * ca + tz * sa - p.Trail * 0.22f * t; // the wind of flying bends it back
			if (p.Floor) dy = dy * 0.5f - t * 1.1f; // limp
			float nx = x + dx * step, ny = y + dy * step, nz = z + dz * step, k = Thick + (Thin - Thick) * t;
			if (p.Floor && ny < 1) ny = 1;
			s.Limb(x, y, z, nx, ny, nz, r, k, ink);
			x = nx; y = ny; z = nz; r = k;
		}
		s.Ball(x, y, z, 1.15f, bulb);
		for (int n = 0; n < links; n++) { s.End(); s.Pop(); }
	}

	/// Begins a part at (x, y, z) with its z axis along f and its y axis along u, and goes on in the old axes.
	static void Along(Sculptor s, float x, float y, float z, float fx, float fy, float fz, float ux, float uy, float uz, string name) {
		const double Deg = 180 / Math.PI;
		float yaw = (float)(Math.Atan2(fx, fz) * Deg), pitch = (float)(Math.Asin(Math.Max(-1, Math.Min(1, -fy))) * Deg);
		float sy = Sculptor.Sin(yaw), cy = Sculptor.Cos(yaw), sp = Sculptor.Sin(pitch), cp = Sculptor.Cos(pitch);
		float roll = (float)(Math.Atan2(cy * ux - sy * uz, sy * sp * ux + cp * uy + cy * sp * uz) * Deg);
		s.Move(x, y, z); s.Turn(yaw, pitch, roll);
		s.Bone(name);
		s.Turn(0, 0, -roll); s.Turn(0, -pitch); s.Turn(-yaw); s.Move(-x, -y, -z);
	}
}
}
