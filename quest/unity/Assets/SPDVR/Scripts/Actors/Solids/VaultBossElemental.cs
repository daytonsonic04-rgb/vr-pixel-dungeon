// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid vaultBossElemental = new VaultBossElementalBody();

	static readonly Moves[] vaultBossElementalMoves = {
		new VaultBossElementalMoves { Idle = new VaultBossFireIdle(), Attack = new VaultBossFireAttack(), Zap = new VaultBossFireZap(), Operate = new VaultBossFireOperate() },
		new VaultBossElementalMoves { Idle = new VaultBossFrostIdle(), Attack = new VaultBossFrostAttack(), Zap = new VaultBossFrostZap(), Operate = new VaultBossFrostOperate() },
		new VaultBossElementalMoves { Idle = new VaultBossShockIdle(), Attack = new VaultBossShockAttack(), Zap = new VaultBossShockZap(), Operate = new VaultBossShockOperate() } };

	static partial void Sheet_vault_boss_elemental(string key, int fx, int fy, ref CharLook l) {
		if (key != "vault_boss_elemental") return;
		Give(ref l, vaultBossElemental);
		int form = fy / 30;
		if (form < 3 && fx < 7 * 31) { l.Moves = vaultBossElementalMoves[form]; l.RestX = 0; }
	}
}

/// The original (VaultBossElementalSprite, VaultBossElemental), the same four actions in each of its three forms:
/// Idle, frames 0-3 at 10 fps (0.4 s a round): it hovers, two frames low and two a pixel higher, and never stops moving at its edge. Fire: the flames
/// on top lick up in turn, the highest peak wanders from the right to the middle and back. Frost: calm, heavy-lidded; the icicles of its beard grow
/// and melt in turn. Shock: it grins; the thin bolts at its sides and the short ones jump to other places, up on one side, down on the other. All the
/// while flames, magic motes or sparks pour from its middle.
/// Attack, frames 4-6 at 12 fps (0.25 s, then the blow lands), only at somebody beside it: it pulls itself together to a smooth white-hot ball with a
/// small sulking mouth, swells by a pixel all round, then the brows drop, the mouth tears open and it throws itself at the victim.
/// Zap, the same frames, at a marked place at any distance, every 6-10 turns; the shot leaves at once. Fire spits a fireball, frost breathes a wide
/// cone of cold, shock sends a bolt of lightning.
/// Operate, the same frames, every 10-15 turns; nothing leaves its body, it calls up the room: walls of fire that sweep through the hall, a turning
/// vortex of cold, lines of sparks from the edges.
sealed class VaultBossElementalMoves : Moves {
	public override Motion For(Act a, int column, bool far) => a == Act.Other ? column < 4 ? Idle : column < 7 ? Attack : null : base.For(a, column, far);
}

