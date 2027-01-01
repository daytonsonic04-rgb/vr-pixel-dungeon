// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid piranha = new PiranhaBody();
	static readonly Moves piranhaMoves = new PiranhaMoves();

	static partial void Sheet_piranha(string key, int fx, int fy, ref CharLook l) {
		if (key != "piranha") return;
		Give(ref l, piranha);
		l.Scale = 0.95f / PiranhaBody.Big; // built bigger than drawn, so that there are voxels enough for teeth
		l.NoShadow = true; // it is in the water, or above it
		int column = fx / 12;
		if (column < 12) { l.Moves = piranhaMoves; l.RestX = 12; } // always the level swimming body of frame 1; the attack lifts it out of the water
	}
}

/// Original (PiranhaSprite, and PhantomPiranhaSprite with the same frames in the second row):
/// Idle 0 1 2 1 at 8 fps (a round of half a second): only a shadow under water, seen from the side. The snout stays where it is, the tail fin comes
/// two pixels nearer to the body and goes back: it beats its tail from side to side on the spot, without a pause.
/// Attack 3-11 at 20 fps (0.45 s, then the bite lands and the water ripples): 3-6 it shoots straight up out of the water, snout first, belly and grey jaw
/// forwards, the tail fin last, and hangs in the air for a moment; 7 it tips over and is level, at the highest point; 8-11 it drops back snout first,
/// until only the tail fin sticks out.
/// It has no other action: it bites only who is beside it, never from afar. Running is the idle at 20 fps, dying 12-14: both stay frame by frame.
sealed class PiranhaMoves : Moves {
	public PiranhaMoves() { Idle = new PiranhaIdle(); Attack = new PiranhaAttack(); }
}

/// A deep, blunt-headed fish with red eyes, a heavy grey lower jaw and white fangs. The original shows it from the side.
/// Frames: 0-2 swimming (only a shadow there; here it swims at the surface, the belly under water), 3-6 shooting up out of the water,
/// 7 level, 8-11 diving back in, 12-14 dead, belly up in its blood. The second row is the phantom: a dark see-through fish with pale edges.
///
/// Parts (joint moves are in px of the fish, 1.4 times those of the body; those of the left side are mirrored: the same numbers give the mirror image):
///   fish       all of it, turns round its middle, 2.4 px above the water; holds the middle of the trunk. Pitch < 0: snout up
///   head       from the gills forwards, with the eyes; turns behind the gills. Up to about 20 degrees
///   jaw        the lower jaw, a child of head, hinged at its back. Pitch > 0 opens it: 30-40 is a wide bite, up to -4 shuts it tight
///   teeth      (hidden) the lower fangs, and the tongue: show them (Show = 1) whenever the jaw is more than a little open
///   pupilR/L   Move them by up to 0.4 px to look about
///   finR/L, finTipR/L   breast fins, which stick out to the side: roll < 0 lifts, > 0 lowers, pitch sweeps them back and forth, yaw twists the blade
///   dorsal     back fin: roll bends it to the side, pitch < 0 lays it back
///   rear, tail, tailFin   three links, one in the other: yaw for the beat of the tail, each a little later than the one before; pitch curls it up (> 0) or down. Up to
///              about 25 degrees at each link: the phantom has no filling in its joints
///   throat, chin, belly, loin, lobe, ventR, ventL   (hidden) what is under water at rest, and so was never built: the undersides of head, jaw, trunk,
///              rear and tail fin, and the belly fins. Every motion calls PiranhaBody.Whole(p), which puts them in their places. ventR/L may be turned after that
sealed class PiranhaBody : Solid {
	struct Pose {
		/// Middle of the fish; Pitch: nose down; Roll: 180 is belly up; Jaw: how far it is open; Tail: bent to the side; Fins: spread (90 = straight out).
		public float Y, Z, Pitch, Roll, Jaw, Tail, Fins;
		public Pose(float y, float z, float pitch, float jaw, float tail, float fins, float roll = 0) { Y = y; Z = z; Pitch = pitch; Jaw = jaw; Tail = tail; Fins = fins; Roll = roll; }
	}
	static readonly Pose[] poses = {
		new Pose(2.4f, 0, 0, 12, 24, 84), new Pose(2.4f, 0, 0, 12, 0, 92), new Pose(2.4f, 0, 0, 12, -24, 100),
		new Pose(3, -3, -62, 25, 20, 120), new Pose(6.5f, -1.5f, -58, 35, -20, 130), new Pose(10, 1, -45, 45, 15, 125), new Pose(12, 4, -24, 52, -12, 110),
		new Pose(12, 7, 4, 40, 8, 95), new Pose(10.5f, 8.5f, 32, 8, -12, 110), new Pose(8, 9.5f, 48, 8, 12, 125), new Pose(5, 10.5f, 58, 12, -12, 130), new Pose(1.5f, 11, 64, 12, 12, 130),
		new Pose(2.6f, 0, 0, 22, 12, 110, 125), new Pose(3.2f, 0, 0, 26, 6, 115, 168), new Pose(2.6f, 0, 0, 26, 0, 120, 180),
	};
	public const float Big = 1.4f;
	const float Lip = -0.6f, Hinge = 2.2f, Waist = -3.5f, Neck = 0.3f, Rear = -1;

