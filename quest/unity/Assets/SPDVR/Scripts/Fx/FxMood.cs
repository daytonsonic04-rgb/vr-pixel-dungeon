// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Fx {

/// The light and air of a region.
public struct MoodLook {
	public Color Ambient;      // light from everywhere
	public Color Fog;          // what distance fades to
	public Color Hero;         // the light the hero carries
	public Color Mote;         // dust in the air
	public float HeroPower, HeroRadius;   // cells
	public float FogStart, FogEnd;        // cells
	public float Motes;        // 0..1 of the full number
	public float MoteRise;     // cells per second, up
}

/// Chooses and blends the mood. The fog of war already hides what the hero cannot see; this only sets the tone, and in
/// first person it never hides anything within the hero's view distance.
public static class FxMood {
	// Level.Feeling
	public const int Chasm = 1, Water = 2, Grass = 3, Dark = 4;

	static Color C(int rgb) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

	public static MoodLook For(Region region, int feeling, int viewDistance) {
		var m = new MoodLook { HeroPower = 0.85f, HeroRadius = 7, Motes = 0.5f, MoteRise = 0.01f };
		switch (region) {
			case Region.Sewers: m.Ambient = C(0x5A6E62); m.Fog = C(0x0A120E); m.Hero = C(0xFFE2B8); m.Mote = C(0xA8C8B0); break;
			case Region.Prison: m.Ambient = C(0x5C5E70); m.Fog = C(0x0B0B12); m.Hero = C(0xFFDDB0); m.Mote = C(0xC8C0B0); m.Motes = 0.8f; break;
			case Region.Caves:  m.Ambient = C(0x70624E); m.Fog = C(0x120D07); m.Hero = C(0xFFE0B4); m.Mote = C(0xD8C090); m.Motes = 0.9f; break;
			case Region.City:   m.Ambient = C(0x6A6478); m.Fog = C(0x100D16); m.Hero = C(0xFFE6C8); m.Mote = C(0xD0C8E0); m.Motes = 0.6f; break;
			case Region.Halls:  m.Ambient = C(0x74504A); m.Fog = C(0x160605); m.Hero = C(0xFFD0A0); m.Mote = C(0xFF8040); m.MoteRise = 0.12f; m.Motes = 0.9f; break;
			default:            m.Ambient = C(0x808080); m.Fog = C(0x101010); m.Hero = C(0xFFF0DC); m.Mote = C(0xE0E0E0); break;
		}
		switch (feeling) {
			case Dark: m.Ambient *= 0.62f; m.Ambient.a = 1; m.HeroRadius = 5.5f; m.Motes *= 0.5f; break;
			case Water: m.Ambient = Color.Lerp(m.Ambient, C(0x5A7E92), 0.3f); m.Mote = Color.Lerp(m.Mote, C(0xA0D8F0), 0.6f); break;
			case Grass: m.Ambient = Color.Lerp(m.Ambient, C(0x6E8A50), 0.3f); m.Mote = Color.Lerp(m.Mote, C(0xD8F090), 0.7f); m.Motes = 1; break;
			case Chasm: m.MoteRise = Mathf.Max(m.MoteRise, 0.08f); m.Motes = Mathf.Max(m.Motes, 0.8f); break;
		}
		int see = Mathf.Clamp(viewDistance, 2, 12);
		m.FogStart = see + 0.5f;
		m.FogEnd = see + 9;
		return m;
	}

	public static MoodLook Lerp(in MoodLook a, in MoodLook b, float t) => new MoodLook {
		Ambient = Color.Lerp(a.Ambient, b.Ambient, t), Fog = Color.Lerp(a.Fog, b.Fog, t), Hero = Color.Lerp(a.Hero, b.Hero, t),
		Mote = Color.Lerp(a.Mote, b.Mote, t), HeroPower = Mathf.Lerp(a.HeroPower, b.HeroPower, t), HeroRadius = Mathf.Lerp(a.HeroRadius, b.HeroRadius, t),
		FogStart = Mathf.Lerp(a.FogStart, b.FogStart, t), FogEnd = Mathf.Lerp(a.FogEnd, b.FogEnd, t),
		Motes = Mathf.Lerp(a.Motes, b.Motes, t), MoteRise = Mathf.Lerp(a.MoteRise, b.MoteRise, t)
	};

	/// Writes the look into Unity's global light settings.
	public static void Apply(in MoodLook m, bool firstPerson, float cellSize) {
		RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
		// the model on the table must be readable as a whole
		RenderSettings.ambientLight = firstPerson ? m.Ambient : Color.Lerp(m.Ambient, Color.white, 0.35f);
		RenderSettings.fog = firstPerson;
		if (!firstPerson) return;
		RenderSettings.fogMode = FogMode.Linear;
		RenderSettings.fogColor = m.Fog;
		RenderSettings.fogStartDistance = m.FogStart * cellSize;
		RenderSettings.fogEndDistance = m.FogEnd * cellSize;
	}
}

/// Dust in the air round the player, first person only. Every mote has a fixed home in an endless grid of boxes, so the
/// dust stands still in the world while the player walks through it, and nothing has to be stored.
public static class FxMotes {
	const int Count = 70;
	const float Box = 7f; // cells

