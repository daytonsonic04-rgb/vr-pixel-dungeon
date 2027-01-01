// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid sentry = new SentryBody();

	static partial void Sheet_sentry(string key, int fx, int fy, ref CharLook l) {
		if (key != "sentry") return;
		Give(ref l, sentry);
		int kind = fx / 8; // the kinds lie beside one another
		if (kind < 3) { l.RestX = kind * 8; }
	}
}

/// Original (SentrySprite): one still frame for everything (1 fps), and what moves is the whole crystal: it hovers up and down by a pixel each way on
/// a slow sine (6.3 s), its shadow the other way. It never turns. The rest is light:
/// Red (SentryRoom.Sentry), when the hero steps on the special floor: CHARGING, for several turns: a stream of motes (20 a second) is sucked into its
/// middle from all round, with a rising hum. Then the SHOT: it flashes white for 0.05 s, two sparks rise, and a death ray (0.5 s, thinning out) goes from
/// its middle to the hero at once; it charges again straight away, a shot each turn.
/// Blue (VaultSentry) SCANS a cone in its turn, one direction after another; whom it finds is struck by lightning from its middle.
/// Purple (VaultLaser) shoots the same death ray as the red one, in fixed directions, without charging.
/// By the user's wish it has NO animation of its own, idle or attack: it just stands there as a crystal and shoots its beam (drawn by the game's effects).
/// A floating crystal: a long pyramid up, a shorter one down, both with four facets and a ridge straight ahead, as in the picture.
/// The artist lights it from the left and above; here light and dark facets take turns, so that it looks like that from every ridge.
/// Each column is a kind of its own, not a pose: 0 red (shoots), 1 blue (scans), 2 purple and slimmer (laser), 3 is empty.
///
/// Parts. It is a hollow shell of ten pieces that fit without a seam at rest:
///   gem                         the whole crystal, round its middle (0, 8.5, 0): hover, lean, turn, swell
///   top, base (in gem)          its upper and lower half, round the middle: twist them against each other (yaw), pull them apart (y)
///   topFR topFL topBR topBL     the four facets of the upper half (front/back, right/left). Each has its own axes: z points OUT of the crystal, its pivot is
///                               at its edge on the girdle. Move(0, 0, d) pushes it out, pitch > 0 opens it like a petal, its upper end outwards
///   baseFR baseFL baseBR baseBL the same below; here pitch < 0 opens it, its lower end outwards
///   crown (in top)              the upper tip, above the facets, round its lower face: y > 0 lifts it off, yaw spins it
///   point (in base)             the lower tip, round its upper face: y < 0 drops it
/// Hidden, unused now:
///   core (in gem)               the bright heart in the hollow; seen once the shell opens by 1 px or more
///   aim                         (empty, always there, NOT in gem) the middle, pointing at the target whatever the gem does; holds:
///   flare                       a four-pointed spark in front of the front ridge, where a shot leaves; round its own middle
///   ray (red, purple)           a lance of light from the middle forwards, to 12 px before the front ridge: Size(w, w, l) makes it thin out and grow from its root
///   wave1 wave2 wave3 (blue)    arcs of the scan, lying level, 8 px ahead of the middle, 70 degrees wide: Size(f) lets them run outwards (0.5 to 1.9)
///   bolt1 > bolt2 > bolt3 (blue) a zigzag of lightning forwards from the front ridge, in links of 4 px: jerk them by yaw and pitch
///   mote1 .. mote8              specks of light in the middle of the crystal: Move them to where they are to be, they are sucked in or fly off
sealed class SentryBody : Solid {
	public override void Build(Sculptor s) {
		int kind = s.Column;
		if (kind > 2) return;
		s.BaseX = kind * s.FrameW;
		bool slim = kind == 2;
		Ink light = s.At(3, 3), mid = s.At(4, 3), dark = s.At(4, 9);
		const float Bottom = 2, Girdle = 8.5f, Top = 15, Tip = 4; // the tips begin this far from the girdle
		float wide = slim ? 3.5f : 4.6f, tip = 0.7f;

		s.Move(0, Girdle, 0);
		s.Bone("gem");
		for (int half = 1; half >= -1; half -= 2) {
			bool up = half > 0;
			s.Bone(up ? "top" : "base");
			for (int i = 0; i < 4; i++) {
				int sx = (i & 1) == 0 ? 1 : -1, sz = i < 2 ? 1 : -1;
				float yaw = sz > 0 ? sx * 45 : sx * 135, px = sx * wide * 0.4f, pz = sz * wide * 0.4f;
				s.Push();
				s.Move(px, 0, pz); s.Turn(yaw);
				s.Bone(up ? Tops[i] : Bases[i]);
				s.Turn(-yaw); s.Move(-px, 0, -pz);
				Shell(s, (x, y, z) => y * half > 0 && y * half < Tip && x * sx > 0 && z * sz > 0);
				s.End();
				s.Pop();
			}
			s.Push();
			s.Move(0, half * Tip, 0);
			s.Bone(up ? "crown" : "point");
			s.Move(0, -half * Tip, 0);
			Shell(s, (x, y, z) => y * half > Tip);
			s.End();
			s.Pop();
			s.End();
		}
		float heart = slim ? 2.2f : 2.8f;
		s.Bone("core", true);
		s.Fill(0, 0, 0, heart, heart * 1.3f, heart, (x, y, z) => Math.Abs(x) + Math.Abs(y) / 1.3f + Math.Abs(z) <= heart, (x, y, z) => light);
		s.End();
		s.End();

		// ---- light
		s.Bone("aim");
		s.Push();
		s.Move(0, 0, wide + 1.5f);
		s.Bone("flare", true);
		s.Fill(0, 0, 0, 3.5f, 3.5f, 1, (x, y, z) => (float)(Math.Sqrt(Math.Abs(x)) + Math.Sqrt(Math.Abs(y))) <= 1.9f - Math.Abs(z) * 0.5f, (x, y, z) => light);
		s.End();
		s.Pop();
		if (kind != 1) {
			s.Bone("ray", true);
			s.Limb(0, 0, 0, 0, 0, wide + 11.5f, 1.1f, 0.8f, light);
			s.End();
		} else {
			for (int i = 0; i < 3; i++) {
				s.Bone(Waves[i], true);
				s.Fill(0, 0, 0, 8.5f, 0.5f, 8.5f, (x, y, z) => { float r = x * x + z * z; return z > 0 && r < 72 && r > 50 && Math.Abs(x) < z * 0.7f; }, (x, y, z) => light);
				s.End();
			}
			s.Push();
			s.Move(0, 0, wide - 0.5f); s.Bone("bolt1", true); s.Limb(0, 0, 0, 1.6f, 0.9f, 4, 0.8f, 0.7f, light);
			s.Move(1.6f, 0.9f, 4); s.Bone("bolt2", true); s.Limb(0, 0, 0, -2.8f, -1.5f, 4, 0.7f, 0.6f, light);
			s.Move(-2.8f, -1.5f, 4); s.Bone("bolt3", true); s.Limb(0, 0, 0, 1.8f, 0.8f, 4, 0.6f, 0.4f, light);
			s.End(); s.End(); s.End();
			s.Pop();
		}
		s.End();
		for (int i = 0; i < 8; i++) {
			s.Bone(Motes[i], true);
			float r = i % 2 == 0 ? 1.1f : 0.85f;
			s.Fill(0, 0, 0, r, r, r, (x, y, z) => Math.Abs(x) + Math.Abs(y) + Math.Abs(z) <= r, (x, y, z) => light);
			s.End();
		}

		// a piece of the crystal: hollow, its inside a shade of its own; only what nobody sees at rest differs from a solid one
		void Shell(Sculptor q, Func<float, float, float, bool> piece) => q.Fill(0, 0, 0, wide, Top - Girdle, wide, (x, y, z) => {
			float d = Depth(x, y, z);
			return d >= -1e-4f && d < 2.2f && piece(x, y, z);
		}, (x, y, z) => {
			if (Depth(x, y, z) > 1.1f) return mid;
			bool lit = x < 0 == z > 0;
			return y > 0 ? lit ? light : mid : lit ? mid : dark;
		});
		float Depth(float x, float y, float z) {
			float k = y > 0 ? y / (Top - Girdle) : -y / (Girdle - Bottom);
			return k > 1 ? -1 : wide + (tip - wide) * k - Math.Abs(x) - Math.Abs(z);
		}
	}
	static readonly string[] Tops = { "topFR", "topFL", "topBR", "topBL" }, Bases = { "baseFR", "baseFL", "baseBR", "baseBL" },
		Waves = { "wave1", "wave2", "wave3" }, Motes = { "mote1", "mote2", "mote3", "mote4", "mote5", "mote6", "mote7", "mote8" };
}
}
