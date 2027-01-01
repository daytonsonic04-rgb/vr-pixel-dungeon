// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original, alike for all heroes (0 0 0 1 0 0 1 1 at 1 fps, 8 s): he stands with both arms a little out from the body and looks to one side for
/// three seconds, then head and body are turned to the other side for a second, back for two seconds, and over there again for two. Arms and legs stay
/// where they are; nothing breathes or steps.
/// Here: Broad and sure of himself, a big barrel chest. Slow deep breaths: the torso rises and leans back 3 degrees, shoulder plates, arms and beard lift
/// with it and sink a little later. The weight goes over to one hip and back with planted feet. At 1.6 s he blinks and the whole chest turns from the one
/// side to the other, as in the second frame, while the face stays with the player (Poser.FaceAhead leaves only a hint of its turn): chin up, he sizes
/// him up for a second. Then his own small act: he rolls the shoulders up, back and down and clenches the fist of armL before the belly, once; the beard
/// juts out with a snort, and he settles. Crest, tufts and nape follow the head late; the flames on his shoulders lick all the time by p.Time.
sealed class WarriorIdle : Motion {
	public WarriorIdle() { Length = 4.4f; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 1; }

	// out is slower than in; the second breath is the big one that goes with the shoulders and ends in the snort
	static readonly Curve breath = new Curve(0, 0, 0.85f, 1, 1.05f, 0.97f, 2.1f, 0, 2.4f, 0, 3.05f, 1.35f, 3.25f, 1.3f, 3.5f, 0.1f, 3.75f, -0.15f, 4.4f, 0),
		hip = new Curve(0, -0.5f, 0.35f, -0.55f, 1.3f, 0.95f, 2.5f, 1, 3.3f, -0.3f, 3.9f, -0.6f, 4.4f, -0.5f),
		look = new Curve(0, -0.34f, 1.4f, -0.4f, 1.58f, -0.5f, 1.9f, 1.04f, 2.1f, 1, 2.65f, 0.97f, 2.98f, -0.05f, 3.6f, 0, 4.05f, -0.36f, 4.4f, -0.34f),
		nod = new Curve(0, 0, 1.55f, 0, 1.75f, 6, 2, -7, 2.5f, -6, 2.8f, 4, 3.15f, -8, 3.34f, 9, 3.6f, 3, 3.85f, -1, 4.4f, 0),
		shrug = new Curve(0, 0, 2.55f, 0, 2.95f, 1, 3.15f, 0.55f, 3.4f, -0.3f, 3.9f, 0.05f, 4.4f, 0), back = new Curve(0, 0, 2.5f, 0, 2.75f, -0.6f, 3.15f, 1, 3.45f, 0.6f, 4, 0, 4.4f, 0),
		fist = new Curve(0, 0, 2.5f, 0, 2.62f, -0.08f, 3, 1.05f, 3.15f, 1, 3.5f, 1, 3.95f, -0.1f, 4.2f, 0.03f, 4.4f, 0), clench = new Curve(0, 0, 3, 0, 3.1f, -0.5f, 3.24f, 1, 3.48f, 0.9f, 3.7f, 0, 4.4f, 0),
		snort = new Curve(0, 0, 3.1f, 0, 3.22f, -0.3f, 3.36f, 1, 3.52f, 0.45f, 3.62f, 0.6f, 3.95f, -0.12f, 4.4f, 0), blink = new Curve(0, 0, 1.56f, 0, 1.6f, 1, 1.68f, 1, 1.74f, 0, 4.4f, 0);

