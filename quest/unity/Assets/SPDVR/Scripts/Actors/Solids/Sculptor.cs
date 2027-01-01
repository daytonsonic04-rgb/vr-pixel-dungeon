// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
//
// A kit for true 3D bodies of creatures: put together from balls, boxes and limbs, coloured with pixels of the original sheet.
// No engine types: runs on worker threads and in the offline preview (quest/tools/solids.sh). See Solids/README.md.
using System;
using System.Collections.Generic;

namespace SPDVR.Actors {

/// The body of one kind of creature. Has no state: the same object is used from several threads at once.
public abstract class Solid {
	/// Puts the body together in the pose of the frame s.Column, s.Row.
	public abstract void Build(Sculptor s);
}

/// A colour: one pixel of the sheet.
public readonly struct Ink : IEquatable<Ink> {
	public readonly ushort X, Y;
	/// 0 nothing, 1 solid, 2 see-through with the alpha of its pixel.
	public readonly byte Kind;
	public Ink(int x, int y, int kind = 1) { X = (ushort)Math.Max(0, x); Y = (ushort)Math.Max(0, y); Kind = (byte)kind; }
	public static readonly Ink None = default;
	public bool Equals(Ink o) => X == o.X && Y == o.Y && Kind == o.Kind;
	public override bool Equals(object o) => o is Ink i && Equals(i);
	public override int GetHashCode() => X << 16 ^ Y << 2 ^ Kind;
}

/// Colour at a point of a shape, in px from the shape's own centre (a limb: z runs from 0 at its start to its length).
/// Ink.None leaves the point out.
public delegate Ink Skin(float x, float y, float z);

/// The sides of a body. Right is the side at +x, to the right of someone who looks at its front.
public enum Face { Front, Back, Right, Left, Top }

/// Voxels of half a px. Units are px of the sheet (16 = 1 cell), the origin is on the floor in the middle of the cell:
/// x to the right of someone who looks at the creature's face, y up, z forwards, to where the creature looks.
public sealed class Sculptor {
	public const int NX = 112, NY = 104, NZ = 112;
	public const float Step = 0.5f;

	// ---- the frame to show
	public int FrameX, FrameY, FrameW, FrameH, SheetW, SheetH;
	public int Column => FrameX / FrameW;
	public int Row => FrameY / FrameH;
	byte[] pixels;
	/// Where At(0, 0) is on the sheet. Starts as the first frame of the frame's row, so that every row (variant) has its own colours.
	public int BaseX, BaseY;

	// ---- output
	internal readonly ushort[] Grid = new ushort[NX * NY * NZ];
	internal readonly List<Ink> Palette = new List<Ink>();
	readonly Dictionary<Ink, ushort> known = new Dictionary<Ink, ushort>();
	internal int X0, Y0, Z0, X1, Y1, Z1;

	// ---- how the next shapes are made
	/// Only recolours what is already there.
	public bool Painting;
	/// Takes away instead of adding; the ink does not matter.
	public bool Carving;

	// local to body: p = m * l + t
	struct Frame { public float A, B, C, D, E, F, G, H, I, X, Y, Z; }
	Frame m;
	readonly Stack<Frame> saved = new Stack<Frame>();
	readonly Dictionary<char, Ink> letters = new Dictionary<char, Ink>();

	// ------------------------------------------------------------------ moving parts

	// A rigged body is built once to count its parts, then once for each part with only that one's shapes, so parts may overlap.
	internal bool Rigged; internal int Only;
	internal readonly List<Bone> Bones = new List<Bone>();
	readonly Stack<int> inside = new Stack<int>();
	int bone, away;

	/// What follows until End is one moving part. It turns round the place that is current now (Move there first), along the current axes.
	/// Parts inside parts move with them. Painting, Carving and Draw touch only the part they are in. hidden: not there until a motion shows it.
	public void Bone(string name, bool hidden = false) {
		Push(); inside.Push(bone);
		var b = new Bone { Name = name, Parent = bone, Hidden = hidden, Rest = Place() };
		b.Undo = b.Rest.Inverse(); b.FromParent = Bones[bone].Undo * b.Rest;
		bone = Bones.Count; Bones.Add(b);
		if (hidden || away > 0) away++;
	}
	public void End() { if (away > 0) away--; bone = inside.Pop(); Pop(); }
	Affine Place() => new Affine { A = m.A, B = m.B, C = m.C, D = m.D, E = m.E, F = m.F, G = m.G, H = m.H, I = m.I, X = m.X, Y = m.Y, Z = m.Z };
	bool Skipped => Rigged ? bone != Only : away > 0;

