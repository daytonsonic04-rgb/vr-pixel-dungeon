// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original, alike for all heroes (0 0 0 1 0 0 1 1 at 1 fps, 8 s): he stands with both arms a little out from the body and looks to one side for
/// three seconds, then head and body are turned to the other side for a second, back for two seconds, and over there again for two. Arms and legs stay
/// where they are; nothing breathes or steps.
/// Here: Old, thoughtful, a little bent. Shallow breaths, the torso 3 degrees bowed and swaying slowly like an old man on tired legs. He looks to the
/// side of the first frame; then something occurs to him: the shoulder comes forward, the hand of armL goes up to the goatee and strokes it twice, the
/// head nods with each stroke, the eyes are closed during the second, and the goatee is pulled along and wobbles as he mutters. The hand sinks, and he
/// turns slowly to the other side, as in the second frame, looks there for a while, sighs, and comes back. Slow, heavy blinks. Robe halves and high collar
/// sway late, fringe, crown and the locks behind stir a little.
sealed class MageIdle : Motion {
	public MageIdle() { Length = 5; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 1; }

	static readonly Curve
		look = new Curve(0, 15, 0.45f, 17, 1.2f, 3, 2.1f, 1, 2.8f, 4, 3.55f, -21, 4.15f, -19, 5, 15),
		turn = new Curve(0, 3, 0.5f, 4, 1.3f, 13, 2.75f, 12, 3.7f, -10, 4.25f, -9, 5, 3),
		nod = new Curve(0, 2, 0.5f, 0, 1.3f, 5, 1.9f, 12, 2.22f, 4, 2.78f, 13, 3.25f, 2, 3.75f, -3, 4.2f, -2, 5, 2),
		tilt = new Curve(0, 0, 0.6f, 2, 1.5f, -5, 2.6f, -6, 3.5f, 2, 5, 0),
		// the hand: 0 hangs, 1 is at the chin; and how far it has gone down along the goatee
		raise = new Curve(0, 0, 0.45f, 0, 1.32f, 1, 2.8f, 1, 3.8f, 0, 5, 0),
		stroke = new Curve(0, 0, 1.35f, 0, 1.85f, 1, 2.17f, 0, 2.75f, 1, 3.1f, 1.2f, 3.8f, 0, 5, 0),
		sigh = new Curve(0, 0, 3.3f, 0, 3.95f, 1, 4.55f, -0.35f, 5, 0),
		mutter = new Curve(0, 0, 1.3f, 0, 1.6f, 1, 2.7f, 1, 3.1f, 0, 5, 0),
		lids = new Curve(0, 0, 0.28f, 0, 0.36f, 1, 0.48f, 1, 0.6f, 0, 2.2f, 0, 2.32f, 1, 2.84f, 1, 2.98f, 0, 4.28f, 0, 4.36f, 1, 4.48f, 1, 4.6f, 0, 5, 0);

	/// A curve of this loop some time ago, for what comes late.
	float Late(Curve c, float t, float by) => c.At(t >= by ? t - by : t - by + Length);

	/// Where a part is at this moment, before Solve.
	static Affine At(Poser p, string bone) {
		int i = p.Rig.Find(bone); var m = Affine.One;
		for (; i >= 0; i = i == 0 ? -1 : p.Rig.Bones[i].Parent) {
			ref var j = ref p.Joints[i];
			var a = new Affine { A = 1, E = 1, I = 1, X = j.X, Y = j.Y, Z = j.Z } * Affine.Turn(j.Yaw, j.Pitch, j.Roll);
			m = (i == 0 ? a : p.Rig.Bones[i].FromParent * a) * m;
		}
		return m;
	}

