// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original, alike for all heroes (0 0 0 1 0 0 1 1 at 1 fps, 8 s): she stands with both arms a little out from the body and looks to one side for
/// three seconds, then head and body are turned to the other side for a second, back for two seconds, and over there again for two. Arms and legs stay
/// where they are; nothing breathes or steps.
/// Here: a proud fencer, upright, chest out, the hand of armR at the hip under the cape. Breathing lifts chest and chin. From 2.8 s on, when the
/// original shows its second frame: the weight goes to the back foot and the body turns side-on, as behind a blade, while the face stays on whom she
/// watches: a look over the shoulder. Over the end of the loop back to the front, weight forwards. 0.5 to 2.1 s: her own act, a salute: a small dip, the fist of armL rises close to the body to before
/// the chest and stops dead; a slow blink and a nod; then it opens away in a clean arc to the side and down, and a little past its place. The braids
/// follow one after another, the cape runs as a slow wave from link to link and swings late after every turn.
sealed class DuelistIdle : Motion {
	public DuelistIdle() { Length = 4; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 1; }

	static readonly Curve
		twist = new Curve(0, 0, 0.3f, 3, 0.85f, -24, 1.2f, -26, 1.5f, -25, 1.95f, 7, 2.2f, 9, 2.5f, -5, 2.9f, -5, 3.3f, 7, 3.7f, 0, 4, 0),
		// along z: back foot, front foot
		weight = new Curve(0, 0, 0.3f, 0.15f, 0.8f, -0.8f, 1.5f, -0.75f, 1.95f, 0.6f, 2.5f, 0.45f, 2.9f, 0.45f, 3.5f, -0.1f, 4, 0),
		hip = new Curve(0, 0, 0.8f, 0.65f, 1.5f, 0.65f, 2, -0.45f, 2.9f, -0.4f, 3.6f, 0.05f, 4, 0),
		sink = new Curve(0, 0, 0.55f, -0.3f, 0.95f, -0.1f, 1.5f, -0.1f, 1.75f, -0.35f, 2, -0.15f, 2.18f, -0.5f, 2.5f, 0.05f, 2.9f, 0.05f, 3.25f, -0.35f, 3.6f, 0, 4, 0),
		nod = new Curve(0, 0, 0.3f, 2, 0.9f, -3, 1.5f, -2, 1.95f, 2, 2.2f, 5, 2.5f, -3, 2.62f, -2, 2.8f, 10, 3.08f, -3, 3.5f, 1, 4, 0),
		// the salute: the upper arm forwards and aside, the forearm bent and turned inwards
		raise = new Curve(0, 0, 1.92f, 0, 2.14f, 12, 2.5f, -54, 2.58f, -51, 2.9f, -51, 3.2f, -42, 3.58f, 10, 3.82f, -2, 4, 0),
		away = new Curve(0, 0, 1.92f, 0, 2.28f, 8, 2.54f, -16, 2.9f, -16, 3.2f, 36, 3.58f, 12, 3.84f, -1.5f, 4, 0),
		bend = new Curve(0, 0, 1.95f, 0, 2.14f, -8, 2.48f, -73, 2.58f, -67, 2.9f, -67, 3.22f, -16, 3.6f, 0, 3.84f, -4, 4, 0),
		inward = new Curve(0, 0, 2, 0, 2.54f, 60, 2.9f, 60, 3.24f, 10, 3.5f, 0, 4, 0),
		blink = new Curve(0, 0, 0.42f, 0, 0.47f, 1, 0.53f, 1, 0.6f, 0, 2.62f, 0, 2.7f, 1, 2.84f, 1, 2.94f, 0, 4, 0);

	/// The curves begin this much before the loop does.
	const float Early = 1.5f;

	float At(Curve c, float t) => c.At(t < 0 ? t + Length : t);
	/// How a loose thing swings after what it hangs on: first it stays behind, then it goes past, ever less.
	float Drag(Curve c, float t, float late) =>
		At(c, t) - At(c, t - late) - 0.5f * (At(c, t - late * 2) - At(c, t - late * 3)) + 0.2f * (At(c, t - late * 4) - At(c, t - late * 5));

	static readonly string[] row = { "braid1", "braid2", "braid3", "braid4", "braid5", "braid6", "braid7" };