	// outline at z from tail to snout: half width, top, bottom
	static readonly float[] at = { -5.5f, -3.5f, -1, 1, 3, 4.6f, 5.7f, 6.4f }, wide = { 0.7f, 1, 2.1f, 2.7f, 2.7f, 2.3f, 1.7f, 0.7f },
		high = { 0.9f, 1.3f, 2.9f, 3.5f, 3.2f, 2.3f, 1.2f, 0.2f }, deep = { 0.9f, 1.3f, 2.8f, 3.4f, 3.2f, 2.7f, 2.1f, 1.3f };
	static float Along(float[] v, float z) {
		int i = 0; while (i < at.Length - 2 && z > at[i + 1]) i++;
		float t = Math.Max(0, Math.Min(1, (z - at[i]) / (at[i + 1] - at[i])));
		return v[i] + (v[i + 1] - v[i]) * t;
	}
	static bool Inside(float x, float y, float z) {
		if (z < at[0] || z > at[at.Length - 1]) return false;
		float a = x / Along(wide, z), b = y / (y > 0 ? Along(high, z) : Along(deep, z));
		return a * a + b * b <= 1;
	}

	/// What lies below the surface cannot be built there (nothing can be below the floor), so it is built this much higher, hidden. In px of the body.
	const float Sunk = 5;
	const float RestJaw = 12;
	static readonly string[] under = { "throat", "belly", "loin", "lobe", "ventR", "ventL" };
	/// Makes the fish whole: its underside is there and in its place. Call it in every motion; sets, not adds, so idle and attack may both do it.
	public static void Whole(Poser p) {
		for (int i = 0; i < under.Length; i++) { ref var j = ref p[under[i]]; j.Show = 1; j.X = j.Z = 0; j.Y = -Sunk / Big; }
		ref var c = ref p["chin"]; c.Show = 1; c.X = 0; c.Y = -Sunk / Big * Sculptor.Cos(RestJaw); c.Z = Sunk / Big * Sculptor.Sin(RestJaw); // the jaw is tilted
	}
	/// The part of a shape that is under water, as a hidden part. tilt: how far the axes are pitched here.
	static void Under(Sculptor s, string name, float tilt, Action shape) {
		s.Push();
		s.Move(0, Sunk / Big * Sculptor.Cos(tilt), -Sunk / Big * Sculptor.Sin(tilt));
		s.Bone(name, true);
		shape();
		s.End();
		s.Pop();
	}
	/// Cuts off what is above the water, in a part built by Under. y: height of the pivot above the water, in px of the fish.
	static void Dry(Sculptor s, float tilt, float y) {
		s.Push(); s.Turn(0, -tilt); s.Move(0, -y, 0);
		s.Carving = true; s.Box(0, 10, 0, 40, 20, 40, Ink.None); s.Carving = false;
		s.Pop();
	}

	struct Inks { public Ink Back, Light, Flank, Silver, Pale, Belly, Fin, Ray, Eye, Pupil, Nose, Maw, Tongue, Tooth; }

