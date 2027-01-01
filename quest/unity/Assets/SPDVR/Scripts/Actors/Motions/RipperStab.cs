// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The stab, by turns with the slash. The original (0 9 11 9 at 12 fps, the damage at 0.33 s): sinks, coils back, then throws the trunk forwards and shoots the near arm (armL)
/// out level at the height of the chest, claws straight ahead like a blade; the other arm is pulled back.
/// 0 to 0.19 s: sinks into its knees, leans back and winds the trunk up; the left elbow goes far back, the hooks lie pressed together beside the ribs, the right claws come up as a guard. The eyes flare.
/// To 0.33 s: the hind heel pushes off, hips, waist, chest and shoulder unwind one after the other and the arm shoots out quite straight, the hooks stretched to one blade; the right arm is ripped back to the hip.
/// The skull goes along, level, its jaw open. Held for 0.04 s, then the hooks spring open and the arm is torn back with a twist; the trunk follows late, sinks into the coil again, leans back a little too far and settles.
sealed class RipperStab : Motion {
	public RipperStab() { Length = 0.85f; Hit = 0.33f; Frames = new[] { 0, 9, 11, 9 }; Fps = 12; }

	static readonly Curve
		sink = new Curve(0,0, 0.15f,-1.35f, 0.2f,-1.4f, 0.33f,-0.9f, 0.38f,-1, 0.58f,-1.2f, 0.74f,0.15f, 0.85f,0),
		thrust = new Curve(0,0, 0.15f,-0.4f, 0.18f,-0.5f, 0.32f,1.6f, 0.38f,1.5f, 0.62f,-0.3f, 0.85f,0),
		hipYaw = new Curve(0,0, 0.15f,-10, 0.18f,-10, 0.3f,10, 0.4f,10, 0.62f,-3, 0.85f,0),
		bow = new Curve(0,0, 0.15f,-7, 0.19f,-8, 0.32f,27, 0.39f,26, 0.64f,-3.5f, 0.85f,0),
		chestBow = new Curve(0,0, 0.16f,-7, 0.2f,-8, 0.33f,28, 0.4f,26, 0.67f,-4, 0.85f,0),
		twist = new Curve(0,0, 0.15f,-10, 0.19f,-11, 0.32f,9, 0.39f,9, 0.64f,-3, 0.85f,0),
		chestTwist = new Curve(0,0, 0.16f,-14, 0.2f,-15, 0.33f,13, 0.4f,12, 0.66f,-5, 0.85f,0),
		headOut = new Curve(0,0, 0.16f,0.6f, 0.2f,0.6f, 0.34f,1.1f, 0.42f,1, 0.66f,0, 0.85f,0),
		jaw = new Curve(0,0, 0.18f,2, 0.33f,17, 0.42f,19, 0.62f,0, 0.85f,0),
		flare = new Curve(0,0, 0.12f,0, 0.2f,0.9f, 0.3f,1, 0.45f,1, 0.58f,0, 0.85f,0),
		heel = new Curve(0,0, 0.19f,0, 0.32f,26, 0.4f,26, 0.58f,0, 0.85f,0),
		pressed = new Curve(0,0, 0.14f,1, 0.37f,1, 0.44f,-1, 0.56f,-0.7f, 0.85f,0),
		guard = new Curve(0,0, 0.17f,-1, 0.33f,0.7f, 0.45f,0.6f, 0.7f,-0.3f, 0.85f,0);
	// Joint angles worked out from where the hands and the face should be and point at each of these moments, with the trunk as above;
	// sole: where to plant the feet, in hundredths of a px, so that they stand still (and the left one on its ball while the heel is up): Plant is only nearly exact for legs this short.
	static readonly Curve
		headYaw = new Curve(0,0, 0.05f,6, 0.1f,19, 0.15f,28, 0.19f,30, 0.225f,20, 0.26f,-3, 0.295f,-29, 0.33f,-40, 0.365f,-38, 0.41f,-34, 0.46f,-23, 0.52f,-8, 0.6f,6, 0.7f,8, 0.85f,0),
		headPitch = new Curve(0,0, 0.05f,4, 0.1f,11, 0.15f,18, 0.19f,18, 0.225f,4, 0.26f,-23, 0.295f,-43, 0.33f,-47, 0.365f,-45, 0.41f,-42, 0.46f,-35, 0.52f,-21, 0.6f,-2, 0.7f,4, 0.85f,0),
		headRoll = new Curve(0,0, 0.05f,1, 0.1f,1, 0.15f,0, 0.19f,-1, 0.225f,1, 0.26f,-2, 0.295f,-21, 0.33f,-31, 0.365f,-30, 0.41f,-26, 0.46f,-16, 0.52f,-4, 0.6f,1, 0.7f,1, 0.85f,0),
		soleLX = new Curve(0,0, 0.05f,13, 0.1f,51, 0.15f,130, 0.19f,149, 0.225f,73, 0.26f,39, 0.295f,20, 0.33f,17, 0.365f,21, 0.41f,31, 0.46f,40, 0.52f,40, 0.6f,53, 0.7f,9, 0.85f,0),
		soleLY = new Curve(0,0, 0.05f,27, 0.1f,87, 0.15f,192, 0.19f,216, 0.225f,124, 0.26f,124, 0.295f,148, 0.33f,159, 0.365f,161, 0.41f,168, 0.46f,146, 0.52f,92, 0.6f,86, 0.7f,20, 0.85f,0),
		soleLZ = new Curve(0,0, 0.05f,28, 0.1f,102, 0.15f,240, 0.19f,271, 0.225f,173, 0.26f,152, 0.295f,145, 0.33f,147, 0.365f,157, 0.41f,180, 0.46f,173, 0.52f,120, 0.6f,111, 0.7f,19, 0.85f,0),
		soleRX = new Curve(0,0, 0.05f,-3, 0.1f,-10, 0.15f,-16, 0.19f,-17, 0.225f,-17, 0.26f,-14, 0.295f,-10, 0.33f,-8, 0.365f,-9, 0.41f,-11, 0.46f,-13, 0.52f,-14, 0.6f,-12, 0.7f,0, 0.85f,0),
		soleRY = new Curve(0,0, 0.05f,6, 0.1f,17, 0.15f,24, 0.19f,24, 0.225f,26, 0.26f,23, 0.295f,17, 0.33f,14, 0.365f,16, 0.41f,18, 0.46f,21, 0.52f,22, 0.6f,20, 0.7f,1, 0.85f,0),
		soleRZ = new Curve(0,0, 0.05f,-1, 0.1f,-3, 0.15f,-6, 0.19f,-6, 0.225f,-4, 0.26f,1, 0.295f,4, 0.33f,4, 0.365f,4, 0.41f,4, 0.46f,1, 0.52f,-2, 0.6f,-5, 0.7f,0, 0.85f,0),
		armLYaw = new Curve(0,0, 0.05f,5, 0.1f,12, 0.15f,10, 0.19f,9, 0.225f,26, 0.26f,3, 0.295f,-43, 0.33f,-60, 0.365f,-63, 0.41f,-38, 0.46f,0, 0.52f,18, 0.6f,8, 0.7f,-10, 0.85f,0),
		armLPitch = new Curve(0,0, 0.05f,6, 0.1f,13, 0.15f,11, 0.19f,10, 0.225f,29, 0.26f,5, 0.295f,-27, 0.33f,-10, 0.365f,-11, 0.41f,-23, 0.46f,0, 0.52f,22, 0.6f,9, 0.7f,-13, 0.85f,0),
		armLRoll = new Curve(0,0, 0.05f,-2, 0.1f,-6, 0.15f,-4, 0.19f,-4, 0.225f,-4, 0.26f,2, 0.295f,-44, 0.33f,-97, 0.365f,-96, 0.41f,-50, 0.46f,2, 0.52f,0, 0.6f,-2, 0.7f,8, 0.85f,0),
		foreLYaw = new Curve(0,0, 0.05f,-5, 0.1f,-2, 0.15f,11, 0.19f,14, 0.225f,-5, 0.26f,-34, 0.295f,41, 0.33f,59, 0.365f,59, 0.41f,52, 0.46f,18, 0.52f,-4, 0.6f,4, 0.7f,25, 0.85f,0),
		foreLPitch = new Curve(0,0, 0.05f,-12, 0.1f,-32, 0.15f,-41, 0.19f,-42, 0.225f,-64, 0.26f,-57, 0.295f,-47, 0.33f,20, 0.365f,20, 0.41f,-46, 0.46f,-73, 0.52f,-51, 0.6f,-18, 0.7f,18, 0.85f,0),
		foreLRoll = new Curve(0,0, 0.05f,4, 0.1f,7, 0.15f,7, 0.19f,7, 0.225f,17, 0.26f,13, 0.295f,7, 0.33f,-46, 0.365f,-46, 0.41f,5, 0.46f,30, 0.52f,12, 0.6f,2, 0.7f,-19, 0.85f,0),
		handLYaw = new Curve(0,0, 0.05f,-10, 0.1f,-40, 0.15f,-64, 0.19f,-67, 0.225f,-48, 0.26f,20, 0.295f,33, 0.33f,22, 0.365f,22, 0.41f,28, 0.46f,6, 0.52f,-9, 0.6f,-19, 0.7f,-20, 0.85f,0),
		handLPitch = new Curve(0,0, 0.05f,6, 0.1f,16, 0.15f,13, 0.19f,11, 0.225f,22, 0.26f,6, 0.295f,26, 0.33f,35, 0.365f,35, 0.41f,25, 0.46f,5, 0.52f,3, 0.6f,17, 0.7f,0, 0.85f,0),
		handLRoll = new Curve(0,0, 0.05f,9, 0.1f,46, 0.15f,84, 0.19f,89, 0.225f,58, 0.26f,-13, 0.295f,-8, 0.33f,60, 0.365f,53, 0.41f,-29, 0.46f,-73, 0.52f,-44, 0.6f,-7, 0.7f,0, 0.85f,0),
		armRYaw = new Curve(0,0, 0.05f,4, 0.1f,7, 0.15f,6, 0.19f,8, 0.225f,13, 0.26f,24, 0.295f,19, 0.33f,4, 0.365f,1, 0.41f,6, 0.46f,16, 0.52f,21, 0.6f,13, 0.7f,8, 0.85f,0),
		armRPitch = new Curve(0,0, 0.05f,4, 0.1f,9, 0.15f,9, 0.19f,11, 0.225f,17, 0.26f,23, 0.295f,21, 0.33f,5, 0.365f,1, 0.41f,8, 0.46f,20, 0.52f,22, 0.6f,15, 0.7f,8, 0.85f,0),
		armRRoll = new Curve(0,0, 0.05f,-1, 0.1f,1, 0.15f,2, 0.19f,2, 0.225f,-1, 0.26f,-9, 0.295f,-4, 0.33f,1, 0.365f,0, 0.41f,1, 0.46f,-2, 0.52f,-6, 0.6f,-3, 0.7f,-2, 0.85f,0),
		foreRYaw = new Curve(0,0, 0.05f,-4, 0.1f,-3, 0.15f,4, 0.19f,5, 0.225f,-8, 0.26f,-23, 0.295f,3, 0.33f,33, 0.365f,42, 0.41f,33, 0.46f,11, 0.52f,-7, 0.6f,-2, 0.7f,-1, 0.85f,0),
		foreRPitch = new Curve(0,0, 0.05f,-11, 0.1f,-27, 0.15f,-32, 0.19f,-33, 0.225f,-38, 0.26f,-39, 0.295f,-23, 0.33f,3, 0.365f,14, 0.41f,1, 0.46f,-18, 0.52f,-28, 0.6f,-22, 0.7f,2, 0.85f,0),
		foreRRoll = new Curve(0,0, 0.05f,3, 0.1f,5, 0.15f,5, 0.19f,5, 0.225f,7, 0.26f,7, 0.295f,3, 0.33f,-15, 0.365f,-24, 0.41f,-15, 0.46f,0, 0.52f,5, 0.6f,4, 0.7f,0, 0.85f,0),
		handRYaw = new Curve(0,0, 0.05f,5, 0.1f,11, 0.15f,11, 0.19f,11, 0.225f,13, 0.26f,-2, 0.295f,-38, 0.33f,-58, 0.365f,-65, 0.41f,-58, 0.46f,-39, 0.52f,-12, 0.6f,4, 0.7f,5, 0.85f,0),
		handRPitch = new Curve(0,0, 0.05f,5, 0.1f,12, 0.15f,16, 0.19f,18, 0.225f,18, 0.26f,1, 0.295f,-24, 0.33f,-46, 0.365f,-53, 0.41f,-41, 0.46f,-21, 0.52f,-4, 0.6f,4, 0.7f,-8, 0.85f,0),
		handRRoll = new Curve(0,0, 0.05f,-1, 0.1f,-4, 0.15f,-4, 0.19f,-5, 0.225f,-10, 0.26f,-12, 0.295f,-17, 0.33f,-25, 0.365f,-30, 0.41f,-21, 0.46f,-13, 0.52f,-9, 0.6f,-8, 0.7f,-1, 0.85f,0);

