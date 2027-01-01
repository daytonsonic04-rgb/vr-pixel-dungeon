// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid fungalCore = new FungalCoreBody();
	static readonly Moves fungalCoreMoves = new FungalCoreMoves();

	static partial void Sheet_fungal_core(string key, int fx, int fy, ref CharLook l) {
		if (key != "fungal_core") return;
		Give(ref l, fungalCore);
		l.Stance = Stance.Fixed;
		l.Moves = fungalCoreMoves; l.RestX = 0;
	}
}

/// Original (FungalCoreSprite, FungalCore): one single frame, 0, for idle, run, attack, zap and death: a giant mushroom that stands stock-still and never
/// turns (turnTo does nothing). It is passive and rooted: it waits to be cut down, and the sentries round it fight. Only when noise or rage wakes
/// it (beckon: scroll of rage and the like) does it strike, at whoever stands beside it, and always misses (attackSkill 0): the picture stands still for
/// 1 frame at 24 fps and the blow counts. Nothing ever calls its zap. So there is one idle and one attack. The body stands in
/// quarter turns, its front on the viewer's side: the attack strikes forwards, but its spores fly on all sides.
sealed class FungalCoreMoves : Moves {
	public FungalCoreMoves() { Idle = new FungalCoreIdle(); Attack = new FungalCoreAttack(); }
}

/// The gigantic mushroom of the fungal cave: a heavy, lopsided cap with warts and gills that hangs down at -x, on a short bent
/// stem with roots, and its young round the foot. The original has one frame for everything (a mushroom tile, three times as big).
/// Parts (Size also stretches the parts inside; to lengthen the stem, move "cap" up by at most 3 px):
///   body: the thick foot with its roots, which hold it in the ground: never moves.
///   stem: lower half, pivot in the foot; in it ring (the torn collar) and neck (upper half, pivot inside the ring); in neck: cap.
///   cap: the whole hat, pivot where the stem enters it, its axes tilted like the hat (Squash flattens it properly). In it:
///     skirt0-skirt4: the rim in 5 pieces, counted from the front over +x round the back (middles at 17, 76, 151, 244, 318 degrees),
///       z outwards; negative pitch lifts and opens the rim, positive lets it droop. At most 10 degrees, or their warts sink in.
///     wart0-wart10: y points out of the cap: Size swells them, Y pushes them out. Front: 0, 1, 4 and, on the rim, 2; 0 1 5 7 9 10 sit on the
///       crown, 2 3 4 6 8 on the rim (they move with their skirt piece).
///     glow (hidden): bars of bright green light in the hollow under the cap, between the gills.
///   youngR, youngL, youngB: the young ones in front at +x, in front at -x, and behind, pivot at the foot; in each its capR, capL, capB.
///   spore0-spore9 (hidden): balls of spores under the rim, all round at 36 degrees each, 0 in front; z points outwards: move them along Z and Y. They hang on nothing.
sealed class FungalCoreBody : Solid {
	const float Radius = 12.6f, Dome = 11.6f, Lip = 3.4f;

	/// Places of the warts on the cap: degrees round it (0 = front, 90 = +x), how far out from the top (0-1), radius, colour
	/// (0 dark green, 1 bright green, 2 olive). Those in front are where the original has them.
	static readonly float[] warts = {
		-28, 0.62f, 2.5f, 1,   34, 0.5f, 2.3f, 2,   22, 0.9f, 2.5f, 0,   72, 0.84f, 2.5f, 0,   -50, 0.93f, 2.5f, 0,
		112, 0.5f, 2.5f, 1,   136, 0.88f, 2.5f, 0,   178, 0.68f, 2.5f, 1,   -142, 0.9f, 2.5f, 0,   -98, 0.72f, 2.5f, 1,   -130, 0.36f, 2.3f, 2,
	};

	static readonly string[] skirts = { "skirt0", "skirt1", "skirt2", "skirt3", "skirt4" },
		wartNames = { "wart0", "wart1", "wart2", "wart3", "wart4", "wart5", "wart6", "wart7", "wart8", "wart9", "wart10" },
		spores = { "spore0", "spore1", "spore2", "spore3", "spore4", "spore5", "spore6", "spore7", "spore8", "spore9" };
	/// Where the pieces of the rim meet, in degrees: never on a wart. Hinge: how far out they turn, in px.
	static readonly float[] edges = { -14, 47, 104, 197, 290, 346 };
	const float Hinge = 8.5f;
	/// The piece of the rim that carries this wart, or -1: the crown.
	static int Rim(int wart) {
		if (warts[wart + 1] < 0.8f) return -1;
		float a = warts[wart]; if (a < edges[0]) a += 360;
		int k = 0; while (a > edges[k + 1]) k++;
		return k;
	}

