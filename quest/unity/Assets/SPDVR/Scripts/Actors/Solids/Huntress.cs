// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid huntress = new HuntressBody();
	static readonly HeroMoves huntressMoves = new HeroMoves(new HuntressIdle(), new HuntressAttack());

	static partial void Sheet_huntress(string key, int fx, int fy, ref CharLook l) {
		if (key == "huntress") { Give(ref l, huntress); huntressMoves.To(ref l, fx); }
	}
}

/// Slim, with blonde hair pinned up in a knot, and one long lock beside the face, always on her right (-x).
/// Class armour: a teal hood, a top with green straps, trousers; arms and belly are free.
/// Her own parts, besides those of HeroBody, all in head: lock1, in it lock2: the long lock beside the face at -x, upper and lower half; lockR: the
/// short one on the other side; knot: the bun high at the back, in it wisp: its loose end (these three are empty under the hood);
/// hoodTip: the soft tip of the hood, hoodBack: its cloth on neck and shoulders (only with the class armour).
sealed class HuntressBody : HeroBody {
	public HuntressBody() { Jointed = true; Woman = true; Chest = 3.1f; Waist = 2.5f; Hips = 2.9f; Deep = 1.95f; ArmThick = 1.1f; LegThick = 1.3f; }

	protected override HeroWear Wear(HeroFrame h) {
		var s = h.S;
		if (h.Tier < 6) return Common(s, h.Tier);
		return new HeroWear { Cut = HeroCut.Bare, Light = s.At(6, 9), Main = s.At(6, 11), Mid = s.At(5, 9), Shade = s.At(4, 9), Dark = s.At(3, 11),
			Legs = s.At(4, 12), LegShade = s.At(5, 12), Boot = s.At(3, 14) };
	}

	protected override Ink TorsoInk(HeroFrame h, float x, float y, float z) {
		if (h.Tier == 6) {
			float t = Torso, ax = Math.Abs(x);
			if (y >= t * 0.82f && ax > 1.1f && ax < 2.3f) return z > 0 ? h.S.At(6, 8) : h.S.At(9, 8);   // straps
			if (y > t * 0.72f && y < t * 0.82f && z > 0.4f && ax > 1.1f && ax < 2.3f) return h.S.At(8, 9);
		}
		return base.TorsoInk(h, x, y, z);
	}

	protected override void Face(HeroFrame h) => DrawFace(h, h.SkinShade, false);

	protected override void Hair(HeroFrame h) {
		if (h.Tier == 6) { Hood(h); foreach (var n in new[] { "lockR", "knot", "wisp" }) { h.S.Bone(n); h.S.End(); } return; }
		var s = h.S; Ink gold = new Ink(6, 1), pale = new Ink(3, 1), main = new Ink(2, 1), deep = new Ink(3, 2);
		// combed up from the nape, the ears are free; parted on her left, the fringe swept to her right
		Shell(h, 0.75f, (x, y, z) => y > (z > 1.2f ? 2.4f + x * 0.12f : z > -0.9f ? 0.9f : -1.3f - z * 0.2f),
			(x, y, z) => z < -0.9f ? y < -0.1f - z * 0.2f - 0.6f ? deep : Math.Abs(Math.Abs(x) - 0.9f - (2 - y) * 0.35f) < 0.3f && y < 2.5f ? pale : main : y > 2.6f ? gold : Math.Abs(x) > 2.8f && z < 1 ? main : pale);
		// the long lock, and a short one on the other side
		Lock(s, -2.5f, HeadUp + 2.2f, 2.4f, -3.2f, HeadUp - 1.9f, 1.9f, 1, 0.65f, pale);
		Part(s, "lockR", 2.7f, HeadUp + 2.1f, 2.1f, () => s.Limb(2.7f, HeadUp + 2.1f, 2.1f, 3.3f, HeadUp + 0.9f, 1.6f, 0.9f, 0.6f, main));
		// the knot, high at the back: wound up, with a short loose end on her right
		Part(s, "knot", 0, HeadUp + 2.2f, -2.2f, () => {
		s.Ball(0, HeadUp + 2.9f, -2.9f, 2, 1.7f, 1.7f, (x, y, z) => z > 0.3f || x * x + y * y > 2.2f ? deep : Math.Abs(x) < 0.5f && y < 0.5f ? main : pale);
		Part(s, "wisp", -1, HeadUp + 3.3f, -3.2f, () => s.Limb(-1, HeadUp + 3.3f, -3.2f, -2.5f, HeadUp + 3.5f, -4, 0.9f, 0.6f, main));
		});
		foreach (var n in new[] { "hoodTip", "hoodBack" }) { s.Bone(n); s.End(); } // so that all armours have the same parts
	}

	static void Lock(Sculptor s, float ax, float ay, float az, float bx, float by, float bz, float ra, float rb, Ink ink) {
		float x = (ax + bx) / 2, y = (ay + by) / 2, z = (az + bz) / 2, r = (ra + rb) / 2;
		Part(s, "lock1", ax, ay, az, () => {
			s.Limb(ax, ay, az, x, y, z, ra, r, ink);
			Part(s, "lock2", x, y, z, () => s.Limb(x, y, z, bx, by, bz, r, rb, ink));
		});
	}

	void Hood(HeroFrame h) {
		var s = h.S; Ink light = s.At(3, 1), main = s.At(5, 1), dark = s.At(2, 1), deep = s.At(1, 5), blonde = s.At(5, 4), gleam = s.At(9, 2);
		// hair that looks out
		Shell(h, 0.4f, (x, y, z) => z > 1 && y > 1.9f + Math.Abs(x - 1.4f) * 0.35f, (x, y, z) => x > 0.3f ? gleam : blonde);
		Lock(s, -2.3f, HeadUp + 2, 2.4f, -2.7f, HeadUp - 1.9f, 2.1f, 0.9f, 0.65f, blonde);
		// the hood: open in front, down to the shoulders, with a soft tip behind
		Shell(h, 1.25f, (x, y, z) => !Open(x, y, z, 0), (x, y, z) => Open(x, y, z, 0.7f) ? dark : y < -2.6f ? deep : z < -1.5f && Math.Abs(x) < 0.5f ? dark : z < -0.2f - y * 0.45f ? main : light);
		Part(s, "hoodTip", 0, HeadUp + 1.6f, -1.4f, () => s.Limb(0, HeadUp + 1.6f, -1.4f, 0, HeadUp + 3.4f, -2.6f, 3, 1.7f, (x, y, z) => z > 3 ? dark : z > 1 ? main : light));
		Part(s, "hoodBack", 0, HeadUp - 1.2f, -2, () => s.Limb(0, HeadUp - 1.2f, -2.2f, 0, -0.3f, -1.9f, 2.6f, 2, (x, y, z) => z > 2.4f ? deep : Math.Abs(x) < 0.5f ? dark : main));
	}

	static bool Open(float x, float y, float z, float more) => z > 1 - more && Math.Abs(x) < 2.9f + more && y < 2.9f - x * x * 0.1f + more;
}
}