	static Inks Colours(Sculptor s, bool dead) {
		if (s.Row == 0) {
			s.BaseX = 7 * s.FrameW; // the fish from the side
			var c = new Inks { Back = s.At(5, 3), Light = s.At(5, 4), Flank = s.At(6, 4), Silver = s.At(6, 6), Pale = s.At(5, 6), Belly = s.At(6, 7), Fin = s.At(5, 1), Ray = s.At(7, 2),
				Eye = s.At(9, 5), Pupil = s.At(5, 1), Nose = s.At(10, 5), Maw = s.At(5, 1), Tongue = s.At(9, 5), Tooth = s.At(11, 5) };
			if (dead) { c.Eye = c.Pale; c.Pupil = c.Belly; }
			return c;
		}
		s.BaseX = 3 * s.FrameW;
		Ink edge = Sculptor.Glass(s.At(5, 6)), green = Sculptor.Glass(s.At(5, 7)), violet = Sculptor.Glass(s.At(7, 8)), dark = Sculptor.Glass(s.At(5, 8)), white = s.At(6, 6);
		return new Inks { Back = edge, Light = green, Flank = dark, Silver = dark, Pale = violet, Belly = edge, Fin = edge, Ray = green,
			Eye = dead ? violet : white, Pupil = dead ? edge : dark, Nose = green, Maw = dark, Tongue = violet, Tooth = white };
	}

