// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using SPDVR.App;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Actors {

public enum HoldKind : byte {
	/// Handle in the lower left corner of the picture, business end in the upper right one.
	Blade,
	/// The same with the handle in the lower right corner.
	BladeLeft,
	Shield, Fist, Bow,
	/// Held like a pistol: the end points where the fist points.
	Crossbow
}

/// How an item of items.png is held.
public struct HoldLook {
	public HoldKind Kind;
	/// Metres from corner to corner of the drawn picture.
	public float Length;
	/// Where the hand is, as a part of the way from the handle's corner to the tip.
	public float Grip;
	/// The cutting edge is on the right of the blade in the picture, not on the left.
	public bool EdgeRight;
}

public static class HoldLooks {
	static HoldLook Blade(float length, float grip, bool right = false) => new HoldLook { Kind = HoldKind.Blade, Length = length, Grip = grip, EdgeRight = right };

	/// (col, row) of the 16 px grid of items.png.
	public static HoldLook Get(int col, int row) {
		switch (row * 16 + col) {
			case 6 * 16 + 0: return Blade(0.62f, 0.12f);   // worn shortsword
			case 6 * 16 + 1: return Blade(0.62f, 0.15f);   // cudgel
			case 6 * 16 + 2: return new HoldLook { Kind = HoldKind.Fist, Length = 0.26f };
			case 6 * 16 + 3: return Blade(0.85f, 0.12f);   // rapier
			case 6 * 16 + 4: return Blade(0.42f, 0.16f);   // dagger
			case 6 * 16 + 5: return Blade(1.35f, 0.42f);   // mage's staff
			case 6 * 16 + 8: return Blade(0.68f, 0.12f);   // shortsword
			case 6 * 16 + 9: return Blade(0.58f, 0.18f);   // hand axe
			case 6 * 16 + 10: return Blade(1.6f, 0.4f);    // spear
			case 6 * 16 + 11: return Blade(1.45f, 0.42f);  // quarterstaff
			case 6 * 16 + 12: return Blade(0.48f, 0.16f);  // dirk
			case 6 * 16 + 13: return Blade(0.6f, 0.12f, true); // sickle
			case 7 * 16 + 0: return Blade(0.85f, 0.12f);   // sword
			case 7 * 16 + 1: return Blade(0.75f, 0.16f);   // mace
			case 7 * 16 + 2: return Blade(0.88f, 0.12f, true); // scimitar
			case 7 * 16 + 3: return new HoldLook { Kind = HoldKind.Shield, Length = 0.8f };
			case 7 * 16 + 4: return Blade(0.55f, 0.16f);   // sai
			case 7 * 16 + 5: return new HoldLook { Kind = HoldKind.Blade, Length = 0.6f, Grip = 0.3f }; // whip
			case 7 * 16 + 8: return Blade(1.0f, 0.12f);    // longsword
			case 7 * 16 + 9: return Blade(0.95f, 0.2f);    // battle axe
			case 7 * 16 + 10: return Blade(0.8f, 0.2f, true); // flail
			case 7 * 16 + 11: return Blade(0.92f, 0.13f);  // runic blade
			case 7 * 16 + 12: return Blade(0.7f, 0.13f);   // assassin's blade
			case 7 * 16 + 13: return new HoldLook { Kind = HoldKind.Crossbow, Length = 0.8f, Grip = 0.2f };
			case 7 * 16 + 14: return Blade(0.98f, 0.12f, true); // katana
			case 8 * 16 + 0: return Blade(1.3f, 0.13f);    // greatsword
			case 8 * 16 + 1: return Blade(1.15f, 0.22f);   // war hammer
			case 8 * 16 + 2: return Blade(1.8f, 0.36f);    // glaive
			case 8 * 16 + 3: return Blade(1.15f, 0.25f);   // greataxe
			case 8 * 16 + 4: return new HoldLook { Kind = HoldKind.Shield, Length = 1.1f };
			case 8 * 16 + 5: return new HoldLook { Kind = HoldKind.Fist, Length = 0.3f };
			case 8 * 16 + 6: return Blade(1.45f, 0.3f);    // war scythe
			case 9 * 16 + 0: return new HoldLook { Kind = HoldKind.Bow, Length = 1.25f };
			case 29 * 16 + 4: return new HoldLook { Kind = HoldKind.BladeLeft, Length = 0.8f, Grip = 0.2f }; // pickaxe
		}
		if (row == 13) return Blade(0.42f, 0.18f);         // wands
		return Blade(0.7f, 0.15f);
	}

	public const float InHand = 0.82f;

