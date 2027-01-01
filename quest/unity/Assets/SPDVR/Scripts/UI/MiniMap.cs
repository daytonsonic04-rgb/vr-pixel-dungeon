// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.UI {

/// The original game seen from above, with all that the player knows of the floor, at the top left of his view and fixed to his head:
/// its tiles, things, creatures and fog. North is up. The player alone is not his picture but an arrow that points where he faces.
public sealed class MiniMap {
	/// Where its middle is in the view, how large it is, degrees, and how far away, metres.
	public const float Yaw = -19, Pitch = 10, Degrees = 22, Distance = 1.2f;
	const float Side = 100, Pad = 2;
	/// A floor of which little is known is not blown up beyond this many cells.
	const int Least = 12;
	/// On a large floor a creature would be a speck: it is never smaller than this on the board, and then stands on its cell's lower edge.
	const float Figures = 5.5f;
	const string RaisedSheet = "environment/raised_terrain.png";

	static readonly Color32 Board = new Color32(0, 0, 0, 205), White = new Color32(255, 255, 255, 255), Hero = new Color32(77, 255, 106, 255), Rim = new Color32(0, 0, 0, 255);

	readonly Transform camera;
	readonly int queue;
	readonly GameTextures textures;
	readonly LevelPicture floor;
	readonly UiDrawable board, picture, over, overRaised, arrow;
	readonly List<UiDrawable> sprites = new List<UiDrawable>();
	readonly List<int> sheets = new List<int>();
	readonly UiMesh mesh = new UiMesh();
	readonly PixelSheet sheet = new PixelSheet { Ref = new Vector2(Side / 2, Side / 2), Mpp = 2 * Distance * Mathf.Tan(Degrees / 2 * Mathf.Deg2Rad) / Side };
	LevelState level;
	bool shown;
	int drawn, pointed = -1;

	/// The part of the floor that is shown, in cells.
	public RectInt Known { get; private set; }
	public bool Shown => shown;
	/// The way the arrow points, degrees clockwise from the top of the map.
	public float Arrow { get; private set; }
	public LevelPicture Floor => floor;

	public MiniMap(Transform camera, GameTextures textures, int queue) {
		this.camera = camera; this.textures = textures; this.queue = queue;
		floor = new LevelPicture(textures);
		board = Part("Mini map", 0, 0);
		picture = Part("Mini map floor", 3, 1);
		over = Part("Mini map walls", 3, 3); // what stands before creatures and things
		overRaised = Part("Mini map grass", 3, 4);
		arrow = Part("Mini map arrow", 0, 5);
	}
	/// Metres of one of the board's hundred units.
	public float Mpp => sheet.Mpp;
	UiDrawable Part(string name, int mode, int order) {
		var d = new UiDrawable(name, camera, UiAssets.WidgetMaterial(mode), queue + order) { Visible = false, Over = true };
		d.T.localPosition = UiPose.Dir(Yaw, Pitch) * Distance;
		d.T.localRotation = UiPose.Look(Yaw, Pitch);
		return d;
	}

	public void Changed(List<int> cells) => floor.Changed(cells);
	public void CustomChanged() => floor.All();

	public void Hide() { if (shown) Show(false); }
	void Show(bool on) {
		shown = on;
		board.Visible = picture.Visible = over.Visible = overRaised.Visible = arrow.Visible = on;
		for (int i = 0; i < sprites.Count; i++) sprites[i].Visible = on && i < sheets.Count;
	}

	/// The picture is kept up to date also while it is hidden.
	public void Work(GameState s) {
		if (s.Level != level) { level = s.Level; Known = default; floor.Begin(level, s.CustomTiles); picture.Mat.mainTexture = floor.Tex; }
		if (floor.Work()) Fit();
	}

	/// facing: where the player looks, degrees clockwise from north.
	public void Tick(GameState s, float facing) {
		if (level == null || Known.width == 0) { Hide(); return; }
		if (!shown) Show(true);
		Arrow = Mathf.Repeat(facing, 360);
		int now = Moving(s);
		if (now != drawn) { drawn = now; Draw(s); }
		now = Mathf.RoundToInt(Arrow) + s.Hero.Cell * 400;
		if (now == pointed) return;
		pointed = now;
		mesh.Clear();
		Vector2 at = At(s.Hero.Cell % level.Width, s.Hero.Cell / level.Width);
		float size = Mathf.Max(2.5f, Unit * 0.38f);
		Pointer(at, size * 1.35f, 0.3f, Rim); Pointer(at, size, 0.35f, Hero);
		mesh.Apply(arrow.Mesh);
	}

