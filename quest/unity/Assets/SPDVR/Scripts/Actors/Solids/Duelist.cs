// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid duelist = new DuelistBody();
	static readonly HeroMoves duelistMoves = new HeroMoves(new DuelistIdle(), new DuelistAttack());

	static partial void Sheet_duelist(string key, int fx, int fy, ref CharLook l) {
		if (key == "duelist") { Give(ref l, duelist); duelistMoves.To(ref l, fx); }
	}
}

/// Dark skin, and black hair in braids that falls over one shoulder and is tucked behind the other ear. Class armour: a breastplate
/// of pale steel over brown leather, and a purple cape that hangs from her left shoulder.
/// Her own parts, besides those of HeroBody. In head: braid1 to braid7: the row of braids down the back, from -x to +x; sideA1, in it sideA2, and
/// sideB1, in it sideB2: the two braids that fall before the shoulder at -x, upper and lower half (A is the front one).
/// In torso: cape1: the cape over the left shoulder, in it cape2, in it cape3: the cloth down the back, link by link, each turning at its upper
/// edge: positive pitch blows it out behind (only with the class armour, otherwise empty).
sealed class DuelistBody : HeroBody {
	public DuelistBody() {
		Jointed = true; Chest = 3.1f; Waist = 2.6f; Hips = 3; Deep = 1.9f; ArmThick = 1.15f; LegThick = 1.35f; Woman = true;
		HeadX = 3.3f; HeadY = 3.1f; HeadZ = 3; HeadUp = 3.1f;
	}

	protected override HeroWear Wear(HeroFrame h) {
		var s = h.S;
		if (h.Tier < 6) { // as all heroes, but for what her own pictures show
			var w = Common(s, h.Tier);
			if (h.Tier == 1) w.Belt = Ink.None;
			if (h.Tier == 2) { w.Legs = s.At(4, 12); w.LegShade = s.At(5, 12); w.BootTop = 1.6f; }
			if (h.Tier >= 3) w.Belt = s.At(6, 10);
			if (h.Tier == 4) { w.Buckle = Ink.None; w.Pauldron = 0; w.BootTop = 1.6f; } // flat shoulders, see DrawArm
			return w;
		}
		return new HeroWear { Cut = HeroCut.Plate, Light = s.At(6, 9), Main = s.At(6, 9), Mid = s.At(5, 9), Shade = s.At(5, 10), Dark = s.At(7, 8), Collar = s.At(6, 8), Belt = s.At(5, 10),
			Sleeve = 1, SleeveInk = s.At(3, 8), SleeveShade = s.At(4, 12), Cuff = s.At(1, 9), Skirt = 1.5f, SkirtInk = s.At(5, 11), SkirtShade = s.At(4, 11),
			Legs = s.At(4, 12), LegShade = s.At(5, 12), Boot = s.At(3, 14), BootTop = 2, Cape = s.At(9, 9), CapeShade = s.At(1, 13), CapeLength = 3.1f };
	}

	protected override Ink TorsoInk(HeroFrame h, float x, float y, float z) {
		if (h.Tier == 4 && y < 0.6f) return h.Wear.SkirtInk;
		if (h.Tier != 6) return base.TorsoInk(h, x, y, z);
		var w = h.Wear; var s = h.S; float t = Torso, ax = Math.Abs(x);
		if (y < 0.6f) return w.SkirtInk;
		if (y < 1.7f) return w.Belt;
		if (z < 0.2f) return ax > 2.2f ? w.SleeveInk : w.SleeveShade;                  // the leather coat
		if (y > t - 1.5f + ax * 0.35f) return ax < 0.8f ? w.Dark : w.Collar;             // a dark scarf in the neckline
		if (ax > Chest - 0.35f) return w.SleeveInk;
		return y < 2.2f || ax > Chest - 0.7f ? w.Mid : w.Main;
	}

	protected override void DrawArm(HeroFrame h, int side, float l, bool upper) {
		if (h.Tier == 4 && upper) { // the bronze reaches a little over the red sleeve
			h.S.Limb(0, 0, 0, 0, -l, 0, ArmThick + 0.4f, ArmThick + 0.1f, (x, y, z) => z < 1 ? h.Wear.PauldronInk : z < 1.5f ? h.Wear.PauldronEdge : x * side < -0.5f ? h.Wear.SleeveShade : h.Wear.SleeveInk);
			return;
		}
		if (!upper || h.Tier != 1 && (h.Tier != 6 || side < 0)) { base.DrawArm(h, side, l, upper); return; }
		// white linen above the blue; the cape over the left arm
		Ink a = h.Tier == 1 ? h.S.At(3, 8) : h.S.At(9, 8), b = h.Tier == 1 ? h.S.At(2, 8) : h.Wear.CapeShade; float r = ArmThick + (h.Tier == 1 ? 0.15f : 0.35f);
		h.S.Limb(0, 0, 0, 0, -l, 0, r, r, (x, y, z) => z > l + (h.Tier == 1 ? 0 : 0.5f) ? Ink.None : h.Tier == 1 ? x * side < -0.6f ? b : a : z > l - 0.3f ? b : a);
	}

	protected override void DrawLeg(HeroFrame h, int side, float l, bool upper) {
		if (h.Tier != 6 || upper) { base.DrawLeg(h, side, l, upper); return; }
		var w = h.Wear; float r = LegThick * 0.9f; // no knee plates
		h.S.Limb(0, 0, 0, 0, -l, 0, r, r * 0.95f, (x, y, z) => x * side < -0.5f ? w.LegShade : w.Legs);
	}

	/// One cloth: over her left shoulder, open in front so that the arm can come out, round the back, and free of the other arm.
	protected override void Cape(HeroFrame h) { }

