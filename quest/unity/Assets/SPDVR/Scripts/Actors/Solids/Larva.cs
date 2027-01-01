// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid larva = new LarvaBody();
	static readonly Moves larvaMoves = new LarvaMoves();

	static partial void Sheet_larva(string key, int fx, int fy, ref CharLook l) {
		if (key != "larva") return;
		Give(ref l, larva);
		l.Scale = 0.7f / LarvaBody.Fine;
		l.Moves = larvaMoves; l.RestX = 4 * 12;
	}
}

/// Original (LarvaSprite, 12 x 8 px, one row, one kind):
/// Idle 4 4 4 4 4 5 5 at 5 fps, 1.4 s: the rear lies on the floor, the front third stands up like a cobra with the golden head on top. For a second it
/// holds still, then neck and head stretch up by one pixel for 0.4 s, and sink back: it sniffs about for prey.
/// Attack 6 5 7 at 15 fps, the bite lands after 0.2 s: 6 the front is drawn back over the rear, short and bunched up, head high; 5 it shoots up to its full
/// height; 7 the neck is thrown forwards, the head two or three pixels ahead and a little lower, maw first. The rear never leaves its place.
/// It only ever bites what is next to it: no spell, no shot, nothing else (YogDzewa.Larva is a plain Mob).
sealed class LarvaMoves : Moves {
	public LarvaMoves() { Idle = new LarvaIdle(); Attack = new LarvaAttack(); }
}

/// Yog's larva: a fat pale maggot of seven rings on yellow stub feet, with a hard golden head that is mostly maw. It crawls with a hump
/// that travels along its back, and rears its front half up to look and to bite.
/// Frames: 0-3 crawling, 4 5 idle (5 stretched up), 6 5 7 biting, 8 dead (empty in the original: only a splash is left).
///
/// Moving parts, rings counted from the tail (0) to the neck (6). All lengths are in units of 1.5 px (Fine), also those of Joint.Move.
/// ring2        the root: the heavy middle of the lying rear. Moves everything but the feet on the floor; it may slide or sink by about 0.8.
///   ring1 ring0      the tail, turned from the middle outwards: NEGATIVE pitch lowers, positive lifts it; yaw wags.
///   ring3 ring4 ring5 ring6   the spine from the middle up to the neck, each turning round its own middle and carrying all that follows. Axes upright:
///                pitch > 0 bends forwards, yaw looks round, roll leans aside. Spread a bend over all four. Do not Move them by more than 0.6, nor Size them.
///     head       turns on the neck: pitch > 0 looks down.
///       jaw      the lower half of the maw with the lower teeth: pitch 0..35 opens it.
///       pincerR pincerL   the pincers beside the maw: roll does little, yaw > 0 spreads, yaw < 0 closes them (both mirrored: same sign, same movement).
/// fat2..fat5   the flesh of each ring, which carries nothing: Size(girth, girth, length) to swell and squeeze (0.85..1.2): breathing, and waves along it. ring0, ring1 and ring6 have no flesh
///              of their own: size ring0 freely, ring1 a little (ring0 goes along), ring6 not (it carries the head).
/// Tried: ring2.Z 0.8, ring3 15, ring4 35, ring5 22 degrees forwards, head -70, jaw 35, pincers 30, claws4 -30 is the full bite (6.7 px ahead); ring3..5 -12 -14 -10, head +20 the coil.
/// claws4 claws5 claws6   the pairs of little feet on the reared rings, in front of the chest: pitch < 0 lifts both, > 0 lowers them (up to 35; claws6 lifted more than 15 pokes into the jaw);
///              roll lifts one and lowers the other, yaw brings one forward: to fidget in turn.
/// body         only the three pairs of feet on the floor: leave it. They hang on no ring and stay where they stand while the rings slide over them.
sealed class LarvaBody : Solid {
	const int Rings = 7;
	/// Built this much larger than the sprite, and shown smaller again: a small creature with small teeth needs the finer voxels.
	public const float Fine = 1.5f;

