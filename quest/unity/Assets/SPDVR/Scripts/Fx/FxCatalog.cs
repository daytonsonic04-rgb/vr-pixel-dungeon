// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Fx {

/// What a 2D visual is, worked out from its texture and frame. The protocol does not send Java class names for visuals,
/// but the game keeps every effect at a fixed place in a few files, so the picture identifies the effect.
public enum FxKind : byte {
	Generic,         // any other picture
	Pixel,           // a plain coloured particle
	Ripple, Lightning, Wound, Surprise, Chain, EtherealChain, DeathRay, LightRay, HealthRay,
	Speck,           // Sub = SpeckSheet index
	SpellIcon, StatusIcon, Target, Sleep, Alert, Lost, Investigate,
	Item,            // a picture of an item: thrown, held or shown over a head
	Halo,            // soft light: wall torches and lit characters
	Shield,          // the same picture inverted: a bright edge around a character
	Text, Polygon
}

/// Frames of effects/specks.png, 7 px each, in the order of Speck.java.
public static class SpeckSheet {
	public const int Healing = 0, Star = 1, Light = 2, Question = 3, Up = 4, Scream = 5, Bone = 6, Wool = 7, Rock = 8,
		Note = 9, Change = 10, Heart = 11, Bubble = 12, Steam = 13, Coin = 14, Down = 15;
	public const int Size = 7;
}

public struct FxIdentity {
	public FxKind Kind;
	public byte Sub;
}

/// Finds the kind of a visual. The class of a texture is cached per texture, so the string work is done once.
public sealed class FxCatalog {
	enum Sheet : byte { Other, Effects, Specks, SpellIcons, TextIcons, Icons, Items, Halo, Solid }
	struct Entry { public int Version; public Sheet Sheet; public Color32 Solid; }

	const int HaloSize = 257; // Halo.java: 2 * 128 + 1

	readonly Dictionary<GameTexture, Entry> sheets = new Dictionary<GameTexture, Entry>();

	public void Clear() => sheets.Clear();

	Entry Look(GameTexture t) {
		if (sheets.TryGetValue(t, out var e) && e.Version == t.Version) return e;
		e = new Entry { Version = t.Version, Sheet = Classify(t.Path, t.Width, t.Height), Solid = new Color32(255, 255, 255, 255) };
		if (e.Sheet == Sheet.Solid && t.Tex != null) e.Solid = t.RawPixels()[0];
		sheets[t] = e;
		return e;
	}

	static Sheet Classify(string path, int w, int h) {
		if (path == null) {
			if (w == 1 && h == 1) return Sheet.Solid;
			return w == HaloSize && h == HaloSize ? Sheet.Halo : Sheet.Other;
		}
		switch (path) {
			case "effects/effects.png": return Sheet.Effects;
			case "effects/specks.png": return Sheet.Specks;
			case "effects/spell_icons.png": return Sheet.SpellIcons;
			case "effects/text_icons.png": return Sheet.TextIcons;
			case "interfaces/icons.png": return Sheet.Icons;
			case "sprites/items.png": case "custom/items_custom.png": return Sheet.Items;
			default: return Sheet.Other;
		}
	}

	/// The colour of a one-pixel texture, white for anything else.
	public Color32 SolidColor(GameTexture t) => t == null ? new Color32(255, 255, 255, 255) : Look(t).Solid;

	public FxIdentity Identify(VisualState v, GameTexture t) {
		if (v.Class == VisualClass.Text) return new FxIdentity { Kind = FxKind.Text };
		if (v.Class == VisualClass.Polygon) return new FxIdentity { Kind = FxKind.Polygon };
		if (t == null) return new FxIdentity { Kind = v.Class == VisualClass.Particle ? FxKind.Pixel : FxKind.Generic };
		var sheet = Look(t).Sheet;
		if (sheet == Sheet.Halo) {
			// ShieldHalo draws the halo with alpha * -p + p. A negative multiplier does not fit the protocol's bytes, but the
			// added alpha does, and only the shield adds any.
			return new FxIdentity { Kind = (v.Add & 255) > 130 ? FxKind.Shield : FxKind.Halo };
		}
		if (sheet == Sheet.Solid || v.Class == VisualClass.Particle) return new FxIdentity { Kind = FxKind.Pixel };
		return Identify(sheet, v.Frame.X, v.Frame.Y);
	}

	static FxIdentity Identify(Sheet sheet, int x, int y) {
		switch (sheet) {
			case Sheet.Effects: return new FxIdentity { Kind = EffectAt(x, y) };
			case Sheet.Specks: return new FxIdentity { Kind = FxKind.Speck, Sub = (byte)Mathf.Clamp(x / SpeckSheet.Size, 0, 17) };
			case Sheet.SpellIcons: return new FxIdentity { Kind = FxKind.SpellIcon, Sub = (byte)(x / 16) };
			case Sheet.TextIcons: return new FxIdentity { Kind = FxKind.StatusIcon };
			case Sheet.Items: return new FxIdentity { Kind = FxKind.Item };
			case Sheet.Icons: return new FxIdentity { Kind = IconAt(x, y) };
			default: return new FxIdentity { Kind = FxKind.Generic };
		}
	}

	// Effects.java
	static FxKind EffectAt(int x, int y) {
		if (x < 16) {
			if (y < 16) return FxKind.Ripple;
			return x < 6 ? FxKind.Surprise : x < 11 ? FxKind.Chain : FxKind.EtherealChain;
		}
		if (y < 8) return FxKind.Lightning;
		if (y < 16) return FxKind.Wound;
		return y < 23 ? FxKind.DeathRay : y < 30 ? FxKind.LightRay : FxKind.HealthRay;
	}

	// Icons.java
	static FxKind IconAt(int x, int y) {
		if (x < 16 && y >= 32 && y < 48) return FxKind.Target;
		if (y == 88 && x == 7) return FxKind.Sleep;
		if (y == 88 && x == 16) return FxKind.Investigate;
		if (y == 80 && x == 16) return FxKind.Alert;
		if (y == 80 && x == 24) return FxKind.Lost;
		return FxKind.Generic;
	}
}
}
