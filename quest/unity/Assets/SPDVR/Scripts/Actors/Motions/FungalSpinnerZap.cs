// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The fungal spider spits a seed that becomes grass, and its whole mushroom-covered back is the pump. The abdomen rears up at the waist, squeezed tall and thin, the caps
/// pressed flat, the head ducks with the fangs spread round a green seed. Then the abdomen slams down and swells, the head thrusts up and forwards, and the seed shoots
/// out and unfolds into a spinning tuft of leaves. The caps pop up one after the other, big, middle, small, and each puffs its spores. The shot throws the body back on
/// planted feet, front legs lifted and spread; the fangs snap shut, the abdomen bounces twice and the caps wobble on, each in its own rhythm. The bolt leaves at once.
sealed class FungalSpinnerZap : Motion {
	public FungalSpinnerZap() { Length = 1; Hit = 0.1f; Frames = new[] { 0, 4, 5, 0 }; Fps = 12; }

	static readonly Curve
		ahead = new Curve(0, 0, 0.05f, -1.3f, 0.1f, 2, 0.13f, 1.8f, 0.22f, -2, 0.32f, -1.7f, 0.56f, 0.4f, 0.76f, -0.1f, 1, 0),
		up = new Curve(0, 0, 0.05f, 0.5f, 0.11f, -0.9f, 0.22f, 0.7f, 0.38f, -0.5f, 0.56f, 0.2f, 0.8f, 0, 1, 0),
		rear = new Curve(0, 0, 0.05f, 3, 0.1f, -3, 0.22f, -9, 0.32f, -7, 0.54f, 1.5f, 0.76f, -0.4f, 1, 0),
		// the pump
		lift = new Curve(0, 0, 0.05f, 25, 0.11f, -5, 0.15f, -4, 0.28f, 14, 0.42f, -4, 0.56f, 8, 0.69f, -2, 0.82f, 1.5f, 1, 0),
		tall = new Curve(0, 1, 0.05f, 1.2f, 0.11f, 0.8f, 0.15f, 0.82f, 0.27f, 1.12f, 0.41f, 0.88f, 0.55f, 1.08f, 0.69f, 0.95f, 0.83f, 1.02f, 1, 1),
		fat = new Curve(0, 1, 0.05f, 0.93f, 0.12f, 1.06f, 0.3f, 1, 1, 1),
		// the spitting
		nod = new Curve(0, 0, 0.05f, 13, 0.1f, -17, 0.15f, -15, 0.27f, 5, 0.36f, 7, 0.52f, -2, 0.7f, 0, 1, 0),
		thrust = new Curve(0, 0, 0.05f, -0.4f, 0.1f, 1, 0.15f, 0.9f, 0.27f, -0.2f, 0.45f, 0, 1, 0),
		open = new Curve(0, 0, 0.045f, 1, 0.13f, 1.1f, 0.25f, 0.8f, 0.33f, -0.6f, 0.38f, -0.6f, 0.52f, 0.15f, 0.7f, 0, 1, 0),
		// front legs: up and apart
		wave = new Curve(0, 0, 0.05f, 0.08f, 0.11f, 0.3f, 0.2f, 1, 0.3f, 0.9f, 0.46f, 0, 1, 0),
		// what flies
		seed = new Curve(0, 0, 0.012f, 0.3f, 0.05f, 1, 0.1f, 1, 0.15f, 0.6f, 0.19f, 0, 1, 0), fly = new Curve(0, 0, 0.06f, 0, 0.1f, 2.5f, 0.28f, 12, 1, 12),
		leaf = new Curve(0, 0, 0.07f, 0, 0.1f, 0.4f, 0.17f, 0.95f, 0.23f, 1, 0.3f, 0, 1, 0), unfold = new Curve(0, 0.45f, 0.09f, 0.45f, 0.2f, 1.05f, 1, 1.05f), drop = new Curve(0, -3, 0.08f, -3, 0.2f, 0, 1, 0),
		// a cap over the time since it pops: how tall, and its puff
		pop = new Curve(0, 0, 0.05f, 1, 0.13f, -0.4f, 0.22f, 0.3f, 0.32f, -0.15f, 0.44f, 0.06f, 0.56f, 0), press = new Curve(0, 0, 0.05f, 1, 0.08f, 1, 0.12f, 0, 1, 0),
		puff = new Curve(0, 0, 0.04f, 0.6f, 0.16f, 0.85f, 0.46f, 0), rise = new Curve(0, 0.5f, 0.11f, 4, 0.46f, 6.5f), spread = new Curve(0, 0.7f, 0.15f, 1.05f, 0.46f, 1.5f);

	public override void Pose(Poser p, float t) {
		ref var hull = ref p["hull"];
		hull.Move(0, up.At(t), ahead.At(t)); hull.Pitch += rear.At(t);

		ref var back = ref p["abdomen"];
		back.Pitch += lift.At(t); back.Squash(tall.At(t)); back.Size(fat.At(t));
		p["spinneret"].Pitch -= lift.At(t - 0.03f) * 0.8f;

		p["head"].Turn(0, nod.At(t)); p["head"].Z += thrust.At(t);
		float o = open.At(t);
		p["jawR"].Turn(o * 14, -Math.Max(0, o) * 16); p["jawL"].Turn(o * 14, -Math.Max(0, o) * 16);
		p["fangR"].Turn(0, -Math.Max(0, o) * 14, -o * 20); p["fangL"].Turn(0, -Math.Max(0, o) * 14, -o * 20);

		SpinnerLegs.PlantAll(p);
		float r = wave.At(t), l = wave.At(t * 0.88f);
		SpinnerLegs.Plant(p, 0, r * 3.4f, r * 14.5f, r * 0.5f); SpinnerLegs.Plant(p, 4, -l * 4, l * 12.5f, l * 1.2f);

		Cap(p, "cap1", "spore1", t, 0.085f, 3.1f, 1); Cap(p, "cap2", "spore2", t, 0.125f, 4, -1); Cap(p, "cap3", "spore3", t, 0.165f, 5.1f, 1);

		p["seed"].Show = seed.At(t); p["seed"].Z += fly.At(t) - 0.6f; p["seed"].Y += 0.2f;
		ref var s = ref p["sprout"];
		s.Show = leaf.At(t); s.Move(0, drop.At(t), fly.At(t)); s.Roll += t * 1100; s.Pitch -= 24; s.Yaw += 18; s.Size(unfold.At(t), unfold.At(t), 3.2f - 2 * unfold.At(t));
	}

	/// One mushroom: pressed flat with the squeeze, then it pops up over-tall at its own moment, puffs, and nods on in its own rhythm.
	static void Cap(Poser p, string cap, string spore, float t, float at, float perSecond, float side) {
		float a = t - at; ref var c = ref p[cap];
		c.Squash(1 - press.At(Math.Min(t, 0.08f) + Math.Max(0, a)) * 0.45f + pop.At(a) * 0.5f);
		if (a <= 0) return;
		float fade = Math.Max(0, (1 - t) / (1 - at)), swing = (float)Math.Sin(a * perSecond * 2 * Math.PI) * fade;
		c.Roll += swing * 30 * side; c.Pitch -= (float)Math.Sin(a * perSecond * 1.7f * Math.PI) * fade * 20;
		ref var s = ref p[spore];
		s.Show = puff.At(a); s.Y += rise.At(a); s.X += side * rise.At(a) * 0.35f; s.Yaw += a * 160 * side; s.Size(spread.At(a), 0.5f + spread.At(a) * 0.5f, spread.At(a));
	}
}
}
