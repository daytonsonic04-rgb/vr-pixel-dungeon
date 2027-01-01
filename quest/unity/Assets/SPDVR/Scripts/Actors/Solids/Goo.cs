// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid goo = new GooBody();
	static readonly Moves gooMoves = new GooMoves();

	static partial void Sheet_goo(string key, int fx, int fy, ref CharLook l) {
		if (key != "goo") return;
		Give(ref l, goo);
		int f = fx / 20;
		if (f != 5 && f != 6) { l.Moves = gooMoves; l.RestX = GooBody.Rest * 20; } // 5 and 6: dying; 7 also ends the pumped blow
	}
}

/// Original (GooSprite), a sheet of 20 x 14 px with one row:
/// idle 2 1 0 0 1 at 10 fps: the heap sinks from drawn up (11 px) to flat and broad (8 px), rests there a moment and rises again, twice a second;
///   the foot stays on the floor and gets broader as the top comes down.
/// attack 8 9 10 at 10 fps (0.3 s, then the blow lands), only at whom it touches: the mass piles up at the back, high behind and low in front;
///   stands up straight and tall; topples forwards, the top hanging far over the victim while the foot drags behind.
/// pump 4 3 2 1 0 at 20 fps, over and over for one or two turns: shoots up to a narrow pillar (15 px) and sags to a flat heap, four times a second.
/// pumpAttack 4 3 2 1 0 7 at 20 fps (0.3 s, then the blow), at up to two cells away: one last pillar that falls in and bursts to a flat puddle
///   over the floor round it. The game tells it from the pumping only by its last frame, 7.
sealed class GooMoves : Moves {
	readonly Motion pump = new GooPump(), burst = new GooBurst();
	public GooMoves() { Idle = new GooIdle(); Attack = new GooAttack(); }
	public override Motion For(Act a, int column, bool far) =>
		a == Act.Other ? column == 7 ? burst : pump : a == Act.Zap ? burst : a == Act.Attack ? Attack : base.For(a, column, far);
	public override IEnumerable<(string name, Motion m)> All() {
		yield return ("idle", Idle); yield return ("attack", Attack); yield return ("pump", pump); yield return ("burst", burst);
	}
}

/// A heavy heap of black slime, round from all sides: a thick dark grey coat runs down in drips over the black mass that spreads on the
/// floor. The original has no eyes, only the big wet shine on its upper left; that marks the front here, smaller ones mark the other sides.
/// Frames: 0-4 from flat to drawn up (idle 2 1 0 0 1, run 3 2 1 2, pumping up 4 3 2 1 0), 5-7 swelling, bursting, a puddle, 8-10 rearing up
/// and falling on its victim.
/// Moving parts (frame 1 only, the middle one between flat and tall, 9.5 px high; all upright parts stand along the body's axes):
///   heap: all of it but the hidden parts, from the middle of the floor: Squash makes it a pillar or a pancake.
///   foot: the black rim on the floor (0-2.5 px). Spread it with Size(x, 1, z), never lift it.
///   belly, waist, chest, crown: the spine, each on the one before, pivots at 1.5, 4, 5.8, 7.4 px. Turn each at most some 12 degrees (belly 7, or it dips into the floor) to bend the heap over,
///     Move it up to 1.5 px to shear it; both together topple it.
///   ring1..ring4: the skin round belly, waist, chest and crown. Size(w, 1, w) one for a swelling that leaves
///     those above alone (waves that run up or down); neighbours should differ by less than 0.1, or an edge shows. ring1 carries the drips.
///   drip0..drip8: the tongues of the coat that run down over the black, from the front left (-38 degrees) round by the front, +x and the back to -74.
///     They hang from the coat's edge at 4 px: Size(1, f, 1), f 0.5 to 1.3 (longer ones reach the floor), makes one run down or draw back; their own z looks outwards.
///   bubble0..bubble3: bulges at the front right (58 degrees), left (-98), back right (146), back left (-158). Size makes them swell and sink.
///   hidden: pool: the flat puddle on the floor, 9 px round. splash0..splash5: tongues that shoot up round the rim, 60 degrees apart, splash0 straight
///     ahead; pivot on the floor, own z outwards (pitch > 0 falls outwards). drop0..drop5: drops inside the heap, own z outwards, first at 20 degrees.
sealed class GooBody : Solid {
	/// The frame whose body is moved.
	public const int Rest = 1;
	struct Pose {
		/// Radius of the heap and its height, in px; how far its foot spreads beyond that; how much narrower the top is than the belly (0-1).
		public float Wide, High, Foot, Taper;
		/// How far the top is ahead of the foot (negative: behind), and how much of the mass has gone there (0-1).
		public float Lean, Surge;
		/// How far the whole heap has slid forwards.
		public float Ahead;
		public Pose(float wide, float high, float foot, float taper, float lean = 0, float surge = 0, float ahead = 0) {
			Wide = wide; High = high; Foot = foot; Taper = taper; Lean = lean; Surge = surge; Ahead = ahead;
		}
	}
	static readonly Pose[] Poses = {
		new Pose(8.2f, 8, 1.2f, 0), new Pose(7.3f, 9.5f, 1, 0.05f), new Pose(6.6f, 11, 1, 0.1f), new Pose(6.2f, 13, 1.1f, 0.18f), new Pose(5.8f, 15, 1, 0.24f),
		new Pose(9, 14, 0.8f, 0), default, default,
		new Pose(6.8f, 11.5f, 1.2f, 0.15f, -4, 0, -1.5f), new Pose(6.3f, 13.5f, 1.1f, 0.15f, 2.5f, 0.1f, 1), new Pose(7, 10.5f, 1.2f, 0.05f, 7.5f, 0.35f, 4),
	};

