// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid mage = new MageBody();
	static readonly HeroMoves mageMoves = new HeroMoves(new MageIdle(), new MageAttack());

	static partial void Sheet_mage(string key, int fx, int fy, ref CharLook l) {
		if (key == "mage") { Give(ref l, mage); mageMoves.To(ref l, fx); }
	}
}

/// A lean old man: white hair swept to one side from a parting, lined eyes, a white tuft on the chin. Class armour: a long red
/// robe with golden cuffs, a golden collar with a blue stone, and a high dark collar that stands up behind the head.
/// His own parts, besides those of HeroBody. In head: fringe: the locks swept over the forehead, from the parting; crown: the hair brushed up on
/// top; nape: the locks behind; goatee: the tuft on the chin (nods when he mutters). In torso: collar: the high collar of the class armour, turns
/// at the nape (empty in the others). There skirtF and skirtB are the long robe, down to the ankles.
sealed class MageBody : HeroBody {
	public MageBody() { Jointed = true; Chest = 3.3f; Waist = 2.8f; Hips = 2.9f; Deep = 2.1f; ArmThick = 1.15f; LegThick = 1.3f; }

	protected override HeroWear Wear(HeroFrame h) {
		var s = h.S;
		if (h.Tier < 6) {
			var w = Common(s, h.Tier);
			if (h.Tier == 1 || h.Tier == 3 || h.Tier == 4) w.Belt = w.Buckle = default; // the mage's art has none there
			if (h.Tier == 4) w.BootTop = 1.6f; // low shoes, bare shins
			return w;
		}
		return new HeroWear { Cut = HeroCut.Cloth, Light = s.At(5, 8), Main = s.At(3, 8), Mid = s.At(4, 9), Shade = s.At(2, 8), Dark = s.At(10, 8),
			Sleeve = 1, SleeveInk = s.At(5, 8), SleeveShade = s.At(3, 8), Cuff = s.At(2, 9), Legs = s.At(2, 8), LegShade = s.At(10, 8), Boot = s.At(3, 14), BootTop = 2.4f };
	}

	// ------------------------------------------------------------------ the robe

	protected override Ink TorsoInk(HeroFrame h, float x, float y, float z) {
		if (h.Tier < 6) return base.TorsoInk(h, x, y, z);
		float ax = Math.Abs(x), e = y - Torso + 2.6f - ax * 0.62f; // the golden collar
		if (z > 0.3f && e > 0 && ax < 2.7f) return e < 0.7f ? h.Wear.Cuff : ax > 1.8f ? h.S.At(9, 9) : h.S.At(7, 8);
		return Robe(h.Wear, x, y, z, Chest);
	}

	/// Bright down the front, darker at the sides, with folds from the waist on.
	static Ink Robe(HeroWear w, float x, float y, float z, float wide) {
		float ax = Math.Abs(x);
		if (z > 0.3f) return ax < wide * (y > 1 ? 0.62f : 0.4f) && y > -1.6f ? w.Light : w.Main;
		return y < 2.5f && ax < 0.3f ? w.Mid : ax > wide * 0.85f && y < 1 ? w.Mid : w.Main;
	}

	protected override void Skirt(HeroFrame h, Func<float, bool> half) {
		if (h.Tier < 6) { base.Skirt(h, half); return; }
		var s = h.S; var w = h.Wear;
		bool moving = h.Act == HeroAct.Run || h.Act == HeroAct.Attack;
		// down to the ankles, open at the hem in front; wide enough for the stride
		float top = 1.2f, low = h.Act == HeroAct.Fly ? -2.6f : -3.3f, tall = top - low, wide = moving ? 1.3f : 0.9f, deep = moving ? 1.9f : 0.9f;
		s.Fill(0, (top + low) / 2, 0, Hips + wide + 0.5f, tall / 2, Deep + deep + 0.5f, (x, y, z) => {
			if (!half(z)) return false;
			float u = 0.5f - y / tall, a = Hips + 0.3f + wide * u, b = Deep + 0.3f + deep * u;
			if (z > 0 && Math.Abs(x) < 0.3f + (u - 0.6f) * 1.6f && u > 0.6f) return false;
			return x * x / (a * a) + z * z / (b * b) <= 1;
		}, (x, y, z) => {
			float v = y + (top + low) / 2;
			if (v < low + 0.8f) return Math.Abs(x) > 2.6f || z < 0 ? w.Shade : w.Mid;
			if (z > 0 && Math.Abs(x) < 1.1f && v < low + 1.6f) return w.Mid;
			return Robe(w, x, v, z, Hips + wide);
		});
	}

	protected override void Dress(HeroFrame h) {
		base.Dress(h);
		Part(h.S, "collar", 0, Torso - 0.6f, -1.8f, () => { if (h.Tier == 6) Collar(h); });
		if (h.Tier == 6) h.S.Box(0, Torso - 1.2f, Deep + 0.3f, 1.5f, 1.5f, 1.2f, h.S.At(8, 8), 0.3f); // the blue stone
	}

	void Collar(HeroFrame h) {
		var s = h.S; var w = h.Wear; float t = Torso;
		// the high collar: round the back of the head, free in front, with points at the height of the eyes
		Ink outside = w.Mid, inside = w.Dark;
		const float High = 5.2f;
		static float Wide(float u) => 3.1f + 2 * (float)Math.Sqrt(Math.Max(0, u)) + (u > 0.72f ? 0.5f : 0);
		s.Fill(0, t - 0.9f + High / 2, -0.3f, 6, High / 2, 5.6f, (x, y, z) => {
			float u = y / High + 0.5f, r = Wide(u), q = (float)Math.Sqrt(x * x + z * z * 1.25f);
			if (z > 0.9f - u * 0.3f || u > 1 - Math.Max(0, Math.Min(0.3f, -z * 0.11f - 0.08f))) return false; // lower behind, so that the hair shows
			return q <= r && q >= r - 1.4f;
		}, (x, y, z) => (float)Math.Sqrt(x * x + z * z * 1.25f) < Wide(y / High + 0.5f) - 0.95f ? inside : outside);
	}

