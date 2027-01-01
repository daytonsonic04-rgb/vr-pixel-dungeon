// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: frames 0 1 at 4 fps. Arms level in front, pillar legs still; the trunk with arms and hood sinks by a pixel and comes up, and the yellow signs on the chest change places.
/// Here: a slow heavy machine of stone, 4 s. The trunk drops between its pillars with a small bounce, rests there and is heaved up again more slowly, its weight on the L pillar, which gives.
/// The beams follow late, R before L: the fists dip, swing past level and settle. Then the weight grinds over to the R pillar and it does its one small act: the hood is lifted out of its seat and turns aside in two jerks,
/// the trunk a little with it, the shoulders making room for its corners, and stops, looking; meanwhile the L fist is lifted slowly and falls back, which shakes the whole trunk. In two jerks the hood returns and drops into its seat.
/// All the time a light steps down the strip of signs, one sign at a time; behind it the signs are those of the other frame: once a second there and back.
sealed class GolemIdle : Motion {
	public GolemIdle() { Length = 4; Frames = new[] { 0, 1 }; Fps = 4; }

	static readonly Curve
		sink = new Curve(0, 0, 0.1f, 0.1f, 0.42f, -1.5f, 0.55f, -1.2f, 0.68f, -1.35f, 0.95f, -1.35f, 1.75f, 0.1f, 2, 0, 2.5f, -0.25f, 2.98f, -0.1f, 3.07f, -0.8f, 3.2f, -0.45f, 3.32f, -0.6f, 3.85f, 0, 4, 0),
		side = new Curve(0, 0, 0.5f, -0.65f, 1.3f, -0.6f, 2.1f, 0.65f, 3.1f, 0.65f, 4, 0),
		bow = new Curve(0, 0, 0.45f, 3, 0.95f, 2.5f, 1.8f, -2, 2.3f, -1, 2.9f, -2, 3.1f, 2.5f, 3.4f, 0.5f, 4, 0),
		dipR = new Curve(0, 0, 0.22f, -2.5f, 0.58f, 8, 0.78f, 5, 1.1f, 6, 1.95f, -3, 2.4f, 0.5f, 3.05f, 1.5f, 3.2f, 4, 3.5f, 0, 4, 0),
		dipL = new Curve(0, 0, 0.32f, -2.5f, 0.72f, 9, 0.95f, 5.5f, 1.3f, 6.5f, 2.1f, -2, 2.25f, 0, 2.75f, -24, 2.88f, -24, 3.07f, 5, 3.2f, -2, 3.36f, 1.5f, 3.6f, 0, 4, 0),
		hood = new Curve(0, 0, 1.95f, 0, 2.09f, 18, 2.15f, 16, 2.38f, 16, 2.52f, 37, 2.6f, 34, 3.28f, 34, 3.41f, 15, 3.47f, 17, 3.6f, 17, 3.75f, -1.5f, 3.84f, 0, 4, 0),
		rise = new Curve(0, 0, 1.7f, 0, 1.95f, 1.2f, 3.02f, 1.2f, 3.1f, 0.9f, 3.2f, 1.2f, 3.74f, 1.1f, 3.9f, 0, 4, 0),
		nod = new Curve(0, 0, 0.3f, -1.5f, 0.6f, 5, 0.85f, 3, 1.2f, 3.5f, 1.9f, 0, 2.5f, 3, 3.02f, 3, 3.15f, 6, 3.4f, 2, 4, 0);

	static readonly string[] amber = Names("amber"), gold = Names("gold"), dim = Names("out");
	static string[] Names(string kind) { var n = new string[7]; for (int i = 0; i < 7; i++) n[i] = kind + (i + 1); return n; }
	const string First = "ag-a-g-", Second = "-g-g-a-";

	public override void Pose(Poser p, float t) {
		float down = sink.At(t), x = side.At(t), yaw = hood.At(t), room = System.Math.Abs(yaw) / 34;

		p["hips"].Move(x, down * 0.9f, 0);
		p["hips"].Turn(0, bow.At(t) * 0.4f, x * 2);
		p["torso"].Move(0, down * 0.1f, 0);
		p["torso"].Turn(yaw * 0.2f, bow.At(t) * 0.6f, x * 1.5f);
		p["head"].Move(0, rise.At(t), 0);
		p["head"].Turn(yaw * 0.9f, nod.At(t), -x * 3);

		// the pillars: the loaded one gives, both lean a little with the trunk
		Pillar(p, "shinR", "legR", x, down); Pillar(p, "shinL", "legL", -x, down);
		p["shinR"].Roll += x * 3; p["legR"].Roll += x * 3; p["shinL"].Roll += x * 3; p["legL"].Roll += x * 3;

		float r = dipR.At(t), l = dipL.At(t);
		p["shoulderR"].Move(room * 1.1f, -r * 0.05f, 0); p["shoulderL"].Move(-room * 1.1f, -System.Math.Max(l, -8) * 0.05f, 0);
		p["armR"].Turn(0, r * 0.7f); p["foreR"].Turn(0, r * 0.3f);
		p["armL"].Turn(-room * 6, l * 0.65f); p["foreL"].Turn(0, l * 0.35f);

		// the signs: twice a second a light runs down and leaves the other pattern behind it
		for (int i = 0; i < 7; i++) {
			float late = (t - i * 0.07f + Length) % 1;
			char c = late < 0.07f || late >= 0.5f && late < 0.57f ? 'g' : late < 0.5f ? First[i] : Second[i];
			p[(c == 'a' ? amber : c == 'g' ? gold : dim)[i]].Show = 1;
		}
	}

	static void Pillar(Poser p, string shin, string leg, float load, float down) {
		p[shin].Size(1, 1 - System.Math.Max(0, load) * 0.07f + down * 0.025f, 1);
	}
}
}
