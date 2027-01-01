// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: the same three white-hot frames (0.2 s), but from afar, and the shot leaves at once: a ball of green fire that bursts over 3 x 3 cells,
/// announced a turn before.
/// Here: A shot much too big for the little one. It rears back white-hot and swells to bursting, an orb growing in its mouth, throws its head forwards and
/// spits the orb, nearly as large as itself. The recoil flings it back: it tips over, mouth still open, and plumps down on the back of its head, flames flat
/// on the floor, bounces once and lies there dazed, panting. It gathers itself, rolls upright too far and back like a tumbler, shakes itself with its eyes
/// shut, so that the flames fly to and fro, blinks; and with a hop the flames shoot up again with a puff of embers.
/// Every link of every flame streams where the air drives it, by the path of its own spot of the ball a moment ago, the tips latest.
sealed class ElementalNewbornZap : Motion {
	public ElementalNewbornZap() { Length = 1.3f; Hit = 0.08f; Calm = 1; Frames = new[] { 18, 19, 20, 14 }; Fps = 15; }

	// the ball
	static readonly Curve ahead = new Curve(0, 0, 0.045f, -2.2f, 0.08f, 3.6f, 0.1f, 3.6f, 0.19f, -2.5f, 0.3f, -6.4f, 0.37f, -7, 0.5f, -7, 0.6f, -6.6f, 0.74f, -1.5f, 0.84f, -0.6f, 1.3f, 0),
		high = new Curve(0, 0, 0.045f, 0.8f, 0.08f, 0, 0.1f, 0, 0.19f, 1.8f, 0.3f, -4.6f, 0.37f, -2.3f, 0.45f, -4.5f, 0.58f, -4.9f, 0.72f, 0.6f, 0.82f, -0.8f, 0.94f, -0.4f, 1.0f, -1.6f, 1.09f, 2.6f, 1.2f, -0.5f, 1.3f, 0),
		bow = new Curve(0, 0, 0.045f, -21, 0.08f, 8, 0.1f, 8, 0.2f, -48, 0.31f, -104, 0.4f, -44, 0.48f, -57, 0.53f, -52, 0.585f, -68, 0.71f, 24, 0.81f, -12, 0.9f, 5, 1.0f, 8, 1.09f, -12, 1.2f, 4, 1.3f, 0),
		lean = new Curve(0, 0, 0.1f, 0, 0.3f, 16, 0.42f, 7, 0.56f, 13, 0.7f, -13, 0.8f, 8, 0.92f, 0, 1.3f, 0),
		shake = new Curve(0, 0, 0.72f, 0, 0.78f, 27, 0.85f, -31, 0.92f, 21, 0.985f, 0, 1.3f, 0),
		big = new Curve(0, 1, 0.05f, 1.3f, 0.08f, 1.18f, 0.12f, 1.04f, 0.2f, 0.94f, 0.32f, 1, 1.3f, 1),
		tall = new Curve(0, 1, 0.05f, 1, 0.3f, 1, 0.56f, 1, 0.58f, 0.95f, 0.66f, 1.14f, 0.74f, 0.9f, 0.82f, 1.04f, 0.92f, 1, 1.0f, 0.78f, 1.07f, 1.24f, 1.19f, 0.88f, 1.26f, 1.03f, 1.3f, 1),
		// along its nose: drawn out at the shot, flattened when it falls on its back, panting
		deep = new Curve(0, 1, 0.045f, 0.92f, 0.08f, 1.16f, 0.12f, 1.1f, 0.24f, 1.08f, 0.31f, 0.76f, 0.37f, 1.1f, 0.44f, 0.86f, 0.49f, 1.04f, 0.54f, 0.9f, 0.62f, 1.04f, 0.7f, 1, 1.3f, 1),
		heat = new Curve(0, 0.8f, 0.025f, 1, 0.3f, 1, 0.42f, 0.8f),
		mouth = new Curve(0, 0.1f, 0.045f, 0.75f, 0.08f, 1.3f, 0.12f, 1.25f, 0.24f, 1, 0.31f, 1.25f, 0.37f, 0.8f, 0.45f, 1, 0.5f, 0.6f, 0.55f, 0.9f, 0.62f, 0.5f, 0.68f, 0, 1.02f, 0, 1.08f, 0.7f, 1.16f, 0.6f, 1.2f, 0),
		lids = new Curve(0, 0, 0.44f, 0, 0.48f, 1, 0.51f, 1, 0.55f, 0, 0.72f, 0, 0.755f, 1, 0.93f, 1, 0.965f, 0, 0.985f, 0, 1.01f, 1, 1.03f, 1, 1.06f, 0, 1.3f, 0);
	/// How much this rules over the idle's hopping.
	static readonly Curve rule = new Curve(0, 0, 0.05f, 1, 1.08f, 1, 1.3f, 0);
	// the flames: lying limp on the floor; how long
	static readonly Curve limp = new Curve(0, 0, 0.16f, 0, 0.4f, 1, 0.58f, 1, 0.68f, 0.1f, 0.74f, 0, 1.3f, 0),
		drawn = new Curve(0, 1, 0.045f, 0.8f, 0.1f, 1.3f, 0.2f, 1.25f, 0.34f, 1.25f, 0.5f, 1.2f, 0.58f, 0.85f, 0.7f, 0.95f, 0.8f, 1.15f, 0.9f, 1.1f, 1.02f, 0.6f, 1.1f, 1.75f, 1.17f, 1.4f, 1.25f, 0.95f, 1.3f, 1);

