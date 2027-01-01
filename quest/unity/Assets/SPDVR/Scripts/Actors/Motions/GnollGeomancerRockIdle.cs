// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Encased in rock (row 1). Original: the same frames at 1 fps (8 s): it sleeps or is armoured, like a statue; the head rises by a pixel at 3 s and from 6 to 8 s.
/// Its description: "you can see the rock magically move in time with the senior gnoll's breathing". Has slabR and slabL.
/// Here: a statue that breathes, twice per loop, in where the original's head rises (held round 3.5 s, and longer and deeper round 7 s). The chest swells and
/// straightens the bowed back, the head is lifted with it and sinks again. The rock opens like scales, one plate after the other: the shoulder slabs lift and part,
/// then the plates down the back and over the head stand up. On breathing out they sink back in the same order and grind into their places with a tiny shudder.
/// The arms are only pushed outwards by the chest; the feet never move. In the long breath one ear slab twitches, once: somebody is in there.
sealed class GnollGeomancerRockIdle : Motion {
	public GnollGeomancerRockIdle() { Length = 8; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 1; }

	/// The curves begin at the emptiest moment, this long after the loop does.
	const float Start = 1.2f;
	static readonly Curve breath = new Curve(0, 0, 0.25f, -0.06f, 2, 0.9f, 2.6f, 0.93f, 3.9f, 0, 4.1f, 0, 5.3f, 1.12f, 6.1f, 1.22f, 7.4f, 0, 8, 0);
	/// How hard the stone grinds as it settles.
	static readonly Curve grind = new Curve(0, 0, 3.1f, 0, 3.65f, 1, 4.2f, 0, 6.6f, 0, 7.2f, 1, 7.9f, 0, 8, 0);
	static readonly Curve twitch = new Curve(0, 0, 5.6f, 0, 5.7f, 1, 5.82f, -0.35f, 5.92f, 0.6f, 6.15f, 0, 8, 0);

	float Late(Curve c, float t, float late) { float x = t - Start - late; if (x < 0) x += Length; return c.At(x); }
	/// The shudder of one plate; whole swings per loop, so that it closes.
	float Shudder(float t, float late, int swings) => Late(grind, t, late) * Wave.Of(t, Length, swings, late);

	public override void Pose(Poser p, float t) {
		float b = Late(breath, t, 0), b1 = Late(breath, t, 0.12f), b2 = Late(breath, t, 0.25f);

		p["torso"].Turn(0, -7 * b);
		p["torso"].Move(0.05f * Shudder(t, 0.15f, 72), 0.35f * b, 0); // the slabs shake it as they fall into place
		p["torso"].Size(1 + 0.06f * b, 1 + 0.03f * b, 1 + 0.07f * b);
		p["head"].Size(1 - 0.056f * b, 1 - 0.029f * b, 1 - 0.065f * b); // only the chest swells
		p["head"].Move(0, 0.7f * b2, 0);
		p["head"].Turn(0, -2 * b2);

		Arm(p, t, "armR", "foreR", 1, b1); Arm(p, t, "armL", "foreL", -1, Late(breath, t, 0.2f));
		Slab(p, t, "slabR", 1, 0.08f); Slab(p, t, "slabL", -1, 0.3f);
		Plate(p, t, "mane1", 0.3f, 1, 74); Plate(p, t, "mane2", 0.52f, 1, 69); Plate(p, t, "mane3", 0.75f, 1, 77);
		Plate(p, t, "crest3", 0.42f, 0.8f, 71); Plate(p, t, "crest2", 0.62f, 0.8f, 75); Plate(p, t, "crest1", 0.82f, 0.7f, 68);

		p["earR"].Turn(0, 0, 4 * b2); p["earL"].Turn(0, 0, -4 * b2);
		p["earL"].Turn(0, 0, -16 * Late(twitch, t, 0));
		p["tail1"].Turn(0, 7 * b2);

		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
	}

	void Arm(Poser p, float t, string arm, string fore, int side, float b) {
		p[arm].Turn(0, 5 * b, side * -6 * b);
		p[fore].Turn(0, 3 * b);
	}

	void Slab(Poser p, float t, string name, int side, float late) {
		float b = Late(breath, t, late), g = Shudder(t, late, side > 0 ? 70 : 73);
		ref var j = ref p[name];
		j.Move(side * (1.1f * b + 0.15f * g), 1.3f * b, -0.5f * b);
		j.Turn(0, -6 * b + 1.8f * g, side * 15 * b + 2.2f * g);
	}

	void Plate(Poser p, float t, string name, float late, float much, int swings) {
		float b = Late(breath, t, late) * much, g = Shudder(t, late, swings);
		ref var j = ref p[name];
		j.Move(0.06f * g, 0.9f * b, -0.1f * b);
		j.Turn(2.2f * g, -18 * b + 2 * g, 0);
	}
}
}
