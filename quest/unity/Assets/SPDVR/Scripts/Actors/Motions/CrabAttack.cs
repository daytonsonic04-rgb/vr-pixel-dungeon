// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 7 sinks aside, left claw back and open; 8 the claw swings high over the head; 9 it reaches flat forwards and snaps shut, body pushed after it. Blow after 3 frames at 12 fps.
/// Here, by 0.1 s: a crouch, drawn back with the left shoulder turned away, the left claw cocked behind and outside, both fingers wide open; the right claw gives way outwards.
/// Then legs, body, arm, claw, each a little later: the body rises and lunges 3 px forwards, the left shoulder comes in, and the claw, swelling, whips up and over in a high arc.
/// At 0.25 s it lies flat forwards and both fingers snap shut; 0.03 s of hold. The right claw closes in as a guard, the eyes stay on the target. Then it springs back a little too
/// far, dips once and settles; the claws swing on last. The feet never leave their spots.
sealed class CrabAttack : Motion {
	public CrabAttack() { Length = 0.8f; Hit = 0.25f; Frames = new[] { 7, 8, 9 }; Fps = 12; }

	// the body: down and back with the left shoulder turned away, then pushed after the claw
	static readonly Curve aside = new Curve(0, 0, 0.1f, -0.9f, 0.24f, 0.5f, 0.29f, 0.5f, 0.48f, -0.3f, 0.8f, 0),
		up = new Curve(0, 0, 0.1f, -1.4f, 0.175f, 0.7f, 0.25f, -0.5f, 0.29f, -0.6f, 0.4f, 0.3f, 0.53f, -0.7f, 0.67f, 0.1f, 0.8f, 0),
		ahead = new Curve(0, 0, 0.1f, -1.6f, 0.16f, -0.3f, 0.245f, 3, 0.28f, 2.9f, 0.46f, -0.9f, 0.62f, 0.25f, 0.8f, 0),
		twist = new Curve(0, 0, 0.1f, -17, 0.23f, 17, 0.29f, 16, 0.47f, -6, 0.64f, 1.5f, 0.8f, 0),
		bow = new Curve(0, 0, 0.1f, -8, 0.25f, 6, 0.29f, 6, 0.46f, -4, 0.62f, 1.5f, 0.8f, 0),
		lean = new Curve(0, 0, 0.1f, -6, 0.24f, 4, 0.29f, 4, 0.48f, -2, 0.8f, 0);
	// the striking claw: shoulder, elbow, wrist, each a little later
	static readonly Curve armYaw = new Curve(0, 0, 0.1f, -4, 0.15f, -10, 0.25f, -52, 0.285f, -51, 0.5f, 7, 0.66f, -2, 0.8f, 0),
		armRoll = new Curve(0, 0, 0.1f, -22, 0.165f, -46, 0.25f, -8, 0.285f, -8, 0.5f, 3, 0.8f, 0),
		forePitch = new Curve(0, 0, 0.1f, -22, 0.135f, -15, 0.185f, 10, 0.25f, 47, 0.285f, 47, 0.52f, -9, 0.68f, 3, 0.8f, 0),
		foreYaw = new Curve(0, 0, 0.11f, 0, 0.25f, 45, 0.29f, 45, 0.5f, 0, 0.8f, 0),
		clawPitch = new Curve(0, 0, 0.11f, -24, 0.15f, -17, 0.195f, 6, 0.25f, 36, 0.285f, 37, 0.55f, -12, 0.7f, 4, 0.8f, 0),
		foreRoll = new Curve(0, 0, 0.1f, 24, 0.16f, 34, 0.25f, 0, 0.5f, 0, 0.8f, 0), // the claw stays out at the side, clear of the head, until it comes over
		clawRoll = new Curve(0, 0, 0.1f, 24, 0.18f, 8, 0.25f, -6, 0.29f, -6, 0.52f, 5, 0.8f, 0),
		swell = new Curve(0, 1, 0.1f, 1.04f, 0.18f, 1.18f, 0.29f, 1.18f, 0.5f, 1, 0.8f, 1),
		open = new Curve(0, 0, 0.1f, 1, 0.215f, 1.1f, 0.25f, -1, 0.34f, -1, 0.5f, 0.25f, 0.66f, -0.1f, 0.8f, 0);
	// the other claw gives way outwards, then closes in as a guard before the face
	static readonly Curve guard = new Curve(0, 0, 0.1f, -0.7f, 0.24f, 1, 0.31f, 1, 0.55f, -0.2f, 0.8f, 0);

	public override void Pose(Poser p, float t) {
		ref var h = ref p["hull"];
		h.Move(aside.At(t), up.At(t), ahead.At(t)); h.Turn(twist.At(t), bow.At(t), lean.At(t));

		p["armL"].Turn(armYaw.At(t), 0, armRoll.At(t));
		p["foreL"].Turn(foreYaw.At(t), forePitch.At(t), foreRoll.At(t));
		p["clawL"].Turn(0, clawPitch.At(t), clawRoll.At(t)); p["clawL"].Size(swell.At(t));
		float o = open.At(t);
		p["thumbL"].Roll -= o * 22; p["tipL"].Roll += o * (o > 0 ? 14 : 19);

		float g = guard.At(t);
		p["armR"].Turn(-18 * g, 0, -14 * g); p["foreR"].Turn(0, 8 * g, -12 * g); p["clawR"].Turn(0, -6 * g, -10 * g);

		// the eyes stay on the target while the body turns under them
		p["eyeR"].Turn(-twist.At(t) * 0.8f, -bow.At(t)); p["eyeL"].Turn(twist.At(t) * 0.8f, -bow.At(t));
		p["mouthR"].Roll += 12 * g; p["mouthL"].Roll += 12 * g;
		CrabLegs.Stand(p); // stays the LAST line: it reads what was done to the hull and keeps the feet on their spots
	}
}
}