	public override void Pose(Poser p, float t) {
		t += Early; if (t >= Length) t -= Length;
		float breath = Wave.Of(t, Length, 2, -0.12f), late = Wave.Of(t, Length, 2, -0.24f), turn = twist.At(t), h = hip.At(t), w = weight.At(t);

		p["body"].Move(h, -0.25f + sink.At(t) + breath * 0.06f, w);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		p["torso"].Turn(turn, -3 - breath * 1.8f - w * 1, -h * 3.5f);
		p["torso"].Size(1, 1 + breath * 0.025f, 1 + breath * 0.05f);
		p["skirtF"].Turn(-turn * 0.5f, 1.5f + breath, Drag(hip, t, 0.15f) * 5); p["skirtB"].Turn(-turn * 0.5f, 1.5f + breath, Drag(hip, t, 0.15f) * 5);

		p["head"].Turn(0, 2.5f + w + nod.At(t) - late * 2);
		p["lids"].Show = blink.At(t);

		// the hand at the hip: elbow out and back; under the cape closer, so that it does not come through the cloth
		bool cape = p.Row == 6;
		p["armR"].Move(cape ? -0.35f : 0, late * 0.3f, cape ? 0.5f : 0);
		p["armR"].Turn(0, (cape ? 14 : 35) + late * 2.5f, (cape ? -5 : -14) - late * (cape ? 1 : 2));
		p["foreR"].Turn(cape ? -16 : -28, (cape ? -50 : -72) - late * 2);
		p["armL"].Move(0, late * 0.3f, inward.At(t) * 0.01f);
		p["armL"].Turn(0, late * 2.5f - Drag(twist, t, 0.14f) * 0.4f + raise.At(t), 4 + late * 1.5f + away.At(t));
		p["foreL"].Turn(inward.At(t), -5 + late * 2 + At(bend, t));
		p["padL"].Turn(0, raise.At(t) * 0.15f, away.At(t) * 0.15f); p["padR"].Turn(0, 0, -3);

		float open = -raise.At(t) * 0.13f, fore = Drag(nod, t, 0.1f), step = Drag(weight, t, 0.16f), side = Drag(hip, t, 0.16f);
		for (int i = 0; i < 7; i++) {
			float s = t - i * 0.05f;
			p[row[i]].Turn(0, 4 + Wave.Of(s, Length, 2, -0.3f) * 3 + Drag(weight, s, 0.16f) * 11, Wave.Of(s, Length, 1, 0.2f) * 3 + Drag(hip, s, 0.16f) * 10);
		}
		// these two lie over the shoulder, not in it
		p["sideA1"].Turn(0, -fore * 0.7f + step * 6 + late * 2, side * 8 + breath * 2 + 13 + open * 0.6f);
		p["sideA2"].Turn(0, -Drag(nod, t, 0.15f) + Drag(weight, t, 0.22f) * 8, Drag(hip, t, 0.22f) * 10 + late * 3 - 4);
		p["sideB1"].Turn(0, open * 3 - Drag(nod, t, 0.13f) * 0.7f + Drag(weight, t, 0.2f) * 6, open * 0.5f + 15 + Drag(hip, t, 0.2f) * 8 + late * 2);
		p["sideB2"].Turn(0, -Drag(nod, t, 0.18f) + Drag(weight, t, 0.26f) * 8, Drag(hip, t, 0.26f) * 10 + Wave.Of(t, Length, 2, -0.35f) * 3 - 4);

		p["cape1"].Turn(-Drag(twist, t, 0.12f) * 0.1f, Wave.Of(t, Length, 2, -0.1f) * 1.2f + step * 2, side * 2); p["cape1"].Size(1.07f, 1, 1.06f); p["cape1"].Move(0, 0, 0.25f);
		p["cape2"].Turn(-Drag(twist, t, 0.18f) * 0.35f, 4 + Wave.Of(t, Length, 2, -0.26f) * 5 + Drag(weight, t, 0.22f) * 8, Drag(hip, t, 0.22f) * 4);
		p["cape3"].Turn(-Drag(twist, t, 0.24f) * 0.45f, 5 + Wave.Of(t, Length, 2, -0.42f) * 8 + Drag(weight, t, 0.28f) * 10, Drag(hip, t, 0.28f) * 5);
	}
}
}
