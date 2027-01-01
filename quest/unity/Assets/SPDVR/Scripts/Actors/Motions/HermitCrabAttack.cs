// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 7 sinks aside, left claw back and open; 8 the claw swings up before the shell; 9 it reaches flat forwards and snaps shut. Blow after 3 frames at 12 fps.
/// Here: by 0.12 s it ducks low and twists away, the left claw cocked low, out to the side and back, wide open, the shell tipping back. Then it bursts out from under the shell: hull first, then arm,
/// then claw, in a high arc over and down, flat forwards at the hit, where the fingers snap shut. The heavy shell stays behind during the thrust, tips forwards just after the blow and
/// rocks twice, weaker each time. The claw is first pulled in before the mouth of the shell, as if to hide, and only then raised again, slowly. The right claw shields the mouth all along.
sealed class HermitCrabAttack : Motion {
	public HermitCrabAttack() { Length = 1f; Hit = 0.25f; Frames = new[] { 7, 8, 9 }; Fps = 12; }

	static readonly Curve
		// the hull: aside, down, back and forth
		aside = new Curve(0, 0, 0.11f, 0.9f, 0.14f, 0.9f, 0.25f, -0.5f, 0.32f, -0.5f, 0.55f, 0.4f, 0.8f, -0.1f, 1, 0),
		high = new Curve(0, 0, 0.11f, -1.6f, 0.13f, -1.6f, 0.19f, 0.5f, 0.26f, -0.2f, 0.36f, -0.7f, 0.54f, -1.7f, 0.82f, 0.2f, 1, 0),
		ahead = new Curve(0, 0, 0.12f, -1.3f, 0.14f, -1.2f, 0.24f, 2.5f, 0.3f, 2.4f, 0.54f, -0.9f, 0.8f, 0.15f, 1, 0),
		twist = new Curve(0, 0, 0.11f, -9, 0.13f, -9, 0.24f, 14, 0.3f, 13, 0.54f, -4, 0.8f, 1, 1, 0),
		bow = new Curve(0, 0, 0.12f, -5, 0.24f, 6, 0.31f, 5, 0.52f, -2, 0.78f, 0.8f, 1, 0),
		// the shell on top of it
		rock = new Curve(0, 0, 0.12f, -4, 0.21f, -8, 0.33f, 7.5f, 0.48f, -5, 0.64f, 3, 0.8f, -1.3f, 1, 0),
		sway = new Curve(0, 0, 0.14f, 4, 0.27f, -4, 0.42f, 3.5f, 0.58f, -2, 0.76f, 1, 1, 0),
		// the striking arm, from the shoulder to the fingers, each a little later
		armPitch = new Curve(0, 0, 0.1f, -18, 0.12f, -18, 0.185f, 2, 0.245f, 31, 0.3f, 31, 0.5f, 20, 0.82f, -5, 1, 0),
		armYaw = new Curve(0, 0, 0.1f, 10, 0.12f, 10, 0.245f, -46, 0.3f, -46, 0.5f, -33, 0.8f, 4, 1, 0),
		armRoll = new Curve(0, 0, 0.1f, 22, 0.12f, 22, 0.187f, -22, 0.25f, -8, 0.5f, 10, 0.82f, -3, 1, 0),
		forePitch = new Curve(0, 0, 0.105f, -10, 0.125f, -10, 0.25f, 16, 0.31f, 15, 0.52f, 14, 0.82f, -4, 1, 0),
		foreRoll = new Curve(0, 0, 0.105f, 16, 0.25f, 18, 0.31f, 18, 0.52f, -16, 1, 0),
		clawPitch = new Curve(0, 0, 0.11f, -8, 0.13f, -9, 0.25f, 21, 0.31f, 22, 0.52f, 27, 0.84f, -6, 1, 0),
		clawRoll = new Curve(0, 0, 0.11f, 20, 0.25f, 24, 0.31f, 22, 0.52f, -14, 0.84f, 5, 1, 0),
		swell = new Curve(0, 1, 0.13f, 1, 0.25f, 1.15f, 0.32f, 1.13f, 0.55f, 1, 1, 1),
		shut = new Curve(0, 0, 0.11f, -1.4f, 0.215f, -1.4f, 0.252f, 1, 0.42f, 1, 0.62f, 0.5f, 0.78f, -0.25f, 1, 0),
		// the other one before the mouth
		guard = new Curve(0, 0, 0.12f, 0.45f, 0.22f, 1, 0.3f, 0.88f, 0.5f, 1, 0.64f, 0.95f, 0.92f, -0.05f, 1, 0),
		blink = new Curve(0, 0, 0.1f, 1, 0.23f, -0.5f, 0.33f, 0.8f, 0.56f, 1, 0.8f, -0.2f, 1, 0);

	public override void Pose(Poser p, float t) {
		ref var hull = ref p["hull"];
		hull.Move(aside.At(t), high.At(t), ahead.At(t)); hull.Turn(twist.At(t), bow.At(t), -aside.At(t) * 2);
		p["house"].Turn(-twist.At(t) * 0.25f, rock.At(t), sway.At(t));

		p["armL"].Turn(armYaw.At(t), armPitch.At(t), armRoll.At(t));
		p["foreL"].Turn(0, forePitch.At(t), foreRoll.At(t));
		p["clawL"].Turn(0, clawPitch.At(t), clawRoll.At(t)); p["clawL"].Size(swell.At(t));
		float s = shut.At(t);
		p["thumbL"].Roll += s * 22; p["tipL"].Roll -= s * (s > 0 ? 19 : 12);

		float g = guard.At(t), late = guard.At(t - 0.03f);
		p["armR"].Turn(-36 * g, 20 * g, 4 * g); p["foreR"].Turn(0, 8 * late, -14 * late); p["clawR"].Turn(0, 8 * late, -18 * late);
		p["thumbR"].Roll += 8 * late;

		float b = blink.At(t); // the eyes shrink back into the mouth and look out at the blow
		p["eyeR"].Move(0, -0.3f * b, -0.7f * b); p["eyeL"].Move(0, -0.3f * b, -0.7f * blink.At(t - 0.02f));
		p["mouthR"].Turn(0, -14 * s, 0); p["mouthL"].Turn(0, -14 * shut.At(t - 0.04f), 0);
		CrabLegs.Stand(p); // stays the LAST line: it reads what was done to the hull and keeps the feet on their spots
	}
}
}
