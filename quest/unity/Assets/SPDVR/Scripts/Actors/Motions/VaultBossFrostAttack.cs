// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// A heavy block of ice as a ram. It tips back and draws off, its eyes fall shut and the beard is pulled up under it, until it is a smooth ball that
/// turns white; then the brows drop, the mouth tears open and it rams forwards and a little down, hardly stretched, for it is hard. A mane of icicles
/// shoots out behind, the beard trails. It stops dead at the victim and shivers from the blow, splinters burst off and drop. Slowly and heavily it
/// rolls back past its place; the icicles swing forwards late and rattle to rest one after another, the mane draws in, the white fades, and the
/// sleepy face is back and puffs out a little cloud.
sealed class VaultBossFrostAttack : Motion {
	public VaultBossFrostAttack() { Length = 1.0f; Hit = 0.25f; Calm = 1; Frames = new[] { 4, 5, 6 }; Fps = 12; }

	static readonly Curve ahead = new Curve(0, 0, 0.12f, -4.5f, 0.145f, -4.3f, 0.25f, 8, 0.295f, 7.7f, 0.56f, -2.6f, 0.78f, 0.7f, 0.94f, 0),
		up = new Curve(0, 0, 0.12f, 1.6f, 0.15f, 1.6f, 0.25f, -0.7f, 0.3f, -0.7f, 0.5f, 1.4f, 0.7f, -0.6f, 0.9f, 0),
		bow = new Curve(0, 0, 0.12f, -22, 0.145f, -21, 0.25f, 15, 0.3f, 13, 0.54f, -11, 0.76f, 4, 0.94f, 0),
		lean = new Curve(0, 0, 0.13f, -7, 0.25f, 5, 0.3f, 5, 0.58f, -5, 0.8f, 2, 0.95f, 0),
		along = new Curve(0, 1, 0.12f, 0.93f, 0.2f, 1.07f, 0.25f, 0.98f, 0.275f, 0.93f, 0.33f, 1.02f, 0.4f, 1),
		white = new Curve(0, 0, 0.04f, 0.8f, 0.07f, 0.89f, 0.13f, 1, 0.5f, 1, 0.62f, 0.87f, 0.76f, 0),
		swell = new Curve(0.1f, 1, 0.2f, 1.06f, 0.32f, 1.06f, 0.5f, 1),
		lids = new Curve(0, 1, 0.08f, 0.25f, 0.4f, 0.25f, 0.55f, 0.45f, 0.76f, 0.5f, 0.96f, 1),
		mane = new Curve(0.12f, 0, 0.16f, 0.75f, 0.24f, 1, 0.34f, 1, 0.62f, 0), maneLong = new Curve(0.12f, 0.7f, 0.25f, 1.25f, 0.3f, 1.3f, 0.42f, 1, 0.6f, 0.8f),
		// the beard: how long, pulled up by how many px, and bent to the back by how many degrees
		tall = new Curve(0, 1, 0.1f, 0.3f, 0.14f, 0.35f, 0.24f, 1.4f, 0.32f, 1.2f, 0.46f, 1, 0.9f, 1), pull = new Curve(0, 0, 0.1f, 3, 0.14f, 3, 0.23f, 1.8f, 0.3f, 1.5f, 0.42f, 0),
		trail = new Curve(0, 0, 0.1f, -14, 0.24f, 72, 0.29f, 76, 0.42f, -42, 0.53f, 22, 0.63f, -13, 0.72f, 6, 0.8f, -2, 0.86f, 0),
		later = new Curve(0.24f, 0, 0.5f, 1), rattle = new Curve(0.36f, 0, 0.46f, 1, 0.9f, 0),
		chip = new Curve(0.235f, 0, 0.27f, 1, 0.45f, 0.9f, 0.6f, 0), circling = new Curve(0, 1, 0.13f, 0, 0.66f, 0, 0.98f, 1), mine = new Curve(0, 0, 0.14f, 1, 0.7f, 1, 1, 0),
		puff = new Curve(0.7f, 0, 0.79f, 0.75f, 0.86f, 0.7f, 0.98f, 0);