/// A hovering ball of living energy with a scowling face. Row 0 is fire (crowned and wrapped in flames), row 1 frost (a hood of ice, a beard of
/// icicles all round), row 2 shock (lightning leaps from its sides and crawls over its back).
/// Frames: 0-3 idle and moving, 4-6 heats up to white and lunges, 7 8 collapses to an orb, 9 burnt out, 10-13 the cinder falls and bounces.
///
/// Parts. All are inside "ball", so they move, turn and stretch with it. "ball" turns round its middle (13 px up): the whole creature.
/// Flames, icicles, embers, shards, arcs and sparks each have their own axes: z points outwards from the middle of the creature, so pitch > 0 bends
/// them outwards, pitch < 0 inwards, roll sideways; Size y makes them longer. Numbers run from the front round by its +x side (R) and the back to the other.
///  all forms: ball, eyeR eyeL (slide them, with a little +z, or flatten them to blink), and hidden:
///   hot    the whole ball white hot, with dropped brows and the mouth torn open, as in frame 6: a shell over the ball. It comes through the surface at
///          Show 0.9 and covers it at 1, face and all; Size up to 1.06 for the last frame
///   maw    a mouth torn open on the normal face, grows from the middle of the mouth
///   mane   (frost) icicles streaming out behind, as in frames 4-6; grows out of the back. Fire has its real flames for that: bend those at the sides and the back
///   ring   round its middle, lying flat, to grow (Size x z) and turn (Yaw): fire: a wreath of flames, frost: a whirl of splinters, shock: a jagged hoop
///  fire: low0-low6 and high0-high6: two rings of flames, each with its tip (low0Tip ...), low3 at the back, high0 and high6 over the brows; crown crownTip.
///   Hidden: ember0-ember5 scraps of fire beside it, which rise and go out; fireball in front of the mouth, wake its tail
///  frost: ice0-ice13 the outer row of icicles (0 and 13 beside the chin), in0-in6 the inner row, drip the one in the middle.
///   Hidden: shard0-shard5 splinters that circle; flake0-flake3 snow; breath0-breath4 clouds of cold in the mouth, 2 in the middle, pointing where they go
///  shock: boltR boltR1 boltR2 boltR3 (and L) the long bolt at its side, link by link; backR backR1 backR2 (and L) the short one behind.
///   The L ones are mirrored: the same numbers make the mirrored movement. To stab forwards: Yaw -80 and X +3, or the ball hides them.
///   Hidden: sulk the ball white hot with a small sulking mouth, as in frames 4 and 5 (Show as hot, which covers it when it is a little larger);
///   arc0-arc5 discharges that lie on its skin, turn round the middle of the ball; spark0-spark5 loose sparks; mark the other lightning mark on
///   its back; ray ray1 ray2 the bolt out of its mouth, link by link; skyR skyL bolts upwards from its head
/// Everything is made of cubes of a whole px, like the pixels of the original (and a big ball of half px would have too many faces).
sealed class VaultBossElementalBody : Solid {
	// ---- poses, by frame (whole px, so that the cubes stay whole)
	static readonly int[] rise = { 0, 0, 1, 1, 0, 0, 0 }, lunge = { 0, 0, 0, 0, -2, 2, 6 };
	static readonly float[] radius = { 9.5f, 9.5f, 9.5f, 9.5f, 9.5f, 10.4f, 11 }, sweep = { 0, 0, 0, 0, 3, 5, 7.5f };
	static readonly float[] orbSize = { 7.2f, 5.7f, 4.2f, 4.2f, 4.2f, 4.2f, 4.2f };
	static readonly int[] orbHeight = { 13, 13, 13, 11, 7, 4, 5 };

	static readonly string[] idleFace = {
		"e........e/ee......ee/..e....e../........../..eeeeee../.eeeeeeee./.eeeeeeee.",
		"eee....eee/........../........../........../..eeeeee../.eeeeeeee.",
		"ee......ee/..e....e../........../e........e/.eeeeeeee./..eeeeee.." };
	static readonly string[] chargeFace = {
		"e........e/ee......ee/..e....e../........../....ee..../...eeee.../..eeeeee..",
		"eee....eee/........../........../....ee..../...eeee.../..eeeeee..",
		"ee......ee/..e....e../........../....ee..../...eeee.../..eeeeee.." };
	const string StrikeFace = "e........e/ee......ee/eee....eee/........../...eeee.../..eddddee../..eddddee../...eeee...";

	public override void Build(Sculptor s) {
		int f = s.Column, form = s.Row;
		if (form > 2 || f > 13) return; // empty in the original as well
		if (f >= 7) { Orb(s, f); return; }

		bool hot = f >= 4;
		int h = 4 * 31; // the first frame of the attack
		Ink core, pale, rim, face, tip = s.At(7 * 31 + 13, form == 1 ? 8 : 9), deep = s.At(8 * 31 + 13, form == 1 ? 10 : 11);
		if (hot) { core = s.At(h + 15, 12); pale = s.At(h + 15, 8); rim = form == 0 ? s.At(h + 15, 7) : s.At(7 * 31 + 15, 10); face = s.At(h + 15, 19); }
		else { core = s.At(15, 12); pale = s.At(form == 0 ? 11 : 12, form == 0 ? 10 : 8); rim = s.At(15, form == 0 ? 25 : 7); face = s.At(16, form == 2 ? 19 : 18); }

		s.Move(0, 13 + rise[f], lunge[f]);
		float r = radius[f];
		if (!hot) { Living(s, f, form, r, core, pale, rim, face, tip, deep); return; }
		Hot(s, form, r, sweep[f], core, pale, rim, tip);
		if (form == 2) Shock(s, f, r, hot, core, pale, rim, tip);
		s.Name('e', face); s.Name('d', deep);
		Features(s, r, f == 6 ? StrikeFace : chargeFace[form], -5, form == 0 || f == 6 ? 4 : 3);
	}

