// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The pylon without power. The original is one still, dark picture: it does nothing, cannot be hurt and never attacks. Here it is dead iron and glass:
/// no light, no rings, and for most of the loop hardly a movement.
///   0 - 2.3 s    It creaks under its own weight. The rod leans a little to one side and the insulator sinks on it, not evenly but sticking and then slipping by a
///                notch (at 1.1 s); its plates tip after it one by one, the lowest first, the middle one the other way.
///   2.4 - 2.9 s  It tries to start. A weak spark flickers low on the rod, three times, each a little further round; the crown twitches with each.
///   2.9 - 3.1 s  One spark answers higher up on the other side. The crown jerks up, the plates fly apart above it, a strut kicks off the foot, a bolt jumps out.
///   3.1 - 4 s    It fails. All is dark and drops back: the crown lands and rebounds once, the plates clatter round on their edges like dropped coins, each at its own
///                speed, the tip falls in last, strut and bolt knock twice. Then stillness, and the iron slowly springs back.
sealed class PylonOff : Motion {
	public PylonOff() { Length = 5; Frames = new[] { 0 }; Fps = 1; }

	const float Jerk = 2.94f, Land = 3.24f;
	static readonly Curve sink = new Curve(0, 0, 0.95f, -0.12f, 1.1f, -0.42f, 1.18f, -0.36f, 2.38f, -0.48f, 2.43f, -0.2f, 2.5f, -0.48f, 2.57f, -0.48f, 2.62f, -0.12f, 2.7f, -0.5f,
		2.74f, -0.5f, 2.8f, -0.05f, 2.88f, -0.6f, Jerk, -0.6f, 3.03f, 0.95f, 3.1f, 0.85f, Land, -0.6f, 3.34f, 0.05f, 3.45f, -0.45f, 3.53f, -0.28f, 3.62f, -0.36f, 4.1f, -0.34f, 5, 0);
	static readonly Curve lean = new Curve(0, 0, 0.95f, 0.6f, 1.1f, 1.7f, 1.2f, 1.45f, 2.9f, 1.8f, 3.03f, -1.2f, Land, 2, 3.4f, 0.9f, 3.56f, 1.5f, 4.1f, 1.3f, 5, 0);
	// how far each plate tips while it only creaks; how high it flies above the one below
	static readonly Curve tipLow = new Curve(0, 0, 1.08f, 0.3f, 1.2f, 1.8f, 2.9f, 1.8f, 3.05f, 0, 4, 0, 5, 0);
	static readonly Curve tipMid = new Curve(0, 0, 1.2f, 0.3f, 1.34f, 2.2f, 2.9f, 2, 3.05f, 0, 4, 0, 5, 0);
	static readonly Curve tipTop = new Curve(0, 0, 1.36f, 0.3f, 1.5f, 2.8f, 2.9f, 2.4f, 3.05f, 0, 4, 0, 5, 0);
	static readonly Curve flyLow = new Curve(2.96f, 0, 3.07f, 0.3f, 3.22f, 0, 3.3f, 0.12f, 3.38f, 0);
	static readonly Curve flyMid = new Curve(2.98f, 0, 3.11f, 0.5f, 3.28f, 0, 3.37f, 0.2f, 3.46f, 0);
	static readonly Curve flyTop = new Curve(3, 0, 3.15f, 1.1f, 3.34f, 0, 3.44f, 0.35f, 3.55f, 0);
	static readonly Curve flyTip = new Curve(3, 0, 3.19f, 1.3f, 3.42f, 0, 3.53f, 0.4f, 3.64f, 0);
	static readonly Curve kick = new Curve(2.78f, 0, 2.82f, -4, 2.88f, 0, 2.97f, 0, 3.05f, -20, 3.22f, 0, 3.31f, -7, 3.4f, 0, 3.45f, -2, 3.5f, 0);
	static readonly Curve bolt = new Curve(2.99f, 0, 3.08f, 1.1f, 3.28f, 0, 3.36f, 0.4f, 3.45f, 0);

	static float On(float t, float from, float to) => t >= from && t < to ? 1 : 0;

	/// A plate that runs out on its edge like a dropped coin.
	static void Clatter(ref Joint plate, float t, float start, float perSecond, float much, float way) {
		float d = t - start; if (d <= 0) return;
		float a = much * Math.Min(1, d / 0.06f) * (float)Math.Exp(-d * 4.5f), w = d * perSecond * 2 * (float)Math.PI;
		plate.Turn(0, a * (float)Math.Cos(w + way), a * (float)Math.Sin(w + way));
	}

	public override void Pose(Poser p, float t) {
		float l = lean.At(t);
		p["rod"].Turn(0, l * -0.7f, l); // to its right and back: across the view of someone who sees it from 45 degrees
		p["crown"].Move(0, sink.At(t), 0);
		p["crown"].Turn(0, l * -0.4f, l * 0.6f);

		float low = tipLow.At(t), mid = tipMid.At(t), top = tipTop.At(t);
		ref var a = ref p["plateLow"]; a.Move(0, flyLow.At(t), 0); a.Turn(0, low * -0.6f, low); Clatter(ref a, t, 3.0f, 5.5f, 3.5f, 0.4f);
		ref var b = ref p["plateMid"]; b.Move(0, flyMid.At(t), 0); b.Turn(0, mid * 0.5f, -mid); Clatter(ref b, t, 3.03f, 4.3f, 4.5f, 2.6f);
		ref var c = ref p["plateTop"]; c.Move(0, flyTop.At(t), 0); c.Turn(0, top * -0.8f, top); Clatter(ref c, t, 3.06f, 3.6f, 7, 4.4f);
		p["tip"].Move(0, flyTip.At(t), 0);

		p["strutFL"].Turn(0, kick.At(t));
		p["boltF"].Move(0, 0, bolt.At(t));

		// the sparks: there or not, never growing
		float one = On(t, 2.4f, 2.45f), two = On(t, 2.59f, 2.63f), three = On(t, 2.75f, 2.84f);
		p["spark1"].Show = one + two + three;
		p["spark1"].Turn(one * 60 + two * 25 + three * -25, 0);
		p["spark2"].Show = On(t, 2.95f, 2.99f) + On(t, 3.01f, 3.09f);
		p["spark2"].Turn(t < 3 ? -75 : -50, 0);
		p["spark1"].Size(0.8f, 1, 0.8f); p["spark2"].Size(0.75f, 1, 0.75f); // weak: they cling to the glass
	}
}
}
