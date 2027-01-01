// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// From afar. The original shows its one picture for 0.04 s, then a bolt of poison leaves it. Here a rooted cannon that spits a spore:
/// 0 to 0.045 s: loads: the crown swells with air, the cap tips back, the muzzle draws in, the lips pucker, the throat lights up.
/// 0.045 to 0.08 s: clenches: the crown is pressed flat and the brim bulges, the cap nods down to aim, the muzzle shoots out, the lips burst
/// open round the spore. At 0.08 s it leaves, straight ahead, and is soon gone: the game's own bolt flies on. Two small puffs dawdle after it and sink.
/// Then the recoil: the muzzle is knocked in, the cap thrown back, the stem bends after it from the top down, the front roots are tugged up,
/// and the jolt runs through the warts from front to back. It nods forwards past rest, the lips smack shut, and the heavy cap wobbles out on
/// its thin stem. It stays upright all the time, unlike in the close blow, where the cap itself comes down.
sealed class FungalSentryZap : Motion {
	public FungalSentryZap() { Length = 0.9f; Hit = 0.08f; Frames = new[] { 0 }; Fps = 24; }

	static readonly Curve
		cap = new Curve(0, 0, 0.045f, -7, 0.08f, 6, 0.09f, 6, 0.18f, -15, 0.23f, -14, 0.4f, 5.5f, 0.56f, -3.4f, 0.72f, 1.5f, 0.9f, 0),
		upper = new Curve(0, 0, 0.05f, -3, 0.085f, 4, 0.2f, -9, 0.25f, -8.5f, 0.43f, 3.5f, 0.6f, -2, 0.76f, 0.7f, 0.9f, 0),
		lower = new Curve(0, 0, 0.055f, -1.5f, 0.09f, 2.5f, 0.22f, -5, 0.27f, -4.6f, 0.48f, 1.6f, 0.9f, 0),
		lean = new Curve(0, 0, 0.1f, 0, 0.25f, 3.5f, 0.43f, -3.6f, 0.6f, 2.4f, 0.76f, -1, 0.9f, 0),
		wide = new Curve(0, 1, 0.045f, 1.09f, 0.08f, 1.03f, 0.2f, 1, 0.34f, 1.045f, 0.5f, 0.99f, 0.66f, 1.015f, 0.9f, 1),
		tall = new Curve(0, 1, 0.045f, 1.16f, 0.08f, 0.84f, 0.1f, 0.85f, 0.2f, 1.1f, 0.34f, 0.93f, 0.49f, 1.06f, 0.64f, 0.965f, 0.78f, 1.01f, 0.9f, 1),
		flare = new Curve(0, 1, 0.045f, 0.98f, 0.085f, 1.08f, 0.2f, 1.02f, 0.28f, 0.98f, 0.44f, 1.05f, 0.6f, 0.99f, 0.9f, 1),
		flap = new Curve(0, 0, 0.1f, 0, 0.2f, 3.5f, 0.28f, 2, 0.46f, -3, 0.62f, 1.5f, 0.9f, 0),
		barrel = new Curve(0, 0, 0.045f, -0.3f, 0.08f, 3.2f, 0.095f, 3, 0.16f, -1.2f, 0.22f, -1.1f, 0.42f, 0.9f, 0.5f, 1, 0.58f, -0.4f, 0.72f, 0),
		mouth = new Curve(0, 1, 0.045f, 0.75f, 0.08f, 1.27f, 0.12f, 1.25f, 0.34f, 1.1f, 0.5f, 0.8f, 0.58f, 1.07f, 0.72f, 1),
		peel = new Curve(0, 0, 0.045f, -0.3f, 0.08f, 1, 0.13f, 0.9f, 0.34f, 0.4f, 0.5f, -0.3f, 0.62f, 0),
		light = new Curve(0, 0, 0.03f, 0.8f, 0.08f, 1.05f, 0.14f, 0.9f, 0.45f, 0),
		jolt = new Curve(0, 0, 0.05f, 1, 0.12f, -0.45f, 0.2f, 0.25f, 0.3f, 0),
		tug = new Curve(0, 0, 0.1f, 0, 0.2f, -8, 0.27f, -6, 0.4f, 1, 0.55f, 0),
		sporeShow = new Curve(0, 0, 0.05f, 0, 0.07f, 1, 0.11f, 1, 0.155f, 0), sporeWay = new Curve(0, -1.5f, 0.055f, -1.5f, 0.08f, 0.6f, 0.155f, 7),
		puffShow = new Curve(0, 0, 0.02f, 1, 0.1f, 1.15f, 0.22f, 0), puffWay = new Curve(0, 0, 0.1f, 4, 0.22f, 6.2f), puffSink = new Curve(0, 0, 0.08f, 0.3f, 0.22f, -2.6f);