	public override void Pose(Poser p, float t) {
		float yaw = hipYaw.At(t), b = bow.At(t), cb = chestBow.At(t), tw = twist.At(t), ct = chestTwist.At(t);
		p["hips"].Move(0, sink.At(t), thrust.At(t)); p["hips"].Turn(yaw, 0);
		p["belly"].Turn(tw, b);
		p["chest"].Turn(ct, cb);
		p["head"].Turn(headYaw.At(t), headPitch.At(t), headRoll.At(t)); p["head"].Move(0, headOut.At(t), headOut.At(t) * 0.35f);
		p["jaw"].Pitch += jaw.At(t); p["flare"].Show = flare.At(t);

		p["footL"].Pitch += heel.At(t);
		p.Plant("legL", "shinL", "footL", soleLX.At(t) * 0.01f, soleLY.At(t) * 0.01f, soleLZ.At(t) * 0.01f); p.Plant("legR", "shinR", "footR", soleRX.At(t) * 0.01f, soleRY.At(t) * 0.01f, soleRZ.At(t) * 0.01f);

		p["armL"].Turn(armLYaw.At(t), armLPitch.At(t), armLRoll.At(t)); p["foreL"].Turn(foreLYaw.At(t), foreLPitch.At(t), foreLRoll.At(t)); p["handL"].Turn(handLYaw.At(t), handLPitch.At(t), handLRoll.At(t));
		p["armR"].Turn(armRYaw.At(t), armRPitch.At(t), armRRoll.At(t)); p["foreR"].Turn(foreRYaw.At(t), foreRPitch.At(t), foreRRoll.At(t)); p["handR"].Turn(handRYaw.At(t), handRPitch.At(t), handRRoll.At(t));

		// 1: hooks together and straight, a blade; -1: torn open
		float c = pressed.At(t), g = guard.At(t);
		p["hookL1"].Turn(c * -19, c > 0 ? c * -3 : c * 24); p["hookL2"].Turn(c * 19, c > 0 ? c * -3 : c * 17);
		if (c > 0) { p["hookL1"].Size(1, 1 - 0.4f * c, 1 + 0.22f * c); p["hookL2"].Size(1, 1 - 0.4f * c, 1 + 0.22f * c); }
		p["hookR1"].Turn(g * -12, g * 20); p["hookR2"].Turn(g * 12, g * 16);
	}
}
}
