// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid swarm = new SwarmBody();
	static readonly Moves swarmMoves = new SwarmMoves();

	static partial void Sheet_swarm(string key, int fx, int fy, ref CharLook l) {
		if (key != "swarm") return;
		Give(ref l, swarm);
		if (fy == 0 && fx / 16 < 10) { l.Moves = swarmMoves; l.RestX = 0; }
		// the dead drop to the floor
		int f = fx / 16;
		if (f >= 11 && f <= 14) l.Lift *= (14 - f) / 4f;
	}
}

/// Original (SwarmSprite), one fat fly in a picture of 16 x 16:
/// Idle 0-5 at 15 fps, 0.4 s round (flying about is the same): it hovers. The whole fly rises by a pixel, hangs there, sinks through its starting height to a
/// pixel below it and comes up again; eyes, body and the six hanging legs keep their shape. The see-through wings shimmer differently in every frame.
/// Attack 6-9 at 20 fps, 0.2 s: at once it is 2 pixels higher with its legs drawn up and the foremost foot flung out level in front; the next frame it is highest,
/// 3 pixels up; then it plunges at its victim, a pixel forwards and a pixel down with each of the last two frames. The bite lands when the last one is over.
/// The body keeps its shape, the wings go on shimmering. It bites only who is beside it; there is no shot, no spell.
/// (When it is hurt it splits in two, but the game just puts a second swarm beside it, without any frames for it.)
sealed class SwarmMoves : Moves {
	public SwarmMoves() { Idle = new SwarmIdle(); Attack = new SwarmAttack(); }
}

