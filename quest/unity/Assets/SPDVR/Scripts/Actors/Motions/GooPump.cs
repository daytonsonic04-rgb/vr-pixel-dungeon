// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 4 3 2 1 0 at 20 fps, over and over: shoots up to a narrow pillar and sags to a flat heap, four times a second. No blow: a warning.
/// A frantic pump, four beats of 0.25 s. In each the foot pulls in and the heap shoots up to a pillar (0.075 s); a swelling runs up inside it from the foot
/// to the crown, where the bubbles puff up; then it sags through rest to a flat, broad heap (0.19 s), the foot splashing wide, and springs back.
/// The beats: straight; whipping over to one side; twisted and over to the other side; straight and highest, shivering as if about to burst.
/// EVERY beat begins and ends at rest (t = 0, 0.25, 0.5, 0.75, 1): the game may start it anew with each round of the original's frames. It runs THROUGH
/// rest there without stopping, only the last beat settles. Hit is only the top of the first beat.
sealed class GooPump : Motion {
	public GooPump() { Length = 1; Hit = 0.08f; Calm = 1; Frames = new[] { 4, 3, 2, 1, 0 }; Fps = 20; }
	const float Beat = 0.25f;

	// per beat: how much taller, lean to the side (degrees, for the whole spine), bow, twist
	static readonly float[] high = { 0.65f, 0.6f, 0.6f, 0.85f }, lean = { 0, 32, -30, 0 }, bow = { 3, 5, -4, -3 }, twist = { 0, -10, 50, 0 };
	// the keys before 0 and after 0.25 are only there for the speed at the seams
	static readonly Curve up = new Curve(-0.06f, -0.24f, 0, 0, 0.075f, 1, 0.105f, 0.94f, 0.19f, -0.24f, 0.25f, 0, 0.325f, 1),
		upLast = new Curve(-0.06f, -0.24f, 0, 0, 0.075f, 1, 0.11f, 0.95f, 0.19f, -0.19f, 0.25f, 0),
		foot = new Curve(0, 0, 0.055f, -0.13f, 0.11f, -0.09f, 0.2f, 0.11f, 0.25f, 0),
		shiver = new Curve(0, 0, 0.05f, 0.3f, 0.09f, 1, 0.14f, 0.5f, 0.2f, 0);
	static readonly string[] spine = { "belly", "waist", "chest", "crown" }, rings = { "ring1", "ring2", "ring3", "ring4" },
		drips = { "drip0", "drip1", "drip2", "drip3", "drip4", "drip5", "drip6", "drip7", "drip8" }, bubbles = { "bubble0", "bubble1", "bubble2", "bubble3" };
	static readonly float[] share = { 0.07f, 0.37f, 0.33f, 0.23f }, taper = { 0.07f, 0.09f, 0.12f, 0.15f };
	// the swelling reaches one ring after the other; before it comes the ring is drawn in
	static readonly Curve[] swell = {
		new Curve(0, 0, 0.035f, 0.08f, 0.085f, 0.02f, 0.19f, 0.05f, 0.25f, 0), new Curve(0, 0, 0.025f, -0.01f, 0.07f, 0.08f, 0.12f, 0, 0.2f, 0.05f, 0.25f, 0),
		new Curve(0, 0, 0.05f, -0.03f, 0.1f, 0.11f, 0.15f, 0.03f, 0.25f, 0), new Curve(0, 0, 0.065f, -0.04f, 0.125f, 0.13f, 0.18f, 0.06f, 0.25f, 0) };
	// the bend runs up the spine and whips back past the middle
	static readonly Curve[] bend = {
		new Curve(0, 0, 0.07f, 1, 0.19f, -0.25f, 0.25f, 0), new Curve(0, 0, 0.085f, 1, 0.2f, -0.3f, 0.25f, 0),
		new Curve(0, 0, 0.1f, 1, 0.205f, -0.35f, 0.25f, 0), new Curve(0, 0, 0.115f, 1, 0.21f, -0.4f, 0.25f, 0) };
	// the two high bubbles blow up as the swelling passes; the low ones are sucked in on the way up and squeezed out on the sag
	static readonly Curve[] puff = {
		new Curve(0, 0, 0.06f, -0.3f, 0.13f, 0.22f, 0.19f, 0, 0.25f, 0), new Curve(0, 0, 0.07f, -0.4f, 0.12f, -0.3f, 0.2f, 0.15f, 0.25f, 0),
		new Curve(0, 0, 0.07f, -0.3f, 0.145f, 0.25f, 0.2f, 0, 0.25f, 0), new Curve(0, 0, 0.06f, -0.35f, 0.11f, -0.3f, 0.19f, 0.15f, 0.25f, 0) };
	// the coat comes late: drawn up after the pillar, thrown down on the sag
	static readonly Curve hang = new Curve(0, 0, 0.03f, 0.05f, 0.095f, -0.32f, 0.2f, 0.12f, 0.25f, 0);

	public override void Pose(Poser p, float t) {
		int b = t >= 3 * Beat ? 3 : t >= 2 * Beat ? 2 : t >= Beat ? 1 : 0;
		float u = t - b * Beat, side = p.Seed > 0.5f ? -1 : 1, rise = (b == 3 ? upLast : up).At(u), force = high[b] / 0.65f;
		float f = 1 + foot.At(u) * force; p["foot"].Size(f, 1, f);
		float tall = rise > 0 ? rise : 0, shake = shiver.At(u) * (b == 3 ? 1 : 0.35f);
		// the top is equally high wherever the idle below is just now
		ref var heap = ref p["heap"]; heap.Squash((1 + high[b] * rise) * (1 + (1 / heap.SY - 1) * tall));
		for (int i = 0; i < 4; i++) {
			float k = bend[i].At(u) * share[i], w = 1 - taper[i] * tall * (lean[b] == 0 ? 1 : 0.7f) + swell[i].At(u) * (lean[b] == 0 ? force : 0.7f);
			ref var j = ref p[spine[i]];
			j.Turn(twist[b] * side * k, bow[b] * k, lean[b] * side * k);
			j.Move(lean[b] * side * k * 0.07f + Wave.Free(t, 31, i * 0.3f) * shake * 0.25f, i == 0 ? -0.13f * System.Math.Abs(lean[b] * k) : 0, 0); // the belly sinks in, or its far side would lift off the foot
			p[rings[i]].Size(w, 1, w);
			// bubbles stay round and sink into the pillar, or they would make it broad
			float q = 1 + puff[i].At(u); ref var c = ref p[bubbles[i]];
			c.Size(q, q * (1 - 0.3f * tall), q); c.Move(0, 0, -1.8f * tall);
		}
		float fold = 8 * tall - 50 * (f > 1 ? f - 1 : 0); // the drips lie close to the narrow foot, and over the broad one
		for (int i = 0; i < drips.Length; i++) {
			ref var j = ref p[drips[i]]; j.Size(1, 1 + hang.At(u) * (0.7f + 0.3f * Wave.Of(i, 9, 4, b * 0.2f)), 1); j.Pitch += fold;
		}
	}
}
}