	/// The middle line, from the tail to the neck: z and height of every ring, then the head.
	struct Pose { public float[] Z, Y; public float HeadZ, HeadY, HeadBow, Maw; }

	static readonly Pose Reared = new Pose {
		Z = new[] { -5.6f, -3.9f, -2.0f, -0.1f, 1.5f, 2.3f, 2.5f }, Y = new[] { 1.5f, 2.1f, 2.5f, 2.6f, 3.1f, 4.3f, 5.5f },
		HeadZ = 3.3f, HeadY = 6.9f, HeadBow = 8, Maw = 1.2f,
	};
	static readonly Pose Stretched = new Pose {
		Z = new[] { -5.4f, -3.7f, -1.9f, -0.1f, 1.4f, 2.0f, 2.2f }, Y = new[] { 1.5f, 2.1f, 2.5f, 2.7f, 3.4f, 4.9f, 6.4f },
		HeadZ = 3.0f, HeadY = 7.9f, HeadBow = 2, Maw = 1.3f,
	};
	static readonly Pose Drawn = new Pose { // coiled back before the bite
		Z = new[] { -5.4f, -4.0f, -2.4f, -0.8f, 0.5f, 0.7f, 0.3f }, Y = new[] { 1.5f, 2.2f, 2.7f, 2.9f, 3.5f, 4.9f, 6.1f },
		HeadZ = 0.9f, HeadY = 7.3f, HeadBow = -12, Maw = 1.2f,
	};
	static readonly Pose Bite = new Pose {
		Z = new[] { -5.2f, -3.3f, -1.3f, 0.8f, 2.8f, 4.4f, 5.8f }, Y = new[] { 1.5f, 2.1f, 2.5f, 2.7f, 3.3f, 4.2f, 5.0f },
		HeadZ = 7.7f, HeadY = 5.6f, HeadBow = 12, Maw = 1.6f,
	};

	static Pose Crawl(float hump) { // where the hump is, in rings from the tail; negative: none, the body lies long
		var p = new Pose { Z = new float[Rings], Y = new float[Rings], HeadZ = 5.2f, HeadY = 2.6f, HeadBow = 2, Maw = 1.2f };
		for (int i = 0; i < Rings; i++) {
			float d = i - hump, up = hump < 0 ? 0 : (float)Math.Exp(-d * d / 2.2f) * 1.7f;
			p.Z[i] = -5 + i * 1.5f; p.Y[i] = (i == 0 ? 1.5f : i == 1 ? 2 : 2.4f) + up;
		}
		return p;
	}

	static Pose Of(int frame) => frame switch {
		0 => Crawl(4.6f), 1 => Crawl(3.2f), 2 => Crawl(1.9f), 3 => Crawl(-1),
		5 => Stretched, 6 => Drawn, 7 => Bite, _ => Reared,
	};

	static readonly float[] Wide = { 1.7f, 2.4f, 2.9f, 3.1f, 3, 2.7f, 2.3f }, High = { 1.5f, 2.1f, 2.5f, 2.6f, 2.5f, 2.3f, 2.1f };

	public override void Build(Sculptor s) {
		if (s.Column == 8) return;
		var p = Of(s.Column);
		s.Size(Fine);

		// Every later part is drawn a hair larger, so the small ones come last.
		Ring(s, p, 2, () => {
			Ring(s, p, 1, () => Ring(s, p, 0, null));
			Ring(s, p, 3, () => Ring(s, p, 4, () => Ring(s, p, 5, () => Ring(s, p, 6, () => Head(s, p)))));
		});
		for (int i = 1; i < 4; i++) Feet(s, p, i);
	}

	/// How far the body rises at this ring.
	static float Slope(Pose p, int i) {
		int a = Math.Max(0, i - 1), b = i + 1;
		return (float)(Math.Atan2(-((b < Rings ? p.Y[b] : p.HeadY) - p.Y[a]), (b < Rings ? p.Z[b] : p.HeadZ) - p.Z[a]) * 180 / Math.PI);
	}