	internal void Start(byte[] rgba, int w, int h, int fx, int fy, int sheetW, int sheetH) {
		Bones.Clear(); Bones.Add(new Bone { Name = "body", Rest = Affine.One, Undo = Affine.One, FromParent = Affine.One }); inside.Clear(); bone = away = 0;
		if (X1 > X0) for (int y = Y0; y < Y1; y++) for (int z = Z0; z < Z1; z++) Array.Clear(Grid, (y * NZ + z) * NX + X0, X1 - X0);
		X0 = Y0 = Z0 = int.MaxValue; X1 = Y1 = Z1 = 0;
		Palette.Clear(); Palette.Add(Ink.None); known.Clear(); letters.Clear(); saved.Clear();
		m = new Frame { A = 1, E = 1, I = 1 };
		Painting = Carving = false;
		pixels = rgba; FrameW = w; FrameH = h; FrameX = fx; FrameY = fy; SheetW = sheetW; SheetH = sheetH;
		BaseX = 0; BaseY = fy;
	}

	// ------------------------------------------------------------------ colours

	/// The pixel (x, y), y down, of the base frame.
	public Ink At(int x, int y) => new Ink(BaseX + x, BaseY + y);
	/// The pixel (x, y), y down, of the frame that is shown; None where it is transparent, see-through where it is half transparent.
	public Ink Here(int x, int y) {
		if ((uint)x >= (uint)FrameW || (uint)y >= (uint)FrameH) return Ink.None;
		int a = pixels[(y * FrameW + x) * 4 + 3];
		return a < SpriteExtruder.MinAlpha ? Ink.None : new Ink(FrameX + x, FrameY + y, a >= SpriteExtruder.OpaqueAlpha ? 1 : 2);
	}
	/// The same colour, drawn with the alpha of its pixel.
	public static Ink Glass(Ink i) => new Ink(i.X, i.Y, 2);
	/// Names a colour for Draw.
	public void Name(char c, Ink i) { letters[c] = i; }
	public Ink this[char c] => letters.TryGetValue(c, out var i) ? i : Ink.None;

	// ------------------------------------------------------------------ places

	public void Push() { saved.Push(m); }
	public void Pop() { m = saved.Pop(); }
	public void Move(float x, float y, float z) {
		m.X += m.A * x + m.B * y + m.C * z; m.Y += m.D * x + m.E * y + m.F * z; m.Z += m.G * x + m.H * y + m.I * z;
	}
	/// Degrees. yaw: its front turns to +x. pitch: bows forwards. roll: leans to +x. Applied as roll, then pitch, then yaw.
	public void Turn(float yaw, float pitch = 0, float roll = 0) {
		float s = Sin(yaw), c = Cos(yaw); if (yaw != 0) Apply(c, 0, s, 0, 1, 0, -s, 0, c);
		s = Sin(pitch); c = Cos(pitch); if (pitch != 0) Apply(1, 0, 0, 0, c, -s, 0, s, c);
		s = Sin(roll); c = Cos(roll); if (roll != 0) Apply(c, s, 0, -s, c, 0, 0, 0, 1);
	}
	public void Size(float x, float y, float z) { Apply(x, 0, 0, 0, y, 0, 0, 0, z); }
	public void Size(float f) { Size(f, f, f); }
	/// What follows is the mirror image, left for right.
	public void Mirror() { Size(-1, 1, 1); }
	void Apply(float a, float b, float c, float d, float e, float f, float g, float h, float i) {
		var o = m;
		m.A = o.A * a + o.B * d + o.C * g; m.B = o.A * b + o.B * e + o.C * h; m.C = o.A * c + o.B * f + o.C * i;
		m.D = o.D * a + o.E * d + o.F * g; m.E = o.D * b + o.E * e + o.F * h; m.F = o.D * c + o.E * f + o.F * i;
		m.G = o.G * a + o.H * d + o.I * g; m.H = o.G * b + o.H * e + o.I * h; m.I = o.G * c + o.H * f + o.I * i;
	}
	public static float Sin(float degrees) => (float)Math.Sin(degrees * Math.PI / 180);
	public static float Cos(float degrees) => (float)Math.Cos(degrees * Math.PI / 180);

