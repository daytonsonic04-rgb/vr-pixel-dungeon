// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: 7 8 at 5 fps until the skeleton has risen: arms out, eyes and hands flashing on and off.
/// 0-0.4 s up into NecromancerMoves.Peak (exactly, at 0.4; as the cast): he gathers himself over the opening cloak, flings it wide, and both arms shoot out from under it.
/// 0.4-1.7 he holds it under strain, with a course that repeats EVERY 0.4 s (the game shows only one round of it, over and over, see Charging): the light sinks almost to
///   nothing while the arms give way a little, then they heave, hands bent back and fingers spread, as if they dragged something heavy out of the ground, and eyes and hands
///   flare up. Chest first, then arms, hands, sleeves, and the hems of the cloak last. Trembling and flutter come from p.Time and are still at each start of a round.
/// 1.7-2.5 released: a last glint and the light is out, the arms drop, fold in and vanish, head and shoulders sink, the cloak falls shut behind them, and the hems swing out.
sealed class NecromancerCharge : Motion {
	public NecromancerCharge() { Length = 2.5f; Hit = 0.4f; Calm = 1; Frames = new[] { 5, 6, 7, 8, 7, 8, 7, 8, 7, 8, 7, 8, 7, 8, 7, 8, 0 }; Fps = 5; }

	// at 0.4 and at 1.7 all of these have the values of NecromancerMoves.Peak
	static readonly Curve
		rise = new Curve(0, 0, 0.11f, -0.35f, 0.3f, 0.75f, 0.4f, 0.5f, 1.7f, 0.5f, 1.82f, 0.6f, 2.15f, -0.35f, 2.35f, 0.08f, 2.5f, 0),
		lean = new Curve(0, 0, 0.11f, 4, 0.3f, -4.5f, 0.4f, -3, 1.7f, -3, 1.8f, -3.5f, 2.12f, 3.2f, 2.36f, -0.5f, 2.5f, 0),
		face = new Curve(0, 0, 0.13f, 9, 0.33f, -5, 0.4f, -3, 1.7f, -3, 1.84f, -4, 2.18f, 10, 2.5f, 0),
		show = new Curve(0, 0, 0.09f, 0, 0.18f, 1, 1.7f, 1, 2.06f, 1, 2.22f, 0, 2.5f, 0),
		armYaw = new Curve(0, -25, 0.12f, -25, 0.32f, 25, 0.4f, 20, 1.7f, 20, 1.84f, 21, 2.2f, -25, 2.5f, -25),
		armPitch = new Curve(0, 34, 0.12f, 32, 0.32f, -13, 0.4f, -8, 1.7f, -8, 1.8f, -11, 2.0f, 17, 2.2f, 24, 2.5f, 24),
		elbow = new Curve(0, -88, 0.15f, -82, 0.35f, 5, 0.4f, 0, 1.7f, 0, 1.84f, -4, 2.16f, -92, 2.5f, -92),
		hand = new Curve(0, 22, 0.2f, 30, 0.35f, -12, 0.4f, 0, 1.7f, 0, 1.86f, 24, 2.05f, 6, 2.5f, 6),
		drape = new Curve(0, 0, 0.2f, 22, 0.36f, -8, 0.4f, 0, 1.7f, 0, 1.9f, -14, 2.1f, 12, 2.5f, 0),
		panel = new Curve(0, 0, 0.1f, 16, 0.3f, 70, 0.4f, 62, 1.7f, 62, 1.86f, 64, 2.28f, -2, 2.4f, 2, 2.5f, 0),
		hem = new Curve(0, 0, 0.12f, 5, 0.3f, -16, 0.4f, -8, 1.7f, -8, 1.95f, -4, 2.12f, -15, 2.34f, 5, 2.5f, 0),
		behind = new Curve(0, 0, 0.14f, -2, 0.28f, 9, 0.4f, 0, 1.7f, 0, 2.08f, 8, 2.3f, -2, 2.5f, 0),
		light = new Curve(0, 0, 0.3f, 0, 0.4f, 1, 1.7f, 1, 1.79f, 0.9f, 1.9f, 0, 2.5f, 0),
		strain = new Curve(0, 1, 1.7f, 1, 2, 0, 2.5f, 0);

