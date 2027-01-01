// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 0 1 at 10 fps: hull and arm rattle up and down by one pixel; tracks and eyes are still.
/// An idling engine that misfires once per loop. The hull rattles on its ring all the time, over a slow heave; it turns to look to one side and, shorter, to the other.
/// Then pressure builds: it sinks and rattles harder, blinks, and coughs: the hull hops, the lid on the roof is thrown open, claps down and bounces, two clouds of steam rise,
/// and the hull settles in ever smaller swings. The heavy arms hang in their joints and follow late, each in its own time; cylinders creep in and out; louvres and gas tank tremble.
/// The tracks only quiver.
sealed class Dm200Idle : Motion {
	public Dm200Idle() { Length = 2.4f; Frames = new[] { 0, 1 }; Fps = 10; }

	static readonly Curve
		heave = new Curve(0, 0.1f, 0.4f, 0.75f, 0.85f, 0.15f, 1.0f, 0.2f, 1.28f, -0.4f, 1.38f, 1.35f, 1.54f, -0.3f, 1.72f, 0.5f, 1.92f, -0.1f, 2.4f, 0.1f),
		look = new Curve(0, 0, 0.3f, 11, 0.62f, 11, 0.92f, -6, 1.12f, -6, 1.35f, 0, 2.4f, 0),
		nod = new Curve(0, 0, 0.45f, -2, 0.95f, 0.5f, 1.28f, 3, 1.4f, -4, 1.58f, 2.5f, 1.78f, -1, 2.0f, 0.4f, 2.4f, 0),
		strain = new Curve(0, 1, 0.95f, 1, 1.26f, 2, 1.4f, 1.8f, 1.9f, 1, 2.4f, 1),
		lid = new Curve(0, 0, 1.3f, 0, 1.39f, -84, 1.55f, -76, 1.68f, 0, 1.77f, -17, 1.86f, 0, 1.92f, -5, 1.98f, 0, 2.4f, 0),
		shut = new Curve(0, 0, 1.16f, 0, 1.24f, 1, 1.36f, 1, 1.46f, 0, 2.4f, 0),
		armR = new Curve(0, 0, 0.5f, -5, 1.05f, 2, 1.34f, 5, 1.5f, -9, 1.7f, 5, 1.92f, -3, 2.15f, 1, 2.4f, 0),
		armL = new Curve(0, 1.5f, 0.25f, 3, 0.75f, -4, 1.38f, 4, 1.56f, -7, 1.8f, 4, 2.05f, -1.5f, 2.4f, 1.5f),
		creepR = new Curve(0, 0, 0.55f, 0.9f, 1.25f, -0.6f, 1.44f, 0.9f, 1.75f, -0.2f, 2.4f, 0),
		creepL = new Curve(0, 0.5f, 0.35f, -0.3f, 1.0f, 0.8f, 1.3f, -0.5f, 1.5f, 0.7f, 1.9f, 0, 2.4f, 0.5f);

	public override void Pose(Poser p, float t) {
		float hard = strain.At(t), rattle = Wave.Of(t, Length, 12) * 0.2f + Wave.Of(t, Length, 24, 0.15f) * 0.09f;
		p["hull"].Move(0, heave.At(t) + rattle * hard, 0);
		p["hull"].Turn(look.At(t), nod.At(t) + Wave.Of(t, Length, 24, 0.4f) * 0.25f * hard, Wave.Of(t, Length, 1, 0.1f) * 1.6f + Wave.Of(t, Length, 12, 0.3f) * 0.4f * hard);

		p["armR"].Turn(0, armR.At(t) + Wave.Of(t, Length, 12, 0.6f) * 0.7f * hard);
		p["armL"].Turn(0, armL.At(t) + Wave.Of(t, Length, 12, 0.35f) * 0.7f * hard);
		p["pistonR"].Move(0, 0, creepR.At(t)); p["pistonL"].Move(0, 0, creepL.At(t));
		p["ramR"].Move(0, 0, 0.3f + 0.3f * Wave.Of(t, Length, 2, 0.75f)); p["ramL"].Move(0, 0, 0.3f + 0.3f * Wave.Of(t, Length, 2, 0.1f));

		p["slat0"].Turn(0, Wave.Of(t, Length, 24, 0.0f) * 5 * hard); p["slat1"].Turn(0, Wave.Of(t, Length, 19, 0.3f) * 5 * hard);
		p["slat2"].Turn(0, Wave.Of(t, Length, 24, 0.55f) * 5 * hard); p["slat3"].Turn(0, Wave.Of(t, Length, 17, 0.8f) * 5 * hard);
		float swell = 1 + 0.03f * (hard - 1) + 0.012f * Wave.Of(t, Length, 24, 0.7f);
		p["tank"].Size(1, swell, swell); p["tank"].Move(0, Wave.Of(t, Length, 24, 0.25f) * 0.1f * hard, 0);
		p["trackR"].Turn(0, Wave.Of(t, Length, 12, 0.5f) * 0.12f); p["trackL"].Turn(0, Wave.Of(t, Length, 12, 0.1f) * 0.12f);

		p["hatch"].Pitch += lid.At(t);
		float s = shut.At(t);
		if (s > 0.02f) { Shut(ref p["lidR"], s); Shut(ref p["lidL"], s); }
		Steam(ref p["steam0"], (t - 1.33f) / 0.8f, -1.2f, 9); Steam(ref p["steam1"], (t - 1.36f) / 0.9f, 1.3f, 7);
	}

	static void Shut(ref Joint lid, float how) { lid.Show = 1; lid.Size(1, 0.05f + 0.95f * how, 1); }

	static float Fade(float x) => x * x * x * x;

	/// A cloud shoots out of the shaft, slows down, swells and is gone.
	static void Steam(ref Joint j, float k, float aside, float high) {
		if (k <= 0 || k >= 1) return;
		float slow = 1 - (1 - k) * (1 - k) * (1 - k);
		j.Show = k < 0.3f ? 0.5f + k * 2.3f : 1.2f * (1 - Fade((k - 0.3f) / 0.7f));
		j.Move(aside * slow, high * slow, 1.8f * slow);
		j.Yaw += k * 90;
	}
}
}