	/// Frames 0-3, in parts.
	static void Living(Sculptor s, int f, int form, float r, Ink core, Ink pale, Ink rim, Ink face, Ink tip, Ink deep) {
		int h = 4 * 31, top = form == 0 ? 4 : 3; string look = idleFace[form];
		Ink white = s.At(h + 15, 12), glow = s.At(h + 15, 8), halo = form == 0 ? s.At(h + 15, 7) : s.At(7 * 31 + 15, 10);
		s.Bone("ball");
		s.Name('e', face); s.Name('d', deep);
		if (form == 0) Fire(s, f, r, core, pale, rim, tip); else if (form == 1) Frost(s, f, r, core, pale, rim, tip); else Shock(s, f, r, false, core, pale, rim, tip);
		Features(s, r, look, -5, top, false);
		Eye(s, "eyeR", r, look, top, 1, face); Eye(s, "eyeL", r, look, top, -1, face);

		s.Move(0, -2, 9); s.Bone("maw", true); s.Move(0, 2, -9);
		Maw(s, r, face, deep);
		s.End(); s.Move(0, 2, -9);

		s.Bone("hot", true);
		Ball(s, 10.4f, (x, y, z) => z > 0 ? white : z > -3 ? glow : form > 0 || z > -4 ? halo : Ink.None); // the back of the fiery one is all flames
		s.Name('e', s.At(h + 15, 19)); Features(s, 10.4f, StrikeFace, -5, 4);
		s.End();
		if (form == 2) { // the same with the small sulking mouth
			s.Bone("sulk", true); Ball(s, 10.4f, (x, y, z) => z > 0 ? white : z > -3 ? glow : halo); Features(s, 10.4f, chargeFace[2], -5, 3); s.End();
		}
		if (form == 1) { s.Bone("mane", true); Mane(s, form, 5, halo, tip); s.End(); }

		s.Bone("ring", true);
		if (form == 0) for (int i = 0; i < 8; i++) {
			float x = Sculptor.Sin(i * 45), z = Sculptor.Cos(i * 45);
			Rod(s, Snap(x * 12), -3, Snap(z * 12), x, 6 + i % 3 * 1.5f, z, 1.7f, 0.6f, t => t < 0.3f ? pale : t < 0.7f ? rim : tip);
		}
		else if (form == 1) for (int i = 0; i < 12; i++) {
			float x = Sculptor.Sin(i * 30), z = Sculptor.Cos(i * 30), y = (i % 3 - 1) * 2.5f;
			Rod(s, x * 12, y, z * 12, z * 5, 1, -x * 5, 1.5f, 0.6f, t => t > 0.6f ? tip : rim);
		}
		else for (int i = 0; i < 16; i++) Rod(s, Sculptor.Sin(i * 22.5f) * 13, i % 2 * 3 - 1.5f, Sculptor.Cos(i * 22.5f) * 13,
			(Sculptor.Sin((i + 1) * 22.5f) - Sculptor.Sin(i * 22.5f)) * 13, 3 - i % 2 * 6, (Sculptor.Cos((i + 1) * 22.5f) - Sculptor.Cos(i * 22.5f)) * 13, 0.8f, 0.8f, t => tip);
		s.End();
		if (form == 0) FireExtras(s, white, pale, rim, tip); else if (form == 1) FrostExtras(s, white, pale, rim, tip); else ShockExtras(s, r, core, rim, tip);
		s.End();
	}

	/// A part that turns round (x, y, z), its z axis outwards at this angle; what follows is still given from the middle of the ball, so that its cubes stay whole.
	static void Part(Sculptor s, string name, float x, float y, float z, float angle, bool hidden = false) {
		s.Push(); s.Move(x, y, z); s.Turn(angle); s.Bone(name, hidden); s.Turn(-angle); s.Move(-x, -y, -z);
	}
	static void Done(Sculptor s) { s.End(); s.Pop(); }