	protected override void DrawArm(HeroFrame h, int side, float l, bool upper) {
		var w = h.Wear;
		if (h.Tier == 1 && upper) { h.S.Limb(0, 0, 0, 0, -l, 0, ArmThick + 0.15f, ArmThick + 0.1f, (x, y, z) => x * side < -0.4f || z > l - 0.3f ? w.Mid : w.Main); return; } // linen, blue from the elbow on
		if (h.Tier < 6) { base.DrawArm(h, side, l, upper); return; }
		if (upper) { h.S.Limb(0, 0, 0, 0, -l, 0, 1.45f, 1.4f, (x, y, z) => x * side < -0.4f ? w.SleeveShade : w.SleeveInk); return; }
		h.S.Limb(0, 0, 0, 0, -l + 0.6f, 0, 1.4f, 1.5f, (x, y, z) => x * side < -0.4f ? w.SleeveShade : w.SleeveInk);
		h.S.Drum(0, -l + 0.15f, 0, 1.2f, 1.9f, 1.75f, (x, y, z) => y < -0.35f && x * x + z * z < 1.7f ? w.Dark : w.Cuff);
	}

	// ------------------------------------------------------------------ the head

	protected override void Face(HeroFrame h) {
		DrawFace(h, h.SkinLight, false);
		h.S.Ball(0, HeadUp - 0.7f, HeadZ, 0.65f, 0.82f, 0.82f, (x, y, z) => y < -0.4f ? h.SkinShade : h.Skin);
		h.S.Draw(SPDVR.Actors.Face.Front, "s...ss...s/s...ss...s", -2.5f, HeadUp + 0.6f, 0.5f); // deep-set eyes
		h.S.Draw(SPDVR.Actors.Face.Front, ".ss....ss.", -2.5f, HeadUp - 0.9f, 0.5f); // rings under the eyes
		h.S.Draw(SPDVR.Actors.Face.Front, ".ee....ee./.ee....ee./.ee....ee.", -2.5f, HeadUp + 0.6f, 0.5f);
	}

	protected override void Hair(HeroFrame h) {
		var s = h.S; Ink white = new Ink(6, 1), light = new Ink(7, 0), pale = new Ink(4, 2), grey = new Ink(4, 1), dark = new Ink(3, 2);
		Shell(h, 0, (x, y, z) => z < -0.7f && y < 1, (x, y, z) => h.SkinShade); // the nape is in the shade
		// short at the sides and the nape; in front the forehead is free up to the parting, which is left of the middle
		Shell(h, 0.8f, (x, y, z) => {
			if (z > 1.3f) return y > (x < -2 ? 1.7f : x < -0.2f ? 2.5f : x < 2 ? 1.5f : 1);
			if (z > -0.7f) return y > 0.7f;
			return y > 0.7f + (z + 0.7f) * 0.55f;
		}, (x, y, z) => z < 1.3f && y < (z < -0.7f ? 1.2f + (z + 0.7f) * 0.45f : 1.2f) ? dark : y < 1.6f ? z > 1 ? pale : grey : y > 3 ? white : z < -1.5f ? pale : white);
		// the fringe: three locks from the parting over the brow to the other side
		Part(s, "fringe", -1, HeadUp + 3.1f, 1.8f, () => {
		s.Limb(-0.9f, HeadUp + 3, 2.3f, 3.5f, HeadUp + 1.5f, 2.4f, 1, 0.9f, (x, y, z) => z > 3.6f ? grey : y < -0.1f ? pale : white);
		s.Limb(-0.6f, HeadUp + 3.5f, 1.5f, 4, HeadUp + 2.7f, 1.1f, 1.2f, 0.9f, (x, y, z) => z > 3.9f ? grey : white);
		s.Limb(-1.1f, HeadUp + 3.1f, 2.2f, -3.3f, HeadUp + 2.1f, 1.8f, 0.9f, 0.7f, (x, y, z) => z > 1.6f ? grey : light);
		});
		// the crown, brushed up and back
		Part(s, "crown", 0, HeadUp + 3, 0.6f, () => {
		s.Limb(0.5f, HeadUp + 3.5f, 1.4f, 1.3f, HeadUp + 4.1f, -0.9f, 1.3f, 0.9f, (x, y, z) => z > 2.2f ? grey : light);
		s.Limb(-1.2f, HeadUp + 3.3f, 0.6f, -1.9f, HeadUp + 3.3f, -2, 1.2f, 0.8f, (x, y, z) => z > 2.2f ? grey : white);
		});
		float nape = h.Tier == 6 ? 0.5f : -0.8f; // the high collar leaves less room
		Part(s, "nape", 0, HeadUp + 1.8f, -2.4f, () => { for (int n = -1; n <= 1; n++) { int k = n; s.Limb(k * 1.7f, HeadUp + 1.8f, -2.7f, k * 1.8f, HeadUp + nape, -3, 1.1f, 0.6f, (x, y, z) => z > 2 ? dark : k == 0 ? pale : grey); } });
		// the tuft on the chin
		Part(s, "goatee", 0, HeadUp - 2.3f, HeadZ - 0.8f, () => s.Ball(0, HeadUp - 2.7f, HeadZ - 0.3f, 1.6f, 0.85f, 1.1f, (x, y, z) => Math.Abs(x) > 1 || y < -0.5f ? grey : light));
	}
}
}