	/// Position, rotation and scale of the solid relative to the hand. In the grip pose +z leaves the fist at the thumb,
	/// and the knuckles face -y. w, h: size of the frame in px.
	public static void Pose(in HoldLook look, int w, int h, out Vector3 position, out Quaternion rotation, out float scale) {
		float wide = w / 16f, high = h / 16f, diagonal = Mathf.Sqrt(wide * wide + high * high);
		// full lengths, on 16 px pictures, make blades as thick as an arm that fill the view
		scale = look.Length * (look.Kind == HoldKind.Fist ? 1 : InHand) / diagonal;
		Vector3 grip, thumb, knuckles; // the point of the solid in the hand, and what goes along +z and -y
		switch (look.Kind) {
			case HoldKind.Shield:
				grip = new Vector3(0, high / 2, 0.16f); thumb = Vector3.up; knuckles = Vector3.back;
				break;
			case HoldKind.Fist:
				grip = new Vector3(0, high * 0.45f, 0); thumb = Vector3.right; knuckles = Vector3.up;
				break;
			case HoldKind.Bow:
				grip = new Vector3(0.22f, 0.72f, 0); thumb = new Vector3(-1, 1, 0).normalized; knuckles = new Vector3(1, 1, 0).normalized;
				break;
			default:
				float side = look.Kind == HoldKind.BladeLeft ? -1 : 1;
				var tip = new Vector3(side * wide, high, 0) / diagonal;
				grip = new Vector3(-side * wide / 2, 0, 0) + tip * (diagonal * look.Grip);
				if (look.Kind == HoldKind.Crossbow) { thumb = Vector3.back; knuckles = tip; }
				else { thumb = tip; knuckles = look.EdgeRight ? new Vector3(tip.y, -tip.x, 0) : new Vector3(-tip.y, tip.x, 0); }
				break;
		}
		rotation = Quaternion.Inverse(Quaternion.LookRotation(thumb, -knuckles));
		position = -(rotation * grip) * scale;
	}
}

/// The equipped weapon and off-hand item in the player's hands.
public sealed class HeldItem {
	readonly ActorAssets assets;
	readonly ActorBody body;
	readonly Transform wrist; // between the hand and the item: the swing
	float swing;

	public ActorBody Body => body;

	public HeldItem(ActorAssets assets, string name) {
		this.assets = assets;
		wrist = new GameObject(name).transform;
		body = assets.Take(name);
		body.T.SetParent(wrist, false);
	}

	/// Shows an attack that was not made with the arm, as after a click with the ray.
	public void Swing() { swing = 1; }

	/// hero: what the hero suffers from shows on what he holds; his own body is out of sight in first person.
	public void Draw(in ItemIcon icon, GameSheet sheet, Transform hand, bool tracked, bool visible, float dt, Fx.IHeroLook hero = null) {
		visible &= icon.Has && sheet != null && hand != null;
		if (!visible) { body.Show(false); return; }
		if (wrist.parent != hand) wrist.SetParent(hand, false);
		body.SetFrame(sheet, icon.Frame, Extrude(sheet.Key, icon.Frame), false);
		var look = sheet.Key == "items" ? HoldLooks.Get(icon.Frame.X / 16, icon.Frame.Y / 16) : new HoldLook { Kind = HoldKind.Blade, Length = 0.7f, Grip = 0.15f };
		HoldLooks.Pose(look, icon.Frame.W, icon.Frame.H, out var p, out var q, out float s);
		body.T.localPosition = p; body.T.localRotation = q; body.T.localScale = new Vector3(s, s, s);
		// without a headset the stand-in hand points straight ahead; hold things up instead
		var rest = tracked ? Quaternion.identity : Quaternion.Euler(-60, 0, 0);
		if (swing > 0) {
			swing = Mathf.Max(0, swing - dt / 0.32f);
			rest *= Quaternion.Euler(75 * Mathf.Sin(swing * swing * Mathf.PI), 0, 0);
		}
		wrist.localRotation = rest;
		body.SetLook(hero != null ? hero.HandMul : Color.white, hero != null ? hero.HandAdd : Vector4.zero, Color.clear, SpriteLooks.Item(sheet.Key, icon.Frame.X, icon.Frame.Y).Glow, false, 1);
		body.Show(true);
	}

	static ExtrudeOptions Extrude(string key, in TexFrame f) => SpriteLooks.Item(key, f.X, f.Y).Extrude;

	public void Dispose() {
		body.Destroy();
		if (wrist != null) { if (Application.isPlaying) UnityEngine.Object.Destroy(wrist.gameObject); else UnityEngine.Object.DestroyImmediate(wrist.gameObject); }
	}
}
}