	/// One eye, as a plug in the ball, side 1: at +x.
	static void Eye(Sculptor s, string name, float radius, string rows, int top, int side, Ink ink) {
		var r = rows.Split('/');
		Part(s, name, side * 3.5f, top - 1.5f, 8.5f, 0);
		for (int y = 0; y < 4; y++) for (int x = 0; x < r[y].Length; x++) {
			float px = x - 4.5f, py = top - y - 0.5f;
			if (r[y][x] != 'e' || px * side < 0) continue;
			s.Fill(px, py, 7, 0.5f, 0.5f, 4, (a, b, c) => { c = Snap(c + 7); return px * px + py * py + c * c <= radius * radius; }, (a, b, c) => ink);
		}
		Done(s);
	}

	static readonly string[] maw = { ".eeeeee.", "eeddddee", "eddddddd", "eeddddee", ".eeeeee." };
	static void Maw(Sculptor s, float radius, Ink lip, Ink deep) {
		for (int y = 0; y < 5; y++) for (int x = 0; x < 8; x++) {
			char c = y == 2 && x == 7 ? 'e' : maw[y][x]; if (c == '.') continue;
			float px = x - 3.5f, py = 0.5f - y, far = radius + (c == 'e' ? 1.1f : 0.3f);
			s.Fill(px, py, 8, 0.5f, 0.5f, 4, (a, b, d) => { d = Snap(d + 8); float l = px * px + py * py + d * d; return l <= far * far && l >= (radius - 3) * (radius - 3); }, (a, b, d) => c == 'e' ? lip : deep);
		}
	}

	// ------------------------------------------------------------------ cubes

	static float Snap(float v) => (float)Math.Floor(v) + 0.5f;

	static void Ball(Sculptor s, float r, Ink ink) => Ball(s, r, (x, y, z) => ink);
	static void Ball(Sculptor s, float r, Skin skin) =>
		s.Fill(0, 0, 0, r + 1, r + 1, r + 1, (x, y, z) => { x = Snap(x); y = Snap(y); z = Snap(z); return x * x + y * y + z * z <= r * r; },
			(x, y, z) => skin(Snap(x), Snap(y), Snap(z)));

	/// A rod of cubes from a by d, ra thick at a and rb at its end. skin gets 0..1, how far along.
	static void Rod(Sculptor s, float ax, float ay, float az, float dx, float dy, float dz, float ra, float rb, Func<float, Ink> skin) {
		float l = Math.Max(0.01f, dx * dx + dy * dy + dz * dz), m = Math.Max(ra, rb) + 1;
		float cx = ax + dx / 2, cy = ay + dy / 2, cz = az + dz / 2;
		float Along(float x, float y, float z) => Math.Max(0, Math.Min(1, (x * dx + y * dy + z * dz) / l));
		s.Fill(cx, cy, cz, Math.Abs(dx) / 2 + m, Math.Abs(dy) / 2 + m, Math.Abs(dz) / 2 + m, (x, y, z) => {
			x = Snap(x + cx) - ax; y = Snap(y + cy) - ay; z = Snap(z + cz) - az;
			float t = Along(x, y, z), k = ra + (rb - ra) * t;
			x -= dx * t; y -= dy * t; z -= dz * t;
			return x * x + y * y + z * z <= k * k;
		}, (x, y, z) => skin(Along(Snap(x + cx) - ax, Snap(y + cy) - ay, Snap(z + cz) - az)));
	}

	/// Colours whole cubes for the eyes, so that they show from the side too, and cuts the mouth (from the fifth line on) into the ball.
	static void Features(Sculptor s, float radius, string rows, int u, int top, bool eyes = true) {
		var r = rows.Split('/');
		for (int y = 0; y < r.Length; y++) for (int x = 0; x < r[y].Length; x++) {
			char c = r[y][x];
			if (c == '.' || !eyes && y < 4) continue;
			float px = u + x + 0.5f, py = top - y - 0.5f;
			float z = (float)Math.Floor(Math.Sqrt(Math.Max(0, radius * radius - px * px - py * py)) + 0.5f); // the surface there
			if (y > 3) { s.Carving = true; s.Box(px, py, z + (c == 'd' ? 0 : 1), 1, 1, 4, Ink.None); s.Carving = false; }
			s.Painting = true; s.Box(px, py, z - 2, 1, 1, 6, s[c]); s.Painting = false;
		}
	}