	/// Once per round of 0.4 s and 0 at its start; late: how much behind, 0..1 of a round. Low in the first half, high in the second, as the original's 7 and 8.
	static float Heave(float round, float late) => Wave.Of(round - late, 1, 1, 0.5f) - Wave.Of(-late, 1, 1, 0.5f);

	public override void Pose(Poser p, float t) {
		float hold = t < 0.4f ? 0 : strain.At(t), round = (t - 0.4f) / 0.4f, swell = (1 - Wave.Of(round, 1, 1, 0.25f)) / 2, time = p.Time + p.Seed * 7;
		float shake = hold * swell;
		p["torso"].Y += rise.At(t) + 0.14f * hold * Heave(round, 0); p["torso"].Turn(0, lean.At(t) - 1.3f * hold * Heave(round, 0), 1.2f * shake * Wave.Flicker(time, 2.2f, 1));
		p["head"].Turn(2.5f * shake * Wave.Flicker(time, 2, 2), face.At(t) - 2.2f * hold * Heave(round, 0.12f), 2.5f * shake * Wave.Flicker(time, 2.4f, 3));
		p["tip"].Pitch += 1.1f * behind.At(t) + 4 * hold * Heave(round, 0.25f);
		p["collar"].Y += 0.12f * hold * Heave(round, 0.05f);
		p["back"].Pitch += behind.At(t) * 0.5f + 1.2f * hold * Heave(round, 0.15f);
		p["hemB"].Pitch += behind.At(t) + 4 * hold * Heave(round, 0.3f) + 4 * shake * Wave.Flicker(time, 1.6f, 4);

		NecromancerMoves.Arms(p, show.At(t));
		Side(p, t, hold, round, shake, time, "armR", "foreR", "drapeR", "handR", "fingersR", "thumbR", "panelR", "hemR", 0.05f, 5);
		Side(p, t - 0.02f * Apart(t), hold, round, shake, time, "armL", "foreL", "drapeL", "handL", "fingersL", "thumbL", "panelL", "hemL", 0.13f, 9);

		float on = light.At(t), glow = -0.41f * Wave.Of(round, 1) - 0.16f * (1 - Wave.Of(round, 1, 2, 0.25f)) / 2; // 0.43 to 1.25
		if (on > 0.06f) {
			NecromancerMoves.Light(p, on, on);
			float eyes = 1 + hold * glow * 1.2f, palms = 1 + hold * (glow + 0.06f * swell * Wave.Flicker(time, 3, 13));
			float wide = Math.Min(1, eyes); // any wider and both eyes would run into one
			p["glareR"].Size(wide, eyes, wide); p["glareL"].Size(wide, eyes, wide); p["gleamR"].Size(palms); p["gleamL"].Size(palms);
		}
	}

	/// The left side comes a trifle later, but not where the pose must be exact.
	static float Apart(float t) => t < 0.4f ? Wave.Of(t, 0.8f) * (0.4f - t) * 2.5f : t > 1.7f && t < 2.5f ? Wave.Of(t - 1.7f, 1.6f) : 0;

	static void Side(Poser p, float t, float hold, float round, float shake, float time, string arm, string fore, string drapes, string palm, string fingers, string thumb, string door, string low, float late, float which) {
		float lift = hold * Heave(round, late), bend = hold * Heave(round, late + 0.1f);
		p[arm].Turn(armYaw.At(t) + 1.5f * shake * Wave.Flicker(time, 2.3f, which), armPitch.At(t) - 5.5f * lift + 1.5f * shake * Wave.Flicker(time, 2.6f, which + 1));
		p[fore].Turn(elbow.At(t), -3.5f * bend);
		p[drapes].Pitch += drape.At(t) + 9 * hold * Heave(round, late + 0.25f);
		p[palm].Pitch += hand.At(t) - 13 * bend;
		p[fingers].Pitch += hand.At(t) * 0.8f - 14 * hold * Heave(round, late + 0.15f) + 5 * shake * Wave.Flicker(time, 3, which + 2);
		p[thumb].Pitch += hand.At(t) * 0.6f - 10 * hold * Heave(round, late + 0.15f);
		p[door].Yaw += panel.At(t) + 3 * hold * Heave(round, late + 0.12f);
		p[low].Pitch += hem.At(t) - 5 * hold * Heave(round, late + 0.28f) + 5 * shake * Wave.Flicker(time, 1.7f, which + 3);
	}
}
}