	/// The drips of the coat: direction (0 = front, 90 = +x), half width in degrees, length as a part of the height.
	static readonly float[,] Drips = {
		{ -38, 13, 0.16f }, { 4, 17, 0.3f }, { 47, 12, 0.14f }, { 84, 18, 0.28f }, { 128, 13, 0.14f }, { 166, 17, 0.3f }, { -152, 12, 0.13f }, { -112, 16, 0.24f }, { -74, 11, 0.1f },
	};
	/// Bulges: direction, height as a part of the whole, radius in px.
	static readonly float[,] Bulges = { { 58, 0.46f, 3 }, { -98, 0.42f, 3.1f }, { 146, 0.5f, 3.1f }, { -158, 0.36f, 2.4f } };
	/// Shines: direction, height, radius; the last ones are only dull gleams on the bulges.
	const int Bright = 3;
	static readonly float[,] Shines = { { -32, 0.76f, 2.3f }, { -14, 0.84f, 1.5f }, { 160, 0.8f, 1.3f }, { 56, 0.66f, 1.3f }, { -104, 0.62f, 1.4f } };

	public override void Build(Sculptor s) {
		int f = s.Column;
		// the last cell of the sheet is empty and never shown: the resting heap
		if (f >= Poses.Length) f = 0;
		Ink coat = s.At(9, 9), black = s.At(9, 13), shine = s.At(6, 8), sheen = s.At(6 * 20 + 1, 5);
		if (f == 6) Burst(s, coat, black, shine, sheen);
		else if (f == 7) Puddle(s, coat, black, sheen);
		else if (f == Rest) Parts(s, Poses[f], coat, black, shine, sheen);
		else Heap(s, Poses[f], coat, black, shine, sheen);
	}

	const float Coat = 0.6f;
	static readonly string[] Spine = { "belly", "waist", "chest", "crown" }, Rings = { "ring1", "ring2", "ring3", "ring4" };
	static readonly float[] Pivots = { 1.5f, 4, 5.8f, 7.4f }, Cuts = { 2.5f, 4.5f, 6.25f, 7.75f, 99 };
	/// Which link of the spine carries a bulge.
	static readonly int[] Carrier = { 1, 0, 1, 0 };
	static float Angle(float x, float z) => (float)(Math.Atan2(x, z) * 180 / Math.PI);