	/// -1..1, a wave of even teeth; n of them round the full circle.
	static float Teeth(float x, float z, int n, float turn = 0) {
		double a = Math.Atan2(x, z) / (2 * Math.PI) * n + turn;
		return (float)(Math.Abs(a - Math.Floor(a) - 0.5) * 4 - 1);
	}

	static float Lick(int i, int f) => ((i * 3 + f) % 4) switch { 0 => -1.4f, 1 => 0.3f, 2 => 2, _ => 0.3f };

	// ------------------------------------------------------------------ white hot, for the attack of all three

	/// Its flames or icicles are swept back by the lunge.
	static void Hot(Sculptor s, int form, float r, float l, Ink core, Ink pale, Ink rim, Ink tip) {
		HotBall(s, r, core, pale, rim);
		if (form != 2) Mane(s, form, l, rim, tip);
	}
	static void HotBall(Sculptor s, float r, Ink core, Ink pale, Ink rim) => Ball(s, r, (x, y, z) => {
		float edge = z / r + Teeth(x, y, 10) * 0.16f;
		return edge > 0.1f ? core : edge > -0.2f ? pale : rim;
	});
	static void Mane(Sculptor s, int form, float l, Ink rim, Ink tip) {
		float thick = form == 0 ? 2.7f : 1.8f;
		Ink Colour(float t) => t > 0.72f ? tip : rim;
		for (int i = 0; i < 10; i++) {
			float a = i * 36 + 18, x = Sculptor.Sin(a), y = Sculptor.Cos(a), k = l + (i % 2) * 1.5f;
			Rod(s, x * 7, y * 7, -4.5f, x * 1.8f, y * 1.8f, -3 - k, thick, 0.7f, Colour);
		}
		for (int i = 0; i < 5; i++) {
			float a = i * 72, x = Sculptor.Sin(a), y = Sculptor.Cos(a);
			Rod(s, x * 3, y * 3, -7.5f, x, y, -3 - l, thick, 0.7f, Colour);
		}
	}

	// ------------------------------------------------------------------ fire

	static void Fire(Sculptor s, int f, float r, Ink core, Ink pale, Ink rim, Ink tip) {
		Ball(s, r, (x, y, z) => {
			float front = z / r, up = y / r + Teeth(x, z, 10) * 0.2f;
			if (front > 0.4f && y > -7.5f) return core;
			return up < -0.8f ? rim : up < -0.15f ? core : up < 0.2f ? pale : rim;
		});
		// two rings of flames, and the crown; they lick up and down in turn
		for (int i = 0; i < 10; i++) {
			float a = i * 36, x = Sculptor.Sin(a), z = Sculptor.Cos(a);
			if (z < 0.7f) Flame(s, x * 7.6f, -3, z * 7.6f, x * 2.6f, 8 + Lick(i, f), z * 2.6f, 2.9f, pale, rim, tip, "low" + (i - 2), a);
		}
		for (int i = 0; i < 7; i++) {
			float a = (i + 0.5f) * 360 / 7, x = Sculptor.Sin(a), z = Sculptor.Cos(a);
			Flame(s, x * 5.4f, 4.5f, z * 5.4f, x * 2, 7 + Lick(i + 2, f), z * 2, 3, pale, rim, tip, "high" + i, a);
		}
		Flame(s, 0, 6, 0, f < 2 ? 1.5f : -0.5f, 10.5f + Lick(1, f) * 0.6f, -1, 4.2f, pale, rim, tip, "crown", 0);
	}

	/// A tongue of fire from a place on the ball, by (dx, dy, dz) to its tip: first outwards, then curling upwards.
	/// With a name it is two parts, the lower half and the tip.
	static void Flame(Sculptor s, float x, float y, float z, float dx, float dy, float dz, float r, Ink low, Ink mid, Ink tip, string name = null, float angle = 0) {
		if (name != null) Part(s, name, x, y, z, angle);
		Rod(s, x, y, z, dx, dy * 0.45f, dz, r, r * 0.68f, t => t < 0.45f ? low : mid);
		if (name != null) Part(s, name + "Tip", x + dx, y + dy * 0.45f, z + dz, angle);
		Rod(s, x + dx, y + dy * 0.45f, z + dz, -dx * 0.2f, dy * 0.55f, -dz * 0.2f, r * 0.68f, 0.7f, t => t > 0.5f ? tip : mid);
		if (name != null) { Done(s); Done(s); }
	}

