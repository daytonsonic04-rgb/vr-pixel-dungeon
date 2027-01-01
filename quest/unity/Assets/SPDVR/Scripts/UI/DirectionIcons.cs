// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.UI {

/// The ring of direction icons: the game's own pictures of what the player has seen on this floor, each in a round frame where
/// its thing is, with the distance. Pressing one is a click on its cell. What is out of view waits in small circles at the sides
/// of the view, each with its distance as well; to choose it one has to face it. What is where is decided by DirectionFinder and DirectionRing.
public sealed class DirectionIcons : UiPanel {
	/// Metres from the head: as the inventory, which would otherwise stand before them for a hand that points from below.
	public const float Distance = PanelLayout.BarDistance;
	/// Degrees as the eye sees them. The picture, a square, just fits into the circle.
	public const float Radius = 1.6f, Picture = Radius * 1.414f;
	/// The area that is hit, in radii; while aiming a throw must not go astray to it.
	public const float HitShare = 1.6f, HitAiming = 1.05f;
	/// From the middle of the icons down to the lower end of the numbers.
	public const float Below = 2.45f;
	const float PerDegree = 10; // pixels of an icon's own sheet
	const float Rim = Radius + 0.12f, ArrowAt = Radius + 0.55f, ArrowSize = 0.62f, NumberSize = 1.35f;
	public const float NumberAt = 1.85f, NumberH = 1.15f;
	const float NameAt = 3.7f, NameSize = 1.5f;

	static readonly Color32 White = new Color32(255, 255, 255, 255), Sees = Opaque(Fx.FxSystem.EnemyArrow), Unaware = UiColors.WithAlpha(Sees, 0.5f);
	static Color32 Opaque(Color32 c) { c.a = 255; return c; }

	public readonly DirectionFinder Finder = new DirectionFinder();
	public readonly DirectionRing Ring = new DirectionRing();
	public Action<int> Pressed;
	public Action<int, float, float> Haptic;
	/// Panels that hang before the ring: smallest and largest yaw and pitch, seen from its middle. Icons behind them give way.
	public readonly List<Vector4> Covers = new List<Vector4>();
	/// The hot bar, in the same way. Icons stand over it, but it can hang where a clump would go under a panel.
	public Vector4 Bar;
	/// The share of its distance that the walls leave for something at a yaw and pitch; null: no walls.
	public Func<float, float, float> Room;
	public bool Aiming;

	/// Where the head points, in the rig; and how far the rig is turned in the dungeon.
	float head, heading, lowest = -32.5f;

	readonly Transform root;
	readonly UiDrawable shapes, text, nameBack, name;
	readonly List<UiDrawable> pictures = new List<UiDrawable>();
	readonly List<int> sheets = new List<int>();
	readonly Dictionary<long, float> shares = new Dictionary<long, float>(), hidden = new Dictionary<long, float>();
	readonly List<long> old = new List<long>();
	readonly GameTextures textures;
	readonly int queue;
	readonly UiMesh mesh = new UiMesh();
	readonly long[] hover = { -1, -1 };
	int drawn, labelled, fontVersion = -1, nameVersion = -1;
	bool over;
	/// Seen through the body that fades before them.
	public bool Through;

	public DirectionIcons(Transform parent, GameTextures textures, int queue) {
		this.textures = textures; this.queue = queue;
		root = new GameObject("Direction icons").transform;
		root.SetParent(parent, false);
		shapes = New("Frames", 1, 0); text = New("Numbers", 1, 2); nameBack = New("Name's back", 1, 3); name = New("Name", 1, 4);
		shapes.Mat.mainTexture = nameBack.Mat.mainTexture = Shapes;
		Bounds = new PxRect(-60, -60, 120, 120);
		Pokeable = false; // it hangs where a weapon is swung
		Shown = false;
		root.gameObject.SetActive(false);
	}
	UiDrawable New(string what, int mode, int order) => new UiDrawable(what, root, UiAssets.WidgetMaterial(mode), queue + order) { Over = over };

	public void Show(bool on) {
		if (Shown == on) return;
		Shown = on;
		root.gameObject.SetActive(on);
		hover[0] = hover[1] = -1;
		hit = null;
		drawn = labelled = 0;
		if (!on) { Ring.Clear(); shares.Clear(); hidden.Clear(); }
	}

	// ---------------------------------------------------------------- where each is