	/// The size of a cell on the board: the whole known floor always fits.
	float Unit => (Side - 2 * Pad) / Mathf.Max(Least, Mathf.Max(Known.width, Known.height));
	/// Where the middle of a cell is on the board, y down.
	public Vector2 At(float x, float y) =>
		new Vector2(Side / 2 + (x + 0.5f - Known.x - Known.width * 0.5f) * Unit, Side / 2 + (y + 0.5f - Known.y - Known.height * 0.5f) * Unit);

	void Fit() {
		int w = level.Width, h = level.Height, x0 = w, y0 = h, x1 = -1, y1 = -1;
		for (int c = 0; c < level.Length; c++) {
			if (!level.Known(c)) continue;
			int x = c % w, y = c / w;
			x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
		}
		Known = x1 < 0 ? default : new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
		drawn = pointed = -1;
		if (x1 < 0) return;
		mesh.Clear();
		Vector2 a = At(x0 - 0.5f, y0 - 0.5f);
		mesh.Quad(sheet, a.x - Pad, a.y - Pad, Known.width * Unit + 2 * Pad, Known.height * Unit + 2 * Pad, 0, Board);
		mesh.Apply(board.Mesh);
		mesh.Clear();
		mesh.Quad(sheet, a.x, a.y, Known.width * Unit, Known.height * Unit, 0, White,
			new Vector4((float)x0 / w, 1 - (float)(y1 + 1) / h, (float)(x1 + 1) / w, 1 - (float)y0 / h));
		mesh.Apply(picture.Mesh);
	}

	// ---- things and creatures: the game's own pictures, where the game has them

	static bool IsThing(VisualState v) => v.Layer == VisualLayer.Heap && v.Class == VisualClass.Image;
	/// Whoever the game shows: it sends nobody else.
	bool IsThere(GameState s, CharState c) => c != s.Hero && (c.Mul & 255) > 0 && level.Valid(c.Cell);

	int Moving(GameState s) {
		unchecked {
			int h = Known.GetHashCode();
			for (int i = 0; i < s.Visuals.Count; i++) { var v = s.Visuals[i]; if (IsThing(v)) h = Add(h, v.Frame, v.SmoothX, v.SmoothY, v.Mul); }
			for (int i = 0; i < s.Chars.Count; i++) { var c = s.Chars[i]; if (IsThere(s, c)) h = Add(h, c.Frame, c.SmoothX, c.SmoothY, c.Mul) + (int)(c.Flags & CharFlags.FlipH); }
			return h;
		}
	}
	static int Add(int h, in TexFrame f, float x, float y, uint mul) => unchecked((((h * 31 + f.GetHashCode()) * 31 + Mathf.RoundToInt(x * 2)) * 31 + Mathf.RoundToInt(y * 2)) * 31 + (int)mul);

	void Draw(GameState s) {
		sheets.Clear();
		for (int i = 0; i < s.Visuals.Count; i++) if (IsThing(s.Visuals[i])) Sheet(s.Visuals[i].Frame.TexId);
		for (int i = 0; i < s.Chars.Count; i++) if (IsThere(s, s.Chars[i])) Sheet(s.Chars[i].Frame.TexId);
		while (sprites.Count < sheets.Count) sprites.Add(Part("Mini map figures", 3, 2));
		for (int k = 0; k < sprites.Count; k++) {
			sprites[k].Visible = k < sheets.Count;
			if (k >= sheets.Count) continue;
			var t = textures.Get(sheets[k]);
			sprites[k].Mat.mainTexture = t.Tex;
			mesh.Clear();
			for (int i = 0; i < s.Visuals.Count; i++) { var v = s.Visuals[i]; if (IsThing(v)) Figure(t, v.Frame, v.SmoothX, v.SmoothY, v.W, v.H, v.Mul, v.Has(VisualFlags.FlipH)); }
			for (int i = 0; i < s.Chars.Count; i++) { var c = s.Chars[i]; if (IsThere(s, c)) { float big = Larger(c); Figure(t, c.Frame, c.SmoothX, c.SmoothY - c.H * (big - 1) / 2, c.W * big, c.H * big, c.Mul, c.Has(CharFlags.FlipH), true); } }
			mesh.Apply(sprites[k].Mesh);
		}
		Before(s, over, textures.Load(level.TilesTexture), false);
		Before(s, overRaised, textures.Load(RaisedSheet), true);
	}
	void Sheet(int id) { if (!sheets.Contains(id) && textures.Get(id)?.Tex != null) sheets.Add(id); }