	static void FireExtras(Sculptor s, Ink white, Ink pale, Ink rim, Ink tip) {
		for (int i = 0; i < 6; i++) {
			float a = i * 60 + 40, x = Snap(Sculptor.Sin(a) * 11.5f), z = Snap(Sculptor.Cos(a) * 11.5f), y = i % 3 * 2 - 3;
			Part(s, "ember" + i, x, y, z, a, true);
			Rod(s, x, y, z, 0, 2.5f, 0, 1.3f, 0.6f, t => t > 0.5f ? tip : rim);
			Done(s);
		}
		Part(s, "fireball", 0, -1, 12, 0, true);
		s.Push(); s.Move(0, -1, 12); Ball(s, 3.9f, (x, y, z) => z > 1 ? white : z > -1 ? pale : rim); s.Pop();
		Part(s, "wake", 0, -1.5f, 9.5f, 0);
		for (int i = 0; i < 4; i++) { float x = Sculptor.Sin(i * 90 + 45) * 2, y = Sculptor.Cos(i * 90 + 45) * 2; Rod(s, x, y - 1.5f, 9.5f, x * 0.3f, y * 0.3f, -4 - i % 2 * 2, 1.7f, 0.6f, t => t > 0.6f ? tip : rim); }
		Done(s); Done(s);
	}

	// ------------------------------------------------------------------ frost

	static void Frost(Sculptor s, int f, float r, Ink core, Ink pale, Ink rim, Ink tip) {
		Ball(s, r, (x, y, z) => {
			float front = z / r, drip = y / r + Teeth(x, z, 9) * 0.3f; // the hood drips down in points
			if (front > 0.35f && y < 7) return core;
			return front > 0.2f && y < 7.5f ? pale : drip > 0.3f ? rim : drip > 0 ? pale : core;
		});
		for (int i = 0; i < 14; i++) {
			float a = (i + 0.5f) * 360 / 14, x = Sculptor.Sin(a), z = Sculptor.Cos(a);
			bool front = z > 0.7f;
			Icicle(s, x * 8, front ? -6 - i % 2 : -3, z * (front ? 6.5f : 8), (front ? -3.5f : -5) - Lick(i, f), 1.3f, rim, tip, "ice" + i, a);
		}
		for (int i = 0; i < 7; i++) {
			float a = i * 360 / 7f, x = Sculptor.Sin(a), z = Sculptor.Cos(a);
			Icicle(s, x * 4.5f, -6.5f, z * 4.5f, -4 - Lick(i + 1, f), 1.7f, pale, rim, "in" + i, a);
		}
		Icicle(s, 0.5f, -8, 0.5f, -4, 1.8f, rim, tip, "drip", 0);
	}

	static void Icicle(Sculptor s, float x, float y, float z, float dy, float r, Ink inner, Ink tip, string name, float angle) {
		Part(s, name, Snap(x), y, Snap(z), angle);
		Rod(s, Snap(x), y, Snap(z), 0, dy, 0, r, 0.6f, t => t > 0.62f ? tip : inner);
		Done(s);
	}

