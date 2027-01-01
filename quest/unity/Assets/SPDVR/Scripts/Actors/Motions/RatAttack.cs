// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// A bite: presses itself down on its haunches with the head drawn in and the ears flat, shoots forwards with a long neck and the red jaws wide open,
/// snaps them shut at the furthest point, worries the bite with two tiny shakes of the head, draws back past upright and sits; the tail whips up behind and lies down last.
/// The force runs hips, torso, head, jaws, each a little later than the one before. Hind feet stay planted, the paws clutch forwards a little out of step.
/// Original, frames 2 3 4 5 (0) at 15 fps: duck, bite with the red mouth open, mouth shut with the head still ahead, drawing back. Hind feet and paws stay.
/// Hit: the albino's damage falls after four frames, 0.27 s, that of the others one frame later; so the teeth stay in until 0.34 s.
sealed class RatAttack : Motion {
	public RatAttack() { Length = 0.9f; Hit = 0.27f; Frames = new[] { 2, 3, 4, 5, 0 }; Fps = 15; }

	static readonly Curve
		ahead = new Curve(0, 0, 0.11f, -1.7f, 0.22f, 2.5f, 0.34f, 2.2f, 0.56f, -0.6f, 0.76f, 0.1f, 0.9f, 0),
		rise = new Curve(0, 0, 0.11f, 0, 0.22f, 0.8f, 0.34f, 0.7f, 0.5f, 0, 0.9f, 0),
		rump = new Curve(0, 1, 0.11f, 0.8f, 0.21f, 1.05f, 0.34f, 1, 0.52f, 0.91f, 0.68f, 1.02f, 0.9f, 1),
		sink = new Curve(0, 0, 0.11f, -1.3f, 0.22f, 0.3f, 0.34f, 0, 0.52f, -0.6f, 0.68f, 0.1f, 0.9f, 0),
		bow = new Curve(0, 0, 0.11f, -12, 0.255f, 37, 0.35f, 32, 0.58f, -8, 0.77f, 2, 0.9f, 0),
		neck = new Curve(0, 0, 0.12f, -1.1f, 0.265f, 2.5f, 0.35f, 1.9f, 0.56f, -0.4f, 0.75f, 0, 0.9f, 0),
		nod = new Curve(0, 0, 0.11f, 14, 0.2f, -34, 0.27f, -36, 0.35f, -32, 0.6f, 7, 0.78f, -2, 0.9f, 0),
		jaw = new Curve(0, 0, 0.1f, 4, 0.2f, 50, 0.238f, 48, 0.27f, 3, 0.34f, 5, 0.42f, 12, 0.52f, 0, 0.9f, 0),
		teeth = new Curve(0, 0, 0.1f, 0, 0.15f, 1, 0.4f, 1, 0.47f, 0, 0.9f, 0),
		shake = new Curve(0, 0, 0.27f, 0, 0.295f, 9, 0.33f, -9, 0.365f, 5, 0.41f, 0, 0.9f, 0),
		ears = new Curve(0, 0, 0.1f, -38, 0.36f, -32, 0.54f, 12, 0.67f, -5, 0.79f, 0, 0.9f, 0),
		pawR = new Curve(0, 0, 0.11f, 5, 0.24f, -58, 0.34f, -52, 0.56f, 5, 0.74f, 0, 0.9f, 0),
		pawL = new Curve(0, 0, 0.13f, 6, 0.27f, -48, 0.37f, -46, 0.61f, 4, 0.8f, 0, 0.9f, 0),
		lift = new Curve(0, 0, 0.1f, 3, 0.24f, -1, 0.45f, 24, 0.67f, 0, 0.9f, 0),
		whip = new Curve(0, 0, 0.12f, -5, 0.3f, 6, 0.44f, 20, 0.6f, -12, 0.76f, 0, 0.9f, 0),
		sniff = new Curve(0, 0, 0.66f, 0, 0.7f, 0.35f, 0.74f, -0.1f, 0.78f, 0.25f, 0.83f, 0, 0.9f, 0);

	public override void Pose(Poser p, float t) {
		float side = p.Seed < 0.5f ? -1 : 1, b = bow.At(t), z = ahead.At(t), n = neck.At(t);
		p["hips"].Move(0, rise.At(t), z); p["tail1"].Y -= rise.At(t); // the tail stays on the floor
		p["rump"].Squash(rump.At(t));
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");

		p["torso"].Y += sink.At(t); p["torso"].Turn(0, b);
		// the neck grows along the line of the blow, not along the bowed back
		p["head"].Move(0, n * Sculptor.Sin(b), n * Sculptor.Cos(b));
		float s = shake.At(t) * side;
		p["head"].Turn(s, nod.At(t), s * 0.8f);
		p["jaw"].Pitch += jaw.At(t);
		p["teeth"].Show = teeth.At(t);
		float e = ears.At(t), e2 = ears.At(t - 0.03f);
		p["earR"].Turn(0, e, -e * 0.3f); p["earL"].Turn(0, e2, e2 * 0.3f);
		float q = sniff.At(t); p["nose"].Move(0, q, -q * 0.5f);

		float r = pawR.At(t), l = pawL.At(t); // reaching out, they part to leave room for the jaws
		p["armR"].Turn(-r * 0.4f, r); p["foreR"].Turn(0, r * 0.35f); p["handR"].Turn(0, -r * 0.5f);
		p["armL"].Turn(-l * 0.4f, l); p["foreL"].Turn(0, l * 0.35f); p["handL"].Turn(0, -l * 0.5f);

		// root first, tip last
		Tail(ref p["tail1"], t, 0.6f, side); Tail(ref p["tail2"], t - 0.035f, 0.8f, side);
		Tail(ref p["tail3"], t - 0.07f, 1, side); Tail(ref p["tail4"], t - 0.105f, 1.2f, side);
	}
	static void Tail(ref Joint j, float t, float much, float side) => j.Turn(whip.At(t) * much * side, lift.At(t) * much);
}
}