	static readonly string[] ember = { "ember1", "ember2", "ember3", "ember4" };
	static readonly float[] puffX = { 4.5f, -5, 2, -1.5f }, puffZ = { 2, 1, -3.5f, 3.5f }, puffY = { 7, 6, 9, 8.5f };
	const float Middle = 8.25f, Puff = 1.05f;

	static readonly Affine lying = Affine.Turn(0, -66, 10);

	struct Link { public string Name; public Affine Rest, Step; }
	static readonly Link[][] tongues = All();
	static Link[][] All() {
		var l = new Link[15][];
		for (int k = 0; k < 15; k++) { // how they stand on the ball: as in ElementalBody
			bool crown = k >= 9; float turn = k < 9 ? 64 + k * 29 : k < 14 ? (k - 9) * 72 + 36 : 180, rise = k < 9 ? k % 2 * 35 - 40 : k < 14 ? 50 : 80, c = Sculptor.Cos(rise), up = Sculptor.Sin(rise);
			string name = k < 9 ? "flame" + (k + 1) : k < 14 ? "crown" + (k - 8) : "top"; var was = Affine.One;
			l[k] = new Link[crown ? 3 : 2];
			for (int n = 0; n < l[k].Length; n++) {
				var rest = Affine.Turn(turn, (float)(Math.Atan2(c * (1 - n * 0.35f), up + n * 0.75f) * 180 / Math.PI), 0);
				l[k][n] = new Link { Name = n == 0 ? name : name + (n == 1 ? "b" : "c"), Rest = rest, Step = was.Inverse() * rest }; was = rest;
			}
		}
		return l;
	}

	static Affine Ball(float t) {
		var m = Affine.Turn(shake.At(t), bow.At(t), lean.At(t)); m.Y = Middle + high.At(t); m.Z = ahead.At(t); return m;
	}

	public override void Pose(Poser p, float t) {
		float time = p.Time + p.Seed * 20, free = 1 - rule.At(t);
		ref var b = ref p["ball"];
		b.X *= free; b.Y *= free; b.Z *= free; b.Yaw *= free; b.Pitch *= free; b.Roll *= free; b.SX = 1 + (b.SX - 1) * free; b.SY = 1 + (b.SY - 1) * free; b.SZ = 1 + (b.SZ - 1) * free;
		b.Move(0, high.At(t), ahead.At(t)); b.Turn(shake.At(t), bow.At(t), lean.At(t));
		float g = big.At(t), d = deep.At(t), w = 1 / (float)Math.Sqrt(d); b.Size(g * w, g * w, g * d); b.Squash(tall.At(t));

		// the face
		float glow = heat.At(t); bool hot = t > 0 && t < 0.42f;
		if (hot) p["hot"].Show = glow;
		float open = mouth.At(t); ref var maw = ref p["maw"]; maw.Show *= free;
		if (t > 0.005f && open > 0.02f) { maw.Show = Math.Min(1, open * 4); maw.X = maw.Y = 0; maw.Z = hot ? -0.4f * Limit((1 - glow) * 5, 0, 1) : -0.4f; maw.SX = 0.75f + 0.4f * Math.Min(1, open); maw.SY = open; maw.SZ = 1; }
		float shut = lids.At(t); ref var lid = ref p["lids"]; lid.Show *= free;
		if (shut > lid.Show) { lid.Show = shut; lid.X = lid.Y = 0; lid.Z = -0.3f; lid.SX = 0.92f; lid.SY = lid.SZ = 1; }

		// the orb swells in the mouth, then flies on by itself, whatever the ball does
		if (t > 0.012f && t < 0.17f) {
			ref var o = ref p["orb"]; float a = (t - 0.012f) / 0.06f, u = Limit((t - 0.072f) / 0.098f, 0, 1);
			if (u <= 0) { o.Show = 1; o.Size(0.25f + 1.05f * a); o.Move(0, 0, -2 + 1.5f * a); }
			else {
				var at = Affine.Turn(b.Yaw, b.Pitch, b.Roll) * new Affine { A = b.SX, E = b.SY, I = b.SZ }; at.X = b.X; at.Y = Middle + b.Y; at.Z = b.Z;
				var back = at.Inverse(); float x = 0, y = 7 + u, z = 9.5f + 8 * u;
				o.Move(back.A * x + back.B * y + back.C * z + back.X, back.D * x + back.E * y + back.F * z + back.Y + 1.5f, back.G * x + back.H * y + back.I * z + back.Z - 6.5f);
				o.Show = 1 - u * u * u; o.Size(1.7f / g);
			}
		}

		Flames(p, t, time);

		// embers: torn along by the shot, and the puff at the end
		for (int k = 0; k < 4; k++) {
			ref var e = ref p[ember[k]];
			float a = (t - 0.085f - k * 0.012f) / (0.34f + k * 0.03f), u = (t - Puff - k * 0.006f) / (0.215f + k * 0.01f);
			if (a > 0 && a < 1) {
				float o = a * (2 - a), side = k % 2 * 2 - 1;
				Put(ref e, side * (2 + o * (5 + k)), 7 + o * (k < 2 ? 5 : -1) - a * a * 3, 8 + o * (6 - k), a * 260 + k * 50, Math.Min(1, a * 8) * (1 - a * a) * 0.9f);
			} else if (u > 0 && u < 1) {
				float o = 1 - (1 - u) * (1 - u);
				Put(ref e, puffX[k] * o, 11 + puffY[k] * (2.2f * u - 1.4f * u * u), puffZ[k] * o, u * 200, Limit(1.1f * (1 - u * u), 0, Math.Min(1, u * 8)));
			} else e.Show *= free;
		}
	}
	static void Put(ref Joint e, float x, float y, float z, float turn, float show) { e.X = x; e.Y = y; e.Z = z; e.Yaw = turn; e.Pitch = turn * 0.7f; e.Roll = 45; e.SX = e.SY = e.SZ = 1; e.Show = show; }