/// A swarm of flies. The original draws a single fat one, half turned: two huge red eyes, a green body, six bent black legs, pale see-through
/// wings. That one is in the middle, with smaller ones of the same kind buzzing round it on all sides.
/// Frames: 0-5 idle and flying, 6-9 attack, 10-14 dying: on their backs with curled legs, falling.
///
/// Parts. R is +x, L is -x; wings and legs of the left are built as mirror images, so the SAME numbers do the same on both sides.
/// The big fly:
///   fly           all of it, turning round its middle, 9 px above the floor: hovering, bowing, diving
///   abdomen       the banded hind body, from the waist: pitch > 0 lifts its tip, pitch < 0 curls it down and under
///   head snout    the head with both eyes; the black proboscis below it, pointing down and a little forwards: NEGATIVE pitch lifts it forwards, Move it to stab
///   wingR wingL   the inner half with all that follows, from the shoulder: NEGATIVE roll lifts it, positive roll beats it down. At rest it stands 44 degrees up;
///                 the original frames beat between 44 up and 12 down, so a full beat is roll 0..56. yaw > 0 folds it backwards
///   tipR tipL     the outer half, bends at the middle of the wing: a few degrees of roll, late after the wing
///   legRF legRM legRB, legLF legLM legLB      thighs: front, middle, back, from the belly: NEGATIVE pitch swings them forwards
///   shinRF shinRM shinRB, shinLF shinLM shinLB the lower legs from the knee, the same way.
///                 For both: NEGATIVE roll spreads them outwards, positive roll draws them in under the belly
/// The four small ones, n = 1 left above in front, 2 right above behind, 3 right below in front, 4 left below behind:
///   flyN          all of it, round its middle, along the axes of the BODY in real px (move +z: at the player), however it looks. At rest they look -20, 25, 15, -30
///                 degrees to +x: to make one look along a heading, turn it by heading minus that
///   abdomenN headN legsN wingRN wingLN        as above; its four legs are one part. At rest the wings stand 20, 36, -12, 20 degrees up
sealed class SwarmBody : Solid {
	// ---- poses, one number per frame (the unused column 15 is like 14)
	/// Height of the middle of the big fly.
	static readonly float[] Height = { 9, 10, 10.5f, 9.5f, 8.5f, 8, 10.5f, 12, 10.5f, 9, 11, 9, 7, 5, 3.3f, 3.3f };
	static readonly float[] Forward = { 0, 0, 0, 0, 0, 0, -1.5f, -0.5f, 4, 7, 0, 0, 0, 0, 0, 0 };
	/// Bows forwards.
	static readonly float[] Pitch = { 0, -3, -3, 0, 3, 3, -15, -8, 15, 8, 0, 0, 0, 0, 0, 0 };
	/// Rolled over to the side; 180 is on its back.
	static readonly float[] Over = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 90, 170, 180, 180, 180, 180 };
	/// The wings: degrees above level.
	static readonly float[] Flap = { 44, 20, -6, 36, 12, -12, 28, 10, 34, -10, 30, 12, 20, 12, 4, 4 };
	/// How far the legs are drawn in to the belly, or stretched out to grab.
	static readonly float[] Curl = { 0, 0, 0, 0, 0, 0, 0.1f, 0, 0, 0, 0.5f, 1, 1, 1, 1, 1 };
	static readonly float[] Grab = { 0, 0, 0, 0, 0, 0, 0.3f, 0.5f, 1, 1, 0, 0, 0, 0, 0, 0 };

	/// The small ones: where they hover from the big one, where they look, how big they are.
	static readonly (float X, float Y, float Z, float Yaw, float Size)[] Small = {
		(-9.5f, 6.5f, 6, -20, 0.5f), (9.5f, 5.5f, -6.5f, 25, 0.5f), (9, -4.5f, 7.5f, 15, 0.45f), (-9, -3.5f, -8.5f, -30, 0.5f)
	};

	public override void Build(Sculptor s) {
		int f = Math.Min(s.Column, 15);
		// the small ones first: the builder makes every next part a hair thicker, and thin legs would show it
		for (int i = 0; i < Small.Length; i++) {
			var b = Small[i];
			int g = f < 6 ? (f + i * 2 + 1) % 6 : f; // each beats its wings in its own time
			float a = f * 60 + i * 140, buzz = f < 10 ? 1.1f : 0, near = f == 8 ? 0.85f : f == 9 ? 0.75f : 1;
			float y = Height[f < 6 ? 0 : f] + b.Y, floor = 3.3f * b.Size;
			if (f >= 10) y = Math.Max(floor, floor + (9 + b.Y - floor) * (f >= 14 ? 0 : (14 - f) / 4f));
			s.Push();
			s.Move(b.X * near + buzz * Sculptor.Cos(a), y + buzz * Sculptor.Sin(a + 50), b.Z * near + Forward[f] * 1.1f + buzz * Sculptor.Sin(a));
			s.Bone("fly" + (i + 1));
			s.Turn(f is 8 or 9 ? b.Yaw * 0.3f : b.Yaw);
			s.Size(b.Size);
			Fly(s, g, b.Size, (i + 1).ToString());
			s.End();
			s.Pop();
		}
		s.Push();
		s.Move(0, Height[f], Forward[f]);
		s.Bone("fly");
		Fly(s, f, 1, "");
		s.End();
		s.Pop();
	}

	/// Begins a part that turns round (x, y, z); what follows is still placed from the middle of the fly.
	static void Part(Sculptor s, string name, float x, float y, float z) { s.Move(x, y, z); s.Bone(name); s.Move(-x, -y, -z); }
	static void End(Sculptor s, float x, float y, float z) { s.End(); s.Move(-x, -y, -z); }

	/// One fly round the origin, 11 px long. size: what it is scaled by; thin parts stay thick enough to be seen. n: its number, for the names of its parts.
	static void Fly(Sculptor s, int f, float size, string n) {
		bool small = size < 0.8f;
		float curl = Curl[f], grab = Grab[f], thin = small ? 0.4f / size : 0.55f;
		Ink bright = s.At(5, 7), green = s.At(6, 8), mid = s.At(4, 8), dark = s.At(9, 9), black = s.At(4, 9),
			red = s.At(7, 5), shade = s.At(7, 6), deep = s.At(6, 6), shine = s.At(8, 6);
		float pitch = small ? 0 : Pitch[f]; // the small ones stay level: hardly visible on them, and it saves triangles
		s.Turn(0, pitch, Over[f]);

		// the wings come first: the builder lets every next part overlap itself a little more, which shows as a grid in glass
		// ---- wings: thin pale leaves from the shoulders, out and back, broad and round
		for (int side = -1; side <= 1; side += 2) {
			Ink pale = Sculptor.Glass(s.At(3, 4));
			s.Push();
			if (side < 0) s.Mirror();
			s.Move(1.4f, 2.5f, -0.6f);
			if (Over[f] == 0) s.Turn(0, -pitch); // the beat stays upright when the body bows
			s.Bone((side > 0 ? "wingR" : "wingL") + n);
			// a leaf that rises outwards with the beat and towards its front edge, so that it shows from all sides; in steps, which saves triangles
			float rise = (float)Math.Tan(Flap[f] * Math.PI / 180), wide = Sculptor.Cos(Flap[f]), step = small ? 0.5f / size : 1, tilt = small ? 0 : 0.65f, half = 3.5f * wide;
			for (int part = small ? 1 : 0; part < 2; part++) { // the big one's wings bend in the middle: the inner half, then the outer one
			bool outer = part == 1;
			if (outer && !small) Part(s, side > 0 ? "tipR" : "tipL", half, half * rise, -0.6f);
			s.Fill(3.6f * wide, 0, -2, 4.6f * wide, 12, 4.4f, (x, y, z) => {
				if (!small && x + 3.6f * wide >= half != outer) return false;
				float a = x / wide, along = a * 0.87f - z * 0.5f, across = a * 0.5f + z * 0.87f;
				if (along * along / 20 + across * across / 7.5f > 1) return false;
				float h = (float)Math.Floor(((x + 3.6f * wide) * rise + (z + 1) * tilt) / step + 0.5f) * step;
				return Math.Abs(y - h) <= step / 2;
			}, (x, y, z) => pale);
			if (outer && !small) s.End();
			}
			s.End();
			s.Pop();
		}

		// ---- legs: three bent ones on either side
		if (small) Part(s, "legs" + n, 0, -1.6f, 0);
		for (int side = -1; side <= 1; side += 2) for (int i = -1; i <= 1; i++) {
			if (small && i == 0) continue;
			float reach = i > 0 ? grab : 0, kx = 3.9f + curl * 0.4f, ky = -2.6f - curl * 1.3f + reach * 1.2f, kz = i * 2.6f + reach * 2.5f,
				tx = 4.6f - curl * 2 - reach * 1.6f, ty = -5.4f - curl * 0.3f + reach * 2, tz = i * 3.6f + curl * i * 0.6f + reach * 4;
			s.Push();
			if (side < 0) s.Mirror();
			if (small) s.Limb(1.8f, -2, i * 2.2f, tx, ty, tz, thin, thin, black);
			else {
				string which = (side > 0 ? "R" : "L") + (i > 0 ? "F" : i == 0 ? "M" : "B");
				Part(s, "leg" + which, 1.6f, -1.8f, i * 1.4f);
				s.Limb(1.6f, -1.8f, i * 1.4f, kx, ky, kz, thin, thin, black);
				Part(s, "shin" + which, kx, ky, kz);
				s.Limb(kx, ky, kz, tx, ty, tz, thin, thin, black);
				s.End(); s.End();
			}
			s.Pop();
		}
		if (small) End(s, 0, -1.6f, 0);

		// ---- body: a banded, pointed abdomen behind, a round shiny back, a dark belly
		Part(s, "abdomen" + n, 0, -0.2f, -1.4f);
		s.Ball(0, -0.4f, -3.2f, 3.1f, 2.8f, 3.8f, (x, y, z) => small ? z < -2.9f ? black : green : y < -1.5f ? dark : z < -2.9f ? black : Math.Abs(z + 1.2f) < 0.4f ? dark : y > 1.5f ? mid : green);
		End(s, 0, -0.2f, -1.4f);
		s.Ball(0, 0, 0.2f, 3.3f, 3, 2.9f, (x, y, z) => small ? y > 1 ? bright : green : y < -1.3f ? dark : y > 1.7f && Math.Abs(x) > 0.7f && Math.Abs(x) < 2 ? bright : y > 0.5f ? green : mid);

		// ---- head: nearly all eyes
		Part(s, "head" + n, 0, -0.2f, 1.6f);
		s.Ball(0, -0.3f, 2.8f, 2.4f, 2.4f, 2, (x, y, z) => y < -0.8f ? black : mid);
		for (int side = -1; side <= 1; side += 2) {
			int k = side;
			s.Ball(side * 2.45f, 0.8f, 3.6f, 2.5f, 2.6f, small ? 2.2f : 2.4f, (x, y, z) => z < -1 || !small && y < -1.7f || k * x < -1.6f ? deep : y < -0.5f || !small && k * x > 1.7f && z < 0.6f ? shade : red);
			s.Painting = true; s.Box(side * 2.45f + 0.5f, 1.7f, 5.5f, 1.05f, 1.05f, 3, shine); s.Painting = false;
		}
		if (!small) Part(s, "snout", 0, -1.6f, 4);
		s.Limb(0, -1.6f, 4, 0, -3.1f, 4.9f + grab, thin, thin * 1.1f, black); // the snout
		if (!small) End(s, 0, -1.6f, 4);
		End(s, 0, -0.2f, 1.6f);
	}
}
}
