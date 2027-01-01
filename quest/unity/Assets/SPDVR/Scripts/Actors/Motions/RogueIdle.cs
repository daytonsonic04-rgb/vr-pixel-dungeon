// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original, alike for all heroes (0 0 0 1 0 0 1 1 at 1 fps, 8 s): he stands with both arms a little out from the body and looks to one side for
/// three seconds, then head and body are turned to the other side for a second, back for two seconds, and over there again for two. Arms and legs stay
/// where they are; nothing breathes or steps.
/// Here: Light on his feet and watchful. Low springy stance with knees a little bent, weight moving softly from ball to ball; quick small breaths.
/// His own act: armL is held level at the hip, and without looking he flicks a coin up from the fist, lets it spin and catches it; the arm gives.
/// At the catch he hears something: with a blink the head snaps to the other side (the second frame) and stops dead, the shoulders follow late; he ducks
/// for a second look a little further, then snaps back; the fist turns the coin over. The ends of the scarf and the fringe swing after every turn.
sealed class RogueIdle : Motion {
	public RogueIdle() { Length = 3.6f; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 1; }

	const float Up = 0.34f, Down = 0.92f; // the coin leaves, and is back
	static readonly Curve
		look = new Curve(0, 24, 1.0f, 26, 1.08f, 29, 1.24f, -27, 1.34f, -23, 1.85f, -23, 1.97f, -35, 2.35f, -34, 2.44f, -37, 2.62f, 28, 2.74f, 23, 3.6f, 24),
		nod = new Curve(0, 0, 0.34f, -3, 0.92f, 1, 1.08f, 3, 1.16f, 8, 1.3f, -2, 1.9f, 0, 2.44f, 1, 2.53f, 8, 2.7f, -2, 3.6f, 0),
		twist = new Curve(0, 9, 1.1f, 10, 1.5f, -15, 1.75f, -12, 2.5f, -14, 2.92f, 11, 3.2f, 8, 3.6f, 9),
		sway = new Curve(0, 0.8f, 0.9f, 1, 1.7f, -1, 2.45f, -0.75f, 3.25f, 0.95f, 3.6f, 0.8f),
		sink = new Curve(0, 0, 0.22f, -0.25f, 0.4f, 0.2f, 0.7f, 0, 0.98f, -0.3f, 1.25f, 0.1f, 1.75f, 0, 2.02f, -0.45f, 2.35f, -0.38f, 2.7f, 0.15f, 3, 0.05f, 3.6f, 0),
		duck = new Curve(0, 0, 1.78f, 0, 2.08f, 7, 2.38f, 6, 2.75f, -1.5f, 3.1f, 0, 3.6f, 0),
		fore = new Curve(0, 0, 0.22f, 16, 0.34f, -20, 0.55f, -6, 0.84f, -10, 0.99f, 14, 1.25f, -4, 1.6f, 0, 3.6f, 0),
		wrist = new Curve(0, 0, 0.22f, 30, 0.36f, -40, 0.6f, -12, 0.9f, -14, 1.0f, 18, 1.3f, 0, 2.85f, 0, 3.02f, -24, 3.2f, 20, 3.38f, -6, 3.6f, 0),
		lids = new Curve(0, 0, 1.08f, 0, 1.12f, 1, 1.19f, 1, 1.24f, 0, 2.46f, 0, 2.5f, 1, 2.56f, 1, 2.61f, 0, 3.6f, 0);

	float Look(float t) => look.At(t < 0 ? t + Length : t);
	/// What hangs on the head stays behind when it turns, and swings out.
	float Swing(float t, float beat) => Look(t) - Look(t - 0.09f) - 0.7f * (Look(t - beat) - Look(t - beat - 0.11f)) + 0.42f * (Look(t - 2 * beat) - Look(t - 2 * beat - 0.12f))
		- 0.2f * (Look(t - 3 * beat) - Look(t - 3 * beat - 0.13f));

	public override void Pose(Poser p, float t) {
		float breath = Wave.Of(t, Length, 3), late = Wave.Of(t, Length, 3, -0.12f), x = sway.At(t), spring = Wave.Of(t, Length, 6, 0.1f) * 0.1f;

		// low on both legs, the weight over one and then the other ball
		p["body"].Move(x, -0.85f + sink.At(t) + spring, 0);
		p["legR"].Turn(0, -25); p["shinR"].Turn(0, 32); p["legL"].Turn(0, -25); p["shinL"].Turn(0, 32);
		float heelR = System.Math.Max(0, -x) * 9, heelL = System.Math.Max(0, x) * 9;
		p["footR"].Turn(0, heelR); p["footL"].Turn(0, heelL);
		p.Plant("legR", "shinR", "footR", 0, heelR * 0.055f); p.Plant("legL", "shinL", "footL", 0, heelL * 0.055f);

		float w = twist.At(t);
		p["torso"].Turn(w, 7 + breath * 1.5f + duck.At(t), -x * 4);
		p["skirtF"].Turn(-w * 0.4f, -8); p["skirtB"].Turn(-w * 0.4f, 2);
		p["head"].Turn(Look(t) - w, -6 + nod.At(t) - breath - duck.At(t), x * 3);
		p["head"].Move(0, late * 0.15f, 0);
		p["lids"].Show = lids.At(t); p["lids"].Size(1, 1, 0.75f);

		// the free arm balances, the other holds the coin
		float drag = twist.At(t < 0.12f ? t - 0.12f + Length : t - 0.12f) - w;
		p["armR"].Move(0, breath * 0.3f, 0); p["armL"].Move(0, breath * 0.3f, 0);
		p["padR"].Move(0, breath * 0.3f, 0); p["padL"].Move(0, breath * 0.3f, 0);
		p["armR"].Turn(0, 8 + drag * 0.8f, -18 - late * 2); p["foreR"].Turn(0, -32 + late * 4 + drag * 0.8f - duck.At(t) * 2);
		p["handR"].Turn(0, -late * 6);
		float f = fore.At(t);
		p["armL"].Turn(0, 2 - f * 0.45f, 20 + late * 1.5f); p["foreL"].Turn(0, -66 + f);
		p["handL"].Turn(wrist.At(t), wrist.At(t) * 0.6f);
		float u = (t - Up) / (Down - Up);
		if (u > 0 && u < 1) {
			p["coin"].Show = System.Math.Min(1, System.Math.Min(u, 1 - u) * 12);
			float high = 4 * u * (1 - u); p["coin"].Move(-1.9f * high, -1.7f * high, 5.6f * high); p["coin"].Size(0.9f, 0.9f, 0.6f); p["coin"].Turn(0, u * 900);
		}

		p["scarfR"].Turn(0, 8 + late * 4, -Swing(t, 0.17f) * 1.5f); p["scarfL"].Turn(0, 5 - breath * 4, -Swing(t - 0.04f, 0.2f) * 1.7f);
		p["fringe"].Turn(Swing(t, 0.14f) * 0.12f, late * 1.5f, Swing(t, 0.14f) * 0.1f);
	}
}
}
