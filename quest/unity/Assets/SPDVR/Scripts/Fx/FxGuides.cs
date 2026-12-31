// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Fx {

/// Why an arrow at the edge of view is there; a later one is more urgent.
public enum GuideKind : byte { None, Enemy, Focus, Danger }

/// Two arrows, at the left and the right of the view, for what the 2D game shows on its screen and the player cannot see
/// because it is beside or behind him. Pure logic: Begin, Add everything, End, then draw the sides.
public sealed class EdgeArrows {
	public struct Side {
		public GuideKind Kind;
		public float Alpha;
		/// 0 beside the player .. 1 right behind him.
		public float Behind;
	}
	/// [0] left, [1] right.
	public readonly Side[] Sides = new Side[2];
	readonly Side[] want = new Side[2];

	/// Within about 45 degrees left and right of where the head points.
	public static bool InView(in FxView view, Vector3 at) => Ahead(view, at) > 0.7f;

	/// Cosine of the horizontal angle between the view and a point; 1 for what is right above or below.
	static float Ahead(in FxView view, Vector3 at) {
		float x = at.x - view.Head.x, z = at.z - view.Head.z, m = Mathf.Sqrt(x * x + z * z);
		float f = Mathf.Sqrt(view.Forward.x * view.Forward.x + view.Forward.z * view.Forward.z);
		return m < 0.3f || f < 0.05f ? 1 : (x * view.Forward.x + z * view.Forward.z) / (m * f);
	}

	public void Begin() { want[0] = want[1] = default; }

	/// Does nothing for what is in view.
	public void Add(in FxView view, Vector3 at, GuideKind kind, float strength) {
		float ahead = Ahead(view, at);
		if (ahead > 0.7f || strength <= 0) return;
		float side = (at.x - view.Head.x) * view.Forward.z - (at.z - view.Head.z) * view.Forward.x;
		ref var w = ref want[side >= 0 ? 1 : 0];
		if (kind < w.Kind || kind == w.Kind && strength <= w.Alpha) return;
		w.Kind = kind; w.Alpha = Mathf.Min(strength, 1); w.Behind = Mathf.Clamp01((-0.5f - ahead) * 2);
	}

	public void End(float dt) {
		for (int i = 0; i < 2; i++) {
			ref var s = ref Sides[i];
			var w = want[i];
			if (w.Kind != GuideKind.None) {
				if (s.Kind != w.Kind && s.Alpha < 0.02f) s.Behind = w.Behind;
				s.Kind = w.Kind;
				s.Behind = Mathf.MoveTowards(s.Behind, w.Behind, dt * 4);
			}
			s.Alpha = Mathf.MoveTowards(s.Alpha, w.Alpha, dt * 4);
			if (s.Alpha <= 0) s.Kind = GuideKind.None;
		}
	}
}

/// What the game turns its camera to (Camera.panFollow, panTo) gets a pointer for a moment: here nobody turns the
/// player's head.
public sealed class FocusModel {
	public const float Seconds = 2.5f;
	int charId = -1, cell = -1;
	float left;

	public void Set(int charId, int cell) { this.charId = charId; this.cell = cell; left = charId >= 0 || cell >= 0 ? Seconds : 0; }
	public void Clear() { left = 0; }

	/// True while there is something to point at; at: over the head of the character, or over the cell. Never the hero, and
	/// never a cell that the player has not seen.
	public bool Update(GameState s, float dt, out Vector3 at, out float alpha) {
		at = default; alpha = 0;
		if (left <= 0) return false;
		left -= dt;
		if (charId >= 0) {
			if (!s.CharById.TryGetValue(charId, out var c) || c == s.Hero || c.Has(CharFlags.Dying)) { left = 0; return false; }
			at = FxPlacer.Middle(c);
			at.y = FxPlacer.Top(c) + 0.45f;
		} else {
			if (s.Level == null || !s.Level.Valid(cell) || !s.Level.Known(cell)) { left = 0; return false; }
			at = Coords.CellCentre(cell, s.Level.Width, 0.9f);
		}
		alpha = Mathf.Clamp01(left / 0.5f) * Mathf.Clamp01((Seconds - left) / 0.15f);
		return alpha > 0;
	}
}

/// What the hero suffers from that the player should feel, most urgent first.
public enum HeroEffect : byte { Frozen, Burning, Paralysed, Blind, Rooted, Vertigo, Charmed, Hexed, Slowed, Chilled, Darkened, Marked, Levitating, Invisible, Count }

/// How the edge of view shows it: all round, from the floor up, reaching further in, or broken into bands.
public enum EdgeStyle : byte { All, Below, Wide, Bands }

/// The colours the hands and what they hold should have. Get it with GameContext.Get<IHeroLook>().
/// As everywhere in the protocol: picture * HandMul + HandAdd, gamma; the alpha of HandMul is opacity.
public interface IHeroLook {
	Color HandMul { get; }
	Vector4 HandAdd { get; }
}

/// In first person the hero's own sprite is out of sight, and with it everything the 2D game shows on it. This turns
/// states and buffs into a tint of the hands and a glow at the edge of view. Several at once take turns.
public sealed class HeroFeel : IHeroLook {
	const float Turn = 2.2f; // seconds each

	struct Look { public Color Edge; public EdgeStyle Style; public Color Mul; public Vector4 Add; }
	static Look L(float r, float g, float b, float a, EdgeStyle style, float tint, float opacity = 1) => new Look {
		Edge = new Color(r, g, b, a), Style = style, Mul = new Color(1 - tint, 1 - tint, 1 - tint, opacity), Add = new Vector4(r * tint, g * tint, b * tint, 0) };