	static void FrostExtras(Sculptor s, Ink white, Ink pale, Ink rim, Ink tip) {
		for (int i = 0; i < 6; i++) {
			float a = i * 60 + 30, x = Snap(Sculptor.Sin(a) * 12.5f), z = Snap(Sculptor.Cos(a) * 12.5f), y = i % 3 * 3 - 3.5f;
			Part(s, "shard" + i, x, y, z, a, true);
			Rod(s, x, y, z, 0, 3, 0, 1.3f, 0.6f, t => t > 0.5f ? tip : rim); Rod(s, x, y, z, 0, -2, 0, 1.3f, 0.6f, t => t > 0.5f ? tip : rim);
			Done(s);
		}
		for (int i = 0; i < 4; i++) {
			float a = i * 90 + 45, x = Snap(Sculptor.Sin(a) * 11.5f), z = Snap(Sculptor.Cos(a) * 11.5f);
			Part(s, "flake" + i, x, 5.5f, z, a, true);
			s.Box(x, 5.5f, z, 3, 1, 1, white); s.Box(x, 5.5f, z, 1, 3, 1, white); s.Box(x, 5.5f, z, 1, 1, 3, white);
			Done(s);
		}
		for (int i = 0; i < 5; i++) { // a fan to both sides
			float a = (i - 2) * 20;
			s.Push(); s.Move(0, -1.5f, 9); s.Turn(a); s.Bone("breath" + i, true);
			s.Turn(-a); float x = Sculptor.Sin(a), z = Sculptor.Cos(a);
			Ball(s, 2.6f, white);
			Rod(s, x * 2, i % 2, z * 2, x * 4, i % 2 - 0.5f, z * 4, 1.3f, 0.6f, t => t > 0.6f ? rim : pale);
			s.End(); s.Pop();
		}
	}

	// ------------------------------------------------------------------ shock

