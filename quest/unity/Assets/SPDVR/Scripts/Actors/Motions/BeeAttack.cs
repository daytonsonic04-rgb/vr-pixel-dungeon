// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Stings. Original: 3 4 5 6 at 20 fps, the blow lands at 0.2 s: it jumps up 2 px and back, rears up (bow -20, -45, -70, -72) while the abdomen swings down and
/// forwards under it (curl 55, 70, 85, 118; at rest 36), legs drawn forwards; in the last frame it drops and thrusts ahead, sting first. The eyes stay on the enemy.
/// Here: to 0.1 s it darts up and back, rears, feelers and wings folded back, sting drawn in, legs tucked, the abdomen beginning to curl from its root. To 0.2 s it swoops down and
/// ahead while the abdomen whips through under it, ring after ring, the legs spread to grab and the sting shoots out. It sticks for a moment, trembling; the sting comes out, the bee recoils up
/// and back past its place, the abdomen uncurls late and swings too far behind; then it settles into the hover, feelers and legs last.
/// Calm = 1: the idle's wings and hovering go on underneath.
sealed class BeeAttack : Motion {
	public BeeAttack() { Length = 0.9f; Hit = 0.2f; Calm = 1; Frames = new[] { 3, 4, 5, 6 }; Fps = 20; }

	static readonly Curve up = new Curve(0, 0, 0.09f, 3, 0.13f, 2.6f, 0.2f, 0, 0.24f, 0, 0.42f, 2.6f, 0.68f, -0.8f, 0.9f, 0),
		ahead = new Curve(0, 0, 0.09f, -3.2f, 0.2f, 6.8f, 0.24f, 6.5f, 0.46f, -2.6f, 0.7f, 0.6f, 0.9f, 0),
		rear = new Curve(0, 0, 0.1f, -42, 0.2f, -65, 0.24f, -64, 0.5f, 9, 0.7f, -3, 0.9f, 0),
		look = new Curve(0, 0, 0.1f, 38, 0.2f, 62, 0.24f, 61, 0.5f, -7, 0.72f, 3, 0.9f, 0),
		lean = new Curve(0, 0, 0.1f, 7, 0.2f, -4, 0.25f, -4, 0.45f, -6, 0.68f, 3, 0.9f, 0),
		sting = new Curve(0, 0, 0.11f, 0.8f, 0.2f, -1.8f, 0.24f, -1.8f, 0.31f, 0.6f, 0.55f, 0, 0.9f, 0),
		feeler = new Curve(0, 0, 0.1f, -30, 0.2f, -12, 0.27f, 16, 0.42f, -20, 0.62f, 10, 0.76f, -3, 0.86f, 0),
		feelertip = new Curve(0, 0, 0.12f, -24, 0.21f, -28, 0.3f, 22, 0.47f, -22, 0.67f, 13, 0.79f, -4, 0.87f, 0),
		wing = new Curve(0, 0, 0.1f, 16, 0.2f, 24, 0.26f, 20, 0.45f, -8, 0.7f, 3, 0.9f, 0),
		leg = new Curve(0, 0, 0.1f, -14, 0.2f, -42, 0.25f, -40, 0.5f, 11, 0.7f, -9, 0.85f, 0),
		shin = new Curve(0, 0, 0.11f, 22, 0.2f, -26, 0.26f, -18, 0.54f, 15, 0.73f, -9, 0.85f, 0),
		splay = new Curve(0, 0, 0.1f, 8, 0.2f, -34, 0.25f, -30, 0.4f, 6, 0.6f, -9, 0.75f, 3, 0.85f, 0),
		stretch = new Curve(0, 0, 0.1f, -0.035f, 0.2f, 0.035f, 0.25f, 0.025f, 0.4f, -0.02f, 0.6f, 0.01f, 0.9f, 0),
		shiver = new Curve(0, 0, 0.2f, 0, 0.22f, 1, 0.3f, 0, 0.9f, 0);
	static readonly string[] rings = { "tail1", "tail2", "tail3", "tail4", "tail5", "tail6" },
		legs = { "legFR", "legFL", "legMR", "legML", "legHR", "legHL" }, shins = { "shinFR", "shinFL", "shinMR", "shinML", "shinHR", "shinHL" };
	static readonly Curve[] curl = { Ring(0, 0.22f, 0.55f), Ring(1, 0.24f, 0.45f), Ring(2, 0.2f, 0.25f), Ring(3, 0.16f, 0), Ring(4, 0.1f, -0.3f), Ring(5, 0.08f, -0.5f) };
	/// share of the whole bend; early: how much of it is there at the end of the wind-up (below 0: still trailing).
	static Curve Ring(int i, float share, float early) {
		float all = -80 * share, late = i * 0.022f;
		return new Curve(0, 0, 0.1f, all * early, 0.2f, all, 0.24f + late * 0.5f, all, 0.46f + late, -all * 0.3f, 0.66f + late, all * 0.1f, 0.9f, 0);
	}

	public override void Pose(Poser p, float t) {
		ref var chest = ref p["chest"];
		chest.Move(0, up.At(t), ahead.At(t)); chest.Turn(0, rear.At(t), lean.At(t));
		p["head"].Turn(0, look.At(t), -lean.At(t) * 0.6f);
		float s = shiver.At(t);
		for (int i = 0; i < rings.Length; i++) p[rings[i]].Turn(s * 1.6f * Wave.Free(t, 24, i * 0.17f), curl[i].At(t));
		for (int i = 0; i < 4; i++) { float l = stretch.At(t); p[rings[i]].Size(1 - l * 0.5f, 1 - l * 0.5f, 1 + l); }
		p["sting"].Z += sting.At(t);
		for (int side = 0; side < 2; side++) {
			float b = t - side * 0.012f;
			p[side == 0 ? "feelerR" : "feelerL"].Turn(0, feeler.At(b)); p[side == 0 ? "feelertipR" : "feelertipL"].Turn(0, feelertip.At(b));
			float w = wing.At(t);
			p[side == 0 ? "wingR" : "wingL"].Turn(w, 0); p[side == 0 ? "hindR" : "hindL"].Turn(w * 0.7f, 0);
		}
		for (int i = 0; i < legs.Length; i++) {
			int pair = i / 2; float b = t < Hit ? t : System.Math.Max(Hit, t - pair * 0.015f - (i & 1) * 0.012f), f = 1 - pair * 0.2f;
			p[legs[i]].Turn(0, leg.At(b) * f, splay.At(b)); p[shins[i]].Turn(0, shin.At(b) * f);
		}
	}
}
}
