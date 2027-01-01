// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Lies coiled with its head sunk low; the coils swell one after another as it breathes and glide a little round their own ring, the head drifts to one side, watching.
/// After 1.5 s the neck unfolds slowly out of the coils, the lowest links first, and the head comes level and looks ahead, swaying a little.
/// At 2.45 s the jaw opens a crack and the forked tongue flicks out, whips down, up and down with the fork lagging behind, and is in again within 0.4 s; then it sinks back softly, over the end of the loop.
/// The tail tip sways all the time, each link later than the one before, and quivers with the tongue. Slow body, quick tongue.
sealed class SnakeIdle : Motion {
	public SnakeIdle() { Length = 3; Frames = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 2, 3, 2, 1, 1 }; Fps = 10; }

	static readonly string[] neck = { "neck1", "neck2", "neck3", "neck4", "neck5", "neck6" }, tail = { "tail1", "tail2", "tail3", "tail4" };
	/// How far each link comes out of the one below when the neck is up, and how much it straightens the S.
	static readonly float[] slide = { 0.6f, 0.7f, 0.7f, 0.4f, 0.3f, 0.2f }, straighten = { -3, -5, -4, 8, 6, -2 };
	/// 0 sunk low, 1 up; counted from half a second after the loop begins, because it is still sinking then. The upper links come later.
	static readonly Curve rise = new Curve(0, 0, 0.75f, 0, 0.93f, -0.14f, 1.42f, 1.07f, 1.65f, 1, 2.3f, 1, 2.8f, -0.05f, 3, 0);
	/// The look to one side while it lies low, straight ahead when up.
	static readonly Curve look = new Curve(0, 0, 0.7f, 1, 1.15f, 1, 1.75f, -0.25f, 2.2f, 0, 3, 0);
	static readonly Curve jaw = new Curve(2.38f, 0, 2.47f, 9, 2.76f, 8, 2.88f, 0);
	/// How long the tongue is: pulled back whole it would come out of the nape, so it gets short inside the mouth.
	static readonly Curve dart = new Curve(2.42f, 0.22f, 2.5f, 1.06f, 2.58f, 0.88f, 2.66f, 1.06f, 2.74f, 0.95f, 2.84f, 0.22f);
	static readonly Curve whip = new Curve(2.42f, 0, 2.52f, 26, 2.6f, -24, 2.7f, 30, 2.84f, 0);
	static readonly Curve quiver = new Curve(2.3f, 0, 2.5f, 1, 2.75f, 1, 2.95f, 0);

	public override void Pose(Poser p, float t) {
		// breathing: below, above, and last the throat
		float a = 1 + 0.035f * Wave.Of(t, Length, 1, 0.05f), b = 1 + 0.035f * Wave.Of(t, Length, 1, -0.05f), c = 1 + 0.045f * Wave.Of(t, Length, 1, -0.15f);
		p["low1"].Size(a, a, a); p["low2"].Size(b / a, b / a, b / a); p["top"].Size(c, c, c);
		p["throat"].Size(1.3f + 0.35f * Wave.Of(t, Length, 1, -0.3f));
		p["low1"].Turn(5 * Wave.Of(t, Length, 1, 0), 0); p["low2"].Turn(3 * Wave.Of(t, Length, 1, -0.12f), 0); p["top"].Turn(-5 * Wave.Of(t, Length, 1, -0.2f), 0);

		// the neck
		float turned = 0, rolled = 0, bowed = 0, side = look.At(t);
		for (int i = 0; i < 6; i++) {
			float up = rise.At(Loop(t - 0.5f - i * 0.035f));
			float roll = 3.3f * Wave.Of(t, Length, 2, -i * 0.07f), pitch = straighten[i] * up, yaw = 3 * look.At(Loop(t - 0.1f + i * 0.02f));
			p[neck[i]].Move(0, slide[i] * up, 0); p[neck[i]].Turn(yaw, pitch, roll);
			turned += yaw; rolled += roll; bowed += pitch;
		}
		float beat = whip.At(t);
		p["head"].Turn(side * 12 - turned * 0.3f, -bowed + 4 * (1 - rise.At(Loop(t - 0.7f))) + beat * 0.1f, -rolled * 0.7f - side * 5);

		// the tongue
		p["jaw"].Turn(0, jaw.At(t));
		if (t > 2.42f && t < 2.84f) {
			float far = dart.At(t), free = System.Math.Max(0, far - 0.3f) / 0.7f; // inside the mouth it stays straight
			p["tongue"].Show = 1; p["tongue"].Size(System.Math.Min(1, 0.5f + free), 1, far); // the fork closed between the lips
			p["tongue"].Move(0, 0.35f * free, 0); p["tongue"].Turn(0, beat * 0.4f * free); // over the lip, not through the chin
			p["tip"].Turn(0, whip.At(t - 0.03f) * 1.7f * free);
		}

		// the tail
		float shiver = quiver.At(t) * Wave.Of(t, Length, 30);
		for (int i = 0; i < 4; i++) p[tail[i]].Turn(0, 1.5f * i + (2 + 2 * i) * Wave.Of(t, Length, 2, 0.1f - i * 0.1f) + shiver * i, 5 + (1.5f + 2.2f * i) * Wave.Of(t, Length, 1, -0.35f - i * 0.09f));
	}
	/// The same moment of the loop, for what comes late.
	float Loop(float t) => t < 0 ? t + Length : t;
}
}
