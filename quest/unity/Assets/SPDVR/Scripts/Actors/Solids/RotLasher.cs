// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid rotLasher = new RotLasherBody();
	static readonly Moves rotLasherMoves = new RotLasherMoves();

	static partial void Sheet_rot_lasher(string key, int fx, int fy, ref CharLook l) {
		if (key != "rot_lasher") return;
		Give(ref l, rotLasher);
		if (fx < 3 * 12) { l.Moves = rotLasherMoves; l.RestX = 0; } // from frame 3 on it dies
	}
}

/// Original (RotLasherSprite, 12 x 16 px): idle and run are one still frame, 0: the vine stands like a question mark, the stem leaning back from its roots,
/// its top bent over, the tip pointing forwards. Attack 0 1 2 2 1 at 24 fps (0.21 s, then the blow lands): the roots stay where they are, the middle of the stem
/// snaps forwards from its backward bow until it stands upright (1), then the crook stretches and the tip darts ahead, 3 px further than at rest, and dips (2);
/// it stays there for two frames and is already on its way back (1) when the blow counts. A whip or a striking snake. It is rooted to the spot, sees one cell
/// far and has no spell or shot, so there is no other motion. The blow cripples the legs for two turns.
sealed class RotLasherMoves : Moves {
	public RotLasherMoves() { Idle = new RotLasherIdle(); Attack = new RotLasherAttack(); }
}

/// A vine that grows out of a knot of roots, leans back like a snake and carries a long bud which splits into three toothed jaws.
/// The original shows it from the side: what points to the right there is the head, and looks forwards here.
/// Frames: 0 idle, 1 2 lashing out (played 0 1 2 2 1), 3-6 dying: it loses its colour and sinks, but stays an arch whose head hangs down. The rest is empty.
/// Parts ("<" = sits on):
/// body: only the middle of the knot of roots, which stays where it is. root1-root5: the roots on the floor, from the front at the right (+x) over the
///   right, the back (3) and the left to the front at the left; tip1, tip3, tip5 < root1, 3, 5: the ends of the long ones. Each looks along its own root: pitch < 0 lifts it,
///   yaw sweeps it sideways (> 0: the way the numbers run).
/// stem1 (with the thick foot), stem2 < stem1 ... stem6 < stem5: the links of the stem from the roots to the neck. All have the axes of the body: pitch > 0 bends
///   forwards what is above, < 0 back, yaw turns it round the upright, roll leans it to +x. At rest 1-3 lean back, 4 rises, 5 and 6 lead forwards.
///   To reach out as in frame 2: pitch 19 30 9 -19 -18 -14 for 1-6, and about -11 for the head.
/// coil < stem2: the loose ends of the two strands that wind round the stem. Size x z loosens them, small yaw winds them.
/// head < stem6: the whole bud; pitch > 0 nods, yaw looks to +x, roll turns it round its own length.
/// jawD (below), jawL, jawR (above, at -x and +x) < head: the petals. Each has y pointing outwards from the middle of the mouth: pitch < 0 OPENS it; -15 half open, -30 wide, -40 the most.
/// fangsD, fangsL, fangsR < their jaw: HIDDEN, three fangs each; Show = 1 only while the jaws are open by more than about 15, or they stick out.
/// tongue < head: dark and pointed, fills the hollow bud while it is shut; pivot in the throat, z to the mouth: Size z (0.4) draws it in, which the open jaws need to look hollow; > 1 darts it out.
/// sepals < head: the three small leaves behind the jaws, pointing back; Size x y (1.3) flares them like a collar, Move z slides them.
sealed class RotLasherBody : Solid {
	// ---- poses. Stem: x, y, z of the points it runs through, from the roots to the neck
	static readonly float[][] Stem = {
		new[] { 0, 1, 0,  0.7f, 3.5f, -0.3f,  1.5f, 6, -2.2f,  1, 8.6f, -3.6f,  -0.5f, 11, -2.7f,  -0.8f, 12, -0.6f,  0, 11.7f, 1 },
		new[] { 0, 1, 0,  0.7f, 3.5f, -0.1f,  1.5f, 6, -1.2f,  1, 8.6f, -1.6f,  -0.5f, 10.7f, 0,  -0.8f, 11.3f, 2.4f,  0, 10.7f, 4.3f },
		new[] { 0, 1, 0,  0.7f, 3.3f, 0.5f,  1.5f, 5.6f, 1,  1, 7.8f, 2.3f,  -0.5f, 9.2f, 4.6f,  -0.8f, 9.4f, 7.2f,  0, 8.8f, 9.2f },
		new[] { 0, 1, 0,  0.7f, 3.5f, -0.3f,  1.5f, 6, -2.2f,  1, 8.6f, -3.2f,  -0.5f, 11, -1.8f,  -0.8f, 11.3f, 0.6f,  0, 10, 2.2f },
		new[] { 0, 1, 0,  0.7f, 3.2f, -0.4f,  1.5f, 5.4f, -1.9f,  1, 7.6f, -2.4f,  -0.5f, 9.2f, -0.8f,  -0.8f, 8.8f, 1.8f,  0, 7.1f, 3.1f },
		new[] { 0, 1, 0,  0.7f, 3, -0.5f,  1.5f, 5, -1.7f,  1, 7, -1.9f,  -0.5f, 8.4f, -0.4f,  -0.8f, 8.3f, 1.7f,  0, 7.2f, 2.8f },
		new[] { 0, 1, 0,  0.6f, 2.6f, -0.5f,  1.2f, 4.3f, -1.3f,  0.8f, 5.9f, -1.3f,  -0.3f, 7, 0,  -0.6f, 7, 1.7f,  0, 6.2f, 2.6f },
	};
	// Nod: how far the head looks down. Gape: degrees each jaw opens. Roll: the head hangs a little askew
	static readonly float[] Nod = { 8, 6, 4, 40, 58, 74, 84 }, Gape = { 4, 18, 34, 6, 6, 5, 4 }, Roll = { 0, 0, 0, 0, 6, 6, 6 };
	// Where the light and the dark pixel of each dying frame are
	static readonly int[] LightX = { 4, 5, 6, 7 }, LightY = { 3, 4, 5, 7 }, DarkX = { 5, 6, 5, 6 }, DarkY = { 3, 4, 5, 7 };