	static void Flames(Poser p, float t, float time) {
		const float Ago = 0.036f;
		var now = Ball(t); float flat = limp.At(t), still = Limit((1.3f - t) * 10, 0, 1);
		Affine u0 = Ball(t), v0 = Ball(t - Ago), u1 = Ball(t - 0.022f), v1 = Ball(t - 0.022f - Ago), u2 = Ball(t - 0.044f), v2 = Ball(t - 0.044f - Ago);
		for (int k = 0; k < 15; k++) {
			var l = tongues[k]; var q = Affine.One; float soft = (k == 4 ? 0.0035f : 0.0085f) * (1 + 0.25f * Sculptor.Sin(k * 137)), rx = l[0].Rest.B, ry = l[0].Rest.E, rz = l[0].Rest.H;
			for (int n = 0; n < l.Length; n++) {
				Affine a = n == 0 ? u0 : n == 1 ? u1 : u2, o = n == 0 ? v0 : n == 1 ? v1 : v2;
				// how fast its spot of the ball goes, px per s, in the body's axes
				float r = 5 + 2 * n, x = rx * r, y = ry * r, z = rz * r, f = -soft * (1 + n * 0.5f) / Ago * still;
				float wx = f * ((a.A - o.A) * x + (a.B - o.B) * y + (a.C - o.C) * z + a.X - o.X), wy = f * ((a.D - o.D) * x + (a.E - o.E) * y + (a.F - o.F) * z + a.Y - o.Y), wz = f * ((a.G - o.G) * x + (a.H - o.H) * y + (a.I - o.I) * z + a.Z - o.Z);
				float much = (float)Math.Sqrt(wx * wx + wy * wy + wz * wz), less = 1 / (1 + much * 0.45f); wx *= less; wy *= less; wz *= less;
				// into the ball's axes, and where the link then points: never into the ball
				var rest = l[n].Rest; float hold = 1 - flat;
				if (flat > 0) { // limp: out to all sides, and down to the floor
					float ox = lying.A * rx + lying.B * ry + lying.C * rz, oz = lying.G * rx + lying.H * ry + lying.I * rz, oy = lying.D * rx + lying.E * ry + lying.F * rz, far = flat / (float)Math.Sqrt(ox * ox + oz * oz + 0.04f);
					wx += ox * far; wz += oz * far; wy += flat * (oy < -0.5f ? 0.1f : -0.25f - 0.3f * n);
				}
				x = rest.B * hold + now.A * wx + now.D * wy + now.G * wz; y = rest.E * hold + now.B * wx + now.E * wy + now.H * wz; z = rest.H * hold + now.C * wx + now.F * wy + now.I * wz;
				float outward = x * rx + y * ry + z * rz, least = 0.25f - n * 0.2f; if (much + flat > 0.001f && outward < least) { outward = least - outward; x += rx * outward; y += ry * outward; z += rz * outward; }
				float s = 1 / (float)Math.Sqrt(x * x + y * y + z * z); x *= s; y *= s; z *= s;
				q = q * l[n].Step;
				float vx = q.A * x + q.D * y + q.G * z, vy = q.B * x + q.E * y + q.H * z, vz = q.C * x + q.F * y + q.I * z;
				float roll = (float)(Math.Asin(Limit(vx, -1, 1)) * 180 / Math.PI), pitch = (float)(Math.Atan2(vz, vy) * 180 / Math.PI);
				q = q * Affine.Turn(0, pitch, roll);
				ref var j = ref p[l[n].Name]; float calm = 1 - 0.6f * Math.Min(1, much + flat);
				j.Pitch *= calm; j.Roll *= calm; j.Turn(0, pitch, roll);
				float len = drawn.At(t - n * 0.015f - k % 4 * 0.006f); j.Size(1, n == 0 ? 1 + (len - 1) * 0.5f : len, 1);
			}
		}
	}
	static float Limit(float v, float low, float high) => v < low ? low : v > high ? high : v;
}
}