	float Larger(CharState c) => Mathf.Clamp(Figures / Mathf.Max(0.01f, Mathf.Max(c.W, c.H) / 16 * Unit), 1, 6);

	void Figure(GameTexture t, in TexFrame f, float x, float y, float w, float h, uint mul, bool flip, bool creature = false) {
		if (f.TexId != t.Id) return;
		Color32 c = TintUtil.Rgba(mul);
		Vector4 uv = t.UvRect(f);
		if (flip) { float l = uv.x; uv.x = uv.z; uv.z = l; }
		Vector2 a = At((x - w / 2) / 16 - 0.5f, (y - h / 2) / 16 - 0.5f);
		mesh.Quad(sheet, a.x, a.y, w / 16 * Unit, h / 16 * Unit, 0, creature ? c : Dimmed(c, Mathf.FloorToInt(x / 16), Mathf.FloorToInt(y / 16)), uv);
	}
	/// The fog lies over everything.
	Color32 Dimmed(Color32 c, int x, int y) {
		if (!level.Inside(x, y)) return c;
		int light = 255 - (int)(level.Fog[x + y * level.Width] >> 24);
		return new Color32((byte)(c.r * light / 255), (byte)(c.g * light / 255), (byte)(c.b * light / 255), c.a);
	}

	/// The upper edge of a wall or of tall grass covers the feet of whoever stands behind it: that tile once more, over the figures.
	void Before(GameState s, UiDrawable d, GameTexture t, bool raised) {
		d.Mat.mainTexture = t.Tex;
		mesh.Clear();
		for (int i = 0; i < s.Visuals.Count; i++) { var v = s.Visuals[i]; if (IsThing(v)) Before(t, raised, v.SmoothX, v.SmoothY, v.W, v.H); }
		for (int i = 0; i < s.Chars.Count; i++) { var c = s.Chars[i]; if (IsThere(s, c) && Larger(c) <= 1) Before(t, raised, c.SmoothX, c.SmoothY, c.W, c.H); }
		mesh.Apply(d.Mesh);
	}
	void Before(GameTexture t, bool raised, float x, float y, float w, float h) {
		int x1 = Mathf.CeilToInt((x + w / 2) / 16), y1 = Mathf.CeilToInt((y + h / 2) / 16);
		for (int v = Mathf.FloorToInt((y - h / 2) / 16); v < y1; v++) for (int u = Mathf.FloorToInt((x - w / 2) / 16); u < x1; u++) {
			if (!level.Inside(u, v)) continue;
			int c = u + v * level.Width, tile = raised ? LevelPicture.RaisedOf(level, c) : LevelPicture.WallOf(level, c), columns = t.Width / 16;
			if (tile < 0 || columns == 0) continue;
			Vector2 a = At(u - 0.5f, v - 0.5f);
			mesh.Quad(sheet, a.x, a.y, Unit, Unit, 0, Dimmed(White, u, v), t.UvRect(tile % columns * 16, tile / columns * 16, 16, 16));
		}
	}

	void Pointer(Vector2 at, float size, float notch, Color32 c) {
		float a = Arrow * Mathf.Deg2Rad;
		Vector2 f = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * size, r = new Vector2(-f.y, f.x) * 0.72f;
		Vector2 tip = at + f, back = at - f * 0.7f, mid = back + f * notch;
		Vector3 T(Vector2 p) => sheet.PixelPoint(p.x, p.y, 0);
		mesh.Triangle(T(tip), T(back + r), T(mid), c);
		mesh.Triangle(T(tip), T(mid), T(back - r), c);
	}

	public void Dispose() {
		floor.Dispose(); board.Dispose(); picture.Dispose(); over.Dispose(); overRaised.Dispose(); arrow.Dispose();
		for (int i = 0; i < sprites.Count; i++) sprites[i].Dispose();
	}
}
}