	static readonly string[] RingName = { "ring0", "ring1", "ring2", "ring3", "ring4", "ring5", "ring6" }, FatName = { null, null, "fat2", "fat3", "fat4", "fat5", null }, ClawName = { "", "", "", "", "claws4", "claws5", "claws6" };

	/// One ring and, within it, those that it carries.
	static void Ring(Sculptor s, Pose p, int i, Action carried) {
		Ink pale = s.At(7, 4), low = s.At(2, 6), seam = s.At(6, 3), belly = s.At(0, 7);
		float w = Wide[i], h = High[i], y0 = p.Y[i], z0 = p.Z[i];
		float by = i + 1 < Rings ? p.Y[i + 1] : p.HeadY, bz = i + 1 < Rings ? p.Z[i + 1] : p.HeadZ;
		s.Push(); s.Move(0, y0, z0);
		s.Bone(RingName[i]);
		// the darker flesh in the folds between the rings; cut off inside the next ring, and inside the head before it fills the maw
		float l = (float)Math.Sqrt((by - y0) * (by - y0) + (bz - z0) * (bz - z0)), end = i + 1 < Rings ? l + 0.5f : l * 0.5f;
		s.Limb(0, 0, 0, 0, by - y0, bz - z0, h * 0.76f, (i + 1 < Rings ? High[i + 1] : 1.9f) * 0.76f, (x, y, z) => z < -0.5f || z > end ? Ink.None : seam);
		if (i > 4) { s.Push(); s.Move(0, -y0, -z0); Maw(s, p); s.Pop(); }
		// the flesh
		s.Push(); s.Turn(0, Slope(p, i));
		bool own = FatName[i] != null; if (own) s.Bone(FatName[i]);
		s.Ball(0, 0, 0, w, h, i == 0 ? 1.5f : 1.15f, (x, y, z) => y < -h * 0.5f ? belly : Math.Abs(z) > 0.5f && (i > 0 || z > 0) ? seam : y < -h * 0.1f ? low : pale);
		if (i > 0 && i < 4) { s.Push(); s.Turn(0, -Slope(p, i)); s.Move(0, -y0, -z0); s.Painting = true; Feet(s, p, i); s.Painting = false; s.Pop(); } // where the feet come out
		if (i > 4) { s.Push(); s.Turn(0, -Slope(p, i)); s.Move(0, -y0, -z0); Maw(s, p); s.Pop(); }
		if (own) s.End();
		s.Pop();
		if (i == 6) { s.Push(); s.Move(0, -y0, -z0); Feet(s, p, i); s.Pop(); } // before the head, which is in front of them
		if (carried != null) { s.Push(); s.Move(0, -y0, -z0); carried(); s.Pop(); }
		if (i == 4 || i == 5) { s.Push(); s.Move(0, -y0, -z0); Feet(s, p, i); s.Pop(); }
		s.End(); s.Pop();
	}

	/// A pair of stub feet. Those of the lying rings belong to "body" and stay on the floor; those of the reared rings are little claws in front of the chest.
	static void Feet(Sculptor s, Pose p, int i) {
		Ink stub = s.At(2, 7); float w = Wide[i], h = High[i];
		s.Push(); s.Move(0, p.Y[i], p.Z[i]); s.Turn(0, Slope(p, i)); s.Move(0, -h * 0.6f, 0.1f);
		if (i > 3) s.Bone(ClawName[i]);
		for (int k = -1; k <= 1; k += 2) {
			if (i < 6) s.Limb(k * w * 0.45f, h * 0.25f, 0, k * w * 0.6f, -h * 0.1f, 0, 0.35f, 0.5f, stub); // the root, inside the flesh; those of the neck would show in the maw
			s.Limb(k * w * 0.6f, -h * 0.1f, 0, k * w * 0.72f, -h * 0.35f, 0.2f, 0.6f, 0.45f, stub);
		}
		if (i > 3) { if (i == 6) { s.Move(0, h * 0.6f, -0.1f); s.Turn(0, -Slope(p, i)); s.Move(0, -p.Y[i], -p.Z[i]); Maw(s, p); } s.End(); }
		s.Pop();
	}