	public override void Build(Sculptor s) {
		int f = s.Column < poses.Length ? s.Column : 1;
		bool dead = f >= 12, ghost = s.Row > 0, open = poses[f].Jaw > 15;
		var p = poses[f];
		var c = Colours(s, dead);
		if (dead) s.Drum(0, 0.25f, -1, 0.5f, 8.5f + (f - 12) * 1.4f, 8.5f + (f - 12) * 1.4f, Sculptor.Glass(s.Here(1, 12)), 1.25f);

		s.Size(Big);
		s.Move(0, p.Y, p.Z);
		s.Turn(-p.Tail * 0.1f, p.Pitch, p.Roll);

		Skin skin = (x, y, z) => {
			float v = y / (y > 0 ? Along(high, z) : Along(deep, z));
			if (z > 5.6f && y > Lip) return c.Nose;
			if (Math.Abs(z - 1.5f + y * y * 0.12f) < 0.3f && v > -0.6f && v < 0.6f) return c.Back; // the edge of the gills
			if (ghost) return v > 0.85f ? c.Back : v > 0.65f ? c.Light : v > -0.6f ? c.Flank : v > -0.8f ? c.Pale : c.Belly;
			return v > 0.72f ? c.Back : v > 0.4f ? c.Light : v > -0.2f ? c.Flank : v > -0.5f ? c.Silver : v > -0.8f ? c.Pale : c.Belly;
		};

		// ---- body without the mouth, in three parts; in front of each joint the part behind reaches a little into the next, so that it does not gape
		// (not in the phantom: one sees what is inside it)
		float level = p.Y / Big; // of the middle above the water
		bool core(float x, float y, float z) { float a = x / Along(wide, z), b = y / (y > 0 ? Along(high, z) : Along(deep, z)); return a * a + b * b <= 0.74f; }
		bool deepIn(float x, float y, float z) { const float n = 0.38f; return Inside(x + n, y, z) && Inside(x - n, y, z) && Inside(x, y + n, z) && Inside(x, y - n, z) && Inside(x, y, z + n) && Inside(x, y, z - n); }
		float gill(float y) => 1.2f - y * y * 0.12f;
		bool whole(float x, float y, float z) => z > Waist && !(z > Hinge && y < Lip) && Inside(x, y, z);
		Skin flesh = (x, y, z) => z > Hinge - 0.6f && y < Lip + 0.5f && Math.Abs(x) < Along(wide, z) - 0.8f && z < 5.4f && (f > 2 || y > -1.7f || core(x, y, z)) ? c.Maw
			: ghost && deepIn(x, y, z) && (Math.Abs(z - Waist) < 0.5f || Math.Abs(z - Rear) < 0.5f || Math.Abs(z - gill(y)) < 0.5f) ? c.Back : skin(x, y, z); // the cut faces shine through the phantom: pale ones are not seen
		Action trunk = () => s.Fill(0, 0, 0, 3, 4, 6.5f, (x, y, z) => whole(x, y, z) && z > Rear && (z <= gill(y) || !ghost && z < gill(y) + 1.5f && (z < 1.4f || y > Lip + 0.8f) && core(x, y, z)), flesh);
		Action face = () => s.Fill(0, 0, 0, 3, 4, 6.5f, (x, y, z) => whole(x, y, z) && z > gill(y), flesh);
		Action back = () => s.Fill(0, 0, 0, 3, 4, 6.5f, (x, y, z) => whole(x, y, z) && (z <= Rear || !ghost && z < Rear + 1.4f && core(x, y, z)), flesh);
		s.Bone("fish");
		trunk();

		// (each part is built a trifle bigger than the one before, against flicker: so the big ones come first, the hidden ones last)

		// ---- back fin, swept backwards
		s.Push(); s.Move(0, 2.5f, 0); s.Bone("dorsal"); s.Move(0, -2.5f, 0);
		Fin(s, c, 1, 2.5f, new[] { 1.6f, 2.8f, -0.2f, 5.6f, -2.6f, 6.2f, -2, 4.4f, -2.4f, 2 });
		s.End(); s.Pop();

		// ---- breast fins
		for (int side = -1; side <= 1; side += 2) {
			string k = side > 0 ? "R" : "L";
			s.Push();
			if (side < 0) s.Mirror();
			s.Push(); s.Move(2.2f, -1.2f, 0.9f); s.Turn(0, 0, p.Fins); s.Bone("fin" + k);
			TwoFins(s, c, "finTip" + k, 2.1f, -0.6f, 0, 0, new[] { 0.8f, -0.6f, 0.4f, 2.6f, -1.6f, 4.2f, -2.6f, 3.6f, -1.6f, 1, -1, -0.6f });
			s.End(); s.Pop();
			s.Pop();
		}

		// ---- head
		s.Push();
		s.Move(0, 0, Neck); s.Bone("head"); s.Move(0, 0, -Neck);
		face();

		for (int side = -1; side <= 1; side += 2) { // eye under an angry brow
			s.Push();
			if (side < 0) s.Mirror();
			s.Ball(2, 1.1f, 4, 1.15f, c.Eye);
			s.Push(); s.Move(2.5f, 1.05f, 4.85f); s.Bone(side > 0 ? "pupilR" : "pupilL"); s.Ball(0, 0, 0, 0.55f, c.Pupil); s.End(); s.Pop();
			s.Limb(1.1f, 2, 5.2f, 2.5f, 2.5f, 3.1f, 0.6f, 0.7f, c.Back);
			s.Pop();
		}

		// ---- lower jaw, heavy and a little longer than the upper one
		s.Push();
		s.Move(0, Lip, Hinge);
		s.Turn(0, p.Jaw);
		s.Bone("jaw");
		Action jaw = () => s.Fill(0, 0, 0, 3, 3.5f, 5, (x, y, z) => y <= 0 && z > -0.8f && Inside(x, y + Lip, z * 0.94f + Hinge), (x, y, z) => {
			if (y > -0.6f && Math.Abs(x) < Along(wide, z + Hinge) - 0.9f && z < 3.3f) return open && Math.Abs(x) < 0.9f && z > 0.6f ? c.Tongue : c.Maw;
			return y > -0.9f ? c.Pale : c.Belly;
		});
		jaw();
		Under(s, "chin", p.Jaw, () => { jaw(); Dry(s, p.Jaw, level + Lip); });
		if (!open) s.Bone("teeth", true);
		for (int side = -1; side <= 1; side += 2) { // hidden behind the upper ones while it is shut
			Tooth(s, side * 1.1f, -0.2f, 3.3f, 1.3f, c.Tooth);
			Tooth(s, side * 1.9f, -0.2f, 1.9f, 1.1f, c.Tooth);
		}
		if (!open) { s.Ball(0, -0.1f, 1.9f, 0.95f, 0.4f, 1.5f, c.Tongue); s.End(); }
		s.End();
		s.Pop();

		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			// upper fangs, between the lower ones
			Tooth(s, 0.7f, Lip + 0.1f, 6, -1.7f, c.Tooth);
			Tooth(s, 1.85f, Lip + 0.1f, 5.1f, -1.4f, c.Tooth);
			Tooth(s, 2.5f, Lip + 0.1f, 3.4f, -1.2f, c.Tooth);
			s.Pop();
		}
		Under(s, "throat", 0, () => { face(); Dry(s, 0, level); });
		s.End();
		s.Pop();

		// ---- rear, with the fin behind the belly
		s.Push(); s.Move(0, 0, Rear); s.Bone("rear"); s.Move(0, 0, -Rear);
		Action stern = () => { back(); Fin(s, c, -1.5f, -1.5f, new[] { -0.8f, -2.3f, -2.6f, -4.4f, -3.9f, -4.3f, -3.3f, -1 }); };
		stern();