	/// middle: in the rig; headYaw: in the rig, heading: that of the rig's own forward direction in the dungeon; lowest: pitch of
	/// the middle of the lowest icons; tilt: how the head leans from upright, at that yaw. Once per frame while it is shown, after Finder has collected.
	public void Tick(Vector3 middle, float headYaw, float heading, float lowest, float dt, Quaternion tilt) {
		root.localPosition = middle; root.localRotation = tilt;
		Pose = new UiPose(middle, tilt);
		head = headYaw; this.heading = heading; this.lowest = lowest;
		for (int h = 0; h < 2; h++) Ring.Low[h] = Covered(h);
		Ring.Update(Finder.Things, LazyFollow.Wrap(headYaw + heading), dt, hover[0], hover[1]);
		Settle(dt);
		crowd = drawn == 0 ? Crowded(Ring.Slots.Count) : Mathf.MoveTowards(crowd, Crowded(Ring.Slots.Count), dt);
		int now = Look();
		if (now != drawn) { drawn = now; Draw(); }
		Label();
	}

	/// Log and bag come down with the view of one who looks down, and the clumps under them too.
	/// Whether a panel hangs where the clump of a side would be; then it goes right under that panel, or over it where the hot
	/// bar is in the way.
	bool Covered(int side) {
		if (Ring.Count[side] == 0) return false;
		float was = Ring.LowLift[side];
		Ring.LowLift[side] = Ring.Usual;
		float slack = Ring.Low[side] ? 1.5f : 0, half = DirectionRing.ClumpHalf + slack, at = lowest + Ring.Usual;
		float inner = DirectionRing.ClumpOuter - DirectionRing.Columns(Ring.Count[side]) * 3.1f - 2, outer = DirectionRing.ClumpOuter + 2;
		float left = head + (side == 0 ? -outer : inner) - slack, right = head + (side == 0 ? -inner : outer) + slack, bottom = Under(left, right, at - half, at + half, out float top);
		if (bottom == float.MaxValue) return false;
		float lift = Mathf.Clamp(bottom - 0.5f - DirectionRing.ClumpHalf - lowest, -28, 3), space = was > Ring.Usual ? 2 : 0;
		if (Beside(Bar, left, right) < space && lowest + lift - DirectionRing.ClumpHalf < Bar.w) lift = top + 0.5f + DirectionRing.ClumpHalf - lowest;
		Ring.LowLift[side] = lift;
		return true;
	}

	/// How far a panel is beside an area, degrees; negative when they share a part of their width.
	static float Beside(Vector4 c, float left, float right) => Mathf.Abs(LazyFollow.Wrap((left + right - c.x - c.y) * 0.5f)) - (c.y - c.x + right - left) * 0.5f;
	bool Behind(float left, float right, float bottom, float top) => Under(left, right, bottom, top, out _) != float.MaxValue;
	/// The lower end of the panels before such an area, or MaxValue if there is none; and their upper end.
	float Under(float left, float right, float bottom, float top, out float high) {
		float low = float.MaxValue;
		high = float.MinValue;
		for (int i = 0; i < Covers.Count; i++) {
			var c = Covers[i];
			if (bottom >= c.w || top <= c.z) continue;
			if (Beside(c, left, right) < 0) { low = Mathf.Min(low, c.z); high = Mathf.Max(high, c.w); }
		}
		return low;
	}

	/// Walls push icons nearer and panels hide them, both smoothly.
	void Settle(float dt) {
		bool near = Through;
		for (int i = 0; i < Ring.Slots.Count; i++) {
			var s = Ring.Slots[i];
			float yaw = head + s.Yaw, pitch = lowest + s.Lift, want = Room != null ? Room(yaw, pitch) : 1;
			if (!shares.TryGetValue(s.Thing.Key, out float share)) share = want;
			shares[s.Thing.Key] = share = want < share ? Mathf.Max(want, share - dt * 6) : Mathf.Min(want, share + dt * 1.2f);
			near |= share < 0.999f;
			bool behind = s.Clumped < 0.5f && Behind(yaw - Radius, yaw + Radius, pitch - Radius, pitch + Radius);
			if (!hidden.TryGetValue(s.Thing.Key, out float h)) h = behind ? 1 : 0;
			hidden[s.Thing.Key] = Mathf.MoveTowards(h, behind ? 1 : 0, dt * 6);
		}
		if (shares.Count > Ring.Slots.Count + 32) { shares.Clear(); hidden.Clear(); } // of things long gone
		if (near == over) return;
		over = shapes.Over = text.Over = nameBack.Over = name.Over = near;
		for (int i = 0; i < pictures.Count; i++) pictures[i].Over = near;
	}
	float ShareOf(DirectionRing.Slot s) => shares.TryGetValue(s.Thing.Key, out float v) ? v : 1;
	/// 1: as it should be .. 0: a panel hangs before it.
	float FreeOf(DirectionRing.Slot s) => hidden.TryGetValue(s.Thing.Key, out float v) ? 1 - v : 1;