	/// The round hole of the maw, its throat dark; from the head's own place.
	static void Hole(Sculptor s, float r, Ink dark) {
		s.Carving = true; s.Limb(0, -0.5f, 0.9f, 0, -0.6f, 4, r, r, dark); s.Carving = false;
		s.Painting = true; s.Limb(0, -0.5f, 0.8f, 0, -0.5f, 4, r + 0.2f, r + 0.2f, dark); s.Painting = false;
	}
	/// The same in a neck ring that would stick into it.
	static void Maw(Sculptor s, Pose p) {
		s.Push(); s.Move(0, p.HeadY, p.HeadZ); s.Turn(0, p.HeadBow); Hole(s, p.Maw, s.At(11, 6)); s.Pop();
	}

	static void Head(Sculptor s, Pose p) {
		Ink crown = s.At(4 * 12 + 7, 1), gold = s.At(10, 6), dark = s.At(11, 6), tooth = s.At(7, 4);
		s.Push();
		s.Move(0, p.HeadY, p.HeadZ);
		s.Turn(0, p.HeadBow);
		s.Bone("head");
		float r = p.Maw;
		// the lower front of the head is the jaw; where the two meet they are dark inside
		bool Jaw(float y, float z) => y < -0.5f && z > 0.3f;
		Ink Shell(float x, float y, float z) => x * x / 5.76f + y * y / 5.29f + z * z / 4.84f < 0.55f ? dark : z < 0.7f || y > 1.9f ? crown : gold;
		s.Ball(0, 0, 0, 2.4f, 2.3f, 2.2f, (x, y, z) => Jaw(y, z) ? Ink.None : Shell(x, y, z));
		Hole(s, r, dark);
		s.Push(); s.Move(0, -0.5f, 0.3f); s.Bone("jaw"); s.Move(0, 0.5f, -0.3f);
		s.Ball(0, 0, 0, 2.4f, 2.3f, 2.2f, (x, y, z) => Jaw(y, z) ? Shell(x, y, z) : Ink.None);
		Hole(s, r, dark);
		for (int k = -1; k <= 1; k += 2) s.Box(k * 0.5f, -r * 0.85f - 0.5f, 1.8f, 0.3f, 0.4f, 0.7f, tooth);
		s.End(); s.Pop();
		// small teeth all round
		s.Box(0, r * 0.95f - 0.6f, 1.9f, 0.6f, 0.4f, 0.7f, tooth);
		for (int k = -1; k <= 1; k += 2) {
			s.Ball(k * 1.3f, 1.35f, 1.5f, 0.55f, dark); // a beady eye
			s.Box(k * 0.83f, r * 0.7f - 0.6f, 1.8f, 0.3f, 0.4f, 0.7f, tooth);
		}
		for (int k = -1; k <= 1; k += 2) { // a pincer on either side, curving inwards
			s.Push(); if (k < 0) s.Mirror();
			s.Move(r + 0.8f, -0.9f, 1); s.Bone(k > 0 ? "pincerR" : "pincerL"); s.Move(-r - 0.8f, 0.9f, -1);
			s.Limb(r + 0.8f, -0.9f, 1, r + 0.9f, -0.9f, 2.4f, 0.55f, 0.45f, crown);
			s.Limb(r + 0.9f, -0.9f, 2.4f, r + 0.3f, -0.9f, 3.2f, 0.45f, 0.35f, tooth);
			s.End(); s.Pop();
		}
		s.End();
		s.Pop();
	}
}
}