	public override void Build(Sculptor s) {
		// ---- pose
		float squash = 0, tilt = -10, sway = 0; // squash: lower and wider, 0-0.2; tilt: of the cap, to +x; sway: of the cap, forwards

		Ink lime = s.At(7, 1), olive = s.At(16, 4), moss = s.At(25, 7), edge = s.At(4, 1), bright = s.At(10, 4), green = s.At(16, 7), deep = s.At(13, 13),
			dark = s.At(13, 19), stalk = s.At(13, 22), pale = s.At(13, 25);

		// ---- the young ones (first: the higher the number of a part, the further the kit moves its faces out)
		Young(s, "youngR", "capR", 9, 5, 6, 3.3f, -2, lime, olive, bright, pale, deep);
		Young(s, "youngL", "capL", -8, 6, 4.5f, 2.6f, 1.5f, lime, olive, green, pale, deep);
		Young(s, "youngB", "capB", -4, -9, 5, 3, 1, lime, olive, bright, pale, deep);

		// ---- stem: pale at the foot, darker up in the shadow of the cap
		Ink Stem(float z) => z > 7.8f ? dark : z > 5 ? stalk : pale;
		s.Ball(0.5f, 0.6f, 0, 4, 2.8f, 4, pale);
		for (int i = 0; i < 5; i++) { // roots
			float a = i * 72 + 36, r = i % 2 == 0 ? 7.4f : 6.2f;
			s.Limb(0.5f + 2.5f * Sculptor.Sin(a), 1.2f, 2.5f * Sculptor.Cos(a), 0.5f + r * Sculptor.Sin(a + 14), 0.2f, r * Sculptor.Cos(a + 14), 1.5f, 0.9f, pale);
		}
		// two halves that overlap inside the ring
		s.Push(); s.Move(0.5f, 1, 0); s.Bone("stem"); s.Move(-0.5f, -1, 0);
		s.Limb(0.5f, 1, 0, 0, 13.5f, 0, 2.9f, 2.1f, (x, y, z) => z < 6.5f ? Stem(z) : Ink.None);
		s.Push(); s.Move(0.2f, 6.25f, 0); s.Bone("neck"); s.Move(-0.2f, -6.25f, 0);
		s.Limb(0.5f, 1, 0, 0, 13.5f, 0, 2.9f, 2.1f, (x, y, z) => z >= 4.5f ? Stem(z) : Ink.None);
		s.Box(0, 16.5f, 0, 3, 4, 3, dark); // goes on inside the cap, for when that rises

		// ---- cap, in steps of a whole px: as chunky as the original, and a quarter of the triangles
		float ct = Sculptor.Cos(tilt), st = Sculptor.Sin(tilt), cs = Sculptor.Cos(sway), ss = Sculptor.Sin(sway), wide = 1 + squash * 0.5f, high = 1 - squash;
		void Own(ref float x, ref float y, ref float z) { // from the cell to the cap's own axes
			x = (float)Math.Floor(x) + 0.5f; y = (float)Math.Floor(y) + 0.5f; z = (float)Math.Floor(z) + 0.5f;
			float v = y * cs + z * ss, w = z * cs - y * ss, u = x * ct - v * st;
			y = (x * st + v * ct) / high; x = u / wide; z = w / wide;
		}
		float cap = 14 - (float)Math.Round(squash * 6);
		Skin skin = (x, y, z) => {
			Own(ref x, ref y, ref z);
			float r = Out(x, z), a = (float)Math.Atan2(x, z);
			if (y < 0 && r < 0.88f) return Gill(x, z, r) ? deep : edge;
			return y < -1.2f ? moss : y < 3.6f + 1.5f * (float)Math.Sin(a * 3 - 0.6f) + 0.6f * (float)Math.Sin(a * 5) ? olive : lime;
		};
		bool Flesh(float x, float y, float z, float r) => r <= 1 && (y > 0 ? y <= Top(r) : y >= Under(r) + (Gill(x, z, r) ? 1 : 0));
		bool Core(float x, float z, float half) => Math.Abs(x) <= half && Math.Abs(z) <= half && Math.Abs(x) + Math.Abs(z) <= half * 1.45f;
		const float Neck = 12;
		s.Push(); s.Move(0, Neck, 0); s.Turn(0, 0, tilt); s.Bone("cap"); s.Turn(0, 0, -tilt); s.Move(0, -Neck, 0);
		// the crown, and a core that reaches some way under the rim. Flat cuts, which make few faces
		s.Fill(0, cap, 0, 17, 16, 17, (x, y, z) => {
			bool core = y >= 2 || Core(x, z, 9);
			Own(ref x, ref y, ref z);
			float r = Out(x, z);
			return (core || y < 0 && r < 0.88f) && Flesh(x, y, z, r);
		}, (x, y, z) => {
			float u = x, h = y, w = z; Own(ref u, ref h, ref w);
			return y < 2 && h > -1 && !Core(x, z, 8) ? olive : skin(x, y, z); // behind the rim
		});
		s.Push(); s.Move(0, cap - 1, 0); s.Turn(0, 0, tilt); s.Bone("glow", true); s.Turn(0, 0, -tilt);
		for (int i = -4; i <= 4; i++) { // bars of light between the gills, as high as the tilted hollow is there
			float x = i * 2 + 0.5f, half = (float)Math.Round(Math.Sqrt(84 - i * i * 4));
			s.Box(x, (float)Math.Round(x * -st * 2) / 2 - 2, 0, 1, 1, half * 2, bright);
		}
		s.End(); s.Pop();
		void Body(ref float x, ref float y, ref float z) { // and back
			float u = x * wide, h = y * high, w = z * wide, v = h * ct - u * st;
			x = u * ct + h * st; y = v * cs - w * ss; z = v * ss + w * cs;
		}
		for (int i = 0; i < warts.Length; i += 4) if (Rim(i) < 0) Wart(i);
		for (int k = 0; k < skirts.Length; k++) {
			float from = edges[k] - 3, to = edges[k + 1] + 3, mid = (edges[k] + edges[k + 1]) / 2, hx = Hinge * Sculptor.Sin(mid), hy = 1, hz = Hinge * Sculptor.Cos(mid);
			Body(ref hx, ref hy, ref hz);
			s.Push(); s.Move(hx, cap + hy, hz); s.Turn(0, 0, tilt); s.Turn(mid); s.Bone(skirts[k]); s.Turn(-mid); s.Turn(0, 0, -tilt); s.Move(-hx, -cap - hy, -hz);
			s.Fill(0, cap, 0, 17, 16, 17, (x, y, z) => {
				if (y > 3 || Core(x, z, 8)) return false;
				Own(ref x, ref y, ref z);
				float r = Out(x, z);
				if (y < 0 && r < 0.88f || !Flesh(x, y, z, r)) return false; // the gills stay with the crown
				float a = (float)(Math.Atan2(x, z) * 180 / Math.PI); if (a < from) a += 360;
				return a >= from && a <= to;
			}, (x, y, z) => {
				float u = x, h = y, w = z; Own(ref u, ref h, ref w);
				return y < 2 && h > -1 && Core(x, z, 9) ? olive : skin(x, y, z); // its inner side
			});
			for (int i = 0; i < warts.Length; i += 4) if (Rim(i) == k) Wart(i);
			s.End(); s.Pop();
		}
		void Wart(int i) {
			float a = warts[i], r = warts[i + 1], big = warts[i + 2], far = Radius * r, x = far * Sculptor.Sin(a), z = far * Sculptor.Cos(a), lie = 75 * r * r;
			float y = Top(Math.Min(0.97f, Out(x, z))), nx = Sculptor.Sin(lie) * Sculptor.Sin(a), ny = Sculptor.Cos(lie), nz = Sculptor.Sin(lie) * Sculptor.Cos(a);
			Body(ref x, ref y, ref z); Body(ref nx, ref ny, ref nz);
			// a ball sunk into the cap, its middle in the middle of a cell, which keeps it round
			float cx = (float)Math.Floor(x - nx) + 0.5f, cy = cap + (float)Math.Floor(y - ny) + 0.5f, cz = (float)Math.Floor(z - nz) + 0.5f;
			s.Push(); s.Move(cx, cy, cz); s.Turn(0, 0, tilt); s.Turn(a, lie); s.Bone(wartNames[i / 4]); s.Turn(0, -lie); s.Turn(-a); s.Turn(0, 0, -tilt);
			s.Fill(0, 0, 0, 3.5f, 3.5f, 3.5f, (p, q, o) => {
				p = (float)Math.Round(p); q = (float)Math.Round(q); o = (float)Math.Round(o);
				return p * p + q * q + o * o <= big * big && (q >= -1 || r > 0.6f);
			}, (p, q, o) => warts[i + 3] == 1 ? bright : warts[i + 3] == 2 ? olive : green);
			s.End(); s.Pop();
		}
		s.End(); s.Pop(); // cap
		s.End(); s.Pop(); // neck
		// the torn ring round the stem, over both halves
		s.Push(); s.Move(0.2f, 6.25f, 0); s.Bone("ring");
		s.Drum(0, 0, 0, 1.5f, 4, 2.6f, (x, y, z) => y < -0.25f ? edge : olive);
		s.End(); s.Pop();
		s.End(); s.Pop(); // stem

		// ---- spores, for the attack
		for (int i = 0; i < spores.Length; i++) {
			s.Push(); s.Turn(i * 36); s.Move(0, 10, 8); s.Bone(spores[i], true);
			// built straight, its edges on those of the voxels, which makes few faces
			float h = i % 3 == 0 ? 1.5f : 1, sx = 8 * Sculptor.Sin(i * 36), sz = 8 * Sculptor.Cos(i * 36);
			s.Turn(-i * 36); s.Move((float)Math.Round(sx) - sx, 0, (float)Math.Round(sz) - sz);
			Ink dust = i % 2 == 0 ? lime : bright;
			if (h > 1) { s.Box(0, 0, 0, 2, 3, 2, dust); s.Box(0, 0, 0, 3, 2, 2, dust); s.Box(0, 0, 0, 2, 2, 3, dust); } else s.Box(0, 0, 0, 2, 2, 2, dust);
			s.End(); s.Pop();
		}
	}