	// ------------------------------------------------------------------ shapes

	static Skin Plain(Ink i) => (x, y, z) => i;

	public void Ball(float x, float y, float z, float r, Ink ink) => Ball(x, y, z, r, r, r, Plain(ink));
	public void Ball(float x, float y, float z, float rx, float ry, float rz, Ink ink) => Ball(x, y, z, rx, ry, rz, Plain(ink));
	/// An ellipsoid round (x, y, z) with these half sizes.
	public void Ball(float x, float y, float z, float rx, float ry, float rz, Skin skin) =>
		Fill(x, y, z, rx, ry, rz, (a, b, c) => a * a / (rx * rx) + b * b / (ry * ry) + c * c / (rz * rz) <= 1, skin);

	public void Box(float x, float y, float z, float w, float h, float d, Ink ink, float round = 0) => Box(x, y, z, w, h, d, Plain(ink), round);
	/// A box round (x, y, z), w wide, h high, d deep, with edges rounded by this radius.
	public void Box(float x, float y, float z, float w, float h, float d, Skin skin, float round = 0) {
		float a = w / 2 - round, b = h / 2 - round, c = d / 2 - round;
		Fill(x, y, z, w / 2, h / 2, d / 2, (p, q, r) => {
			if (round <= 0) return true;
			p = Math.Max(0, Math.Abs(p) - a); q = Math.Max(0, Math.Abs(q) - b); r = Math.Max(0, Math.Abs(r) - c);
			return p * p + q * q + r * r <= round * round;
		}, skin);
	}

	/// An upright drum round (x, y, z): a round table, a hat brim, a skirt. bottom, top: its radii; flat: depth relative to width.
	public void Drum(float x, float y, float z, float h, float bottom, float top, Skin skin, float flat = 1) {
		float r = Math.Max(bottom, top);
		Fill(x, y, z, r, h / 2, r * flat, (a, b, c) => { float k = bottom + (top - bottom) * (b / h + 0.5f); return a * a + c * c / (flat * flat) <= k * k; }, skin);
	}
	public void Drum(float x, float y, float z, float h, float bottom, float top, Ink ink, float flat = 1) => Drum(x, y, z, h, bottom, top, Plain(ink), flat);

	public void Limb(float ax, float ay, float az, float bx, float by, float bz, float ra, float rb, Ink ink) => Limb(ax, ay, az, bx, by, bz, ra, rb, Plain(ink));
	/// A round rod with round ends from a to b, ra thick (radius) at a and rb at b. In the skin z runs from a (0) to b (the length).
	public void Limb(float ax, float ay, float az, float bx, float by, float bz, float ra, float rb, Skin skin) {
		float dx = bx - ax, dy = by - ay, dz = bz - az, l = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
		if (l < 0.01f) { Ball(ax, ay, az, Math.Max(ra, rb), Math.Max(ra, rb), Math.Max(ra, rb), skin); return; }
		Push();
		Move(ax, ay, az);
		float flat = (float)Math.Sqrt(dx * dx + dz * dz);
		Turn((float)(Math.Atan2(dx, dz) * 180 / Math.PI), (float)(Math.Atan2(-dy, flat) * 180 / Math.PI));
		float r = Math.Max(ra, rb);
		Fill(0, 0, l / 2, r, r, l / 2 + r, (x, y, z) => {
			z += l / 2;
			float t = Math.Max(0, Math.Min(1, z / l)), k = ra + (rb - ra) * t, e = z - t * l;
			return x * x + y * y + e * e <= k * k;
		}, (x, y, z) => skin(x, y, z + l / 2));
		Pop();
	}