	/// From the middle of the ring to an icon.
	Vector3 Way(DirectionRing.Slot s) => UiPose.Dir(head + s.Yaw, lowest + s.Lift);
	static UiPose PoseAt(Vector3 way, float share) => UiPose.Facing(way * (Distance * share), Vector3.zero);
	static PixelSheet SheetOf(float share, float size = 1) => new PixelSheet { Mpp = Distance * share * size * Mathf.Deg2Rad / PerDegree };
	/// Of an icon, in the rig.
	public Vector3 PointOf(DirectionRing.Slot s) => Pose.Pos + Pose.Rot * Way(s) * (Distance * ShareOf(s));
	public bool CanBeHit(DirectionRing.Slot s) => !s.Out && s.Clumped < 0.3f && FreeOf(s) > 0.5f;

	// ---------------------------------------------------------------- the picture

	/// Changes with all that is drawn.
	int Look() {
		int h = (17 + Ring.Slots.Count * 31 + UiAssets.FontVersion) * 31 + Mathf.RoundToInt(crowd * 200);
		unchecked {
			for (int i = 0; i < Ring.Slots.Count; i++) {
				var s = Ring.Slots[i];
				h = ((h * 31 + Mathf.RoundToInt((head + s.Yaw) * 20)) * 31 + Mathf.RoundToInt((lowest + s.Lift) * 20)) * 31 + Mathf.RoundToInt(s.Arrow);
				h = ((h * 31 + Mathf.RoundToInt(s.Alpha * FreeOf(s) * 50)) * 31 + Mathf.RoundToInt(ShareOf(s) * 200)) * 31 + Mathf.RoundToInt(s.Clumped * 50);
				h = ((h * 31 + (int)s.Thing.Tone) * 31 + s.Thing.Steps) * 31 + s.Thing.Frame.GetHashCode();
				h = (h * 31 + Mathf.RoundToInt(s.Pulse * 100)) * 31 + (Hovered(s) ? 1 : 0) + (s.Thing.Here ? 2 : 0) + (textures.Get(s.Thing.Frame.TexId)?.Tex != null ? 4 : 0);
			}
			h = (h * 31 + Mathf.RoundToInt(Ring.LiftOf(0) * 20)) * 31 + Mathf.RoundToInt(Ring.LiftOf(1) * 20);
		}
		return h == 0 ? 1 : h;
	}

	bool Hovered(DirectionRing.Slot s) => s.Thing.Key == hover[0] || s.Thing.Key == hover[1];
	static Color32 Faded(Color32 c, float a) { c.a = (byte)(c.a * Mathf.Clamp01(a)); return c; }
	static Color32 ToneColor(DirectionTone t) => t == DirectionTone.Sees ? Sees : t == DirectionTone.Unaware ? Unaware : White;

	/// Many at once are drawn smaller, so that the view stays free. They keep their places, and are as easy to hit.
	public static float Crowded(int things) => Mathf.Lerp(1, 0.68f, Mathf.InverseLerp(6, 18, things));
	float crowd = 1;
	public float Crowd => crowd;

	float SizeOf(DirectionRing.Slot s, bool on) {
		float size = Mathf.Lerp(1, DirectionRing.ClumpSize, Mathf.SmoothStep(0, 1, s.Clumped));
		// it swells twice: somebody behind the player has noticed him
		if (s.Pulse > 0) size *= 1 + 0.45f * s.Clumped * Mathf.Abs(Mathf.Sin(s.Pulse * Mathf.PI * 2));
		return (on ? size * 1.08f : size) * crowd;
	}

