// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original (16 17 16 17 at 8 fps, 0.5 s; picking up, opening, drinking, eating, putting on): he turns to face us squarely, both elbows out, both
/// hands together before the belly, and the hands shift against each other by a pixel, twice to and fro. Head and legs stay still, the feet a little
/// apart.
/// Here: He squares up, bows a little and looks down at his hands. By 0.1 s both hands are together before the belly (Reach), elbows out. Until 0.5 s
/// they work against each other, two turns to and fro as in the original, one up and forward while the other goes down and back, wrists turning, the head
/// following them in small nods, shoulders working too. At 0.5 s a last firm push of both, down and forward, from the knees and the back; then the hands
/// part outwards and sink, with a blink the head comes up, a little too far, and hair, cape and skirt settle last.
sealed class HeroOperate : Motion {
	public HeroOperate() { Length = 0.9f; Hit = 0.5f; Frames = new[] { 16, 17, 16, 17 }; Fps = 8; }

	// hold: how far the hands are at their work; work: 1 = handR is up and in front, -1 = handL is; push: the last one, drawn back first
	static readonly Curve hold = new Curve(0, 0, 0.1f, 1, 0.53f, 1, 0.7f, 0.25f, 0.84f, 0, 0.9f, 0),
		work = new Curve(0, 0, 0.1f, 0.8f, 0.2f, -1, 0.3f, 1, 0.4f, -1, 0.49f, 0, 0.9f, 0),
		push = new Curve(0, 0, 0.36f, 0, 0.43f, -0.5f, 0.5f, 1, 0.535f, 0.95f, 0.66f, -0.2f, 0.78f, 0, 0.9f, 0),
		bow = new Curve(0, 0, 0.13f, 1, 0.5f, 1, 0.68f, -0.18f, 0.81f, 0.05f, 0.9f, 0),
		part = new Curve(0, 0, 0.05f, 0.5f, 0.1f, 0, 0.53f, 0, 0.63f, 1, 0.8f, 0, 0.9f, 0),
		blink = new Curve(0, 0, 0.54f, 0, 0.56f, 1, 0.63f, 1, 0.65f, 0, 0.9f, 0);

	static readonly string[] front = { "fringe", "fringeR", "fringeL", "curlR", "curlL", "crest", "tuftR", "tuftL", "crown", "lockR" }, hanging = { "lock1", "sideA1", "sideB1" }, tips = { "lock2", "sideA2", "sideB2" },
		behind = { "nape", "knot", "wisp", "hoodTip", "scarfR", "scarfL", "braid1", "braid2", "braid3", "braid4", "braid5", "braid6", "braid7" }, cape = { "cape1", "cape2", "cape3" },
		fire = { "fireR0", "fireR1", "fireR2", "fireL0", "fireL1", "fireL2" };

	static float Nod(float t) => bow.At(t) * 10 + Math.Abs(work.At(t - 0.03f)) * 4 * hold.At(t) + push.At(t - 0.02f) * 7;
	static void Turn(Poser p, string[] parts, float pitch, float roll, float more) {
		for (int i = 0; i < parts.Length; i++) if (p.Has(parts[i])) p[parts[i]].Turn(0, pitch * (1 + i * more), roll);
	}