	/// Any shape round (x, y, z) within these half sizes: inside gets px from there.
	public void Fill(float x, float y, float z, float rx, float ry, float rz, Func<float, float, float, bool> inside, Skin skin) {
		if (Skipped) return;
		Push();
		Move(x, y, z);
		var k = m; Pop();
		float ex = Math.Abs(k.A) * rx + Math.Abs(k.B) * ry + Math.Abs(k.C) * rz, ey = Math.Abs(k.D) * rx + Math.Abs(k.E) * ry + Math.Abs(k.F) * rz,
			ez = Math.Abs(k.G) * rx + Math.Abs(k.H) * ry + Math.Abs(k.I) * rz;
		int x0 = Cell(k.X - ex, NX / 2, NX), x1 = Cell(k.X + ex, NX / 2, NX) + 1, y0 = Cell(k.Y - ey, 0, NY), y1 = Cell(k.Y + ey, 0, NY) + 1,
			z0 = Cell(k.Z - ez, NZ / 2, NZ), z1 = Cell(k.Z + ez, NZ / 2, NZ) + 1;
		if (k.Y + ey <= 0) return; // wholly below the floor
		float det = k.A * (k.E * k.I - k.F * k.H) - k.B * (k.D * k.I - k.F * k.G) + k.C * (k.D * k.H - k.E * k.G);
		if (Math.Abs(det) < 1e-6f) return;
		float a = (k.E * k.I - k.F * k.H) / det, b = (k.C * k.H - k.B * k.I) / det, c = (k.B * k.F - k.C * k.E) / det,
			d = (k.F * k.G - k.D * k.I) / det, e = (k.A * k.I - k.C * k.G) / det, f = (k.C * k.D - k.A * k.F) / det,
			g = (k.D * k.H - k.E * k.G) / det, h = (k.B * k.G - k.A * k.H) / det, i = (k.A * k.E - k.B * k.D) / det;
		const float Edge = 1e-3f;
		for (int yy = y0; yy < y1; yy++) for (int zz = z0; zz < z1; zz++) for (int xx = x0; xx < x1; xx++) {
			float px = (xx - NX / 2 + 0.5f) * Step - k.X, py = (yy + 0.5f) * Step - k.Y, pz = (zz - NZ / 2 + 0.5f) * Step - k.Z;
			float lx = a * px + b * py + c * pz, ly = d * px + e * py + f * pz, lz = g * px + h * py + i * pz;
			if (Math.Abs(lx) > rx + Edge || Math.Abs(ly) > ry + Edge || Math.Abs(lz) > rz + Edge || !inside(lx, ly, lz)) continue;
			Put(xx, yy, zz, Carving ? default : skin(lx, ly, lz));
		}
	}
	static int Cell(float p, int middle, int n) => Math.Max(0, Math.Min(n - 1, (int)Math.Floor(p / Step) + middle));

	void Put(int x, int y, int z, Ink ink) {
		int at = (y * NZ + z) * NX + x;
		if (Carving) { Grid[at] = 0; return; }
		if (ink.Kind == 0 || Painting && Grid[at] == 0) return;
		if (!known.TryGetValue(ink, out ushort p)) { known.Add(ink, p = (ushort)Palette.Count); Palette.Add(ink); }
		Grid[at] = p;
		if (x < X0) X0 = x; if (x >= X1) X1 = x + 1;
		if (y < Y0) Y0 = y; if (y >= Y1) Y1 = y + 1;
		if (z < Z0) Z0 = z; if (z >= Z1) Z1 = z + 1;
	}

	// ------------------------------------------------------------------ drawing on the surface

	/// Draws a picture on what is there, as seen from one side: rows of letters (see Name) separated by '/', other letters
	/// leave the surface as it is. u, top: its upper left corner as seen from that side, in px: to the viewer's right, and up
	/// (from above: towards the back). pixel: size of a letter in px. Follows Move and Turn. near: only what is at most this far
	/// out from the middle plane, far: nor further in than this.
	public void Draw(Face side, string rows, float u, float top, float pixel = 1, float near = 99, float far = -99) {
		var r = rows.Split('/');
		for (int y = 0; y < r.Length; y++) for (int x = 0; x < r[y].Length; x++)
			if (letters.TryGetValue(r[y][x], out var i)) Stamp(side, u + x * pixel, top - (y + 1) * pixel, pixel, i, near, far);
	}

	/// Draws the part (x, y, w, h), y down, of the frame that is shown on the surface; flip: mirrored.
	public void Copy(Face side, int x, int y, int w, int h, float u, float top, bool flip = false, float near = 99, float far = -99) {
		for (int b = 0; b < h; b++) for (int a = 0; a < w; a++) {
			var i = Here(x + (flip ? w - 1 - a : a), y + b);
			if (i.Kind != 0) Stamp(side, u + a, top - b - 1, 1, i, near, far);
		}
	}