	void Draw() {
		mesh.Clear();
		for (int i = 0; i < Ring.Slots.Count; i++) {
			var s = Ring.Slots[i];
			float a = s.Alpha * FreeOf(s);
			if (a < 0.01f) continue;
			bool on = Hovered(s);
			float share = ShareOf(s);
			var sheet = SheetOf(share, SizeOf(s, on));
			int first = mesh.VertexCount;
			Disc(sheet, 0, 0, Rim, Faded(UiColors.RimDark, a * 0.85f), DiscUv);
			if (on) Disc(sheet, 0, 0, Radius, Faded(UiColors.ButtonHover, a), DiscUv);
			Disc(sheet, 0, 0, Radius, Faded(on ? UiColors.Title : ToneColor(s.Thing.Tone), a), RingUv);
			if (s.Thing.Here) Pill(sheet, 0, -ArrowAt, 1.5f, 0.35f, Faded(White, a)); // a bar: it is where one stands
			else {
				Arrow(sheet, s.Arrow, ArrowSize + 0.16f, Faded(UiColors.RimDark, a * 0.85f)); // dark round it, for bright floors
				Arrow(sheet, s.Arrow, ArrowSize, Faded(ToneColor(s.Thing.Tone), a));
			}
			if (!s.Thing.Here) Pill(sheet, 0, NumberAt, NumberWidth(s.Thing.Steps), NumberH, Faded(UiColors.RimDark, a));
			mesh.Place(first, PoseAt(Way(s), share));
		}
		mesh.Apply(shapes.Mesh);

		// one mesh for all pictures from the same sheet of the game
		sheets.Clear();
		for (int i = 0; i < Ring.Slots.Count; i++) { int id = Ring.Slots[i].Thing.Frame.TexId; if (!sheets.Contains(id) && textures.Get(id)?.Tex != null) sheets.Add(id); }
		while (pictures.Count < sheets.Count) pictures.Add(New("Pictures", 2, 1));
		for (int k = 0; k < pictures.Count; k++) {
			pictures[k].Visible = k < sheets.Count;
			if (k >= sheets.Count) continue;
			var t = textures.Get(sheets[k]);
			pictures[k].Mat.mainTexture = t.Tex;
			mesh.Clear();
			for (int i = 0; i < Ring.Slots.Count; i++) {
				var s = Ring.Slots[i];
				var f = s.Thing.Frame;
				float a = s.Alpha * FreeOf(s);
				if (f.TexId != sheets[k] || a < 0.01f) continue;
				float share = ShareOf(s), z = Picture * PerDegree / Mathf.Max(16f, Mathf.Max(f.W, f.H)), w = f.W * z, h = f.H * z;
				float ex = 0.02f / t.Width, ey = 0.02f / t.Height; // do not touch the neighbours on the sheet
				int first = mesh.VertexCount;
				mesh.Quad(SheetOf(share, SizeOf(s, Hovered(s))), -w / 2, -h / 2, w, h, 0, Faded(White, a), t.UvRect(f) + new Vector4(ex, ey, -ex, -ey));
				mesh.Place(first, PoseAt(Way(s), share));
			}
			mesh.Apply(pictures[k].Mesh);
		}

		for (int attempt = 0; attempt < 4; attempt++) {
			fontVersion = UiAssets.FontVersion;
			mesh.Clear();
			for (int i = 0; i < Ring.Slots.Count; i++) {
				var s = Ring.Slots[i];
				float a = s.Alpha * FreeOf(s), share = ShareOf(s);
				if (a < 0.01f || s.Thing.Here) continue;
				int first = mesh.VertexCount;
				mesh.Text(SheetOf(share, SizeOf(s, Hovered(s))), Number(s.Thing.Steps), 0, NumberAt * PerDegree, NumberSize * PerDegree, Faded(White, a), UiMesh.Align.Center, 0, 0);
				mesh.Place(first, PoseAt(Way(s), share));
			}
			if (fontVersion == UiAssets.FontVersion) break;
		}
		text.Mat.mainTexture = UiAssets.Font.material.mainTexture;
		mesh.Apply(text.Mesh);
	}

	static readonly string[] numbers = new string[256];
	/// A block of the dungeon is a metre.
	public static string Number(int n) { n = Mathf.Clamp(n, 0, numbers.Length - 1); return numbers[n] ?? (numbers[n] = n + "m"); }
	public static float NumberWidth(int n) => n > 99 ? 3.55f : n > 9 ? 2.85f : 2.2f;
	/// From the middle of an icon to its arrow: farther out where the number is.
	static float ArrowOut(float degrees) => ArrowAt + 0.85f * Mathf.SmoothStep(0, 1, (Mathf.Abs(LazyFollow.Wrap(degrees)) - 120) / 35);

