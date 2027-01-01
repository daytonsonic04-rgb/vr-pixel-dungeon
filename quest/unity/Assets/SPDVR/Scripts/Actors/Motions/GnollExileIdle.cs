// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// A wary veteran in iron, its spear planted upright beside it. It rests its weight on the shaft, the far hip giving way, and breathes slowly and deeply:
/// breastplate and pauldrons rise. At 1.5-2 s it lifts its head for a look past the spear; sinks back, and the free paw stretches its claws and closes them.
/// From 3 s on it straightens off the shaft, lifts its head higher, sniffs, and looks slowly over to the other side with a blink; then it leans on the
/// spear again. Ears turn one by one, skirt, tassels and tail come late. The butt of the spear never leaves its spot: the arm gives way instead.
sealed class GnollExileIdle : Motion {
	public GnollExileIdle() { Length = 4; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 2; }

	// The curves run from 0.6 s to 4.6 s, as the last look ends after the loop has begun again; see At.
	const float From = 0.6f;
	// 0 breathed out, 1 full
	static readonly Curve breath = new Curve(0.6f, 0.12f, 0.95f, 0, 1.85f, 1, 2.7f, 0, 3.6f, 1.15f, 4.6f, 0.12f);
	// 1: leans on the spear, -1: stands on its own, over the other leg
	static readonly Curve lean = new Curve(0.6f, 1, 1.25f, 0.9f, 1.8f, 0.35f, 2.55f, 1.05f, 3.3f, -0.95f, 3.85f, -1, 4.6f, 1);
	// 1: head up
	static readonly Curve lift = new Curve(0.6f, 0, 1.2f, -0.14f, 1.58f, 1, 1.98f, 0.94f, 2.4f, -0.1f, 2.8f, -0.2f, 3.16f, 1.3f, 3.95f, 1.25f, 4.42f, -0.08f, 4.6f, 0);
	static readonly Curve look = new Curve(0.6f, 0, 1.15f, 4, 1.6f, -25, 1.98f, -28, 2.42f, 2, 2.8f, 0, 3.12f, -9, 3.3f, -8, 3.82f, 36, 4.02f, 37, 4.5f, 0, 4.6f, 0);
	static readonly Curve sniff = new Curve(0.6f, 0, 3.1f, 0, 3.17f, 1, 3.27f, -0.2f, 3.35f, 1, 3.47f, 0, 4.6f, 0);
	static readonly Curve blink = new Curve(0.6f, 0, 3.5f, 0, 3.55f, 1, 3.63f, 1, 3.69f, 0, 4.6f, 0);
	// of the free paw; negative: claws spread, positive: closed
	static readonly Curve claws = new Curve(0.6f, 0, 2.1f, 0, 2.38f, -1, 2.52f, -0.95f, 2.8f, 1, 3, 1, 3.4f, 0, 4.6f, 0);
	static readonly Curve paw = new Curve(0.6f, 0, 1.95f, 0, 2.4f, 1, 2.85f, 0.9f, 3.35f, 0, 4.6f, 0);
	static readonly Curve earR = new Curve(0.6f, 0, 0.85f, 0, 0.98f, -1, 1.2f, -0.8f, 1.5f, 0.3f, 2.1f, 0, 2.95f, 0, 3.12f, 1.2f, 3.9f, 1, 4.3f, 0, 4.6f, 0);
	static readonly Curve earL = new Curve(0.6f, 0, 1.26f, 0, 1.42f, 1.1f, 2, 1, 2.3f, 0, 2.5f, 0, 2.57f, -0.9f, 2.65f, 0.3f, 2.75f, 0, 3.3f, 0, 3.5f, 0.9f, 4.05f, 0.8f, 4.4f, 0, 4.6f, 0);
	static readonly Curve flick = new Curve(0.6f, 0, 2.05f, 0, 2.18f, -18, 2.36f, 38, 2.56f, -16, 2.78f, 7, 3, 0, 4.6f, 0);

	static float At(Curve c, float t, float late = 0) { t -= late; while (t < From) t += 4; return c.At(t); }