	void Stamp(Face side, float u, float v, float size, Ink ink, float near, float far) {
		if (Skipped) return;
		const float Fine = 0.25f;
		float reach = Math.Min(near, 60), end = Math.Max(far, -60);
		bool carve = Carving, paint = Painting; Carving = false; Painting = true;
		for (float q = v + Fine / 2; q < v + size; q += Fine) for (float p = u + Fine / 2; p < u + size; p += Fine)
			for (float d = reach; d > end; d -= Fine) {
				float x = side == Face.Right ? d : side == Face.Left ? -d : side == Face.Back ? -p : p;
				float y = side == Face.Top ? d : q;
				float z = side == Face.Front ? d : side == Face.Back ? -d : side == Face.Right ? -p : side == Face.Left ? p : -q;
				int gx = (int)Math.Floor((m.A * x + m.B * y + m.C * z + m.X) / Step) + NX / 2, gy = (int)Math.Floor((m.D * x + m.E * y + m.F * z + m.Y) / Step),
					gz = (int)Math.Floor((m.G * x + m.H * y + m.I * z + m.Z) / Step) + NZ / 2;
				if ((uint)gx >= NX || (uint)gy >= NY || (uint)gz >= NZ || Grid[(gy * NZ + gz) * NX + gx] == 0) continue;
				Put(gx, gy, gz, ink);
				break;
			}
		Carving = carve; Painting = paint;
	}
}

public sealed partial class SpriteExtruder {
	[ThreadStatic] static Sculptor sculptor;
	int[] cells = Array.Empty<int>();

	/// The moving parts of a body built with ExtrudeOptions.Rigged; the part of a vertex is in NW.
	public Rig Rig;
	int part;

	void BuildSolid(byte[] rgba, Solid solid, bool rigged) {
		var s = sculptor ?? (sculptor = new Sculptor());
		Rig = null; part = 0; s.Rigged = rigged;
		if (rigged) {
			s.Only = -1; s.Start(rgba, w, h, frameX, frameY, texW, texH); solid.Build(s);
			if (s.Bones.Count > SPDVR.Actors.Rig.Most) throw new InvalidOperationException("more than " + SPDVR.Actors.Rig.Most + " parts");
			Rig = new Rig(s.Bones);
			for (part = 0; part < Rig.Count; part++) {
				s.Only = part; s.Start(rgba, w, h, frameX, frameY, texW, texH); solid.Build(s);
				if (s.X1 > s.X0) for (int dir = 0; dir < 6; dir++) SolidFaces(s, dir);
			}
			part = 0;
			if (VertexCount == 0) MinX = MinY = MinZ = MaxX = MaxY = MaxZ = 0;
			Close();
			return;
		}
		s.Start(rgba, w, h, frameX, frameY, texW, texH);
		solid.Build(s);
		if (s.X1 <= s.X0) { MinX = MinY = MinZ = MaxX = MaxY = MaxZ = 0; return; }
		for (int dir = 0; dir < 6; dir++) SolidFaces(s, dir);
		if (VertexCount == 0) MinX = MinY = MinZ = MaxX = MaxY = MaxZ = 0;
		Close();
	}
	void Close() {
		OpaqueIndexCount = IndexCount;
		EnsureIndices(translucentCount);
		Array.Copy(translucent, 0, Indices, IndexCount, translucentCount);
		IndexCount += translucentCount;
	}

	/// All faces that look along one axis; neighbours of one colour are joined to rectangles.
	void SolidFaces(Sculptor s, int dir) {
		const int NX = Sculptor.NX, NY = Sculptor.NY, NZ = Sculptor.NZ;
		int axis = dir / 2, sign = (dir & 1) == 0 ? 1 : -1;
		int[] lo = { s.X0, s.Y0, s.Z0 }, hi = { s.X1, s.Y1, s.Z1 }, stride = { 1, NX * NZ, NX }, size = { NX, NY, NZ };
		int pa = (axis + 1) % 3, qa = (axis + 2) % 3, pn = hi[pa] - lo[pa], qn = hi[qa] - lo[qa];
		if (cells.Length < pn * qn) cells = new int[pn * qn];
		for (int a = lo[axis]; a < hi[axis]; a++) {
			bool any = false;
			for (int q = 0; q < qn; q++) for (int p = 0; p < pn; p++) {
				int at = a * stride[axis] + (lo[pa] + p) * stride[pa] + (lo[qa] + q) * stride[qa], c = s.Grid[at];
				if (c != 0) {
					int b = a + sign, n = b < 0 || b >= size[axis] ? 0 : s.Grid[at + sign * stride[axis]];
					if (n != 0 && (s.Palette[n].Kind == 1 || s.Palette[c].Kind == 2)) c = 0;
				}
				cells[q * pn + p] = c;
				any |= c != 0;
			}
			if (!any) continue;
			for (int q = 0; q < qn; q++) for (int p = 0; p < pn;) {
				int c = cells[q * pn + p];
				if (c == 0) { p++; continue; }
				int e = p + 1, f = q + 1;
				while (e < pn && cells[q * pn + e] == c) e++;
				for (; f < qn; f++) { int k = p; while (k < e && cells[f * pn + k] == c) k++; if (k < e) break; }
				for (int y = q; y < f; y++) for (int x = p; x < e; x++) cells[y * pn + x] = 0;
				if (VertexCount > 65000) return;
				SolidQuad(s, s.Palette[c], axis, sign, a + (sign > 0 ? 1 : 0), pa, lo[pa] + p, lo[pa] + e, qa, lo[qa] + q, lo[qa] + f);
				p = e;
			}
		}
	}