	public override void Pose(Poser p, float t) {
		float h = hold.At(t), u = work.At(t), v = work.At(t - 0.03f), b = bow.At(t), f = push.At(t), o = part.At(t), free = 1 - h;

		// where the idle has hands and feet: from there they come, and back there they go
		p.Solve();
		var hr = p.Where("handR"); var hl = p.Where("handL"); var fr = p.Where("footR"); var fl = p.Where("footL");

		// squarely before us, knees giving
		ref var body = ref p["body"]; body.X *= free; body.Y += -0.3f * b - 0.4f * f; body.Z += -0.25f * b;
		Foot(p, "legR", "shinR", "footR", fr); Foot(p, "legL", "shinL", "footL", fl);
		ref var torso = ref p["torso"]; torso.Yaw *= free; torso.Roll *= free;
		torso.Turn(-u * 5, b * 8 + f * 6, -v * 2.5f);
		p["skirtF"].Turn(u * 2, -b * 10 - f * 10); p["skirtB"].Turn(u * 2, -b * 3 - push.At(t - 0.05f) * 4);

		ref var head = ref p["head"]; head.Yaw *= free; head.Roll *= free;
		float n = Nod(t), dn = Nod(t - 0.045f) - n;
		head.Turn(u * 5 - v * 4, n, v * 3.5f);
		p["lids"].Show = Math.Max(p["lids"].Show, blink.At(t));

		// shoulders forward, the one of the upper hand higher
		Arm(p, "armR", "foreR", "handR", "padR", 1, h, u, v, f, o, hr);
		Arm(p, "armL", "foreL", "handL", "padL", -1, h, -u, -v, f, o, hl);

		// what hangs loose comes late
		Turn(p, front, dn * 0.7f, 0, 0); Turn(p, hanging, dn * 0.8f - b * 6, b * 5 - v * 2, 0); Turn(p, tips, dn * 1.1f - b * 4, -v * 2, 0); Turn(p, behind, dn * 1.1f - b * 6, v * 2, 0.02f);
		Turn(p, cape, -b + Math.Max(-0.3f, f - push.At(t - 0.06f)) * 5, 0, 0.3f);
		if (p.Has("beard")) { p["beard"].Turn(0, dn * 0.6f - b * 8); p["moustache"].Turn(0, dn * 0.4f); }
		if (p.Has("goatee")) p["goatee"].Turn(0, dn * 0.8f);
		if (p.Has("fireR0")) for (int i = 0; i < fire.Length; i++) { float k = Wave.Flicker(p.Time, 1.5f, i + 1 + p.Seed * 7) * h; p[fire[i]].Size(1 - k * 0.1f, 1 + k * 0.3f, 1 - k * 0.1f); p[fire[i]].Turn(0, k * 8); }
	}

	static void Foot(Poser p, string leg, string shin, string foot, (float x, float y, float z) at) {
		var r = p.Rig.Bones[p.Rig.Find(foot)].Rest; p.Plant(leg, shin, foot, at.x - r.X, at.y - r.Y, at.z - r.Z);
	}

	/// u, v: this hand's own share of the work (1: up, in front).
	static void Arm(Poser p, string arm, string fore, string hand, string pad, int side, float h, float u, float v, float f, float o, (float x, float y, float z) from) {
		var s = p.Rig.Bones[p.Rig.Find(arm)].Rest; float wide = Math.Abs(s.X);
		ref var a = ref p[arm]; a.Move(-side * 0.35f * h, 0.3f * u * h - 0.25f * f, 1.1f * h + 0.3f * v + 0.3f * f); a.Turn(0, -35 * h, -side * 50 * h);
		p[pad].Move(-side * 0.1f * h, 0.3f * u - 0.15f * f, 0.5f * h + 0.2f * v); p[pad].Turn(0, -10 * h - 6 * v, -side * 9 * h);
		p[fore].Turn(0, -40 * h); p[fore].Move(0, -0.55f * h, 0); // the arms are short for this: both joints give a little, hidden in the sleeve
		float x = side * (wide * 0.3f + 0.05f), y = s.Y - 3.1f + 0.95f * u - 0.9f * f, z = 4.7f + 0.75f * v + 0.9f * f;
		p[hand].Turn(0, -18 * v * h - 12 * f, side * 12 * h * u); p[hand].Move(0, -0.55f * h, 0);
		p.Reach(arm, fore, hand, from.x + (x - from.x) * h + side * 1.3f * o, from.y + (y - from.y) * h, from.z + (z - from.z) * h + 0.8f * o, 0);
	}
}
}