	const float Base = 1.35f, Neck = 0.9f;
	const int Steps = 5;

	public override void Build(Sculptor s) {
		int f = Math.Min(s.Column, 6);
		Ink shine, light, mid, dark;
		if (f < 3) { shine = s.At(4, 3); dark = s.At(5, 3); light = s.At(3, 4); mid = s.At(3, 5); }
		else { s.BaseX = f * s.FrameW; shine = light = mid = s.At(LightX[f - 3], LightY[f - 3]); dark = s.At(DarkX[f - 3], DarkY[f - 3]); }

		// The kit makes each later part a hair thicker: with moving parts the roots come last; in one piece they come first, under the stem
		// ---- the stem: pale belly, darker back with a dark patch every few px
		var p = Stem[f];
		int parts = p.Length / 3 - 1, n = parts * Steps;
		float ax = p[0], ay = p[1], az = p[2], done = 0;
		s.Ball(0, 0.3f, 0, 2.9f, 1.9f, 2.9f, dark);
		if (!s.Rigged) { Roots(s, p, mid, dark); for (int i = 0; i < 2; i++) Coils(s, p, i, light, dark); }
		for (int i = 1; i <= n; i++) {
			int link = (i - 1) / Steps;
			if ((i - 1) % Steps == 0) { Part(s, StemNames[link], ax, ay, az); if (link == 0 && s.Rigged) Coils(s, p, 0, light, dark); }
			At(p, i / (float)Steps, out float bx, out float by, out float bz);
			float ra = Base + (Neck - Base) * (i - 1) / n, rb = Base + (Neck - Base) * i / n, from = done;
			s.Push();
			float l = Aim(s, ax, ay, az, bx, by, bz);
			s.Limb(0, 0, 0, 0, 0, l, ra, rb, (x, y, z) => {
				float along = (from + z) / 2.6f; along -= (float)Math.Floor(along);
				return y > 0.35f * ra ? along < 0.4f ? dark : mid : y < -0.3f * ra ? light : mid;
			});
			if (i % 5 == 3 && i < 22) { // thorns, left and right in turn, leaning up the stem
				float side = i % 10 == 3 ? 1 : -1;
				s.Limb(side * ra * 0.6f, ra * 0.5f, 0, side * (ra + 0.5f), ra + 0.7f, 0.9f, 0.7f, 0.5f, dark);
			}
			s.Pop();
			done += l; ax = bx; ay = by; az = bz;
		}

		// ---- the head
		s.Push();
		s.Move(ax, ay, az);
		s.Turn(0, Nod[f]);
		s.Turn(0, 0, Roll[f]);
		s.Bone("head");
		Head(s, Gape[f], f == 0, shine, light, mid, dark);
		s.End();
		s.Pop();
		for (int i = parts - 1; i >= 0; i--) { if (i == 1 && s.Rigged) Coils(s, p, 1, light, dark); EndPart(s); }
		if (s.Rigged) Roots(s, p, mid, dark);
	}

