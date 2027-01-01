// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid spinner = new SpinnerBody(false), fungalSpinner = new SpinnerBody(true);
	static readonly Moves spinnerMoves = new SpinnerMoves(false), fungalSpinnerMoves = new SpinnerMoves(true);

	static partial void Sheet_spinner(string key, int fx, int fy, ref CharLook l) {
		if (key != "spinner" && key != "fungal_spinner") return;
		Give(ref l, key == "spinner" ? spinner : fungalSpinner);
		l.NoShadow = false;
		l.Scale = 0.85f; // the legs of the original fill its cell, these reach a little further
		if (fx / 16 <= 5) { l.Moves = key == "spinner" ? spinnerMoves : fungalSpinnerMoves; l.RestX = 0; } // from 6 on it swells and bursts: frame by frame
	}
}

/// Original (SpinnerSprite, FungalSpinnerSprite; seen from above, looking to the right; both have the same frames and times):
/// Idle 0 0 0 0 0 1 0 1 at 10 fps (0.8 s): body and legs stand quite still; the two fangs, apart for half a second, snap shut in the middle twice, quickly
/// one after the other. Nothing else moves.
/// Attack 0 4 5 0 at 12 fps, the blow lands when it is over (0.33 s), only on a neighbour. 4: the body draws back from the target by a pixel or two, fangs wide
/// open, front legs reaching forwards, hind legs stretched behind. 5: the whole body darts forwards onto the prey and the fangs close. Then back to the stand.
/// The cave spider's bite poisons (every second time; then it runs away); the fungal one's does not.
/// Zap: the same frames and speed, from afar: it spits at the cell where its prey is going, and a pale bolt leaves the body at the very start. The cave spider's
/// bursts into webs over three cells; the fungal one's is a bolt of leaves, and grass shoots up there.
sealed class SpinnerMoves : Moves {
	public SpinnerMoves(bool fungal) { Idle = new SpinnerIdle(); Attack = new SpinnerAttack(); Zap = fungal ? (Motion)new FungalSpinnerZap() : new SpinnerZap(); }
}

/// The names of the eight legs, for loops in the motions: 0-3 the right ones (+x) from front to back, 4-7 the left ones.
static class SpinnerLegs {
	public static readonly string[] Leg = { "leg1R", "leg2R", "leg3R", "leg4R", "leg1L", "leg2L", "leg3L", "leg4L" },
		Shin = { "shin1R", "shin2R", "shin3R", "shin4R", "shin1L", "shin2L", "shin3L", "shin4L" }, Foot = { "foot1R", "foot2R", "foot3R", "foot4R", "foot1L", "foot2L", "foot3L", "foot4L" };
	/// Keeps foot i on its spot, moved by (x, y, z) px of the body: y lifts it, x > 0 is to the right for both sides. A later call for the same leg replaces this one.
	/// Use this and not p.Plant, which pulls the knees a px forwards: here the leg is exactly at rest when the body is.
	public static void Plant(Poser p, int i, float x = 0, float y = 0, float z = 0) {
		int n = p.Rig.Find(Foot[i]); if (n < 0) { p.Missing = Foot[i]; return; }
		var r = p.Rig.Bones[n].Rest; p.Reach(Leg[i], Shin[i], Foot[i], r.X + x, r.Y + y, r.Z + z, 0);
	}
	public static void PlantAll(Poser p) { for (int i = 0; i < 8; i++) Plant(p, i); }
}

