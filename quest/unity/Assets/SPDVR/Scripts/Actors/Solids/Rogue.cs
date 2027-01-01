// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid rogue = new RogueBody();
	static readonly HeroMoves rogueMoves = new HeroMoves(new RogueIdle(), new RogueAttack());

	static partial void Sheet_rogue(string key, int fx, int fy, ref CharLook l) {
		if (key == "rogue") { Give(ref l, rogue); rogueMoves.To(ref l, fx); }
	}
}

/// Slim, with short fair hair that is darker on the crown and the nape. Class armour: grey clothes with a pale buckle, and a
/// magenta scarf over nose and mouth.
/// His own parts, besides those of HeroBody, all in head: fringe: the hair swept over the forehead, from its root at -x; scarfR scarfL: the two loose
/// ends behind, each at the knot (only with the class armour, otherwise empty).
/// In foreL: coin (hidden): a small gold coin inside the fist, for the idle; with the forearm held level its +z goes up.
sealed class RogueBody : HeroBody {
	public RogueBody() { Jointed = true; Chest = 3.2f; Waist = 2.6f; Hips = 2.7f; Deep = 1.95f; ArmThick = 1.15f; LegThick = 1.3f; }

	protected override HeroWear Wear(HeroFrame h) {
		var s = h.S;
		if (h.Tier < 6) {
			var w = Common(s, h.Tier);
			w.Buckle = default; // see Dress; the bronze armour shows none here
			return w;
		}
		return new HeroWear { Cut = HeroCut.Cloth, Light = s.At(5, 9), Main = s.At(5, 9), Mid = s.At(3, 9), Shade = s.At(4, 9), Dark = s.At(1, 9), Belt = s.At(4, 10),
			Sleeve = 0.9f, SleeveInk = s.At(3, 9), SleeveShade = s.At(4, 9), Cuff = s.At(2, 8), Skirt = 0.9f, SkirtInk = s.At(3, 9), SkirtShade = s.At(4, 9),
			Legs = s.At(3, 13), LegShade = s.At(2, 13), Boot = s.At(3, 14) };
	}

	protected override Ink TorsoInk(HeroFrame h, float x, float y, float z) {
		if (h.Tier == 6 && y > 1.5f) {
			if (y > Torso - 0.9f) return h.Wear.Dark;                                                      // in the shadow of the scarf
			if (z > 0.4f && Math.Abs(x - (y - 1.5f) * 0.5f) < 0.3f) return h.Wear.Shade;                          // the jacket closes aslant
		}
		return base.TorsoInk(h, x, y, z);
	}

	protected override void DrawArm(HeroFrame h, int side, float l, bool upper) {
		base.DrawArm(h, side, l, upper);
		if (h.Act != HeroAct.Idle || upper || side > 0) return;
		Part(h.S, "coin", 0, -l - 0.3f, 0.2f, () => h.S.Fill(0, -l - 0.3f, 0.2f, 1.3f, 1.3f, 0.5f, (x, y, z) => x * x + y * y <= 1.7f, (x, y, z) => x * x + y * y > 0.8f ? new Ink(6, 2) : new Ink(4, 2)), true);
	}

	protected override void Dress(HeroFrame h) {
		base.Dress(h);
		if (h.Tier == 6 || h.Tier == 2) h.S.Box(0, 1, Deep + 0.3f, 2.4f, 1.1f, 0.9f, h.S.At(7, 10)); // the buckle: broad and low
	}

	// no brows: a bright forehead
	protected override void Face(HeroFrame h) => DrawFace(h, h.SkinLight, false);

	protected override void Hair(HeroFrame h) {
		var s = h.S; Ink crown = new Ink(5, 1), edge = new Ink(4, 1), fair = new Ink(6, 2), gold = new Ink(4, 2), dark = new Ink(3, 2);
		// short: a straight fringe, free ears, down to the nape
		Shell(h, 0.7f, (x, y, z) => y > (z > 1.4f ? 2 : z > 0.5f ? 0.6f : z > -1 ? 0.3f : -2.1f), (x, y, z) => {
			if (z < 1.4f) y += (Round(x, z, 18, out _) % 3 - 1) * 0.55f; // in locks
			return y > 2.5f ? Math.Abs(x) > 2.2f || z < -2 ? edge : crown : z > 0.5f ? y < 1 ? dark : fair : y > 0.7f ? gold : y < -1 || z > -1 ? dark : edge;
		});
		// swept to one side over the forehead
		Part(s, "fringe", -1.8f, HeadUp + 2.9f, 1.6f, () => {
		s.Limb(-2, HeadUp + 2.9f, 2.2f, 2.1f, HeadUp + 2.7f, 2.3f, 0.8f, 0.8f, fair);
		s.Limb(-1.6f, HeadUp + 3.3f, 0.8f, 1.6f, HeadUp + 3.3f, 0.8f, 0.9f, 0.9f, crown);
		});
		if (h.Tier == 6) Scarf(h);
		Ink shade = s.At(6, 7);
		for (int n = -1; n <= 1; n += 2) { int k = n; Part(s, k > 0 ? "scarfR" : "scarfL", k * 0.4f, HeadUp - 2.3f, -HeadZ - 0.8f, () => {
			if (h.Tier == 6) s.Limb(k * 0.4f, HeadUp - 2.3f, -HeadZ - 0.8f, k * 1.2f, HeadUp - 3.5f, -HeadZ - 0.7f, 0.7f, 0.7f, shade);
		}); }
	}

	void Scarf(HeroFrame h) {
		var s = h.S; Ink bright = s.At(7, 5), main = s.At(6, 5), low = s.At(5, 7), shade = s.At(6, 7), black = s.At(3, 6);
		Shell(h, 0.75f, (x, y, z) => y < (z > 0.5f ? -0.9f : z > -1.5f ? -1.1f : -1.3f), (x, y, z) =>
			z < -1.6f ? y < -2.2f ? black : low : y < -2.4f ? shade : y < -1.9f && z < 1.5f ? low : y > -1.4f && z > 0 ? main : bright);
		s.Ball(0, HeadUp - 1.3f, HeadZ + 0.2f, 0.8f, 0.7f, 0.9f, main); // the nose under it
		s.Drum(0, 0.1f, 0, 1.4f, 2.5f, 2.9f, (x, y, z) => z < -1 ? black : shade, 0.9f);
		// tied behind
		s.Ball(0, HeadUp - 2, -HeadZ - 0.8f, 1, 0.9f, 0.8f, low);
	}
}
}