	void SolidQuad(Sculptor s, Ink ink, int axis, int sign, int a, int pa, int p0, int p1, int qa, int q0, int q1) {
		// z turns round on the way out (the front is at -z there), and with it the sense of the corners
		int v = Quad(ink.Kind == 2, sign > 0);
		ushort u = Unorm((ink.X + 0.5f) / texW), t = Unorm(1 - (ink.Y + 0.5f) / texH);
		for (int c = 0; c < 4; c++) {
			bool p = c == 1 || c == 2, q = c >= 2;
			int i0 = Coord(0), i1 = Coord(1), i2 = Coord(2);
			int Coord(int k) => k == axis ? a : k == pa ? p ? p1 : p0 : q ? q1 : q0;
			float Push(int k) => k == axis ? sign * part * 0.001f : (k == pa ? p : q) ? Overlap + part * 0.001f : -Overlap - part * 0.001f;
			SolidNormal(s, i0, i1, i2, out float nx, out float ny, out float nz);
			nx *= 0.9f; ny *= 0.9f; nz *= 0.9f;
			if (axis == 0) nx += sign; else if (axis == 1) ny += sign; else nz += sign;
			float l = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
			if (l < 0.2f) { nx = axis == 0 ? sign : 0; ny = axis == 1 ? sign : 0; nz = axis == 2 ? sign : 0; l = 1; }
			float X = ((i0 - Sculptor.NX / 2) * Sculptor.Step + Push(0)) / PxPerCell, Y = (i1 * Sculptor.Step + Push(1)) / PxPerCell,
				Z = -((i2 - Sculptor.NZ / 2) * Sculptor.Step + Push(2)) / PxPerCell;
			Vertices[v + c] = new VoxelVertex { X = X, Y = Y, Z = Z, NX = Snorm(nx / l), NY = Snorm(ny / l), NZ = Snorm(-nz / l), NW = (sbyte)part, U0 = u, V0 = t, U1 = u, V1 = t };
			if (Rig != null && Rig.Bones[part].Hidden) continue;
			MinX = Math.Min(MinX, X); MaxX = Math.Max(MaxX, X); MinY = Math.Min(MinY, Y); MaxY = Math.Max(MaxY, Y); MinZ = Math.Min(MinZ, Z); MaxZ = Math.Max(MaxZ, Z);
		}
	}

	/// Away from the filled voxels round a corner: the direction of the smooth surface.
	static void SolidNormal(Sculptor s, int x, int y, int z, out float nx, out float ny, out float nz) {
		const int R = 3;
		int sx = 0, sy = 0, sz = 0;
		for (int j = -R; j < R; j++) {
			int yy = y + j; if ((uint)yy >= Sculptor.NY) continue;
			for (int k = -R; k < R; k++) {
				int zz = z + k; if ((uint)zz >= Sculptor.NZ) continue;
				int at = (yy * Sculptor.NZ + zz) * Sculptor.NX + x;
				for (int i = -R; i < R; i++) {
					if ((uint)(x + i) >= Sculptor.NX || s.Grid[at + i] == 0) continue;
					sx -= 2 * i + 1; sy -= 2 * j + 1; sz -= 2 * k + 1;
				}
			}
		}
		float l = (float)Math.Sqrt((float)sx * sx + (float)sy * sy + (float)sz * sz);
		if (l < 30) { nx = ny = nz = 0; return; }
		nx = sx / l; ny = sy / l; nz = sz / l;
	}
}
}
