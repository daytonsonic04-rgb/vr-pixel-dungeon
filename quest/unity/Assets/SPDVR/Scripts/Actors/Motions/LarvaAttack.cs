// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 6 drawn back and bunched up, 5 up to full height, 7 the neck thrown forwards, head two or three pixels ahead and lower, maw first; lands after 3 frames of 1/15 s.
/// The rear stays where it is. Here:
/// 0-0.09 coil: the reared rings bend back one after another into an S, tail and middle are drawn together, the flesh bunches up, the rear sinks, the head keeps its eyes on the target.
/// 0.09-0.2 strike: the middle slides forwards over its feet, then ring after ring whips up over the top and down ahead; the flesh stretches thin, jaw and pincers open,
/// the head comes last, tipped back so that the maw arrives first. 0.2 snap: jaw and pincers shut, the head worries its prey from side to side, the flesh piles up behind it, the tail flicks up late.
/// 0.27-0.9 return: drawn back ring by ring, a little past upright, one small sway, the claws trembling until the end.
sealed class LarvaAttack : Motion {
	public LarvaAttack() { Length = 0.9f; Hit = 0.2f; Frames = new[] { 6, 5, 7 }; Fps = 15; }

	static readonly Curve
		slide = new Curve(0, 0, 0.075f, -0.6f, 0.17f, 0.8f, 0.26f, 0.8f, 0.5f, -0.15f, 0.7f, 0.05f, 0.9f, 0),
		sink = new Curve(0, 0, 0.08f, -0.3f, 0.15f, 0.12f, 0.22f, -0.1f, 0.4f, 0.05f, 0.6f, 0),
		bend3 = new Curve(0, 0, 0.07f, -20, 0.17f, 6, 0.25f, 7, 0.48f, -5, 0.68f, 1.5f, 0.9f, 0),
		bend4 = new Curve(0, 0, 0.08f, -26, 0.185f, 23, 0.26f, 24, 0.53f, -7, 0.73f, 2, 0.9f, 0),
		bend5 = new Curve(0, 0, 0.09f, -6, 0.2f, 25, 0.27f, 26, 0.58f, -6, 0.78f, 2, 0.9f, 0),
		bend6 = new Curve(0, 0, 0.09f, 20, 0.16f, 0, 0.9f, 0), // the neck stays under the head in the coil: an S
		rise = new Curve(0, 0, 0.06f, -0.3f, 0.13f, 0.6f, 0.25f, 0.5f, 0.5f, 0, 0.9f, 0),
		// where the head looks, whatever the neck does: up at the face of the prey, and down into it with the snap
		look = new Curve(0, 0, 0.08f, -10, 0.13f, -14, 0.19f, -26, 0.235f, 8, 0.29f, 4, 0.45f, -6, 0.65f, 3, 0.9f, 0),
		thrust = new Curve(0, 0, 0.09f, 0, 0.2f, 1, 0.26f, 0.9f, 0.45f, 0, 0.9f, 0),
		jaw = new Curve(0, 0, 0.09f, 7, 0.17f, 35, 0.2f, 35, 0.23f, 0, 0.27f, 0, 0.32f, 7, 0.4f, 0, 0.9f, 0),
		pinch = new Curve(0, 0, 0.09f, 14, 0.17f, 30, 0.2f, 30, 0.23f, -15, 0.3f, -13, 0.45f, 6, 0.65f, 0, 0.9f, 0),
		shake = new Curve(0, 0, 0.2f, 0, 0.235f, 15, 0.275f, -15, 0.32f, 10, 0.38f, -5, 0.46f, 0, 0.9f, 0),
		sway = new Curve(0, 0, 0.3f, 0, 0.48f, 5, 0.68f, -3.5f, 0.9f, 0),
		// the tail is drawn up to the middle in the coil, and again when the front returns
		bunch = new Curve(0, 0, 0.08f, 0.5f, 0.17f, -0.2f, 0.27f, 0.1f, 0.42f, 0.3f, 0.65f, 0, 0.9f, 0),
		tail = new Curve(0, 0, 0.09f, -3, 0.2f, 4, 0.27f, 15, 0.42f, -3, 0.58f, 4, 0.75f, 0, 0.9f, 0),
		// how thick the flesh is; every ring further ahead a hundredth later
		girth = new Curve(0, 1, 0.08f, 1.15f, 0.16f, 0.89f, 0.24f, 1.14f, 0.36f, 0.97f, 0.55f, 1.04f, 0.75f, 1, 0.9f, 1),
		tremble = new Curve(0, 0, 0.2f, 0, 0.27f, 1, 0.5f, 0.8f, 0.9f, 0);

	public override void Pose(Poser p, float t) {
		float up = rise.At(t), a = thrust.At(t), w = shake.At(t), s = sway.At(t), b3 = bend3.At(t), b4 = bend4.At(t), b5 = bend5.At(t), b6 = bend6.At(t);
		ref var root = ref p["ring2"]; root.Z += slide.At(t); root.Y += sink.At(t);
		p["ring3"].Turn(w * 0.1f, b3, s * 0.5f);
		p["ring4"].Turn(w * 0.2f, b4, s);
		ref var r5 = ref p["ring5"]; r5.Turn(w * 0.3f, b5, s); r5.Y += up;
		ref var r6 = ref p["ring6"]; r6.Y += up; r6.Pitch += b6;
		ref var head = ref p["head"]; head.Turn(w, look.At(t) - b3 - b4 - b5 - b6, w * 0.5f - s * 1.5f); head.Y += a * 0.3f + b6 * 0.02f; head.Z += a * 0.3f + b6 * 0.01f;
		p["jaw"].Pitch += jaw.At(t);
		float c = pinch.At(t); p["pincerR"].Yaw += c; p["pincerL"].Yaw += c;
		Fat(p, "fat2", t, 0.7f); Fat(p, "fat3", t - 0.01f, 1); Fat(p, "fat4", t - 0.02f, 1); Fat(p, "fat5", t - 0.03f, 0.7f);
		float l = tail.At(t), l0 = tail.At(t - 0.04f), b = bunch.At(t); p["ring1"].Z += b; p["ring0"].Z += b;
		p["ring1"].Turn(w * 0.2f, l * 0.5f); p["ring0"].Turn(s * 2 - w * 0.4f, l0);
		float k = tremble.At(t) * 9;
		p["claws4"].Turn(0, -a * 30 + k * Wave.Free(t, 11), k * Wave.Free(t, 9, 0.3f));
		p["claws5"].Turn(0, -a * 20 + k * Wave.Free(t, 12, 0.4f), k * Wave.Free(t, 8, 0.7f));
		p["claws6"].Turn(0, a * 8 + b6 * 0.9f + k * 0.5f * Wave.Free(t, 10, 0.2f), k * 0.5f * Wave.Free(t, 13));
	}
	static void Fat(Poser p, string name, float t, float much) {
		float g = 1 + (girth.At(t) - 1) * much; p[name].Size(g, g, 2 - g);
	}
}
}