	/// The same heap as Heap makes, in parts.
	static void Parts(Sculptor s, Pose p, Ink coat, Ink black, Ink shine, Ink sheen) {
		float hem = Math.Min(p.High, 11) * 0.42f;
		s.Bone("heap");
		s.Bone("foot"); Slice(s, p, 0, Cuts[0], hem, coat, black); s.End();
		for (int i = 0; i < 4; i++) {
			float y = Pivots[i], up = y - (i > 0 ? Pivots[i - 1] : 0);
			s.Move(0, up, 0); s.Bone(Spine[i]);
			s.Bone(Rings[i]);
			s.Move(0, -y, 0); Slice(s, p, Cuts[i], Cuts[i + 1], hem, coat, black); Gleam(s, p, shine, sheen);
			if (i == 0) for (int d = 0; d < Drips.GetLength(0); d++) Drip(s, p, d, hem, coat);
			for (int b = 0; b < Bulges.GetLength(0); b++) if (Carrier[b] == i) {
				float r = Bulges[b, 2] * Math.Min(1, p.Wide / 7.3f), flat = Math.Min(1, p.High / 11);
				At(p, Bulges[b, 0], Bulges[b, 1], -r * 0.5f, out float bx, out float by, out float bz);
				s.Push(); s.Move(bx, by, bz); s.Turn(Bulges[b, 0]); s.Bone("bubble" + b);
				s.Turn(-Bulges[b, 0]); 
				float ox = Sculptor.Sin(Bulges[b, 0]), oz = Sculptor.Cos(Bulges[b, 0]); // without the half that is always inside
				s.Fill(0, 0, 0, r, r * flat, r, (x, y, z) => x * ox + z * oz > -0.6f && x * x / (r * r) + y * y / (r * r * flat * flat) + z * z / (r * r) <= 1, (x, y, z) => coat);
				s.Move(-bx, -by, -bz); Gleam(s, p, shine, sheen);
				s.End(); s.Pop();
			}
			s.End();
		}
		for (int i = 0; i < 4; i++) s.End();
		s.End();

		s.Bone("pool", true);
		s.Fill(0, 0.5f, 0, 11, 0.5f, 11, (x, y, z) => { float r = 9 + 1.2f * Sculptor.Sin(5 * Angle(x, z) + 70); return x * x + z * z <= r * r; }, (x, y, z) => black);
		s.End();
		for (int i = 0; i < 6; i++) {
			float h = 6.5f + 1.5f * Sculptor.Sin(i * 155 + 30);
			s.Push(); s.Turn(i * 60 + 7 * Sculptor.Sin(i * 137)); s.Move(0, 0, 6); s.Bone("splash" + i, true);
			s.Limb(0, 1.5f, 0, 0, h, 0.5f, 1.5f, 0.75f, (x, y, z) => z > h - 3.5f ? sheen : coat);
			s.End(); s.Pop();
		}
		for (int i = 0; i < 6; i++) {
			s.Push(); s.Turn(20 + i * 60 + 11 * Sculptor.Sin(i * 97)); s.Move(0, 4, 4); s.Bone("drop" + i, true);
			s.Ball(0, 0, 0, 1, i % 3 == 0 ? sheen : coat);
			s.End(); s.Pop();
		}
	}

	/// The heap between two heights. Below it goes on inside its neighbour as a plug, so that nothing gapes when it bends.
	static void Slice(Sculptor s, Pose p, float from, float to, float hem, Ink coat, Ink black) {
		const float Plug = 2.1f;
		float reach = p.Wide + p.Foot + 3, half = p.High / 2;
		s.Fill(0, half, 0, reach, half, reach, (x, y, z) => {
			y += half;
			if (y > to || y < from && (from < 3 || y < from - Plug)) return false; // the belly needs none: black on black
			float r = y >= from ? Radius(p, Angle(x, z), y) + (y > hem ? Coat : 0)
				: Radius(p, Angle(x, z), from) + (y > hem ? Coat : 0) - 0.5f; // upright, close under the neighbour's skin: this shows when the heap bends
			return r > 0 && x * x + z * z <= r * r;
		}, (x, y, z) => y + half > hem || from > hem ? coat : black);
	}