	float Late(Curve c, float t, float by) { t -= by; return c.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		float b = breath.At(t), b1 = Late(breath, t, 0.12f), b2 = Late(breath, t, 0.22f), h = hip.At(t), h1 = Late(hip, t, 0.14f), l = look.At(t), l1 = Late(look, t, 0.1f), l2 = Late(look, t, 0.2f), n = nod.At(t),
			sR = Late(shrug, t, 0.05f), sL = shrug.At(t), kR = Late(back, t, 0.05f), kL = back.At(t), f = fist.At(t), f1 = Late(fist, t, 0.07f), c = clench.At(t), sn = snort.At(t);

		// the weight on one hip and the other, on feet that stay
		p["body"].Move(h * 0.75f, -0.12f - Math.Abs(h) * 0.12f, 0);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		p["torso"].Turn(l1 * 15 + f * 10, -3 * b + sn * 5, -h1 * 3.5f); p["torso"].Move(0, 0.3f * b, 0);
		p["torso"].Size(1 + 0.025f * b, 1 + 0.03f * b, 1 + 0.06f * b);
		p["skirtF"].Turn(0, -b2 * 0.6f, 0); p["skirtB"].Turn(0, b2 * 2, h1 * 2);

		p["padR"].Move(0, 0.35f * b1 + sR * 1.1f, -kR * 0.5f); p["padR"].Turn(0, -kR * 10, b1 * 4 + sR * 8);
		p["padL"].Move(0, 0.35f * b1 + sL * 1.1f, -kL * 0.4f); p["padL"].Turn(0, -kL * 8 - f * 8, -b1 * 4 - sL * 8);
		p["armR"].Move(0, 0.25f * b1 + sR * 1, -kR * 0.5f); p["armR"].Turn(0, b2 * 3 + kR * 12, -b2 * 5 - sR * 8 + h1 * 2.5f);
		p["foreR"].Turn(0, -b2 * 5 - sR * 16); p["handR"].Turn(0, -sR * 10);
		p["armL"].Move(0, 0.25f * b1 + sL * 1, -kL * 0.3f + f * 1.3f); p["armL"].Turn(f * 60, b2 * 3 - f * 20 + kL * 6, b2 * 5 + f * 16 + sL * 8 + h1 * 2.5f);
		p["foreL"].Turn(0, -b2 * 5 - f1 * 52); p["handL"].Turn(f1 * 10, -c * 14); p["handL"].Size(1 + c * 0.12f, 1 - c * 0.06f, 1 + c * 0.1f);

		// he leans back to breathe, but his eyes stay level
		p["head"].Turn(l * 32 - f * 9, n + 2.5f * b - sn * 3, h1 * 2.5f + l * 2); p["head"].Move(0, b1 * 0.15f - sL * 0.25f, sn * 0.25f);
		p["lids"].Show = blink.At(t);
		float dy = (l2 - l) * 14, dn = Late(nod, t, 0.1f) - n;
		p["crest"].Turn(dy * 0.35f, Math.Max(-5, dn * 1.3f - b2 * 2), dy * 0.4f);
		p["tuftR"].Turn(dy * 0.4f, dn, -b2 * 3 + dn * 0.6f); p["tuftL"].Turn(dy * 0.4f, dn, b2 * 3 - dn * 0.6f);
		p["nape"].Turn(0, dn * 1.2f + b2 * 4, -dy * 0.35f);
		p["beard"].Turn(dy * 0.25f, b2 * 4 - sn * 19 + dn * 0.5f, dy * 0.2f); p["beard"].Move(0, 0, sn * 0.3f);
		p["moustache"].Turn(0, -sn * 14); p["moustache"].Move(0, sn * 0.3f, 0.15f + Math.Max(0, sn) * 1); p["moustache"].Size(1 + sn * 0.12f, 1, 1);

		Flame(p, "fireR0", 1, -1); Flame(p, "fireR1", 2, -1); Flame(p, "fireR2", 3, -1); Flame(p, "fireL0", 4, 1); Flame(p, "fireL1", 5, 1); Flame(p, "fireL2", 6, 1);
	}

	static void Flame(Poser p, string name, int which, int side) {
		float k = Wave.Flicker(p.Time, 1.5f, which + p.Seed * 7), q = Wave.Flicker(p.Time, 1.1f, which * 1.7f + 3);
		p[name].Size(1 - k * 0.15f, 1.15f + k * 0.45f, 1 - k * 0.15f); p[name].Turn(0, q * 16 - 6, side * (4 + k * 12));
	}
}
}