	static float Top(float r) => Dome * (float)Math.Pow(Math.Max(0, 1 - Math.Pow(r, 2.5)), 0.6);
	/// How far out from the middle of the cap, 1 = its rim, which is not quite round.
	static float Out(float x, float z) {
		float a = (float)Math.Atan2(x, z);
		return (float)Math.Sqrt(x * x + z * z) / (Radius + 0.8f * (float)Math.Sin(a * 3 + 0.6f) + 0.3f * (float)Math.Sin(a * 5));
	}
	/// The underside: a lip that hangs down round a hollow.
	static float Under(float r) => r > 0.9f ? -Lip * (float)Math.Sqrt(Math.Max(0, 1 - (r - 0.9f) * (r - 0.9f) / 0.0144f)) : -Lip * (0.35f + 0.65f * r);
	static bool Gill(float x, float z, float r) => r < 0.88f && r > 0.3f && Math.Sin(Math.Atan2(x, z) * 12) > 0;

	/// foot: how far the foot stands aside, so that the stem leans.
	static void Young(Sculptor s, string name, string hat, float x, float z, float height, float r, float foot, Ink top, Ink rim, Ink wart, Ink stem, Ink under) {
		s.Push();
		s.Move(x, 0, z);
		s.Move(foot, 0, 0); s.Bone(name); s.Move(-foot, 0, 0);
		s.Limb(foot, 0, 0, 0, height - 1, 0, 1.3f, 0.9f, stem);
		s.Move(0, height - 1, 0); s.Bone(hat); s.Move(0, 1 - height, 0);
		s.Fill(0, height - 1, 0, r, r, r, (a, b, c) => b >= -1 && a * a + b * b * 1.2f + c * c <= r * r, (a, b, c) => b < 0 && a * a + c * c < r * r * 0.5f ? under : b < 0.5f ? rim : top);
		s.Ball(r * 0.1f, height - 1 + r * 0.72f, r * 0.5f, 0.9f, wart);
		s.Ball(r * 0.6f, height - 1 + r * 0.55f, -r * 0.3f, 0.9f, wart);
		s.Ball(-r * 0.6f, height - 1 + r * 0.55f, -r * 0.25f, 0.9f, wart);
		s.End(); s.End();
		s.Pop();
	}
}
}
