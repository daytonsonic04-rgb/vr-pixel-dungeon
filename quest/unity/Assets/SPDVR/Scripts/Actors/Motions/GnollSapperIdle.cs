// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: frames 0 0 0 1 0 0 1 1 at 2 fps, 4 s: stands stooped with hanging arms; lifts its snout by a pixel and opens the mouth a little, once for
/// half a second (1.5 to 2 s) and once for a whole second (3 to 4 s): it sniffs the air, or yaps. Nothing else moves.
/// Here: a heavy miner at rest. Feet planted, it breathes deeply (every 2 s) and leans slowly from one leg to the other (every 4 s); big arms, claws and
/// satchel come after. 1.3 s: the ears prick; 1.5 to 2 s: the snout goes up for a short sniff, two small nods, jaw a crack open. 2.75 s: it ducks a little,
/// then 3 to 3.9 s: snout high and a little to the side of the satchel, two yaps, short and long, with the mane on end, the tail flicks and the stones hop. Then it sinks back into its stoop, just
/// about at the seam of the loop. It blinks at 0.75 and 2.45 s.
sealed class GnollSapperIdle : Motion {
	public GnollSapperIdle() { Length = 4; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 2; }

	// The act runs from 1 s to 5 s, as the last snout sinks after the seam.
	static readonly Curve snout = new Curve(1.2f, 0, 1.38f, 4, 1.56f, -19, 1.66f, -14, 1.76f, -20, 1.85f, -15, 1.94f, -18, 2.25f, 2, 2.5f, 0,
		2.82f, 6, 3.06f, -24, 3.16f, -28, 3.32f, -18, 3.5f, -31, 3.66f, -25, 3.82f, -26, 4.14f, 4, 4.4f, 0);
	static readonly Curve jaw = new Curve(1.45f, 0, 1.6f, 9, 1.7f, 5, 1.8f, 10, 2.08f, 0, 2.98f, 0, 3.12f, 26, 3.28f, 2, 3.35f, 2, 3.48f, 33, 3.68f, 24, 3.85f, 12, 4.05f, 0);
	static readonly Curve look = new Curve(1.35f, 0, 1.6f, 5, 1.95f, 5, 2.3f, 0, 2.85f, 2, 3.2f, -15, 3.8f, -17, 4.3f, 0);
	static readonly Curve ears = new Curve(1.15f, 0, 1.3f, 16, 1.9f, 12, 2.3f, 0, 2.7f, 12, 3.0f, 8, 3.16f, -20, 3.32f, -6, 3.48f, -24, 3.8f, -8, 4.3f, 0);
	static readonly Curve bristle = new Curve(1.5f, 0, 1.75f, 0.25f, 2.2f, 0, 2.9f, 0, 3.18f, 0.8f, 3.34f, 0.6f, 3.54f, 1, 3.9f, 0.6f, 4.6f, 0);
	static readonly Curve flick = new Curve(2.95f, 0, 3.15f, 24, 3.33f, -26, 3.52f, 30, 3.72f, -16, 3.95f, 8, 4.25f, 0);
	static readonly Curve hop = new Curve(3.1f, 0, 3.2f, 0.45f, 3.32f, 0, 3.48f, 0, 3.6f, 0.7f, 3.74f, 0, 3.8f, 0.15f, 3.87f, 0);
	static readonly Curve chest = new Curve(1.35f, 0, 1.65f, -2, 2.2f, 0, 2.8f, 2.5f, 3.15f, -4, 3.34f, -2.5f, 3.52f, -5, 3.9f, -3, 4.5f, 0);
	static readonly Curve blink = new Curve(2.38f, 0, 2.43f, 1, 2.49f, 1, 2.56f, 0, 4.68f, 0, 4.73f, 1, 4.79f, 1, 4.86f, 0);