	public override void Pose(Poser p, float t) {
		float b = At(breath, t), b2 = At(breath, t, 0.12f), b3 = At(breath, t, 0.28f);
		float w = At(lean, t), w2 = At(lean, t, 0.12f), w3 = At(lean, t, 0.3f), up = At(lift, t), n = At(sniff, t);

		// the hips go away from the spear, the shoulders lean over to it
		p["body"].Move(w * 0.55f, -Math.Max(0, w) * 0.4f + b * 0.1f, 0);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		float yaw = -w2 * 3, pitch = 1 - b * 3 - up * 1.5f + w * 1.5f, roll = w > 0 ? -w * 5 : -w * 2.5f;
		p["torso"].Turn(yaw, pitch, roll);
		p["chest"].Size(1 + b * 0.04f, 1 + b * 0.03f, 1 + b * 0.055f);
		p["skirt"].Turn((w - w3) * 4, -b3 * 1.5f, (w3 - w) * 7);

		p["armL"].Move(0, b2 * 0.35f, 0); p["armR"].Move(0, b2 * 0.6f, 0);
		// the shaft gives a little under the weight, and the head's turns push it aside
		HoldSpear(p, w2 * 0.8f, -Math.Max(0, w2) * 1.2f - 2.4f - Math.Max(0, -At(look, t, -0.05f)) * 0.07f);

		// the free arm hangs heavily; once the paw comes up a little and stretches
		float o = At(paw, t), c = At(claws, t);
		p["armR"].Turn(0, b2 * 3 - o * 9 - pitch * 0.5f, w3 * 4 - b2 * 3);
		p["foreR"].Turn(0, -b3 * 4 - o * 22 + 2);
		p["handR"].Turn(0, c * 14);
		p["clawsR"].Turn(0, c < 0 ? c * 32 : c * 55);

		// the head stays level above the swaying iron until there is something to see
		float turn = At(look, t);
		p["head"].Move(0, up * 0.7f + n * 0.25f, up * 0.3f + n * 0.3f);
		p["head"].Turn(turn - yaw, -pitch * 0.6f - up * 10 - n * 4, -roll * 0.8f + turn * 0.12f);
		p["nose"].Move(0, n * 0.25f, 0);
		p["jaw"].Turn(0, b3 * 4 + n * 3);
		p["lids"].Show = At(blink, t);
		float er = At(earR, t), el = At(earL, t);
		p["earR"].Turn(er * 26, er * 8 - b3 * 3, -er * 9);
		p["earL"].Turn(-el * 24, el * 9 - b3 * 3, el * 10);
		p["mane1"].Turn(0, (up - At(lift, t, 0.1f)) * 12); p["mane2"].Turn(0, (up - At(lift, t, 0.15f)) * 14);
		p["mane3"].Turn(0, (up - At(lift, t, 0.2f)) * 16); p["mane4"].Turn(0, (up - At(lift, t, 0.24f)) * 16);

		p["tasselR"].Turn(0, Wave.Of(t, Length, 2, 0.1f) * 9, Wave.Of(t, Length, 1, 0.15f) * 9 - w3 * 5 + 9);
		p["tasselL"].Turn(0, Wave.Of(t, Length, 1, 0.6f) * 11, Wave.Of(t, Length, 2, 0.45f) * 8 - At(lean, t, 0.45f) * 8 + 4);
		p["tail1"].Turn(Wave.Of(t, Length, 1, 0.3f) * 12 + At(flick, t) * 0.6f, b3 * 6 - 3);
		p["tail2"].Turn(Wave.Of(t, Length, 1, 0.18f) * 15 + At(flick, t, 0.08f), At(breath, t, 0.42f) * 8 - 4);
	}

	/// Tips the spear round its butt, which stays on its spot on the floor, and bends the left arm so that the fist stays on the shaft where it is, whatever
	/// the body does. Writes only turns of joints (no Reach), so that an attack can take over the arm. Call it when body, torso and the Move of armL are done.
	static void HoldSpear(Poser p, float pitch, float roll) {
		var bones = p.Rig.Bones; int arm = p.Rig.Find("armL"), fore = p.Rig.Find("foreL"), hand = p.Rig.Find("handL"), spear = p.Rig.Find("spear");
		if (arm < 0 || fore < 0 || hand < 0 || spear < 0) return;
				var tip = Affine.Turn(0, pitch, roll); var rest = bones[spear].Rest; float butt = rest.Y;
		float x = rest.X + tip.B * butt, y = rest.Y + (tip.E - 1) * butt, z = rest.Z + tip.H * butt;

		// the target as the shoulder sees it
		var a = World(p, bones[arm].Parent) * bones[arm].FromParent; ref var j = ref p.Joints[arm];
		a *= new Affine { A = 1, E = 1, I = 1, X = j.X, Y = j.Y, Z = j.Z };
		var to = a.Inverse() * new Affine { A = 1, E = 1, I = 1, X = x, Y = y, Z = z };

		// the elbow opens until the fist is as far away as the target (both halves of the arm are equally long)
		float half = bones[hand].FromParent.Y, reach = (float)Math.Sqrt(to.X * to.X + to.Y * to.Y + to.Z * to.Z);
		float bend = (float)(2 * Math.Acos(Math.Min(0.999f, reach / (-2 * half))) * 180 / Math.PI);
		float was = (float)(Math.Atan2(-bones[fore].FromParent.H, bones[fore].FromParent.E) * 180 / Math.PI);
		p.Joints[fore].Pitch = was - bend;
		var f = bones[fore].FromParent * Affine.Turn(0, was - bend, 0) * bones[hand].FromParent;
		var turn = Affine.Between(f.X, f.Y, f.Z, to.X, to.Y, to.Z);
		Set(ref j, turn);
		Set(ref p.Joints[spear], (a * turn * f * bones[spear].FromParent).Inverse() * (rest * tip));
	}
	static Affine World(Poser p, int i) {
		ref var b = ref p.Rig.Bones[i]; ref var j = ref p.Joints[i];
		var m = new Affine { A = 1, E = 1, I = 1, X = j.X, Y = j.Y, Z = j.Z } * Affine.Turn(j.Yaw, j.Pitch, j.Roll);
		return i == 0 ? m : World(p, b.Parent) * b.FromParent * m;
	}
	static void Set(ref Joint j, in Affine m) {
		const float deg = (float)(180 / Math.PI);
		j.Yaw = (float)Math.Atan2(m.C, m.I) * deg; j.Pitch = (float)Math.Asin(Math.Max(-1, Math.Min(1, -m.F))) * deg; j.Roll = (float)Math.Atan2(-m.D, m.E) * deg;
	}
}
}
