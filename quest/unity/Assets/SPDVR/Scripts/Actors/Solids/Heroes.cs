// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid warrior = new WarriorBody();
	static readonly HeroMoves warriorMoves = new HeroMoves(new WarriorIdle(), new WarriorAttack());

	static partial void Heroes(string key, int fx, int fy, ref CharLook l) {
		if (key == "warrior") { Give(ref l, warrior); warriorMoves.To(ref l, fx); }
	}
}

/// Broad, with a shock of red hair and a full beard. Class armour: dark blue plate with bands of ice, shoulders and fists of fire.
/// His own parts, besides those of HeroBody. In head: crest: the forelocks and the lock on the crown; tuftR tuftL: what stands out at the temples;
/// nape: the long locks behind; beard: the full beard below the mouth, turns under the mouth (positive pitch presses it to the chest: a shout or
/// a deep breath moves it); moustache. In padR, padL: fireR0 fireR1 fireR2, fireL0 fireL1 fireL2: the flames of his class armour, from back to
/// front, each on its root (empty in the others): Size y and Turn with p.Time.
sealed class WarriorBody : HeroBody {
	public WarriorBody() { Jointed = true; Chest = 3.8f; Waist = 3.1f; Hips = 3.1f; Deep = 2.3f; ArmThick = 1.4f; LegThick = 1.45f; }

	protected override HeroWear Wear(HeroFrame h) {
		var s = h.S;
		if (h.Tier < 6) return Common(s, h.Tier);
		return new HeroWear { Cut = HeroCut.Plate, Light = s.At(6, 9), Main = s.At(9, 8), Mid = s.At(6, 8), Shade = s.At(7, 8), Dark = s.At(10, 9), Collar = s.At(5, 8), Belt = s.At(7, 8), Buckle = s.At(3, 8),
			Sleeve = 1, SleeveInk = s.At(9, 8), SleeveShade = s.At(6, 8), Cuff = s.At(2, 8), Glove = s.At(3, 8), Skirt = 1.9f, SkirtInk = s.At(6, 8), SkirtShade = s.At(7, 8),
			Pauldron = 2.4f, PauldronInk = s.At(2, 8), PauldronEdge = s.At(10, 8), Legs = s.At(6, 8), LegShade = s.At(7, 8), Boot = s.At(7, 8), BootShade = s.At(3, 14), BootTop = 2.6f };
	}

	protected override Ink TorsoInk(HeroFrame h, float x, float y, float z) {
		if (h.Tier == 6 && (y > Torso * 0.55f && y < Torso * 0.78f || y > 1.7f && y < 2.2f)) return Math.Abs(x) < 2.6f ? h.Wear.Light : h.Wear.Collar;
		return base.TorsoInk(h, x, y, z);
	}

	protected override void Pad(HeroFrame h, int side) {
		base.Pad(h, side);
		// flames on the shoulders
		var s = h.S; Ink hot = h.Wear.PauldronEdge, pale = s.At(4, 8);
		for (int n = -1; n <= 1; n++) {
			int i = n; // tongue by tongue
			Part(s, (side > 0 ? "fireR" : "fireL") + (i + 1), side * 0.5f, 1.4f, i * 1.3f, () => {
				if (h.Tier == 6) s.Limb(side * 0.5f, 1.4f, i * 1.3f, side * 1.6f, 3.4f - Math.Abs(i) * 0.8f, i * 1.6f, 0.9f, 0.5f, (x, y, z) => z > 1 ? hot : pale);
			});
		}
	}

	protected override void Face(HeroFrame h) => DrawFace(h, new Ink(3, 1), false);

	protected override void Hair(HeroFrame h) {
		var s = h.S; Ink red = new Ink(6, 0), dark = new Ink(3, 1), main = new Ink(6, 1), deep = new Ink(3, 3), side = new Ink(4, 2), beard = new Ink(7, 7);
		// the hair: low on the nape, free of the face, with tufts
		Shell(h, 0.9f, (x, y, z) => y > (z > 1.2f ? 2 : z > -0.6f ? 0.9f : -2.6f), (x, y, z) => y > 3.4f ? main : z < -1 ? y < -1 ? deep : side : main);
		for (int n = -1; n <= 1; n += 2) { int k = n; Part(s, k > 0 ? "tuftR" : "tuftL", k * 2.6f, HeadUp + 1.9f, -0.2f, () => {
			s.Limb(k * 2.4f, HeadUp + 2.6f, 0.6f, k * 4.5f, HeadUp + 3.2f, -0.2f, 1.2f, 0.6f, dark);
			s.Limb(k * 3, HeadUp + 1.2f, -1, k * 4.9f, HeadUp + 1.2f, -1.6f, 1.2f, 0.6f, deep);
		}); }
		Part(s, "nape", 0, HeadUp - 1.5f, -2.5f, () => { for (int k = -1; k <= 1; k += 2) s.Limb(k * 1.3f, HeadUp - 1.5f, -2.9f, k * 1.7f, HeadUp - 3.4f, -3.6f, 1.3f, 0.7f, side); });
		Part(s, "crest", 0, HeadUp + 2.8f, 0.4f, () => {
		for (int i = -1; i <= 1; i++) s.Limb(i * 1.5f, HeadUp + 3.2f, 1.8f - Math.Abs(i) * 0.5f, i * 2, HeadUp + 4.3f - Math.Abs(i) * 0.5f, 0.2f, 1.2f, 0.6f, i == 0 ? red : dark);
		s.Limb(0, HeadUp + 2.8f, -1.6f, 0, HeadUp + 3, -3.8f, 1.5f, 0.6f, red);
		});
		// the beard: from ear to ear, full at the chin
		Shell(h, 0.7f, (x, y, z) => z > -0.6f && y < (Math.Abs(x) > 2.4f ? 0.4f : -1.5f), (x, y, z) => y > -1.2f ? side : beard);
		// what moves of it lies over that, so that there is always beard beneath
		Part(s, "beard", 0, HeadUp - 1.5f, 1.6f, () => {
		Shell(h, 0.7f, (x, y, z) => z > 0.4f && y < -1.5f, (x, y, z) => beard);
		s.Ball(0, HeadUp - 3, 2.2f, 2.3f, 1.6f, 1.6f, (x, y, z) => y < -0.9f ? side : beard);
		});
		Part(s, "moustache", 0, HeadUp - 1.5f, HeadZ, () => { for (int k = -1; k <= 1; k += 2) s.Limb(k * 0.5f, HeadUp - 1.5f, HeadZ + 0.3f, k * 2.1f, HeadUp - 2, HeadZ - 0.3f, 0.75f, 0.6f, dark); });
	}
}
}
