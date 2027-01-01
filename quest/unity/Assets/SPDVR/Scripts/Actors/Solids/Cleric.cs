// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid cleric = new ClericBody();
	static readonly HeroMoves clericMoves = new HeroMoves(new ClericIdle(), new ClericAttack());

	static partial void Sheet_cleric(string key, int fx, int fy, ref CharLook l) {
		if (key == "cleric") { Give(ref l, cleric); clericMoves.To(ref l, fx); }
	}
}

/// A gentle, clean-shaven face under a mop of brown hair, parted in the middle and turned up at its ends. Class armour: a white
/// tabard with a red cross over midnight blue, shoulders and gloves of pale steel.
/// His own parts, besides those of HeroBody, all in head: fringeR fringeL: the hair to both sides of the parting, from the parting, in them
/// curlR curlL: the ends that turn up beside the eyes; nape: the turned-up ends behind.
sealed class ClericBody : HeroBody {
	public ClericBody() { Jointed = true; Chest = 3.4f; Waist = 3; Hips = 3; Deep = 2.1f; ArmThick = 1.25f; LegThick = 1.35f; HeadX = 3.4f; }

	protected override HeroWear Wear(HeroFrame h) {
		var s = h.S;
		if (h.Tier < 6) return Common(s, h.Tier);
		return new HeroWear { Cut = HeroCut.Cloth, Light = s.At(5, 9), Main = s.At(5, 9), Mid = s.At(8, 8), Shade = s.At(5, 10), Dark = s.At(7, 8), Collar = s.At(7, 8), Belt = s.At(5, 11), Buckle = s.At(7, 11),
			Sleeve = 0.95f, SleeveInk = s.At(3, 9), SleeveShade = s.At(6, 8), Cuff = s.At(7, 8), Glove = s.At(2, 8), Skirt = 0.6f, SkirtInk = s.At(4, 12), SkirtShade = s.At(5, 10),
			Pauldron = 2.1f, PauldronInk = s.At(3, 8), PauldronEdge = s.At(5, 8), Legs = s.At(4, 12), LegShade = s.At(3, 12), Boot = s.At(3, 14) };
	}

	protected override Ink TorsoInk(HeroFrame h, float x, float y, float z) {
		if (h.Tier != 6 || y < 1.5f) return base.TorsoInk(h, x, y, z);
		var w = h.Wear; float ax = Math.Abs(x);
		if (y > Torso - 0.8f && ax < 2.2f) return w.Dark;
		return ax > 2.5f || Math.Abs(z) < 0.6f ? w.Mid : ax > 2 ? w.Shade : w.Light;
	}

	protected override void Dress(HeroFrame h) {
		base.Dress(h);
		if (h.Tier != 6) return;
		// the red cross with its white heart; the golden buckle is its foot
		var s = h.S; s.Name('r', s.At(7, 9)); s.Name('w', h.Wear.Light);
		s.Draw(SPDVR.Actors.Face.Front, ".r./rwr", -1.5f, 3.75f);
	}

	protected override void Face(HeroFrame h) => DrawFace(h, h.SkinShade, false);

	protected override void Hair(HeroFrame h) {
		var s = h.S; Ink gold = new Ink(5, 1), main = new Ink(5, 2), top = new Ink(5, 0), deep = new Ink(4, 3), dark = new Ink(4, 0);
		// a short mop: the fringe falls to both sides of the forehead, the ears stay free, the nape is covered
		Shell(h, 0.9f, (x, y, z) => {
			float a = Math.Abs(x);
			return y > (z > 1.2f ? a < 0.6f ? 2.4f : a < 2.4f ? 2.3f - a * 0.4f : 0.6f : z > -0.9f ? 0.7f : -1.9f);
		}, (x, y, z) => {
			if (y > 3) return Math.Abs(x) < 0.3f && z > -1.5f ? deep : top;                  // the parting
			if (z < 1.2f && y < (z > -0.9f ? 1.3f : -1.2f)) return dark;
			return z < -1.5f && y < 1.7f && Sculptor.Cos(x * 150) < -0.5f || y < 0 ? deep : y > 1.5f ? gold : main;
		});
		for (int n = -1; n <= 1; n += 2) { int k = n; Part(s, k > 0 ? "fringeR" : "fringeL", k * 0.8f, HeadUp + 3, 1.7f, () => {
			s.Limb(k * 0.8f, HeadUp + 3.2f, 1.9f, k * 2.6f, HeadUp + 2.1f, 2.5f, 1, 0.9f, gold);                                  // the fringe
			s.Limb(k * 2.6f, HeadUp + 2, 2.5f, k * 3.3f, HeadUp + 0.9f, 1.9f, 0.9f, 0.7f, deep);
			Part(s, k > 0 ? "curlR" : "curlL", k * 3.2f, HeadUp + 1, 1.7f, () => s.Limb(k * 3.3f, HeadUp + 0.9f, 1.7f, k * 4.7f, HeadUp + 1.3f, 1.7f, 0.75f, 0.5f, (x, y, z) => z > 1 ? dark : deep));     // its ends turn up
		}); }
		Part(s, "nape", 0, HeadUp - 0.8f, -2.8f, () => {
			for (int k = -1; k <= 1; k += 2) s.Limb(k * 2.3f, HeadUp - 0.8f, -3, k * 3.1f, HeadUp - 1.9f, -4, 1, 0.6f, (x, y, z) => z > 0.8f ? dark : deep);       // and so do those on the nape
		s.Limb(0, HeadUp - 0.9f, -3.3f, 0, HeadUp - 2, -4.4f, 1.1f, 0.6f, (x, y, z) => z > 0.9f ? dark : deep);
		});
	}
}
}
