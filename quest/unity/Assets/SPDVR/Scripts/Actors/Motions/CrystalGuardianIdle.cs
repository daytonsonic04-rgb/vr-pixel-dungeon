// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 3.5 s, five frames dark and still, then two (1 s) in which the eyes burn white in the visor. A living statue of cut stone: one deep, slow
/// breath lifts chest and helm while his weight goes over to one foot, the fists hang like weights and open late, the crystals of the back stir later
/// still, each in its own time. At about 2 s he wakes: the helm comes up and looks to one side, and back over the middle; the eyes light up (burnR burnL),
/// the chest swells, one fist after the other comes up and tries its grip, the crystals bristle and grow. Then the light goes out and he sinks heavily
/// back into stone. Both feet stay where they are.
sealed class CrystalGuardianIdle : Motion {
	public CrystalGuardianIdle() { Length = 3.5f; Frames = new[] { 0, 0, 0, 0, 0, 1, 1 }; Fps = 2; }

	// what is still on its way when the loop ends has the same value at both ends
	static readonly Curve
		lift = new Curve(0, -0.2f, 0.85f, 0.5f, 1.1f, 0.5f, 1.85f, -0.15f, 2.1f, -0.15f, 2.7f, 0.6f, 3.05f, 0.55f, 3.42f, -0.2f, 3.5f, -0.2f),
		lean = new Curve(0, 2, 0.95f, -4, 1.15f, -4, 1.95f, 3, 2.15f, 3, 2.75f, -5, 3.08f, -4.5f, 3.46f, 2, 3.5f, 2),
		side = new Curve(0, 0, 1.15f, 0.6f, 1.5f, 0.6f, 2.45f, -0.55f, 2.9f, -0.55f, 3.5f, 0),
		helmYaw = new Curve(0, 0, 1.7f, 0, 2.15f, 20, 2.4f, 20, 2.78f, -9, 3.05f, -9, 3.46f, 0),
		helmBow = new Curve(0, 5, 0.25f, 5.5f, 1.15f, -2, 1.3f, -2, 1.85f, 7, 2.2f, -5, 2.4f, -5, 2.75f, -9, 3.1f, -8, 3.5f, 5),
		openR = new Curve(0, -1, 0.2f, -2, 1.15f, 9, 1.35f, 9, 2.1f, -1, 2.75f, 11, 3.1f, 10, 3.5f, -1),
		openL = new Curve(0, 2, 0.35f, -2, 1.4f, 10, 1.55f, 10, 2.3f, -1, 2.9f, 11, 3.15f, 11, 3.5f, 2),
		gripR = new Curve(0, -3, 0.35f, 1, 0.7f, 0, 1.3f, 4, 2.15f, 0, 2.62f, 28, 2.8f, 22, 2.95f, 27, 3.05f, 26, 3.45f, -3, 3.5f, -3),
		gripL = new Curve(0, 1, 0.15f, -3, 0.5f, 1, 1.5f, 4, 2.3f, 0, 2.82f, 26, 2.97f, 21, 3.12f, 25, 3.5f, 1),
		bristle = new Curve(0, -0.15f, 0.25f, 0, 2.35f, 0, 2.65f, 1, 2.85f, 0.75f, 3.1f, 0.85f, 3.45f, -0.15f, 3.5f, -0.15f),
		burn = new Curve(0, 0, 2.42f, 0, 2.52f, 1, 3.2f, 1, 3.34f, 0, 3.5f, 0);

	public override void Pose(Poser p, float t) {
		float up = lift.At(t), x = side.At(t), b = bristle.At(t), swell = 1 + up * 0.06f;
		ref var torso = ref p["torso"];
		torso.Move(x, up, 0); torso.Turn(helmYaw.At(t) * 0.18f, lean.At(t), x * 5); torso.Size(swell, 1, swell);
		p["head"].Turn(helmYaw.At(t), helmBow.At(t) - lean.At(t) * 0.5f, -x * 6);

		float r = gripR.At(t), l = gripL.At(t);
		p["armR"].Turn(0, -r * 0.3f - lean.At(t) * 0.6f, -openR.At(t)); p["armL"].Turn(0, -l * 0.3f - lean.At(t) * 0.6f, openL.At(t));
		p["foreR"].Turn(0, -r); p["foreL"].Turn(0, -l);
		p["handR"].Turn(r * 1.3f, -r * 0.4f); p["handL"].Turn(-l * 1.3f, -l * 0.4f);

		p["spikeR"].Turn(0, Wave.Of(t, Length, 1, 0.72f) * 6 + b * 10, b * 3); p["spikeR"].Size(1 + b * 0.12f);
		p["spikeL"].Turn(0, Wave.Of(t, Length, 2, 0.45f) * 4.5f + b * 9, -b * 4); p["spikeL"].Size(1 + b * 0.14f);
		p["spikeM"].Turn(Wave.Of(t, Length, 1, 0.2f) * 4, Wave.Of(t, Length, 1, 0.55f) * 6 + b * 9); p["spikeM"].Size(1 + b * 0.12f);

		float fire = burn.At(t), glow = 1 + 0.12f * Wave.Of(t, Length, 23) + 0.06f * Wave.Of(t, Length, 37);
		p["burnR"].Show = fire; p["burnL"].Show = fire;
		p["burnR"].Size(glow); p["burnL"].Size(glow);

		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
	}
}
}