	/// The bare stem from step a to step b, to carve with.
	static void Tube(Sculptor s, float[] p, int a, int b) {
		int n = (p.Length / 3 - 1) * Steps;
		At(p, a / (float)Steps, out float ax, out float ay, out float az);
		for (int i = a + 1; i <= b; i++) {
			At(p, i / (float)Steps, out float bx, out float by, out float bz);
			s.Limb(ax, ay, az, bx, by, bz, Base + (Neck - Base) * (i - 1) / n, Base + (Neck - Base) * i / n, Ink.None);
			ax = bx; ay = by; az = bz;
		}
	}

	static readonly string[] RootNames = { "root1", "root2", "root3", "root4", "root5" }, TipNames = { "tip1", "tip3", "tip5" },
		StemNames = { "stem1", "stem2", "stem3", "stem4", "stem5", "stem6" },
		JawNames = { "jawD", "jawL", "jawR" }, FangNames = { "fangsD", "fangsL", "fangsR" };

	/// Begins a part that turns round this point and looks to yaw; shapes inside still count from where it was called.
	static void Part(Sculptor s, string name, float x, float y, float z, float yaw = 0) {
		s.Push(); s.Move(x, y, z); s.Turn(yaw); s.Bone(name); s.Turn(-yaw); s.Move(-x, -y, -z);
	}
	static void EndPart(Sculptor s) { s.End(); s.Pop(); }

	/// Five roots reach out over the floor.
	static void Roots(Sculptor s, float[] p, Ink mid, Ink dark) {
		for (int i = 0; i < 5; i++) {
			float a = 36 + i * 72, sx = Sculptor.Sin(a), sz = Sculptor.Cos(a), reach = i % 2 == 0 ? 4.3f : 3.7f, bend = Sculptor.Sin(a + 25), bendZ = Sculptor.Cos(a + 25);
			Ink top = i % 2 == 0 ? mid : dark;
			Part(s, RootNames[i], sx, 1.8f, sz, a);
			s.Limb(sx, 1.8f, sz, sx * 2.6f, 0.9f, sz * 2.6f, 1.1f, 0.9f, top);
			if (s.Rigged) { s.Carving = true; Coils(s, p, 0, top, top); s.Carving = false; } // the strands are on top
			if (i % 2 == 0) Part(s, TipNames[i / 2], sx * 2.6f, 0.9f, sz * 2.6f, a);
			s.Limb(sx * 2.6f, 0.9f, sz * 2.6f, bend * reach, 0.4f, bendZ * reach, 0.9f, 0.6f, top);
			if (i % 2 == 0) EndPart(s);
			EndPart(s);
		}
	}

	/// The strands round the foot of the stem, as far as they belong to this link of it: 0 or 1.
	static void Coils(Sculptor s, float[] p, int link, Ink light, Ink dark) {
		if (link > 0) Part(s, "coil", 0.7f, 3.5f, -0.3f);
		for (int strand = 0; strand < 2; strand++) {
			float px = 0, py = 0, pz = 0;
			for (int i = 0; i <= 8; i++) {
				float a = strand * 180 + i * 38, r = 1.9f - i * 0.09f, x = Sculptor.Sin(a) * r, y = 0.8f + i * 0.55f, z = Sculptor.Cos(a) * r - 0.1f;
				if (i > link * 5 && (link > 0 || i <= 5)) s.Limb(px, py, pz, x, y, z, 1 - i * 0.04f, 0.96f - i * 0.04f, strand == 0 ? dark : light);
				px = x; py = y; pz = z;
			}
		}
		if (link == 0) return;
		// where the strands sink into the stem the stem is on top
		if (s.Rigged) { s.Carving = true; Tube(s, p, 0, 2 * Steps); s.Carving = false; }
		EndPart(s);
	}