	/// One tongue of the coat, with its root under the coat's edge.
	static void Drip(Sculptor s, Pose p, int i, float hem, Ink coat) {
		float a = Drips[i, 0], reach = p.Wide + p.Foot + 3, half = p.High / 2;
		At(p, a, hem / p.High, 0, out float px, out float py, out float pz);
		s.Push(); s.Move(px, py, pz); s.Turn(a); s.Bone("drip" + i); s.Turn(-a); s.Move(-px, -py, -pz);
		s.Fill(0, half, 0, reach, half, reach, (x, y, z) => {
			y += half; if (y > hem + 1) return false;
			float b = Angle(x, z), d = Math.Abs(b - a); if (d > 180) d = 360 - d;
			if (d >= Drips[i, 1] || y <= hem - Math.Min(p.High, 11) * Drips[i, 2] * (float)Math.Sqrt(1 - d * d / (Drips[i, 1] * Drips[i, 1]))) return false;
			float r = Radius(p, b, y) + (y > hem ? -0.5f : Coat), q = x * x + z * z;
			return q <= r * r && q >= (r - 2.2f) * (r - 2.2f);
		}, (x, y, z) => coat);
		s.End(); s.Pop();
	}

	static void Gleam(Sculptor s, Pose p, Ink shine, Ink sheen) {
		float small = Math.Min(1, p.Wide / 7.3f);
		s.Painting = true;
		for (int pass = 0; pass < 2; pass++) for (int i = 0; i < (pass == 0 ? Shines.GetLength(0) : Bright); i++) {
			At(p, Shines[i, 0], Shines[i, 1], Coat, out float x, out float y, out float z);
			s.Ball(x, y, z, Shines[i, 2] * small + (pass == 0 ? 0.6f : 0), pass == 0 ? sheen : shine);
		}
		s.Painting = false;
	}

	/// Radius of the heap in the direction a (degrees) at the height y.
	static float Radius(in Pose p, float a, float y) {
		float t = Math.Max(0, Math.Min(1, y / p.High));
		float u = Math.Max(0, (t - 0.3f) / 0.7f), r = p.Wide * (float)Math.Sqrt(1 - Math.Pow(u, 2.4)); // straight below, a dome above
		float k = Math.Max(0, Math.Min(1, (t - 0.1f) / 0.8f)); r *= 1 - p.Taper * k * k * (3 - 2 * k);
		r *= 1 + 0.035f * Sculptor.Sin(3 * a + 40);
		float low = Math.Max(0, 1 - y / 3);
		return r + low * low * (p.Foot + 0.9f * Sculptor.Sin(5 * a + 70));
	}
	static float Shift(in Pose p, float y) { float t = y / p.High; return p.Lean * t * (0.6f + 0.4f * t); }

	/// Down to where the coat hangs.
	static float Hem(in Pose p, float a) {
		float most = 0;
		for (int i = 0; i < Drips.GetLength(0); i++) {
			float d = Math.Abs(a - Drips[i, 0]); if (d > 180) d = 360 - d;
			d /= Drips[i, 1];
			if (d < 1) most = Math.Max(most, Drips[i, 2] * (float)Math.Sqrt(1 - d * d));
		}
		return Math.Min(p.High, 11) * (0.42f - most);
	}

	static void At(in Pose p, float a, float t, float further, out float x, out float y, out float z) {
		y = t * p.High;
		float r = Radius(p, a, y) * Stretch(p, a, y) + further;
		x = Sculptor.Sin(a) * r; z = Sculptor.Cos(a) * r + Shift(p, y);
	}
	/// The mass that surges forwards bulges over the front.
	static float Stretch(in Pose p, float a, float y) {
		float t = y / p.High;
		return 1 + p.Surge * Math.Max(0, Sculptor.Cos(a)) * 4 * t * Math.Max(0, 1 - t);
	}