/// A cave spider with a fat round abdomen, a low head with black eyes and two pale fangs, on eight arched legs. The original shows it from above,
/// looking to the right. The fungal one is the same spider in poison green, with a few caps growing on its back.
/// Parts (R is +x; the left ones are built mirrored, so the same turn does the mirrored thing on both sides):
///   hull                     the whole spider, legs too, round its middle (0, 5.5, 0): sinks, lunges, rears (pitch < 0). Plant the legs while it moves.
///   leg1R..leg4R, ..L        thigh, from the chest up to the knee; 1 is the front pair, 4 the hindmost. roll < 0 raises it, yaw > 0 swings it backwards.
///   shin1R.., foot1R..       from the knee to the floor, and its tip. Best moved with SpinnerLegs.Plant(p, i, x, y, z): (x, y, z) lifts or puts the foot elsewhere.
///   abdomen                  the fat hind body, hinged at the waist before it: pitch > 0 lifts it, yaw swings it; Size or Squash lets it breathe and pump.
///   spinneret                the small nozzle behind it.  cap1 cap2 cap3: fungal only, the mushrooms on its back (big, middle, small), each round its foot.
///   head                     with eyes, hinged at the neck: pitch > 0 nods, yaw looks round.
///   jawR jawL                the green roots of the fangs: pitch < 0 lifts them forwards, yaw > 0 spreads them.
///   fangR fangL              the pale fangs under them: roll > 0 closes them in the middle (about 14), roll < 0 opens them wide, pitch < 0 swings them forwards.
/// Hidden:
///   dropR dropL              cave spider only: a drop of poison at the tip of each fang, in the fang (falls with Y < 0).
///   web strand net           cave spider only, in front of the mouth at rest (0, 2.4, 7.3) but not moving with it, so that they fly straight: a ball of silk between the fangs; a thread from there forwards, 5 px long (stretch SZ); a round cobweb that faces the
///                            target, flies with Z and spreads with Size; it hangs 3.1 px above the mouth, at (0, 5.5, 7.3): let it start with Y = -3, small.
///   seed sprout              fungal only, in the same place: a green seed between the fangs, and a tuft of leaves that flies and unfolds likewise.
///   spore1 spore2 spore3     fungal only, in the hull: puffs over the three caps, rise with Y.
/// Frames: 0 1 idle (the fangs close), 2 3 running, 4 5 biting or spitting web, 6-9 dying: it swells up and bursts.
sealed class SpinnerBody : Solid {
	readonly bool fungal;
	public SpinnerBody(bool fungal) { this.fungal = fungal; }

	struct Pose {
		/// Body: up, forwards, nose down (degrees), swollen. Bite: 0 fangs apart, 1 closed. Step: legs swing, -1 to 1. Rear: front legs lifted, 0 to 1.
		public float Up, Ahead, Nod, Swell, Bite, Step, Rear;
	}

	static Pose PoseOf(int frame) {
		switch (frame) {
			case 1: return new Pose { Up = -0.5f, Swell = 1, Bite = 1 };
			case 2: return new Pose { Up = 0.5f, Swell = 1, Step = 1 };
			case 3: return new Pose { Up = 0.5f, Swell = 1, Step = -1 };
			case 4: return new Pose { Up = 1, Ahead = -2, Nod = -24, Swell = 1, Rear = 1 };
			case 5: return new Pose { Up = -0.5f, Ahead = 4, Nod = 10, Swell = 1, Bite = 1, Rear = 0.45f };
			case 6: return new Pose { Up = -0.5f, Swell = 1.18f };
			case 7: return new Pose { Up = 0.5f, Swell = 1.4f };
			default: return new Pose { Swell = 1 };
		}
	}