	// sizes in degrees, y downwards
	void Disc(in PixelSheet sheet, float x, float y, float r, Color32 c, Vector4 uv) =>
		mesh.Quad(sheet, (x - r) * PerDegree, (y - r) * PerDegree, 2 * r * PerDegree, 2 * r * PerDegree, 0, c, uv);

	void Pill(in PixelSheet sheet, float x, float y, float w, float h, Color32 c) { Pill(mesh, sheet, x, y, w, h, c); }
	static void Pill(UiMesh mesh, in PixelSheet sheet, float x, float y, float w, float h, Color32 c) {
		float r = h / 2, mid = (DiscUv.x + DiscUv.z) / 2, top = (y - r) * PerDegree, left = (x - w / 2) * PerDegree, e = r * PerDegree;
		mesh.Quad(sheet, left, top, e, 2 * e, 0, c, new Vector4(DiscUv.x, DiscUv.y, mid, DiscUv.w));
		mesh.Quad(sheet, left + e, top, w * PerDegree - 2 * e, 2 * e, 0, c, new Vector4(mid, DiscUv.y, mid, DiscUv.w));
		mesh.Quad(sheet, left + w * PerDegree - e, top, e, 2 * e, 0, c, new Vector4(mid, DiscUv.y, DiscUv.z, DiscUv.w));
	}

	/// On the rim, at the side to which it points.
	void Arrow(in PixelSheet sheet, float degrees, float s, Color32 c) {
		float r = degrees * Mathf.Deg2Rad, sin = Mathf.Sin(r), cos = Mathf.Cos(r), middle = ArrowOut(degrees);
		Vector3 P(in PixelSheet q, float across, float along) { along += middle; return q.PixelPoint((sin * along + cos * across) * PerDegree, (-cos * along + sin * across) * PerDegree); }
		mesh.Quad(P(sheet, -s, s), P(sheet, s, s), P(sheet, s, -s), P(sheet, -s, -s), c,
			new Vector2(ArrowUv.x, ArrowUv.w), new Vector2(ArrowUv.z, ArrowUv.w), new Vector2(ArrowUv.z, ArrowUv.y), new Vector2(ArrowUv.x, ArrowUv.y));
	}

