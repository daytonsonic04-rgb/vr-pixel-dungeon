// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: stooped, both hands hanging before the robe, looking half to the side; twice in the 4 s only his head turns to look straight at you,
/// briefly after 1.5 s and longer after 3 s.
/// Here: he broods, bowed and turned away to -x. Two slow, laboured breaths lift chest and shoulders; the mantle swells and its fringe lifts and falls after them.
/// Once per loop his weight goes from one side to the other, the robe trailing behind, the feet staying where they are. The claws knead finger after
/// finger, the right ones quicker than the left. At 1.5 s the head dips, snaps round and up, fixes you, and sinks back. At 3 s it comes again, slower,
/// pushed forwards and tilted, with the shoulders hunched and the claws spread: he mutters a curse into his beard and something violet glimmers in the
/// eye holes. He turns away over the seam of the loop. Helmet, beard and beard tip follow the head one after the other.
sealed class WarlockIdle : Motion {
	public WarlockIdle() { Length = 4; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 2; }

	// 0 broods, 1 looks at you. From 0.5 to 4.5 s, so that the long look ends over the seam
	static readonly Curve glance = new Curve(0.5f, 0, 1.1f, 0, 1.36f, -0.16f, 1.64f, 1.06f, 1.78f, 1, 2.04f, 1, 2.5f, 0, 4.5f, 0);
	static readonly Curve stare = new Curve(0.5f, 0, 2.5f, 0, 2.84f, -0.18f, 3.24f, 1.05f, 3.42f, 1, 3.9f, 1, 4.42f, 0, 4.5f, 0);
	static readonly Curve mutter = new Curve(0.5f, 0, 3.2f, 0, 3.3f, 1, 3.4f, 0.15f, 3.49f, 0.8f, 3.57f, 0.25f, 3.68f, 1, 3.8f, 0.1f, 3.88f, 0.6f, 4, 0, 4.5f, 0);
	static readonly Curve glimmer = new Curve(0.5f, 0, 3.12f, 0, 3.4f, 1, 3.55f, 0.8f, 3.7f, 1, 4.05f, 0, 4.5f, 0);
	static readonly Curve breath = new Curve(0, 0, 0.95f, 1, 1.15f, 1, 1.85f, 0.04f, 2, 0);

	static float Loop(Curve c, float t) => c.At(t < 0.5f ? t + 4 : t >= 4.5f ? t - 4 : t);
	static float Breath(float t) => breath.At(t < 0 ? t + 2 : t >= 2 ? (t >= 4 ? t - 4 : t - 2) : t);
	static float Yaw(float t) => -18 + 18 * (Loop(glance, t) + Loop(stare, t));
	static float Nod(float t) => 4 - 10 * Loop(glance, t) - 12 * Loop(stare, t);

	public override void Pose(Poser p, float t) {
		float air = Breath(t), airLate = Breath(t - 0.14f), airLast = Breath(t - 0.26f);
		float look = Loop(glance, t), fix = Loop(stare, t), fixLate = Loop(stare, t - 0.1f);
		float side = Wave.Of(t, Length, 1, 0.05f), sideLate = Wave.Of(t, Length, 1, -0.03f), sideLast = Wave.Of(t, Length, 1, -0.09f);

		// weight and robe
		p["hips"].Move(side, -0.15f * side * side, 0);
		p["hips"].Turn(-2 * side, 0, 1.5f * side);
		p["skirt"].Move(side * 0.45f, 0, 0);
		p["skirt"].Turn(0, 0, 3.4f * sideLate);
		p["hem"].Turn(3 * sideLast, 0, 2.5f * sideLast);

		// breath; the long look draws him forwards
		p["torso"].Move(0, 0.7f * air, 0);
		p["torso"].Turn(-1 + 3 * look + 3 * fix, 3 - 5 * air + 3 * fix, -3 * side);
		p["torso"].Size(1 + 0.03f * air, 1, 1 + 0.05f * air);
		p["mantle"].Size(1 + 0.06f * airLate, 1 + 0.03f * airLate, 1 + 0.07f * airLate);
		p["furR"].Turn(0, 0, -11 * airLast - 2 * sideLast);
		p["furL"].Turn(0, 0, 11 * airLast - 2 * sideLast);
		p["furB"].Turn(0, 13 * airLast + 4 * fixLate, 0);
		p["shoulderR"].Move(0.1f * air, 0.5f * airLate + 0.9f * fix, 0.5f * fix);
		p["shoulderL"].Move(0.1f * air, 0.5f * airLast + 0.7f * fixLate, 0.5f * fixLate);

		// arms and claws
		float a = Wave.Of(t, Length, 2, 0.1f), b = Wave.Of(t, Length, 1, 0.45f);
		p["armR"].Turn(-13 + 21 * fixLate, -4 - 5 * a - 9 * fixLate, -7 * fixLate); p["foreR"].Turn(0, -5 + 4 * a - 8 * fixLate, 0); p["handR"].Turn(5 * b, 6 * a + 8 * fixLate, 0);
		p["armL"].Turn(-11 + 22 * fixLate, -4 - 6 * b - 7 * fixLate, -6 * fixLate); p["foreL"].Turn(0, -5 + 5 * b - 10 * fixLate, 0); p["handL"].Turn(5 * a, 7 * b + 8 * fixLate, 0);
		Claws(p, "fingR1", "fingR2", "fingR3", "thumbR", t, 3, 0, fixLate);
		Claws(p, "fingL3", "fingL2", "fingL1", "thumbL", t, 2, 0.3f, fixLate);

		// head, and what hangs on it
		float yaw = Yaw(t), nod = Nod(t), say = Loop(mutter, t);
		p["head"].Move(0, 0.35f * look + 0.3f * fix, 0.3f * look + 0.9f * fix);
		p["head"].Turn(yaw, nod + 1.5f * air - 2 * say, -3 + 3 * look + 9 * fix + 2 * side);
		p["helmet"].Turn((Yaw(t - 0.07f) - yaw) * 0.3f, (Nod(t - 0.07f) - nod) * 0.4f + 1.2f * say, 0);
		p["beard"].Move(0, -0.6f * say, 0.1f * say);
		p["beard"].Turn((Yaw(t - 0.1f) - yaw) * 0.45f, -3 - 8 * say + (Nod(t - 0.1f) - nod) * 0.4f, 0);
		p["beardTip"].Turn((Yaw(t - 0.2f) - yaw) * 0.4f, -4 - 9 * Loop(mutter, t - 0.07f) + (Nod(t - 0.2f) - nod) * 0.5f, 2.5f * sideLast);
		p["glare"].Show = Loop(glimmer, t) * (0.9f + 0.1f * Wave.Of(t, Length, 22));
	}

	/// Opens and closes the fingers one after the other; spread: how far they are held open.
	static void Claws(Poser p, string first, string second, string third, string thumb, float t, int swings, float shift, float spread) {
		p[first].Turn(0, Finger(t, swings, shift, spread), 0);
		p[second].Turn(0, Finger(t, swings, shift - 0.16f, spread), 0);
		p[third].Turn(0, Finger(t, swings, shift - 0.32f, spread), 0);
		p[thumb].Turn(-12 * Wave.Of(t, 4, swings, shift - 0.45f), -10 * spread, 0);
	}
	static float Finger(float t, int swings, float shift, float spread) => (-30 - 42 * Wave.Of(t, 4, swings, shift)) * (1 - 0.6f * spread) - 50 * spread;
}
}