	public override void Build(Sculptor s) {
		int f = s.Column;
		if (f == 8 || f == 9) { Burst(s, f == 9); return; }
		var p = PoseOf(f);
		Ink pale = s.At(5, 2), leg = s.At(6, 2), rim = s.At(6, 4), top = s.At(6, 5), skin = s.At(5, 8), side = s.At(4, 7), spot = s.At(6, 7), under = s.At(4, 8),
			black = s.At(10, 6), fang = s.At(12, 6);

		s.Move(0, 5.5f, 0);
		s.Bone("hull");
		s.Move(0, -5.5f, 0);
		if (s.Rigged) s.Ball(0, 5.4f, 0.6f, 1.9f, 1.5f, 2.3f, skin); // a chest inside, which shows only when head and abdomen part

		// of two parts in one place the later one is seen. With parts the legs come last, because a part is drawn a little larger the later it comes
		if (s.Rigged) { Head(); Abdomen(); Legs(); } else { Legs(); Abdomen(); Head(); }
		if (fungal) { Spore(s, 1, 2, 10.7f, -4.8f, fang); Spore(s, 2, -2.2f, 10, -3, fang); Spore(s, 3, -1.2f, 10, -7.2f, fang); }
		s.End();
		s.Move(0, -3.1f, 7.3f); // from the middle of the hull to the mouth
		if (fungal) Sprout(s, fang, pale); else Silk(s, fang);

		void Legs() {
			for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 4; i++) Leg(s, k, i, p, pale, leg, Roots);
		}
		void Abdomen() {
			s.Push();
			s.Move(0, 5.5f + p.Up, p.Ahead);
			s.Turn(0, p.Nod);
			// ---- abdomen, with a row of chevrons down its back; they fade when it swells
			s.Push();
			s.Move(0, 0.8f, 0);
			s.Bone("abdomen");
			s.Move(0, 1.1f, -3.9f);
			s.Turn(0, 10);
			s.Size(p.Swell);
			AbdomenSkin();
			s.Push();
			s.Move(0, -1.2f, -4.2f);
			s.Painting = true; s.Limb(0, 0, 0, 0, -0.2f, -1.2f, 1.1f, 0.7f, under); s.Painting = false;
			s.Bone("spinneret");
			s.Limb(0, 0, 0, 0, -0.2f, -1.2f, 1.1f, 0.7f, under);
			s.End();
			s.Pop();
			if (fungal) {
				Cap(s, 1, 2, 3.6f, -0.6f, 2, under, fang);
				Cap(s, 2, -2.2f, 3.5f, 1.2f, 1.5f, under, fang);
				Cap(s, 3, -1.2f, 3.4f, -2.8f, 1.2f, under, fang);
			}
			s.End();
			s.Pop();
			s.Pop();
		}
		void AbdomenSkin() {
			bool taut = p.Swell > 1.1f;
			s.Ball(0, 0, 0, 4.9f, 4.4f, 5, (x, y, z) => {
				if (y < -2.2f) return under;
				if (y < -0.9f) return side;
				float v = z + 20 - Math.Abs(x) * 0.8f;
				if (!taut && y > 1.2f && Math.Abs(x) < 3 && v - (float)Math.Floor(v / 2.6f) * 2.6f < 0.9f) return spot;
				if (z < -2 && y < 1.5f && Math.Abs(x) < 0.5f + (y + 0.9f) * 0.5f) return spot; // a wedge behind
				return y > 2.4f ? top : skin;
			});
		}
		void Head() {
			s.Push();
			s.Move(0, 5.5f + p.Up, p.Ahead);
			s.Turn(0, p.Nod);
			// ---- head
			s.Push();
			s.Move(0, -0.3f, 0.9f);
			s.Bone("head");
			s.Move(0, 0, 1.5f);
			s.Size((p.Swell + 1) / 2);
			HeadSkin();
			for (int k = -1; k <= 1; k += 2) {
				s.Push();
				if (k < 0) s.Mirror();
				s.Ball(1.75f, 0.5f, 2.5f, 1.05f, 1.05f, 1, black);
				s.Box(2.25f, 1.25f, 3.25f, 0.5f, 0.5f, 0.5f, fang); // a glint
				s.Box(0.75f, 2.25f, 2.25f, 0.5f, 0.5f, 1, black);   // small eyes above
				float shut = p.Bite;
				s.Move(1.1f, -0.9f, 2.4f);
				// what lies under a part is painted in the part's colour, so that the two never flicker
				s.Painting = true; s.Limb(0, 0, 0, 0.2f - shut * 0.3f, -0.8f, 1.2f, 1, 0.9f, side); s.Painting = false;
				s.Bone(k > 0 ? "jawR" : "jawL");
				s.Limb(0, 0, 0, 0.2f - shut * 0.3f, -0.8f, 1.2f, 1, 0.9f, side);
				s.Painting = true; s.Limb(0.2f - shut * 0.3f, -1.1f, 1.5f, 0.3f - shut * 0.8f, -3, 2.2f, 0.9f, 0.5f, fang); s.Painting = false;
				s.Move(0.2f - shut * 0.3f, -1.1f, 1.5f);
				s.Bone(k > 0 ? "fangR" : "fangL");
				s.Limb(0, 0, 0, 0.1f - shut * 0.5f, -1.9f, 0.7f, 0.9f, 0.5f, fang);
				if (!fungal) {
					s.Move(0.1f, -2.2f, 0.8f);
					s.Bone(k > 0 ? "dropR" : "dropL", true);
					s.Ball(0, 0, 0, 0.8f, 1.1f, 0.8f, pale);
					s.End();
				}
				s.End();
				s.End();
				s.Pop();
			}
			s.End();
			s.Pop();
			s.Pop();
		}
		void HeadSkin() {
			s.Ball(0, 0, 0, 3.3f, 2.7f, 3.3f, (x, y, z) => y < -1.2f ? under : y > 1.4f ? top : y > 0.4f ? rim : skin);
		}
		// the root of a leg has the colours of what it is stuck in, as if that lay over it
		void Roots() {
			s.Painting = true;
			s.Push(); s.Move(0, 7.4f, -3.9f); s.Turn(0, 10); AbdomenSkin(); s.Pop();
			s.Push(); s.Move(0, 5.2f, 2.4f); HeadSkin(); s.Pop();
			s.Painting = false;
		}
	}

	/// What the cave spider spits: a ball, a thread and a cobweb. Hidden.
	static void Silk(Sculptor s, Ink silk) {
		s.Bone("web", true);
		s.Ball(0, 0, 0, 1.5f, silk);
		s.End();
		s.Bone("strand", true);
		s.Limb(0, 0, 0, 0, 0, 5, 0.45f, 0.45f, silk);
		s.End();
		s.Move(0, 3.1f, 0); // clear of the floor, which would cut it off
		s.Bone("net", true);
		s.Fill(0, 0, 0, 5, 5, 0.5f, (x, y, z) => {
			if (z < -0.25f || z > 0.25f) return false;
			float r = (float)Math.Sqrt(x * x + y * y), a = (float)(Math.Atan2(y, x) * 180 / Math.PI) + 360, n = a - (float)Math.Round(a / 45) * 45;
			float ring = r * (1 + 0.16f * (1 - Math.Abs(n) / 22.5f - 0.5f) * -1); // the threads between the spokes sag inwards
			return r < 4.9f && (r < 0.8f || Math.Abs(r * Sculptor.Sin(n)) < 0.36f || Math.Abs(ring - 2.1f) < 0.32f || Math.Abs(ring - 3.9f) < 0.32f);
		}, (x, y, z) => silk);
		s.End();
	}

	/// What the fungal one spits: a seed and a tuft of leaves. Hidden.
	static void Sprout(Sculptor s, Ink bright, Ink leaf) {
		s.Bone("seed", true);
		s.Ball(0, 0, 0, 1.4f, bright);
		s.End();
		s.Move(0, 3.1f, 0); // clear of the floor, which would cut it off
		s.Bone("sprout", true);
		s.Ball(0, 0, 0, 1, bright);
		for (int i = 0; i < 5; i++) {
			s.Push();
			s.Turn(0, 0, i * 72);
			s.Ball(0, 2.4f, 0, 1.1f, 2.3f, 0.6f, (x, y, z) => Math.Abs(x) < 0.3f ? bright : leaf);
			s.Pop();
		}
		s.End();
	}

	static readonly float[] KneeX = { 4.8f, 6.4f, 6.6f, 5.6f }, KneeZ = { 5.4f, 2.4f, -2.2f, -6 }, FootX = { 6, 9.6f, 9.8f, 7 }, FootZ = { 9.4f, 4.2f, -3.6f, -9 };

	/// Leg i, counted from the front, of the side k: from the chest up to the knee and down to the floor.
	static void Leg(Sculptor s, int k, int i, in Pose p, Ink pale, Ink dark, Action roots) {
		float turn = (i + (k > 0 ? 0 : 1) & 1) == 0 ? p.Step : -p.Step, lift = Math.Max(0, turn) * 1.6f, sway = turn * 1.6f;
		float hx = 2.2f * k, hy = 5.2f + p.Up, hz = 2.6f - i * 1.3f + p.Ahead;
		float kx = KneeX[i] * k, ky = 9 + p.Up * 0.6f + lift, kz = KneeZ[i] + sway * 0.6f + p.Ahead * 0.5f;
		float fx = FootX[i] * k, fy = 0.6f + lift, fz = FootZ[i] + sway;
		if (i == 0) { ky += 2.5f * p.Rear; kz += 2 * p.Rear; fy += 8 * p.Rear; fz += 2 * p.Rear; }
		float ax = kx + (fx - kx) * 0.62f, ay = fy + (ky - fy) * 0.45f, az = kz + (fz - kz) * 0.62f;
		// built on the right; the left ones are mirrored
		hx *= k; kx *= k; fx *= k; ax *= k;
		string name = (i + 1) + (k > 0 ? "R" : "L");
		s.Push();
		if (k < 0) s.Mirror();
		s.Move(hx, hy, hz);
		s.Bone("leg" + name);
		s.Limb(0, 0, 0, kx - hx, ky - hy, kz - hz, 0.9f, 0.8f, pale);
		if (s.Rigged) { s.Push(); s.Move(-hx, -hy, -hz); roots(); s.Pop(); }
		s.Move(kx - hx, ky - hy, kz - hz);
		s.Bone("shin" + name);
		s.Limb(0, 0, 0, ax - kx, ay - ky, az - kz, 0.8f, 0.75f, pale);
		s.Limb(ax - kx, ay - ky, az - kz, fx - kx, fy - ky, fz - kz, 0.75f, 0.6f, dark);
		s.Ball(0, 0, 0, 1, dark);
		s.Move(fx - kx, fy - ky, fz - kz);
		s.Bone("foot" + name);
		s.End(); // no shape of its own: the shin ends here
		s.End();
		s.End();
		s.Pop();
	}

	static void Cap(Sculptor s, int n, float x, float y, float z, float r, Ink stem, Ink cap) {
		s.Push();
		s.Move(x, y - 1, z);
		s.Bone("cap" + n);
		s.Limb(0, 0, 0, 0, 1 + r * 0.8f, 0, 0.7f, 0.7f, stem);
		s.Ball(0, 1 + r * 0.8f, 0, r, r * 0.8f, r, (a, b, c) => b < -0.1f ? Ink.None : cap);
		s.End();
		s.Pop();
	}

	static void Spore(Sculptor s, int n, float x, float y, float z, Ink cap) {
		s.Push();
		s.Move(x, y, z);
		s.Bone("spore" + n, true);
		s.Ball(0, 0, 0, 0.9f, cap); s.Ball(1.5f, 0.8f, 0.4f, 0.6f, cap); s.Ball(-1.2f, 1, -0.6f, 0.6f, cap); s.Ball(0.2f, 1.9f, 0.5f, 0.5f, cap);
		s.End();
		s.Pop();
	}

	/// The skin is torn, the inside lies on the floor; at last only small heaps are left.
	void Burst(Sculptor s, bool last) {
		Ink shell = s.At(5, 4), dark = s.At(4, 8), pale = s.At(5, 2), leg = s.At(6, 2), black = s.At(10, 6), fang = s.At(12, 6),
			flesh = s.At(8 * 16 + 5, 5), soft = s.At(8 * 16 + 9, 5);
		float h = last ? 0.5f : 1;
		// what was inside
		s.Ball(0, 0, -0.5f, last ? 4.6f : 5.4f, 1.6f * h, last ? 4.2f : 5, soft);
		s.Ball(-0.6f, 0.4f, -1, 3.4f, 2.6f * h, 3, flesh);
		s.Ball(3.4f, 0, 2.6f, 2.4f, 1.2f * h, 2, flesh);
		s.Ball(-4, 0, 3, 1.8f, 1 * h, 1.6f, soft);
		// the torn skin: curved pieces that fall outwards
		for (int i = 0; i < 6; i++) {
			float a = i * 60 + 20, r = last ? 7.5f : 5.2f, big = (i & 1) == 0 ? 2.4f : 1.9f;
			s.Push();
			s.Turn(a);
			s.Move(0, last ? 0.3f : 1.6f, r);
			s.Turn(0, last ? 80 : 30);
			s.Ball(0, 0, 0, big * (last ? 0.8f : 1), last ? 1.5f : big, 0.9f, (x, y, z) => z > 0 ? shell : dark);
			s.Pop();
		}
		// legs, some already gone
		for (int i = 0; i < 8; i++) {
			if (last && (i & 1) == 0) continue;
			float a = i * 45 + 22, r = last ? 7.5f : 5.5f;
			s.Push();
			s.Turn(a);
			s.Limb(0, 0.8f, r, 1.5f, last ? 0.8f : 2.6f, r + 2, 0.9f, 0.8f, pale);
			s.Limb(1.5f, last ? 0.8f : 2.6f, r + 2, 0.5f, 0.6f, r + 4, 0.8f, 0.6f, leg);
			s.Pop();
		}
		// eyes and fangs in front
		float far = last ? 8.5f : 7;
		for (int k = -1; k <= 1; k += 2) {
			s.Ball(k * (last ? 3.2f : 2), 0.8f, far, 1, black);
			s.Limb(k * 1, 0.6f, far + 0.5f, k * 0.6f, 0.6f, far + 2.4f, 0.8f, 0.6f, fang);
		}
	}
}
}