	static void Heap(Sculptor s, Pose p, Ink coat, Ink black, Ink shine, Ink sheen) {
		float reach = p.Wide * (1 + p.Surge) + p.Foot + 3 + Math.Abs(p.Lean), half = p.High / 2;
		s.Push(); s.Move(0, 0, p.Ahead);
		s.Fill(0, half, 0, reach, half, reach, (x, y, z) => {
			y += half; z -= Shift(p, y);
			float a = Angle(x, z), r = Radius(p, a, y) * Stretch(p, a, y) + (y > Hem(p, a) ? Coat : 0);
			return x * x + z * z <= r * r;
		}, (x, y, z) => { y += half; return y > Hem(p, Angle(x, z - Shift(p, y))) ? coat : black; });
		float flat = Math.Min(1, p.High / 11), small = Math.Min(1, p.Wide / 7.3f);
		for (int i = 0; i < Bulges.GetLength(0); i++) {
			float b = Bulges[i, 2] * small;
			At(p, Bulges[i, 0], Bulges[i, 1], -b * 0.5f, out float x, out float y, out float z);
			s.Ball(x, y, z, b, b * flat, b, coat);
		}
		Gleam(s, p, shine, sheen);
		s.Pop();
	}

	/// It bursts: a crown of splashes round a hollow, and drops that fly off.
	static void Burst(Sculptor s, Ink coat, Ink black, Ink shine, Ink sheen) {
		s.Drum(0, 1.25f, 0, 2.5f, 9.3f, 8.6f, black);
		s.Drum(0, 3, 0, 2, 8.4f, 7, coat);
		for (int i = 0; i < 9; i++) {
			float a = i * 40 + 14 * Sculptor.Sin(i * 137), x = Sculptor.Sin(a), z = Sculptor.Cos(a), h = 6.5f + 2.5f * Sculptor.Sin(i * 155 + 30);
			s.Limb(x * 6.5f, 2.5f, z * 6.5f, x * 8.8f, h, z * 8.8f, 2.4f, 0.9f, (p, q, r) => r > h - 3.2f ? sheen : coat);
			if (i % 2 == 0) s.Ball(x * 10, h + 2.6f, z * 10, 1.1f, coat);
		}
		s.Carving = true; s.Ball(0, 5.5f, 0, 5.6f, 3, 5.6f, black); s.Carving = false;
		s.Limb(-1, 2.5f, 1, -1.5f, 5.5f, 1.4f, 2.4f, 1.1f, coat);
		s.Painting = true; s.Ball(-1.8f, 6.3f, 2, 1.2f, shine); s.Painting = false;
	}

	/// What is left: a puddle with a few low humps.
	static void Puddle(Sculptor s, Ink coat, Ink black, Ink sheen) {
		for (int pass = 0; pass < 2; pass++) {
			float big = 9.2f - pass * 1.7f, h = 1 + pass * 0.8f;
			s.Fill(0, h / 2, 0, 11.5f, h / 2, 11.5f, (x, y, z) => {
				float a = (float)(Math.Atan2(x, z) * 180 / Math.PI), r = big + 1.1f * Sculptor.Sin(5 * a + 70) + 0.6f * Sculptor.Sin(3 * a);
				return x * x + z * z <= r * r;
			}, pass == 0 ? (x, y, z) => black : (x, y, z) => coat);
		}
		float[,] humps = { { -3, 2.5f, 2.6f, 1.7f }, { 3.5f, -1, 2.2f, 1.4f }, { -2, -4, 1.9f, 1.2f } };
		for (int i = 0; i < 3; i++) s.Ball(humps[i, 0], 1.5f, humps[i, 1], humps[i, 2], humps[i, 3], humps[i, 2], coat);
		s.Painting = true;
		for (int i = 0; i < 3; i++) s.Ball(humps[i, 0] - 0.5f, 1.6f + humps[i, 3], humps[i, 1] + 0.5f, 1.1f, sheen);
		s.Painting = false;
	}
}
}