	static float Wrap(float home, float centre) {
		float d = home - centre;
		return centre + d - Box * Mathf.Floor(d / Box + 0.5f);
	}

	public static void Emit(FxBatcher to, LevelState level, in FxView view, in MoodLook m) {
		if (level == null || !view.FirstPerson) return;
		int n = (int)(Count * Mathf.Clamp01(m.Motes));
		uint rgb = FxColor.Pack(m.Mote);
		for (uint i = 0; i < n; i++) {
			float a = FxMath.Hash(i, 11), b = FxMath.Hash(i, 12), c = FxMath.Hash(i, 13), s = FxMath.Hash(i, 14);
			float t = view.Time;
			float x = Wrap(a * Box + 0.12f * Mathf.Sin(t * (0.2f + 0.2f * s) + s * 20), view.Head.x);
			float z = Wrap(b * Box + 0.12f * Mathf.Cos(t * (0.17f + 0.2f * c) + c * 20), view.Head.z);
			float y = Mathf.Repeat(c * 1.4f + t * m.MoteRise * (0.5f + s), 1.4f) + 0.05f;
			int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(-z);
			if (!level.Inside(cx, cy)) continue;
			int cell = level.Cell(cx, cy);
			if (!level.Visible(cell) || Terrain.IsWall(level.Terrain[cell])) continue; // dust must not show where rooms are
			var p = new Vector3(x, y, z);
			float edge = Mathf.Clamp01((Box * 0.5f - Mathf.Max(Mathf.Abs(x - view.Head.x), Mathf.Abs(z - view.Head.z))) * 2);
			float glint = 0.35f + 0.25f * Mathf.Sin(t * (0.6f + s) + a * 30);
			float size = 0.006f + 0.006f * s;
			to.Add(FxShape.Glow, FxBlend.Additive, null, p, FxMath.Face(p, view.Head), new Vector3(size, size, size) * 2.2f,
				new Vector4(0, 0, 1, 1), FxColor.WithAlpha(rgb, glint * edge * Mathf.Min(1, y * 5)));
		}
	}
}

/// Dust that trickles down while the dungeon shakes: the shake itself must not move the player's view.
public static class FxRubble {
	public static void Emit(FxBatcher to, LevelState level, in FxView view, float power) {
		if (level == null || power <= 0.02f) return;
		int n = (int)(60 * Mathf.Clamp01(power * 1.5f));
		for (uint i = 0; i < n; i++) {
			float s = FxMath.Hash(i, 41), t = view.Time * (0.9f + 0.5f * s) + s * 9;
			uint life = (uint)Mathf.FloorToInt(t); // each grain falls once a second, every time somewhere else
			float f = t - life, x = view.Head.x + (FxMath.Hash(i + life * 97, 42) - 0.5f) * 6, z = view.Head.z + (FxMath.Hash(i + life * 97, 43) - 0.5f) * 6;
			int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(-z);
			if (!level.Inside(cx, cy) || !level.Visible(level.Cell(cx, cy)) || Terrain.IsWall(level.Terrain[level.Cell(cx, cy)])) continue;
			var p = new Vector3(x, Coords.WallHeight * (1 - f * f), z);
			float size = 0.014f + 0.02f * s;
			to.Add(FxShape.Solid, FxBlend.Normal, null, p, FxMath.Yaw(s * 360 + f * 200), new Vector3(size, size, size), new Vector4(0, 0, 1, 1),
				FxColor.Pack(0x9A8E7C, 0.8f * Mathf.Min(1, power * 4)));
		}
	}
}

/// Packed 0xRRGGBBAA colours, as in the protocol.
public static class FxColor {
	public const uint White = 0xFFFFFFFF, NoAdd = 0x80808080;
	static uint B(float v) => (uint)(Mathf.Clamp01(v) * 255 + 0.5f);
	public static uint Pack(Color c) => B(c.r) << 24 | B(c.g) << 16 | B(c.b) << 8 | B(c.a);
	public static uint Pack(int rgb, float a) => (uint)rgb << 8 | B(a);
	public static uint WithAlpha(uint c, float a) => c & 0xFFFFFF00 | B(a);
	public static uint ScaleAlpha(uint c, float k) => c & 0xFFFFFF00 | (uint)Mathf.Clamp((c & 255) * k + 0.5f, 0, 255);
	public static int Rgb(uint c) => (int)(c >> 8);
	public static Vector3 Vec(int rgb) => new Vector3((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
	public static uint Mix(uint a, uint b, float t) {
		uint r = 0;
		for (int s = 0; s < 32; s += 8) {
			float v = Mathf.Lerp(a >> s & 255, b >> s & 255, t);
			r |= (uint)(v + 0.5f) << s;
		}
		return r;
	}
	/// The colour that mul and add give on a white texture.
	public static uint OnWhite(uint mul, uint add, Color32 tex) {
		uint r = 0;
		for (int s = 24, i = 0; s >= 0; s -= 8, i++) {
			float t = i == 0 ? tex.r : i == 1 ? tex.g : i == 2 ? tex.b : tex.a;
			float v = t * (mul >> s & 255) / 255f + ((int)(add >> s & 255) - 128) * 255f / 127f;
			r |= (uint)(Mathf.Clamp(v, 0, 255) + 0.5f) << s;
		}
		return r;
	}
}
}