	public override void Pose(Poser p, float t) {
		float u = t < 1 ? t + Length : t;
		float breath = Wave.Of(t, Length, 2, -0.55f), late = Wave.Of(t, Length, 2, -0.66f); // fullest at 1.6 and 3.6 s
		float lean = Wave.Of(t, Length, 1, 0.05f), after = Wave.Of(t, Length, 1, -0.06f); // > 0: on the leg at +x
		float up = chest.At(u), drag = chest.At(u - 0.1f);

		p["body"].Move(lean * 0.95f, breath * 0.15f - 0.25f - 0.15f * lean * lean, 0);
		p["torso"].Turn(after * 2.5f, -breath * 2.6f + up, lean * 2.8f);
		p["torso"].Move(0, breath * 0.2f, 0);

		// the arms hang: they give back what the trunk turns, late, and the shoulders rise with the breath
		p["armR"].Move(0.15f * late, 0.3f * late + 0.3f + 0.08f * drag + 0.35f * lean, 0); p["armL"].Move(-0.15f * late, 0.3f * late + 0.3f + 0.08f * drag - 0.65f * lean, 0);
		p["armR"].Turn(0, late * 4 - drag + after * 4, -2 - late * 2 - after * 2);
		p["armL"].Turn(0, late * 4 - drag - after * 5, 2 + late * 2 - after * 3);
		p["foreR"].Turn(0, -14 - after * 7 + drag * 1.5f); p["foreL"].Turn(0, -20 + Wave.Of(t, Length, 1, 0) * 8 + drag * 1.2f);
		p["handR"].Turn(0, Wave.Of(t, Length, 1, 0.45f) * 9); p["handL"].Turn(0, Wave.Of(t, Length, 1, 0.02f) * 9);
		p["fingersR"].Turn(0, 2 + Wave.Of(t, Length, 1, 0.45f) * 22); p["fingersL"].Turn(0, 2 + Wave.Of(t, Length, 1, 0.87f) * 22);

		// the head keeps level while the trunk breathes
		p["head"].Turn(look.At(u) - after * 2, snout.At(u) + breath * 1.6f - up * 0.6f, -lean * 2.1f + look.At(u - 0.06f) * 0.45f);
		p["jaw"].Turn(0, jaw.At(u));
		float shut = blink.At(u); // the lids come down from the brows
		if (shut > 0.1f) { p["lids"].Show = 1; p["lids"].Size(1, shut, 1); p["lids"].Move(0, 0.9f * (1 - shut), 0); }
		float ear = ears.At(u);
		p["earR"].Turn(0, ear, 0); p["earL"].Turn(0, ears.At(u - 0.05f), 0);

		p["crest1"].Turn(0, bristle.At(u) * 22 + late * 2); p["crest2"].Turn(0, bristle.At(u - 0.04f) * 22 + late * 2); p["crest3"].Turn(0, bristle.At(u - 0.08f) * 18 + late * 2);
		p["mane1"].Turn(0, bristle.At(u - 0.1f) * -20 + late * 3); p["mane2"].Turn(0, bristle.At(u - 0.14f) * -22 + late * 3); p["mane3"].Turn(0, bristle.At(u - 0.18f) * -22 + late * 3);

		p["tail1"].Turn(Wave.Of(t, Length, 1, -0.15f) * 9 + flick.At(u) * 0.45f, late * 3 + bristle.At(u) * 12);
		p["tail2"].Turn(Wave.Of(t, Length, 1, -0.27f) * 12 + flick.At(u - 0.07f), late * 4 + bristle.At(u - 0.07f) * 14);

		p["satchel"].Turn(0, -3 - Wave.Of(t, Length, 1, -0.12f) * 3 + drag * 1.2f, Wave.Of(t, Length, 1, -0.17f) * -7);
		p["stone1"].Move(0, hop.At(u), 0); p["stone1"].Turn(0, 0, hop.At(u) * 20);
		p["stone2"].Move(0, hop.At(u - 0.06f) * 0.6f, 0);

		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
	}
}
}
