// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 4 s, hunched and still on bent legs with hanging paws; twice only its masked head comes up by a pixel and the neck shows: a short peer at 1.5-2 s,
/// a long one at 3-4 s.
/// Here: a patient, suspicious hunchback. Two deep breaths per loop swell the chest and lift the torso; shoulders, hanging arms and at last the claws follow,
/// left and right out of step, while the weight goes slowly from one planted leg to the other. An ear twitches: it has heard something. It ducks a little, the
/// mask comes up and sniffs twice, and sinks back. The other ear twitches, and now it looks properly: trunk straighter, chin out, the mask high and
/// turning to one side, a wait, then over to the other, before it sinks into its hunch again. Mane, ruff and tail come late and swing on.
sealed class ShamanIdle : Motion {
	public ShamanIdle() { Length = 4; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 2; }

	// From 0.7 to 4.7 s: the seam lies in the quiet moment after the long look, not in the middle of it.
	const float Seam = 0.7f;
	static readonly Curve rise = new Curve(0.7f, 0, 1.2f, 0, 1.42f, -0.35f, 1.64f, 1.15f, 1.92f, 1, 2.2f, -0.25f, 2.5f, 0, 2.72f, 0, 2.92f, -0.4f, 3.2f, 1.35f, 3.84f, 1.2f, 4.18f, -0.3f, 4.7f, 0),
		tip = new Curve(0.7f, 0, 1.2f, 0, 1.42f, 4, 1.6f, -12, 1.72f, -3, 1.84f, -12.5f, 1.96f, -8, 2.22f, 3, 2.55f, 0, 2.72f, 0, 2.92f, 4, 3.22f, -9, 3.55f, -6, 3.84f, -8, 4.2f, 3.5f, 4.7f, 0),
		look = new Curve(0.7f, 0, 1.35f, 0, 1.65f, -5, 1.95f, -4, 2.3f, 0, 2.9f, 0, 3.22f, 17, 3.5f, 16, 3.74f, -12, 3.9f, -12, 4.3f, 0, 4.7f, 0),
		chin = new Curve(0.7f, 0, 1.42f, -0.2f, 1.6f, 0.2f, 1.73f, 0.75f, 1.84f, 0.3f, 1.94f, 0.45f, 2.25f, 0, 2.92f, -0.3f, 3.24f, 0.8f, 3.84f, 0.7f, 4.2f, -0.15f, 4.7f, 0),
		straight = new Curve(0.7f, 0, 1.15f, 0, 1.38f, 1.2f, 1.64f, -1.8f, 1.95f, -1.4f, 2.3f, 0.4f, 2.6f, 0, 2.86f, 1.4f, 3.2f, -4.2f, 3.82f, -3.6f, 4.22f, 1, 4.7f, 0),
		earR = new Curve(0.7f, 0, 1.2f, 0, 1.28f, 24, 1.36f, -5, 1.44f, 17, 1.6f, -4, 1.8f, 0, 3.5f, 0, 3.58f, 13, 3.72f, 0, 4.7f, 0),
		earL = new Curve(0.7f, 0, 2.68f, 0, 2.76f, 25, 2.84f, -5, 2.92f, 18, 3.08f, -4, 3.3f, 0, 4.7f, 0);

	static float Time(float t) { while (t < Seam) t += 4; while (t >= Seam + 4) t -= 4; return t; }

	public override void Pose(Poser p, float t) {
		float u = Time(t), late = Time(t - 0.12f), later = Time(t - 0.24f);
		// the weight is on the side that it looks to; drag: what hangs and comes after it
		// full at 1.6 and 3.6 s, with the two looks
		float breath = Wave.Of(t, Length, 2, -0.55f), after = Wave.Of(t, Length, 2, -0.62f), weight = Wave.Of(t, Length, 1, -0.575f), drag = Wave.Of(t, Length, 1, -0.4f);
		float up = straight.At(u);

		p["body"].Move(weight * 0.65f, 0, 0);
		p["torso"].Move(0, breath * 0.22f, 0);
		p["torso"].Turn(weight * 2.5f + look.At(late) * 0.2f, up - breath * 1.6f, weight * 1.8f);
		p["chest"].Size(1 + breath * 0.035f, 1 + breath * 0.02f, 1 + breath * 0.055f);

		// the head keeps level while the trunk breathes, then does its own act
		p["head"].Move(0, rise.At(u), chin.At(u));
		p["head"].Turn(look.At(u) - weight * 2, tip.At(u) + breath * 1.1f - up * 0.5f, -weight * 1.2f + look.At(late) * 0.22f);
		p["earR"].Turn(0, -earR.At(u) * 0.4f, earR.At(u)); p["earL"].Turn(0, -earL.At(u) * 0.4f, -earL.At(u));
		p["mane"].Turn((look.At(later) - look.At(u)) * 0.35f, (tip.At(later) - tip.At(u)) * 0.8f + after * 2);
		p["ruff"].Turn(-weight * 2, after * 5 + straight.At(later) * 1.5f);

		// shoulders, elbows, wrists, claws: each a little later, and the left ones later than the right
		p["armR"].Move(0, after * 0.25f, 0); p["armL"].Move(0, Wave.Of(t, Length, 2, -0.67f) * 0.25f, 0);
		p["armR"].Turn(0, -up * 0.8f + Wave.Of(t, Length, 1, 0.05f) * 6 + after * 1.5f, -2 - after * 2.5f + drag * 2.5f);
		p["armL"].Turn(0, -up * 0.8f + Wave.Of(t, Length, 1, 0.42f) * 6 + after * 1.5f, 2 + drag * 2.5f + Wave.Of(t, Length, 2, -0.72f) * 2.5f);
		p["foreR"].Turn(0, Wave.Of(t, Length, 1, -0.05f) * 6 - 8); p["foreL"].Turn(0, Wave.Of(t, Length, 1, 0.32f) * 6 - 10);
		p["handR"].Turn(0, Wave.Of(t, Length, 1, -0.13f) * 7); p["handL"].Turn(0, Wave.Of(t, Length, 1, 0.24f) * 7);
		float openR = Wave.Of(t, Length, 2, -0.75f), openL = Wave.Of(t, Length, 2, -0.95f);
		p["clawsR"].Turn(0, openR * 14); p["clawsR"].Size(1 + openR * 0.12f, 1, 1);
		p["clawsL"].Turn(0, openL * 14); p["clawsL"].Size(1 + openL * 0.12f, 1, 1);

		p["tail1"].Turn(drag * 10 + (look.At(later) - look.At(u)) * 0.4f, after * 4 - straight.At(later) * 1.5f);
		p["tail2"].Turn(Wave.Of(t, Length, 1, -0.52f) * 15 + (look.At(Time(t - 0.4f)) - look.At(late)) * 0.5f, Wave.Of(t, Length, 2, -0.8f) * 7);

		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
	}
}
}
