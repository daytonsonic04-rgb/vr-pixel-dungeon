// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid slime = new SlimeBody();
	static readonly Moves slimeMoves = new SlimeMoves();

	static partial void Sheet_slime(string key, int fx, int fy, ref CharLook l) {
		if (key == "slime") { Give(ref l, slime); l.Moves = slimeMoves; l.RestX = 0; } // both rows rest in the frame at the left edge
	}
}

/// Original (SlimeSprite, CausticSlimeSprite: the same frames, only black): no limbs and no face, the whole drop is the actor.
/// Idle 0 1 1 0 at 3 fps (1.33 s a breath): it swells one px taller, the sides steeper, and sinks back; the glint rides up with it.
/// Attack 2 3 4 6 5 at 15 fps (0.33 s), the blow lands when the last frame is over: 2 it gathers, as wide as at rest but rounder at the foot; 3 it
/// draws up, narrow and tall; 4 it has let go of the floor, a tight round ball high up; 6 it slaps down, a wide flat cake, half as high;
/// 5 it swells back a little, still wide. Close by only: neither has a shot, a spell or another special act (the caustic one's ooze is on its victim).
/// Here the foot stays on the floor: instead of the leap the crown rears up and is flung forwards out of the foot.
sealed class SlimeMoves : Moves {
	public SlimeMoves() { Idle = new SlimeIdle(); Attack = new SlimeAttack(); }
}

/// For the motions of the slime: gives the whole drop another shape without a seam.
static class SlimeForm {
	/// tall: times as high; wide, deep: times as wide (x) and deep (z); leanX, leanZ: how many px the top goes sideways and forwards
	/// while the foot stays where it is, every layer in proportion. Adds up with other calls, and with an idle below an attack.
	/// Turns and sizes of the parts "lean", "stretch", "jelly" are set here: do not touch them yourself (moving "lean" is fine).
	/// Call it in EVERY Pose, at every t, also for no change (1, 1, 1, 0, 0), or the idle below an attack comes out askew. About the same volume: tall * wide * deep = 1.
	/// The rim "sole" spreads along by itself; size and move it further as you like.
	public static void Shape(Poser p, float tall, float wide, float deep, float leanX, float leanZ) {
		ref var sum = ref p["sum"];
		sum.Move(leanX, 0, leanZ); sum.Size(wide, tall, deep);
		p["sole"].Size(wide, 1, deep);
		// A lean without bowing is a turn, a stretch and a turn back: M = R(a) S R(b), towards the side it leans to.
		float k = (float)Math.Sqrt(sum.X * sum.X + sum.Z * sum.Z) / (6 * Math.Max(0.1f, sum.SY)), root = (float)Math.Sqrt(k * k + 4);
		const float Deg = (float)(180 / Math.PI);
		float yaw = (float)Math.Atan2(sum.X, sum.Z) * Deg;
		ref var lean = ref p["lean"]; lean.Yaw = yaw; lean.Pitch = (float)Math.Atan2(2, -k) * Deg / 2; lean.SX = 1; lean.SY = (root + k) / 2; lean.SZ = (root - k) / 2;
		p["stretch"].Pitch = -(float)Math.Atan2(2, k) * Deg / 2;
		ref var jelly = ref p["jelly"]; jelly.Yaw = -yaw; jelly.SX = sum.SX; jelly.SY = sum.SY; jelly.SZ = sum.SZ;
	}
}

/// A round drop of jelly, see-through as in the original, on a dark rim where it clings to the floor, with a glint on its shoulder and
/// a core that hangs inside. The original has no eyes, so neither has this. Row 0 is the green one, row 1 the black caustic one.
/// Frames: 0 1 idle, 0 2 3 running, 2 3 4 6 5 attacking, 0 5 6 7 dying. The sole never leaves the floor, not even in frame 4, where the
/// original is a ball in the air: here it stretches forwards out of its foot.
///
/// Parts. All jelly is one skin, because cuts through something see-through show; lobes buried in it bulge out when they are moved or enlarged:
///   sole                 the dark rim on the floor; may spread (Size x, z), never lift
///   lean stretch jelly   the whole drop above the rim, standing on it at 1 px; pose it with SlimeForm.Shape (jelly holds the skin with the glint)
///   core                 the dark heart in the middle, turns round itself; let it come late: it floats in the jelly
///   crown, tip           a big lobe under the top (pivot at 3 px height) and a smaller one in it (pivot at 5 px): up and forwards, the "fist"
///   lobeF lobeB lobeR lobeL   lobes low in the front, back, and at the sides, pivots at their inner ends: bulges, and ripples that run round
///   dropA .. dropF       hidden drops of jelly for the slap, inside the front edge (A left .. F right), ready to fly off
///   sum                  empty, keeps the sums for SlimeForm
sealed class SlimeBody : Solid {
	/// Half the width at the sole and at the widest place, how high that is, the height, how far the top leans and the whole
	/// bulges forwards, and how uneven it is.
	readonly struct Pose {
		public readonly float Sole, Wide, Waist, High, Lean, Reach, Wobble;
		public Pose(float sole, float wide, float waist, float high, float lean, float reach, float wobble) {
			Sole = sole; Wide = wide; Waist = waist; High = high; Lean = lean; Reach = reach; Wobble = wobble;
		}
	}
	static readonly Pose[] poses = {
		new Pose(5.4f, 6, 1.8f, 7, 0, 0, 0.03f),
		new Pose(5.2f, 5.8f, 2.2f, 8, 0, 0, 0.02f),
		new Pose(4.4f, 6, 3, 8, -0.8f, 0, 0.03f),
		new Pose(3.6f, 5, 3.6f, 9.2f, 1, 0.5f, 0.02f),
		new Pose(3.8f, 4.8f, 4.6f, 9.5f, 5.5f, 2.5f, 0),
		new Pose(6.4f, 7, 1.5f, 5.8f, 0.5f, 0.5f, 0.04f),
		new Pose(6.8f, 7.2f, 1.2f, 4.6f, 0, 0, 0.06f),
		new Pose(7, 7.2f, 0.9f, 3.2f, 0, 0, 0.09f),
	};

