// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The bite, close by (frames 4 and 5 of the original). It sits back on its bent hind legs and rears, the front legs go up one after the other, the fangs spread
/// wide and swing forwards, the abdomen dips. Then the hind legs push: the whole body darts forwards and down, the front legs come down left and right of the prey
/// like a cage, the head stabs last and the fangs snap shut at the furthest point, at Hit, when the original's attack is over. It holds on with a short shake of
/// the head, lets go, pulls back over its feet, a little too far, and settles; the front legs step home one after the other, the heavy abdomen swings on, and the
/// caps of the fungal one wobble after it. Of the cave spider's fangs a drop of poison falls each, first right, then left.
sealed class SpinnerAttack : Motion {
	public SpinnerAttack() { Length = 1; Hit = 0.33f; Frames = new[] { 0, 4, 5, 0 }; Fps = 12; }

	static readonly Curve
		ahead = new Curve(0, 0, 0.13f, -2.8f, 0.18f, -2.9f, 0.26f, 1.5f, 0.33f, 5.6f, 0.38f, 5.6f, 0.64f, -1, 0.82f, 0.25f, 0.95f, 0),
		up = new Curve(0, 0, 0.05f, -0.5f, 0.14f, 1.3f, 0.18f, 1.2f, 0.33f, -0.3f, 0.38f, -0.3f, 0.52f, 0.7f, 0.68f, -0.5f, 0.84f, 0.15f, 0.97f, 0),
		pitch = new Curve(0, 0, 0.04f, 2, 0.14f, -30, 0.18f, -31, 0.3f, 7, 0.33f, 9, 0.38f, 8, 0.6f, -6, 0.79f, 1.5f, 0.95f, 0),
		lean = new Curve(0, 0, 0.1f, 4, 0.17f, 3, 0.3f, -3, 0.4f, -2, 0.62f, 2, 0.85f, 0),
		// the head looks at the prey while the body rears, and stabs last
		nod = new Curve(0, 0, 0.14f, 15, 0.19f, 17, 0.27f, -18, 0.33f, -12, 0.38f, -13, 0.6f, 4, 0.8f, 0),
		stab = new Curve(0, 0, 0.16f, -0.5f, 0.25f, -0.5f, 0.33f, 1.1f, 0.38f, 1, 0.56f, 0),
		shake = new Curve(0.32f, 0, 0.35f, 7, 0.385f, -7, 0.42f, 5, 0.455f, -3, 0.5f, 0),
		// fangs: 1 wide open, -1 shut
		gape = new Curve(0, 0, 0.12f, 1, 0.27f, 1.1f, 0.33f, -1, 0.41f, -1, 0.5f, 0.5f, 0.64f, -0.15f, 0.76f, 0),
		belly = new Curve(0, 0, 0.16f, -9, 0.21f, -9, 0.33f, 1, 0.42f, 9, 0.58f, -5, 0.74f, 6, 0.88f, -2, 1, 0),
		tail = new Curve(0, 0, 0.2f, -3, 0.38f, 7, 0.56f, -6, 0.74f, 3.5f, 0.88f, -1, 1, 0),
		caps = new Curve(0, 0, 0.15f, 12, 0.25f, 16, 0.36f, -24, 0.48f, 17, 0.6f, -13, 0.72f, 9, 0.84f, -5, 0.94f, 0),
		// front feet: height and way forwards
		highR = new Curve(0, 0, 0.12f, 14, 0.18f, 15, 0.29f, 0, 0.5f, 0, 0.58f, 2.6f, 0.68f, 0), farR = new Curve(0, 0, 0.12f, 0.5f, 0.18f, 0, 0.29f, 4.6f, 0.48f, 4.6f, 0.68f, 0),
		highL = new Curve(0.02f, 0, 0.15f, 10, 0.2f, 11, 0.325f, 0, 0.6f, 0, 0.69f, 2.4f, 0.8f, 0), farL = new Curve(0.02f, 0, 0.15f, 1, 0.2f, 0.8f, 0.325f, 3.6f, 0.58f, 3.6f, 0.8f, 0),
		wideR = new Curve(0, 0, 0.14f, 1.6f, 0.3f, 1, 0.5f, 1, 0.68f, 0), wideL = new Curve(0, 0, 0.17f, 1, 0.33f, 1.6f, 0.6f, 1.6f, 0.8f, 0),
		// how far the floor is below the tips of the fangs while the drops fall
		floorR = new Curve(0.54f, 3.2f, 0.57f, 2.3f, 0.6f, 1.2f, 0.62f, 0.9f, 0.64f, 0.7f, 0.67f, 0.5f), floorL = new Curve(0.6f, 1.1f, 0.62f, 0.87f, 0.64f, 0.63f, 0.66f, 0.4f, 0.68f, 0.2f);

	public override void Pose(Poser p, float t) {
		ref var hull = ref p["hull"];
		hull.Move(0, up.At(t), ahead.At(t)); hull.Turn(lean.At(t), pitch.At(t), lean.At(t) * 0.6f);
		p["head"].Turn(shake.At(t) - lean.At(t), nod.At(t), shake.At(t) * 0.6f); p["head"].Z += stab.At(t);

		float g = gape.At(t), open = g > 0 ? g : 0, shut = g < 0 ? -g : 0;
		p["jawR"].Turn(open * 20, open * -24); p["jawL"].Turn(open * 20, open * -24);
		p["fangR"].Turn(0, open * -22, shut * 25 - open * 22); p["fangL"].Turn(0, open * -22, shut * 25 - open * 22);

		p["abdomen"].Turn(tail.At(t), belly.At(t), tail.At(t) * 0.5f);
		if (p.Has("cap1")) {
			p["cap1"].Turn(0, caps.At(t) * 0.8f, tail.At(t)); p["cap2"].Turn(0, caps.At(t - 0.025f), tail.At(t) * 1.6f); p["cap3"].Turn(0, caps.At(t - 0.045f) * 1.2f, tail.At(t) * 1.3f);
		}
		SpinnerLegs.PlantAll(p);
		SpinnerLegs.Plant(p, 0, wideR.At(t), highR.At(t), farR.At(t)); SpinnerLegs.Plant(p, 4, -wideL.At(t), highL.At(t), farL.At(t));
		if (p.Has("dropR")) { Drop(ref p["dropR"], t, 0.47f, floorR.At(t)); Drop(ref p["dropL"], t, 0.57f, floorL.At(t)); }
	}

	/// Swells at the tip of the fang, lets go at the given moment, falls straight down though the fang goes back, splashes flat on the floor, deep px below, and is gone.
	static void Drop(ref Joint d, float t, float go, float deep) {
		float born = (t - 0.36f) / 0.1f, fall = t - go;
		if (born <= 0 || fall > 0.19f) return;
		d.Show = born < 1 ? born : 1;
		if (fall < 0) return;
		float y = fall * fall * 190; d.Z += ahead.At(go) - ahead.At(t);
		if (y < deep) { d.Y -= y; d.Squash(1.2f); return; }
		d.Y -= deep; d.Size(1.5f, 0.3f, 1.5f);
		if (fall > 0.14f) d.Show = (0.19f - fall) / 0.05f;
	}
}
}