		// ---- tail: swings to the side
		s.Push();
		s.Move(0, 0, Waist);
		s.Turn(p.Tail);
		s.Bone("tail");
		s.Fill(0, 0, 0, 1.5f, 1.6f, 2.2f, (x, y, z) => z < (ghost ? 0 : 0.8f) && Inside(x, y, z + Waist), (x, y, z) => flesh(x, y, z + Waist));
		s.Move(0, 0, -1.4f);
		s.Turn(p.Tail * 0.5f);
		s.Bone("tailFin");
		Action fan = () => Fin(s, c, 1, 0, new[] { 0.6f, 0.8f, -1.6f, 3.6f, -3.8f, 4.4f, -3, 2, -2.2f, 0, -3, -2, -3.8f, -4.4f, -1.6f, -3.6f, 0.6f, -0.8f });
		fan();
		Under(s, "lobe", 0, () => { fan(); Dry(s, 0, level); });
		s.End(); s.End();
		s.Pop();
		Under(s, "loin", 0, () => { stern(); Dry(s, 0, level); });
		s.End();
		s.Pop();

		// ---- belly fins
		for (int side = -1; side <= 1; side += 2) {
			string k = side > 0 ? "R" : "L";
			s.Push();
			if (side < 0) s.Mirror();
			Action vent = () => Fin(s, c, 0, 0, new[] { 0.8f, -0.5f, -0.4f, 2, -2.2f, 2.4f, -1.2f, -0.5f });
			s.Push(); s.Move(0.9f, -2.7f, -0.4f);
			s.Push(); s.Turn(0, 0, 155); vent(); s.Pop();
			Under(s, "vent" + k, 0, () => { s.Push(); s.Turn(0, 0, 155); vent(); s.Pop(); Dry(s, 0, level - 2.7f); });
			s.Pop();
			s.Pop();
		}
		Under(s, "belly", 0, () => { trunk(); Dry(s, 0, level); });
		s.End();
	}

	/// A fin whose outer part, from y = cut, is a part of its own, hinged at (cutZ, cut).
	static void TwoFins(Sculptor s, Inks c, string tip, float cut, float cutZ, float rootZ, float rootY, float[] o) {
		Fin(s, c, rootZ, rootY, o, -99, cut);
		s.Push(); s.Move(0, cut, cutZ); s.Bone(tip); s.Move(0, -cut, -cutZ);
		Fin(s, c, rootZ, rootY, o, cut - 0.4f, 99);
		s.End(); s.Pop();
	}

	static void Tooth(Sculptor s, float x, float y, float z, float length, Ink ink) => s.Limb(x, y, z, x, y + length * 0.75f, z, 0.42f, 0.2f, ink);

	/// A thin plate in the middle plane with this outline (z, y, z, y, ...); its rays spread from (rootZ, rootY).
	static void Fin(Sculptor s, Inks c, float rootZ, float rootY, float[] o, float from = -99, float to = 99) {
		float z0 = 99, z1 = -99, y0 = 99, y1 = -99;
		for (int i = 0; i < o.Length; i += 2) { z0 = Math.Min(z0, o[i]); z1 = Math.Max(z1, o[i]); y0 = Math.Min(y0, o[i + 1]); y1 = Math.Max(y1, o[i + 1]); }
		float cz = (z0 + z1) / 2, cy = (y0 + y1) / 2;
		s.Fill(0, cy, cz, 0.5f, (y1 - y0) / 2, (z1 - z0) / 2, (x, y, z) => {
			y += cy; z += cz;
			if (y < from || y > to) return false;
			bool inside = false;
			for (int i = 0, j = o.Length - 2; i < o.Length; j = i, i += 2)
				if (o[i + 1] > y != o[j + 1] > y && z < (o[j] - o[i]) * (y - o[i + 1]) / (o[j + 1] - o[i + 1]) + o[i]) inside = !inside;
			return inside;
		}, (x, y, z) => {
			y += cy - rootY; z += cz - rootZ;
			double a = Math.Atan2(y, -z) / Math.PI * 6 + 20.15;
			return y * y + z * z > 2 && a - Math.Floor(a) < 0.3 ? c.Ray : c.Fin;
		});
	}
}
}