	/// A disc, a thin ring and an arrow side by side, as coverage: round edges without many corners.
	static Texture2D shapesTexture;
	const int Cell = 128;
	static readonly Vector4 DiscUv = new Vector4(0, 0, 1 / 3f, 1), RingUv = new Vector4(1 / 3f, 0, 2 / 3f, 1), ArrowUv = new Vector4(2 / 3f, 0, 1, 1);
	static Texture2D Shapes {
		get {
			if (shapesTexture != null) return shapesTexture;
			var t = new Texture2D(3 * Cell, Cell, TextureFormat.Alpha8, false, true) { name = "Direction icons", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
			var b = new byte[3 * Cell * Cell];
			const float half = Cell / 2f, r = half - 2, thin = 8;
			for (int y = 0; y < Cell; y++) for (int x = 0; x < Cell; x++) {
				float dx = x + 0.5f - half, dy = y + 0.5f - half, d = Mathf.Sqrt(dx * dx + dy * dy), disc = Mathf.Clamp01(r - d + 0.5f);
				b[y * 3 * Cell + x] = (byte)(255 * disc);
				b[y * 3 * Cell + Cell + x] = (byte)(255 * disc * Mathf.Clamp01(d - r + thin + 0.5f));
				// tip at the top, a notch below: inside both long sides and above the two short ones
				float side = Mathf.Abs(dx), up = dy / r, out1 = side / r;
				float a = (1 - up) * 0.5f - out1, low = up + 0.9f - (0.9f - out1) * 0.45f;
				b[y * 3 * Cell + 2 * Cell + x] = (byte)(255 * Mathf.Clamp01(a * r * 0.89f + 0.5f) * Mathf.Clamp01(low * r * 0.91f + 0.5f));
			}
			t.SetPixelData(b, 0);
			t.Apply(false, true);
			return shapesTexture = t;
		}
	}

	/// The name of what is pointed at, over its arrow.
	void Label() {
		DirectionRing.Slot at = null;
		for (int i = 0; i < Ring.Slots.Count; i++) if (Hovered(Ring.Slots[i])) at = Ring.Slots[i];
		name.Visible = nameBack.Visible = at != null;
		if (at == null) { labelled = 0; return; }
		float share = ShareOf(at);
		int now = unchecked((((at.Thing.Name ?? "").GetHashCode() * 31 + Mathf.RoundToInt((head + at.Yaw) * 20)) * 31 + Mathf.RoundToInt((lowest + at.Lift) * 20)) * 31 + Mathf.RoundToInt(share * 200) | 1);
		if (now == labelled && nameVersion == UiAssets.FontVersion) return;
		labelled = now;
		string title = TitleOf(at.Thing.Name);
		var sheet = SheetOf(share);
		var pose = PoseAt(Way(at), share);
		float w = 0;
		for (int attempt = 0; attempt < 4; attempt++) {
			nameVersion = UiAssets.FontVersion;
			mesh.Clear();
			w = Mathf.Min(UiMesh.Measure(title, NameSize), 24);
			mesh.Text(sheet, title, 0, -NameAt * PerDegree, NameSize * PerDegree, UiColors.Title, UiMesh.Align.Center, 24 * PerDegree, 0);
			mesh.Place(0, pose);
			if (nameVersion == UiAssets.FontVersion) break;
		}
		name.Mat.mainTexture = UiAssets.Font.material.mainTexture;
		mesh.Apply(name.Mesh);
		mesh.Clear();
		Pill(sheet, 0, -NameAt, w + 1.4f, 1.8f, UiColors.WithAlpha(UiColors.RimDark, 0.85f));
		mesh.Place(0, pose);
		mesh.Apply(nameBack.Mesh);
	}

	/// The game gives names in small letters.
	static string TitleOf(string s) => string.IsNullOrEmpty(s) ? "" : char.ToUpperInvariant(s[0]) + s.Substring(1);

	// ---------------------------------------------------------------- pointer

	/// The icon under the ray that was projected last; the router asks for one hand after the other.
	DirectionRing.Slot hit;

	/// Each icon is a sheet of its own that faces the head. Between them the ray goes on into the dungeon.
	public override bool Project(Vector3 rayPos, Vector3 rayDir, out Vector2 px, out float distance) {
		px = default; distance = 0;
		hit = null;
		var level = Quaternion.Inverse(Pose.Rot);
		Vector3 from = level * (rayPos - Pose.Pos);
		rayDir = level * rayDir;
		float best = Radius * (Aiming ? HitAiming : HitShare);
		for (int i = 0; i < Ring.Slots.Count; i++) {
			var s = Ring.Slots[i];
			if (!CanBeHit(s)) continue;
			Vector3 way = Way(s);
			float far = Distance * ShareOf(s), towards = Vector3.Dot(rayDir, way);
			if (towards < 0.05f) continue;
			float t = (far - Vector3.Dot(from, way)) / towards;
			if (t <= 0) continue;
			Vector3 off = from + rayDir * t - way * far;
			float d = off.magnitude / far * Mathf.Rad2Deg;
			if (Hovered(s) && d < best) d -= 0.3f; // no wavering between two
			if (d >= best) continue;
			best = d; hit = s; distance = t;
			Vector3 local = new UiPose(Vector3.zero, UiPose.Look(head + s.Yaw, lowest + s.Lift)).DirToLocal(off);
			px = new Vector2(local.x, -local.y) / (far * Mathf.Deg2Rad) * PerDegree;
		}
		return hit != null;
	}
	public override bool Solid(float x, float y) => hit != null;
	public override Vector3 PointAt(Vector2 px, float depth = 0) =>
		hit == null ? Pose.Pos : Pose.Pos + Pose.Rot * PoseAt(Way(hit), ShareOf(hit)).ToParent(SheetOf(ShareOf(hit)).PixelPoint(px.x, px.y, depth));

	public override void OnHover(int hand, Vector2 px) {
		long key = hit == null ? -1 : hit.Thing.Key;
		if (key == hover[hand]) return;
		hover[hand] = key;
		if (hit != null) Haptic?.Invoke(hand, 0.12f, 0.008f);
	}
	public override void OnLeave(int hand) { hover[hand] = -1; }
	public override void OnCancel(int hand) { hover[hand] = -1; }

	/// At once, as on a cell of the dungeon: what is under the ray now is what is meant.
	public override void OnDown(int hand, Vector2 px, bool poke) {
		if (hit == null) return;
		hover[hand] = hit.Thing.Key;
		Pressed?.Invoke(hit.Thing.Cell);
	}

	public void Dispose() {
		shapes.Dispose(); text.Dispose(); nameBack.Dispose(); name.Dispose();
		foreach (var p in pictures) p.Dispose();
		UiAssets.Kill(root.gameObject);
	}
}
}