	public override void Pose(Poser p, float t) {
		float breath = Wave.Of(t, Length, 2, -0.1f) + sigh.At(t) * 0.9f, late = Wave.Of(t, Length, 2, -0.22f) + Late(sigh, t, 0.15f) * 0.9f, sway = Wave.Of(t, Length, 1, 0.05f), swayLate = Wave.Of(t, Length, 1, -0.06f);
		float up = raise.At(t), down = stroke.At(t), n = nod.At(t), yaw = turn.At(t), talk = mutter.At(t);

		// tired legs: the weight goes from one to the other, the knees give a little
		p["body"].Move(sway * 0.45f, -0.22f - 0.13f * Wave.Of(t, Length, 2, 0.2f), 0);
		float bow = 3 - breath * 1.1f + up * 1.5f + n * 0.12f, lean = -sway * 1.6f;
		p["torso"].Turn(yaw, bow, lean); p["torso"].Move(0, breath * 0.16f, 0);
		p["head"].Turn(look.At(t), n + late * 0.9f - 1, tilt.At(t) + sway);

		// shoulders rise with the breath, arms hang and follow late
		float trail = (Late(turn, t, 0.16f) - yaw) * 0.7f;
		p["armR"].Move(0, breath * 0.28f, 0); p["armR"].Turn(0, -3 - late * 2 - trail - up * 4, 3 + late * 2.2f - swayLate * 1.5f); p["foreR"].Turn(0, -4 - late * 3 - up * 12);
		p["armL"].Move(0.7f * up, breath * 0.28f + 0.35f * up, 0.8f * up); p["armL"].Turn(0, -3 - late * 1.6f + trail - up * 42, -3 - late * 2 - swayLate * 1.5f); p["foreL"].Turn(0, -4 - late * 2.4f - up * 85);
		p["foreL"].Size(1 + 0.07f * up, 1, 1 + 0.07f * up); p["handL"].Size(1 / (1 + 0.07f * up), 1, 1 / (1 + 0.07f * up)); // the lower sleeve lies over the bent elbow
		p["padR"].Move(0, breath * 0.25f, 0); p["padL"].Move(0.4f * up, breath * 0.25f + 0.3f * up, 0.6f * up); p["padL"].Turn(0, -14 * up);
		if (up > 0) { // along an arc to the chin, wherever head and body have it
			var hand = At(p, "handL"); var head = At(p, "head") * new Affine { A = 1, E = 1, I = 1, X = -1.15f + 0.3f * down, Y = 0.05f - 1.25f * down, Z = 3.75f + 0.3f * down };
			float arc = up * (1 - up) * 4;
			p.Reach("armL", "foreL", "handL", hand.X + (head.X - hand.X) * up, hand.Y + (head.Y - hand.Y) * up, hand.Z + (head.Z - hand.Z) * up + arc * 0.4f);
		}

		p["lids"].Show = lids.At(t); p["lids"].Move(0, 0, -0.25f);
		p["goatee"].Turn(0, talk * Wave.Of(t, Length, 17) * 9 + late * 2 - up * down * 10, talk * Wave.Of(t, Length, 11) * 5); p["goatee"].Move(0, -0.25f * up * down, 0.15f * up * down);
		float drag = look.At(t) + yaw - Late(look, t, 0.12f) - Late(turn, t, 0.12f), dip = n - Late(nod, t, 0.12f);
		p["fringe"].Turn(-drag * 0.25f, late * 1.5f - dip * 0.5f, late * 1.5f + drag * 0.2f);
		p["crown"].Turn(-drag * 0.3f, -late * 2.2f - dip * 0.6f, swayLate * 2.5f);
		p["nape"].Turn(-drag * 0.3f, late * 2 - dip * 0.4f, -drag * 0.2f);
		p["collar"].Turn(-drag * 0.15f, late * 1.5f, -swayLate * 1.5f);

		// the robe hangs straight down from the bowed body and swings on after each turn
		float swing = yaw - Late(turn, t, 0.22f);
		p["skirtF"].Turn(-yaw * 0.35f - swing * 0.6f, -bow - 1.5f - Wave.Of(t, Length, 2, -0.3f) * 2, -lean - swayLate * 2.2f);
		p["skirtB"].Turn(-yaw * 0.35f - swing * 0.8f, -bow + 2.5f + Wave.Of(t, Length, 2, -0.4f) * 2, -lean - swayLate * 2.6f);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
	}
}
}