	/// A long bud of three petals, the jaws: two above, one below. Neck at the origin, mouth along z.
	static void Head(Sculptor s, float gape, bool moving, Ink shine, Ink light, Ink mid, Ink dark) {
		const float Long = 5.6f, Thick = 2.1f;
		s.Ball(0, 0, 0.4f, 1.3f, 1.3f, 1.5f, dark);
		// the sepals that held the bud, folded back against the neck
		Part(s, "sepals", 0, 0, 1);
		for (int i = 0; i < 3; i++) {
			s.Push();
			s.Turn(0, 0, i * 120);
			s.Limb(0, 1, 1, 0, 1.9f, -0.9f, 0.8f, 0.5f, dark);
			s.Pop();
		}
		EndPart(s);
		for (int i = 0; i < 3; i++) {
			s.Push();
			s.Turn(0, 0, 180 + i * 120);
			s.Move(0, 0, 0.3f);
			s.Bone(JawNames[i]);
			s.Turn(0, -gape);
			// a third of a pointed bud, hollow once it opens
			s.Fill(0, Thick / 2, Long / 2, Thick, Thick / 2 + 0.1f, Long / 2, (x, y, z) => {
				y += Thick / 2;
				float w = Thick * Width((z + Long / 2) / Long), r = (float)Math.Sqrt(x * x + y * y);
				return y > 0 && Math.Abs(x) <= y * 1.75f && r <= w && (gape < 15 && !moving || r > w - 1.1f);
			}, (x, y, z) => {
				y += Thick / 2;
				float w = Thick * Width((z + Long / 2) / Long), r = (float)Math.Sqrt(x * x + y * y);
				if (r < w - 0.6f || z > -1 && Math.Abs(x) > y * 1.75f - 0.55f) return dark; // the throat and the seams
				return Math.Abs(x) < 0.5f ? shine : light;
			});
			if (gape > 20 || moving) { // fangs, which point inwards; no room for them while the mouth is shut
				if (moving) { s.Push(); s.Move(0, 1.4f, Long * 0.65f); s.Bone(FangNames[i], true); s.Move(0, -1.4f, -Long * 0.65f); }
				float w = Thick * Width(0.85f);
				s.Limb(0, w, Long * 0.86f, 0, w - 1.7f, Long * 0.95f, 0.65f, 0.45f, shine);
				w = Thick * Width(0.55f);
				foreach (int side in new[] { -1, 1 }) s.Limb(side * w * 0.75f, w * 0.5f, Long * 0.55f, side * w * 0.6f, w * 0.5f - 1.4f, Long * 0.62f, 0.6f, 0.45f, shine);
				if (moving) EndPart(s);
			}
			s.End();
			s.Pop();
		}
		if (moving) { // the jaws are hollow: the tongue fills them while they are shut
			s.Push(); s.Move(0, 0, 1.3f); s.Bone("tongue"); s.Move(0, 0, -1.3f);
			s.Fill(0, 0, 0.3f + Long / 2, Thick, Thick, Long / 2, (x, y, z) => x * x + y * y <= Sq(Math.Max(0, Thick * Width((z + Long / 2) / Long) - 0.7f)), (x, y, z) => dark);
			s.End(); s.Pop();
		}
	}
	static float Sq(float x) => x * x;
	static float Width(float t) => t <= 0 || t >= 1 ? 0 : t < 0.35f ? 0.6f + t * 1.14f : 1 - (t - 0.35f) * (t - 0.35f) * 1.9f;

	/// Goes to a and turns z towards b; y stays on the outer side of the bow, the back of the stem. Gives the distance.
	static float Aim(Sculptor s, float ax, float ay, float az, float bx, float by, float bz) {
		float x = bx - ax, y = by - ay, z = bz - az, l = Math.Max(0.02f, (float)Math.Sqrt(x * x + y * y + z * z));
		s.Move(ax, ay, az);
		s.Turn(0, (float)(Math.Atan2(-y, z) * 180 / Math.PI));
		s.Turn((float)(Math.Asin(x / l) * 180 / Math.PI));
		return l;
	}

	/// A smooth curve through all points.
	static void At(float[] p, float t, out float x, out float y, out float z) {
		int last = p.Length / 3 - 1, i = Math.Min((int)t, last - 1);
		float u = t - i;
		float One(int k) {
			float a = p[Math.Max(0, i - 1) * 3 + k], b = p[i * 3 + k], c = p[(i + 1) * 3 + k], d = p[Math.Min(last, i + 2) * 3 + k];
			return b + 0.5f * u * (c - a + u * (2 * a - 5 * b + 4 * c - d + u * (3 * (b - c) + d - a)));
		}
		x = One(0); y = One(1); z = One(2);
	}
}
}