	static void Shock(Sculptor s, int f, float r, bool hot, Ink core, Ink pale, Ink rim, Ink tip) {
		if (!hot) Ball(s, r, (x, y, z) => {
			float edge = z / r + Teeth(x, y, 12) * 0.12f;
			return edge > 0.2f ? core : edge > -0.05f ? pale : edge > -0.45f ? rim : tip;
		});
		// a discharge flickers over the back
		s.Name('w', hot ? tip : core);
		s.Draw(Face.Back, (f & 1) == 0
			? "......ww../.....ww.../....ww..../...wwwww../......ww../.....ww.../....ww..../...ww...../...w......"
			: "..ww....../...ww...../....ww..../..wwwww.../..ww....../...ww...../....ww..../.....ww.../......w...", -5, 5);
		string end = null;
		float strike = f == 4 ? -3 : f == 5 ? 4 : f == 6 ? 9 : 0;
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			int k = f + (side < 0 ? 2 : 0) & 3;
			float w = k == 0 ? 1.5f : k == 1 ? -1.5f : k == 2 ? 2.2f : -2.2f;
			// the long bolt at its side, which strikes forwards in the attack
			if (!hot) end = side > 0 ? "R" : "L";
			Bolt(s, hot ? null : "bolt" + end, tip, rim, 8.5f, 0, 0, 11.5f, w, strike * 0.25f, 12, -w * 0.5f, strike * 0.5f + 0.5f, 14.5f, w * 0.7f, strike * 0.8f, 16, -w * 0.3f, strike * 1.2f + 0.5f);
			// a shorter one backwards, up on one side and down on the other, changing places
			float d = (f & 2) == 0 == side > 0 ? 1 : -1;
			Bolt(s, hot ? null : "back" + end, tip, rim, 6, 4 * d, -6, 8, 4.5f * d, -7.5f, 9, (6.5f + w * 0.4f) * d, -7.5f, 11.5f, (6.5f - w * 0.4f) * d, -10);
			s.Pop();
		}
	}

	/// A zigzag through these points. With a name every link is a part: name, name1, name2...
	static void Bolt(Sculptor s, string name, Ink outer, Ink inner, params float[] p) {
		int n = p.Length / 3 - 1;
		for (int k = 0; k < n; k++) {
			int i = k * 3; var c = k == 0 ? inner : outer;
			if (name != null) Part(s, k == 0 ? name : name + k, p[i], p[i + 1], p[i + 2], 0);
			Rod(s, p[i], p[i + 1], p[i + 2], p[i + 3] - p[i], p[i + 4] - p[i + 1], p[i + 5] - p[i + 2], i == 0 ? 1.2f : 0.72f, 0.72f, t => c);
		}
		if (name != null) for (int k = 0; k < n; k++) Done(s);
	}

	static void ShockExtras(Sculptor s, float r, Ink core, Ink rim, Ink tip) {
		for (int i = 0; i < 6; i++) {
			float a = i * 60 + 30;
			Part(s, "arc" + i, 0, 0, 0, a, true);
			for (int k = 0; k < 5; k++) {
				float y0 = k * 16 - 40, y1 = y0 + 16, a0 = a + (k % 2 * 2 - 1) * 9, a1 = a - (k % 2 * 2 - 1) * 9, q = r + 0.7f;
				float x = Sculptor.Sin(a0) * Sculptor.Cos(y0) * q, y = Sculptor.Sin(y0) * q, z = Sculptor.Cos(a0) * Sculptor.Cos(y0) * q;
				Rod(s, x, y, z, Sculptor.Sin(a1) * Sculptor.Cos(y1) * q - x, Sculptor.Sin(y1) * q - y, Sculptor.Cos(a1) * Sculptor.Cos(y1) * q - z, 0.75f, 0.75f, t => tip);
			}
			Done(s);
		}
		for (int i = 0; i < 6; i++) {
			float a = i * 60, x = Snap(Sculptor.Sin(a) * 12), z = Snap(Sculptor.Cos(a) * 12), y = i % 3 * 4 - 3.5f;
			Part(s, "spark" + i, x, y, z, a, true);
			s.Box(x, y, z, 1, 3, 1, tip); s.Box(x, y, z, 3, 1, 1, rim); s.Box(x, y, z, 1, 1, 3, rim);
			Done(s);
		}
		s.Bone("mark", true);
		s.Fill(0, 0, -7, 8, 8, 4, (x, y, z) => { x = Snap(x); y = Snap(y); z = Snap(z - 7); float l = x * x + y * y + z * z; return z / r < -0.45f && l <= r * r && l > (r - 3) * (r - 3); }, (x, y, z) => tip);
		s.Draw(Face.Back, "..ww....../...ww...../....ww..../..wwwww.../..ww....../...ww...../....ww..../.....ww.../......w...", -5, 5);
		s.End();
		Ray(s, "ray", tip, core, 0, -2, 8, 2, -0.5f, 13, -2, -3, 15, 1.5f, -1, 23);
		for (int side = 1; side >= -1; side -= 2) {
			Part(s, side > 0 ? "skyR" : "skyL", side * 4, 7.5f, 0, 0, true);
			Bolt(s, null, tip, rim, side * 4, 7.5f, 0, side * 7, 12, 1, side * 4.5f, 13, -1, side * 8, 18, 0, side * 6, 19, 1, side * 9, 23, 0);
			Done(s);
		}
	}

	/// The bolt out of its mouth: three links, thick, with a pale core.
	static void Ray(Sculptor s, string name, Ink outer, Ink core, params float[] p) {
		for (int k = 0; k < 3; k++) {
			int i = k * 3; float w = 1.9f - k * 0.3f;
			Part(s, k == 0 ? name : name + k, p[i], p[i + 1], p[i + 2], 0, true); // every link hidden: show each of them
			Rod(s, p[i], p[i + 1], p[i + 2], p[i + 3] - p[i], p[i + 4] - p[i + 1], p[i + 5] - p[i + 2], w, k == 2 ? 0.6f : w - 0.3f, t => t > 0.25f && t < 0.75f ? core : outer);
		}
		for (int k = 0; k < 3; k++) Done(s);
	}

	// ------------------------------------------------------------------ the end

	static void Orb(Sculptor s, int f) {
		int i = f - 7, x0 = f * 31, up = s.Row == 1 ? 1 : 0;
		float r = orbSize[i];
		Ink main, edge, shine;
		if (f == 7) { main = s.At(x0 + 15, 19); edge = s.At(x0 + 13, 9 - up); shine = s.At(x0 + 14, 13 - up); }
		else if (f == 8) { main = s.At(x0 + 15, 18); edge = s.At(x0 + 13, 11 - up); shine = s.At(x0 + 14, 15 - up); }
		else { main = edge = s.At(9 * 31 + 15, 18); shine = s.At(9 * 31 + 14, 15); }
		s.Move(0, orbHeight[i], 0);
		Ball(s, r, (x, y, z) => y < -r * 0.6f ? edge : main);
		s.Name('s', shine);
		string spot = f == 7 ? "..sss/.sss./sss../ss.../s...." : "ss/s.";
		int u = f == 7 ? -4 : f == 8 ? -3 : -2, top = f == 7 ? 4 : f == 8 ? 3 : 2;
		s.Draw(Face.Front, spot, u, top); s.Draw(Face.Back, spot, u, top);
	}
}
}