	protected override void Dress(HeroFrame h) {
		base.Dress(h);
		float top = Torso + 0.3f, tall = top + h.Wear.CapeLength, back = -Deep - 0.6f; bool worn = h.Tier == 6;
		Part(h.S, "cape1", 0, top - 0.6f, back, () => {
			if (worn) Cloth(h, -1, 0.42f);
			Part(h.S, "cape2", 0, top - tall * 0.37f, back, () => {
				if (worn) Cloth(h, 0.32f, 0.74f);
				Part(h.S, "cape3", 0, top - tall * 0.69f, back - 0.3f, () => { if (worn) Cloth(h, 0.64f, 2); });
			});
		});
	}

	/// The cape between two heights, from 0 at the shoulder to 1 at the hem.
	void Cloth(HeroFrame h, float from, float to) {
		var s = h.S; var w = h.Wear; Ink pale = s.At(9, 8), deep = s.At(10, 11);
		float top = Torso + 0.3f, low = -w.CapeLength, tall = top - low;
		float blow = h.Act == HeroAct.Run || h.Act == HeroAct.Fly ? 3 : h.Act == HeroAct.Attack ? 1.8f : 0.5f;
		float wide = h.Body.ShoulderWidth + ArmThick + 0.5f, back = Deep + 0.9f;
		s.Fill(0, (top + low) / 2, 0, wide + 2, tall / 2, back + blow + 2, (x, y, z) => {
			float u = 0.5f - y / tall; if (u < from || u > to) return false;
			float b = back + 0.9f * u + (z < 0 ? blow * u * u : 0), a = x > 0 ? wide + 0.9f * u : wide - 0.9f + 1.6f * u;
			if (u < 0.18f) { float k = (0.18f - u) / 0.18f; k = 1 - 0.45f * k * k; a *= k; b *= k; } // rounded over the shoulder
			if (x < 0 && z > -1.2f || x > 0 && z > (u < 0.3f ? 3 : 1.6f - u) || z > 0 && x < 1.5f) return false;
			double q = Math.Atan2(x, z);
			float fold = 1 + 0.05f * u * (float)Math.Sin(q * 9), e = (float)Math.Sqrt(x * x / (a * a) + z * z / (b * b)) / fold;
			return e <= 1 && (e > 0.78f || u < 0.1f && x > 1.5f);
		}, (x, y, z) => {
			if (y < -tall / 2 + 1) return w.CapeShade;
			if (y > tall / 2 - 1.8f) return pale;
			return Math.Sin(Math.Atan2(x, z) * 9) < -0.45 ? deep : w.Cape;
		});
	}

	protected override void Face(HeroFrame h) => DrawFace(h, h.SkinShade, false);

	protected override void Hair(HeroFrame h) {
		var s = h.S; Ink pale = new Ink(5, 1), main = new Ink(4, 1), dark = new Ink(6, 2), deep = new Ink(4, 5);
		// rows of braids from the forehead over the head and down the back; free of the face
		Shell(h, 0.9f, (x, y, z) => {
			if (z > 1) return y > 1.9f;
			if (x < 0) return y > -2.9f || z < -0.5f;
			return z > -1 ? y > 0.9f : true;
		}, (x, y, z) => {
			bool flank = Math.Abs(x) > HeadX - 0.3f;
			int strand = (int)Math.Floor((flank ? z : x) / 1.1f + 20.5f), link = flank ? (int)Math.Floor(y / 1.1f + 20) : (int)Math.Floor(Math.Atan2(y, -z) * 3.4 + 20);
			bool even = (strand + link & 1) == 0;
			return y > 0.3f ? even ? pale : main : even ? main : dark;
		});
		// the loose ends: on the back in a row, at her right in front of the shoulder
		for (int i = -3; i <= 3; i++) {
			float a = i * 24, x = Sculptor.Sin(a), z = -Sculptor.Cos(a);
			Braid(s, "braid" + (i + 4), x * 3.4f, HeadUp - 0.6f, z * 3.1f, x * 3.9f, (i & 1) == 0 ? -2.6f : -1.9f, z * 3.5f - 0.3f, (i & 1) == 0 ? main : deep, (i & 1) == 0 ? deep : main);
		}
		Braid2(s, "sideA", -3.6f, HeadUp + 0.5f, 0.4f, -4, -0.9f, 0.9f, main, deep);
		Braid2(s, "sideB", -3.7f, HeadUp, -1, -4.3f, -1.3f, -0.8f, deep, main);
	}

	static void Braid(Sculptor s, string name, float ax, float ay, float az, float bx, float by, float bz, Ink a, Ink b) =>
		Part(s, name, ax, ay, az, () => s.Limb(ax, ay, az, bx, by, bz, 1, 0.85f, (x, y, z) => ((int)Math.Floor(z / 1.1f + 20) & 1) == 0 ? a : b));

	/// The same in two halves.
	static void Braid2(Sculptor s, string name, float ax, float ay, float az, float bx, float by, float bz, Ink a, Ink b) {
		float mx = (ax + bx) / 2, my = (ay + by) / 2, mz = (az + bz) / 2, half = (float)Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay) + (bz - az) * (bz - az)) / 2;
		Part(s, name + "1", ax, ay, az, () => {
			s.Limb(ax, ay, az, mx, my, mz, 1, 0.925f, (x, y, z) => ((int)Math.Floor(z / 1.1f + 20) & 1) == 0 ? a : b);
			Part(s, name + "2", mx, my, mz, () => s.Limb(mx, my, mz, bx, by, bz, 0.925f, 0.85f, (x, y, z) => ((int)Math.Floor((z + half) / 1.1f + 20) & 1) == 0 ? a : b));
		});
	}
}
}