	static readonly string[] Drops = { "dropA", "dropB", "dropC", "dropD", "dropE", "dropF" };

	public override void Build(Sculptor s) {
		int f = Math.Min(s.Column, poses.Length - 1);
		var p = poses[f];
		bool caustic = s.Row == 1;
		if (s.Row > 1) s.BaseY = 0;
		Ink rim = s.At(5, 5), jelly = Sculptor.Glass(s.At(5, 8)), glint = s.At(7, 7);

		// how far the middle is forwards, and how wide it is, at a height
		float Ahead(float y) { float t = y / p.High; return p.Lean * t * t; }
		float Radius(float y) {
			if (y < p.Waist) { float d = 1 - y / p.Waist; return p.Wide - (p.Wide - p.Sole) * d * d; }
			float u = (y - p.Waist) / (p.High - p.Waist);
			return u >= 1 ? 0 : p.Wide * (float)Math.Pow(1 - Math.Pow(u, 2.05), 1 / 2.05);
		}

		float deep = p.Wide * 1.1f + Math.Abs(p.Lean) + p.Reach;
		void Drop(bool foot) => s.Fill(0, p.High / 2, 0, p.Wide * 1.1f, p.High / 2, deep, (x, y, z) => {
			y += p.High / 2;
			if (y < 1 != foot) return false;
			z -= Ahead(y);
			float r = Radius(y);
			if (z > 0) z *= r / (r + p.Reach * y / p.High + 0.01f);
			r *= 1 + p.Wobble * (float)Math.Cos(3 * Math.Atan2(x, z) + 0.9f) * (1 - y / p.High);
			return x * x + z * z <= r * r;
		}, (x, y, z) => foot ? rim : jelly);

		s.Bone("sum"); s.End();
		s.Bone("sole"); Drop(true); s.End();
		s.Push(); s.Move(0, 1, 0);
		s.Bone("lean"); s.Bone("stretch"); s.Bone("jelly");
		s.Move(0, -1, 0);
		Drop(false);

		// the glint: two steps down the shoulder, as drawn; from behind it shines through the green jelly, the black one needs a second
		s.Name('c', glint);
		float top = p.High * 0.84f;
		s.Draw(Face.Front, "c./.c", 0.8f, top);
		if (caustic) s.Draw(Face.Back, "c./.c", 0.8f, top);

		// the lobes lie under the skin of the frame that moves, and come after it: what is drawn first hides what is behind it
		if (f == 0) {
			s.Push(); s.Move(0, 3, 0); s.Bone("crown"); s.Ball(0, 1, 0, 3.7f, 2.2f, 3.7f, jelly);
			s.Move(0, 2, 0); s.Bone("tip"); s.Ball(0, -0.5f, 0, 2.3f, 1.5f, 2.3f, jelly); s.End(); s.End(); s.Pop();
			s.Push(); s.Move(0, 2.4f, 2); s.Bone("lobeF"); s.Ball(0, 0, 0.6f, 3.2f, 1.4f, 2.5f, jelly); s.End(); s.Pop();
			s.Push(); s.Move(0, 2.4f, -2); s.Bone("lobeB"); s.Ball(0, 0, -0.6f, 3.2f, 1.4f, 2.5f, jelly); s.End(); s.Pop();
			s.Push(); s.Move(2, 2.4f, 0); s.Bone("lobeR"); s.Ball(0.6f, 0, 0, 2.5f, 1.4f, 3.2f, jelly); s.End(); s.Pop();
			s.Push(); s.Move(-2, 2.4f, 0); s.Bone("lobeL"); s.Ball(-0.6f, 0, 0, 2.5f, 1.4f, 3.2f, jelly); s.End(); s.Pop();
		}

		// the core flattens with the body
		float squash = p.High / 8, cy = p.High * 0.5f, cz = Ahead(cy) + p.Reach * 0.3f;
		s.Push(); s.Move(-0.25f, cy, cz); s.Bone("core");
		s.Ball(0, 0, 0, 2 / (float)Math.Sqrt(squash), 2 * squash, 2 / (float)Math.Sqrt(squash), caustic ? glint : rim);
		s.End(); s.Pop();
		s.End(); s.End(); s.End(); s.Pop();

		for (int i = 0; i < Drops.Length; i++) {
			float a = -65 + 26 * i;
			s.Push(); s.Move(Sculptor.Sin(a) * 4.5f, 1.6f, Sculptor.Cos(a) * 4.5f);
			s.Bone(Drops[i], true); s.Ball(0, 0, 0, i % 2 == 0 ? 1.1f : 0.8f, jelly); s.End(); s.Pop();
		}
	}
}
}