	static readonly string[] lips = { "lip0", "lip1", "lip2", "lip3", "lip4", "lip5", "lip6", "lip7" };
	static readonly string[] warts = { "wart0", "wart1", "wart2", "wart3", "wart4", "wart5", "wart6", "wart7", "wart8" };
	/// When the jolt gets to each wart, from front to back.
	static readonly float[] late = { 0.1f, 0.115f, 0.14f, 0.17f, 0.2f, 0.185f, 0.24f, 0.26f, 0.285f };

	public override void Pose(Poser p, float t) {
		float side = p.Seed < 0.5f ? 1 : -1;
		float c = cap.At(t), u = upper.At(t), l = lower.At(t), r = lean.At(t) * side;
		p["stem"].Turn(0, l, r * 0.5f);
		p["stem2"].Turn(0, u, r * 0.7f);
		p["cap"].Turn(r * 0.8f, c, r);
		p["crown"].Size(wide.At(t), tall.At(t), 1 + (wide.At(t) - 1) * 0.5f); // less to the front, or it would swallow the lips
		p["brim"].Size(flare.At(t), 1, flare.At(t)); p["brim"].Pitch += flap.At(t);

		float z = barrel.At(t), m = mouth.At(t), o = peel.At(t);
		p["muzzle"].Z += z;
		p["lips"].Size(m, m, 1); p["lips"].Z += Math.Max(0, 1 - m) * 3; // a pucker pouts
		for (int i = 0; i < 8; i++) {
			float k = i % 3 == 0 ? 1 : 0.8f;
			p[lips[i]].Y += o * 0.35f * k; p[lips[i]].Pitch -= o * 24 * k;
		}
		p["glow"].Show = light.At(t); p["glow"].Z += 0.9f * Math.Min(1, light.At(t)) - Math.Min(0, barrel.At(t)) * 0.7f; // in front of the floor of the hole

		for (int i = 0; i < warts.Length; i++) {
			float j = jolt.At(t - late[i]);
			ref var w = ref p[warts[i]]; w.Z += 0.7f * j; w.Size(1 + 0.22f * j);
		}
		float pull = tug.At(t);
		p["root0"].Pitch += pull; p["root4"].Pitch += tug.At(t - 0.015f) * 0.8f; p["root1"].Pitch += pull * 0.35f; p["root3"].Pitch += pull * 0.3f;

		// what has left the mouth flies straight on, however the cap is thrown about
		Fly(ref p["spore"], sporeShow.At(t), sporeWay.At(t), 0, z, c + u + l);
		Fly(ref p["puff0"], puffShow.At(t - 0.09f), puffWay.At(t - 0.09f), puffSink.At(t - 0.09f), z, c + u + l);
		p["puff0"].X += puffWay.At(t - 0.09f) * 0.22f; p["puff1"].X -= puffWay.At(t - 0.125f) * 0.3f;
		Fly(ref p["puff1"], puffShow.At(t - 0.125f) * 0.95f, puffWay.At(t - 0.125f) * 0.75f, puffSink.At(t - 0.125f) * 1.2f, z, c + u + l);
	}

	static void Fly(ref Joint j, float show, float way, float rise, float barrel, float pitch) {
		j.Show = Math.Max(0, show);
		if (show <= 0) return;
		const float mouth = 10; // px from the middle of the cap
		float out2 = Math.Min(1, Math.Max(0, way) / 3), a = pitch * (float)Math.PI / 180 * out2;
		float ahead = mouth + way + 3.2f * out2;
		j.Z += way + (3.2f - barrel) * out2; j.Y += rise + ahead * (float)Math.Sin(a);
	}
}
}