	static readonly Look[] looks = {
		L(0.7f, 0.88f, 1, 0.6f, EdgeStyle.All, 0.65f),        // frozen
		L(1, 0.45f, 0.1f, 0.5f, EdgeStyle.Below, 0.45f),      // burning
		L(1, 0.95f, 0.4f, 0.45f, EdgeStyle.All, 0.4f),        // paralysed
		L(0, 0, 0, 0.6f, EdgeStyle.Wide, 0.55f),              // blind
		L(0.33f, 0.45f, 0.12f, 0.55f, EdgeStyle.Below, 0.4f), // rooted
		L(0.55f, 0.75f, 0.35f, 0.4f, EdgeStyle.Bands, 0.3f),  // vertigo; the bands stand still, moving ones would make it real
		L(1, 0.4f, 0.65f, 0.35f, EdgeStyle.All, 0.35f),       // charmed
		L(0.5f, 0.1f, 0.65f, 0.5f, EdgeStyle.Bands, 0.4f),    // hexed
		L(1, 0.33f, 0.2f, 0.3f, EdgeStyle.Bands, 0.25f),      // slowed: the colour of its icon
		L(0.7f, 0.88f, 1, 0.35f, EdgeStyle.All, 0.35f),       // chilled
		L(0, 0, 0, 0.6f, EdgeStyle.All, 0.5f),                // darkened
		L(0.27f, 0, 0.3f, 0.45f, EdgeStyle.All, 0.4f),        // marked
		L(0.6f, 0.8f, 1, 0.25f, EdgeStyle.Below, 0.12f),      // levitating
		L(0.6f, 0.75f, 0.9f, 0.3f, EdgeStyle.All, 0, 0.4f),   // invisible: as see-through as the sprite
	};

	/// Bit per HeroEffect. states: bits of CharSprite.State; the rest has no state and is known by its icon (BuffIndicator).
	public static uint Effects(uint states, List<BuffState> buffs) {
		uint e = 0;
		void If(int state, HeroEffect what) { if ((states & 1u << state) != 0) e |= 1u << (int)what; }
		If(0, HeroEffect.Burning); If(1, HeroEffect.Levitating); If(2, HeroEffect.Invisible); If(3, HeroEffect.Paralysed); If(4, HeroEffect.Frozen);
		If(6, HeroEffect.Chilled); If(7, HeroEffect.Darkened); If(8, HeroEffect.Marked); If(11, HeroEffect.Charmed);
		for (int i = 0; i < buffs.Count; i++) switch (buffs[i].Icon) {
			case 16: e |= 1u << (int)HeroEffect.Blind; break;
			case 11: e |= 1u << (int)HeroEffect.Rooted; break;
			case 33: e |= 1u << (int)HeroEffect.Vertigo; break;
			case 21: e |= 1u << (int)HeroEffect.Charmed; break;
			case 47: e |= 1u << (int)HeroEffect.Hexed; break;
			case 7: if (IsSlow(buffs[i].Tint)) e |= 1u << (int)HeroEffect.Slowed; break;
		}
		if ((e & 1u << (int)HeroEffect.Frozen) != 0) e &= ~(1u << (int)HeroEffect.Paralysed | 1u << (int)HeroEffect.Chilled); // Frost sets them all
		return e;
	}

	/// The hourglass icon serves a dozen buffs, most of them good; Slow is the one tinted (1, 0.33, 0.2).
	static bool IsSlow(uint rgba) => Math.Abs((int)(rgba >> 24) - 255) <= 3 && Math.Abs((int)(rgba >> 16 & 255) - 84) <= 3 && Math.Abs((int)(rgba >> 8 & 255) - 51) <= 3;

	int shown = -1;
	float strength, since;

	/// The effect on display, or -1, and how far it has come up, 0..1.
	public int Shown => shown;
	public float Strength => strength;
	public Color Edge { get { if (shown < 0) return new Color(0, 0, 0, 0); var c = looks[shown].Edge; c.a *= strength; return c; } }
	public EdgeStyle Style => shown < 0 ? EdgeStyle.All : looks[shown].Style;
	public Color HandMul { get { if (shown < 0) return new Color(1, 1, 1, 1); var m = looks[shown].Mul; return new Color(1 + (m.r - 1) * strength, 1 + (m.g - 1) * strength, 1 + (m.b - 1) * strength, 1 + (m.a - 1) * strength); } }
	public Vector4 HandAdd => shown < 0 ? new Vector4(0, 0, 0, 0) : looks[shown].Add * strength;

	public void Update(float dt, uint effects) {
		since += dt;
		int want = shown;
		if (shown < 0 || (effects & 1u << shown) == 0) want = Next(effects, -1);
		else if (since > Turn) want = Next(effects, shown);
		if (want == shown) { strength = Mathf.MoveTowards(strength, shown < 0 ? 0 : 1, dt * 5); if (since > Turn) since = 0; return; }
		strength = Mathf.MoveTowards(strength, 0, dt * 5);
		if (strength > 0) return;
		shown = want; since = 0;
	}

	/// The effect after this one, going round; -1 if there is none.
	static int Next(uint effects, int after) {
		const int n = (int)HeroEffect.Count;
		for (int i = 1; i <= n; i++) { int k = (after + i) % n; if ((effects & 1u << k) != 0) return k; }
		return -1;
	}
}
}