	static readonly string[] ice = { "ice0", "ice1", "ice2", "ice3", "ice4", "ice5", "ice6", "ice7", "ice8", "ice9", "ice10", "ice11", "ice12", "ice13" },
		inner = { "in0", "in1", "in2", "in3", "in4", "in5", "in6" }, shards = { "shard0", "shard1", "shard2", "shard3", "shard4", "shard5" };

	public override void Pose(Poser p, float t) {
		float own = mine.At(t), idle = 1 - own * 0.7f;
		ref var ball = ref p["ball"];
		// less of the idle's bowing and turning, so that the blow goes where it should
		ball.X *= idle; ball.Y *= idle; ball.Yaw *= idle; ball.Pitch *= idle; ball.Roll *= idle;
		float since = t - Hit, shiver = since > 0 ? Wave.Free(since, 21) * (float)Math.Exp(-since * 15) : 0;
		ball.Move(shiver * 0.9f, up.At(t), ahead.At(t)); ball.Turn(lean.At(t) * 0.6f, bow.At(t), lean.At(t) + shiver * 3.5f);
		float l = along.At(t), w = 1 / (float)Math.Sqrt(l); ball.Size(w, w, l);

		ref var hot = ref p["hot"]; hot.Show = white.At(t); hot.Size(swell.At(t));
		ref var back = ref p["mane"]; back.Show = mane.At(t); back.Size(1, 1, maneLong.At(t)); back.Roll += shiver * 5;
		Lid(ref p["eyeR"], lids.At(t)); Lid(ref p["eyeL"], lids.At(t - 0.02f));
		p["maw"].Show *= 1 - own;
		ref var breath = ref p["breath2"]; breath.Show *= 1 - own;
		float cloud = puff.At(t); if (cloud > breath.Show) { breath.Show = cloud; breath.Z = -1 + (t - 0.7f) * 32; breath.Y = (0.7f - t) * 5; }

		for (int i = 0; i < 14; i++) Beard(p, ice[i], (i + 0.5f) * 360 / 14, t, i * 5 % 14 / 14f, 1);
		for (int i = 0; i < 7; i++) Beard(p, inner[i], i * 360 / 7f, t, i * 3 % 7 / 7f, 0.8f);
		Beard(p, "drip", 0, t, 0.5f, 0.8f);

		// the splinters that circle it in the idle melt away; others burst off where it strikes, and fall
		float fly = t - 0.235f, here = circling.At(t); bool burst = fly > 0 && t < 0.63f;
		for (int i = 0; i < 6; i++) {
			ref var s = ref p[shards[i]];
			s.Show *= here; if (!burst) continue;
			// the two in front start beside the face, not before it
			s.X = i == 0 ? 4 + 14 * fly : i == 5 ? -4 - 18 * fly : (i % 2 * 2 - 1) * 9 * fly;
			s.Y = (30 + i * 5 % 4 * 9) * fly - 170 * fly * fly; s.Z = (18 + i * 5 % 3 * 6) * fly;
			s.Yaw = 0; s.Pitch = 300 * fly; s.Roll = (i % 2 * 2 - 1) * 420 * fly;
			s.Show = chip.At(t - i * 2 % 3 * 0.012f);
		}
	}

	/// Closes an eye to this height, if the idle has not closed it further.
	static void Lid(ref Joint eye, float lid) { if (lid < eye.SY) { eye.SY = lid; eye.Y = (lid - 1) * 1.2f; eye.Z += (1 - lid) * 0.5f; } }

	/// An icicle that stands at this angle round the ball; order 0..1: when its turn comes to swing and rattle.
	static void Beard(Poser p, string name, float angle, float t, float order, float much) {
		float mine = t - later.At(t) * order * 0.12f, bend = trail.At(mine) * much;
		if (bend < 0) bend *= 1 - 0.55f * Math.Max(0, Sculptor.Cos(angle)); // those at the chin do not swing up before the face
		float s = Sculptor.Sin(bend);
		ref var j = ref p[name];
		j.Size(1, tall.At(t), 1); j.Y += pull.At(t);
		float shake = rattle.At(t) * 7 * Wave.Free(t, 9 + order * 4, order * 3);
		j.Turn(0, (float)(Math.Atan2(Sculptor.Cos(angle) * s, Sculptor.Cos(bend)) * 180 / Math.PI), -(float)(Math.Asin(Sculptor.Sin(angle) * s) * 180 / Math.PI) + shake);
	}
}
}
