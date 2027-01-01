// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
//
// Turns one frame of a sprite sheet into a rounded voxel mesh. No engine types, so it runs on any thread and in
// plain .NET tools (see Tests/Editor/Actors/Offline~).
using System;
using System.Runtime.InteropServices;

namespace SPDVR.Actors {

public enum ExtrudeProfile : byte {
	/// Inflated: the union of all spheres that fit inside the outline.
	Round,
	/// The same depth everywhere, for chests, books and doors.
	Box
}

/// What the side of a sprite we never saw should look like.
public enum BackFill : byte {
	/// The same as the front.
	None,
	/// The upper half (the face) is painted over with the colours of the back of the head.
	Head,
	/// Everything is painted over, for creatures that are all face, and for labels.
	All,
	/// Every row continues the material just inside its left edge, for chests without their lock.
	Boards
}

public struct ExtrudeOptions : IEquatable<ExtrudeOptions> {
	public ExtrudeProfile Profile;
	public BackFill Back;
	/// Depth relative to a true inflation (Round only).
	public float DepthScale;
	/// Half depth limit in px (Round), or the half depth (Box).
	public float MaxHalf;
	/// The lowest row stands on the floor: it is as deep as the body above it instead of tapering to an edge.
	public bool Grounded;
	/// Leave out the soft black outline that items have in 2D.
	public bool DropOutline;
	/// The far side always shows the back colours, for things that do not turn.
	public bool BackOnFarSide;
	/// Spread wings: the columns before WingLeft and from WingRight on are bent, the more the further out. WingRight 0 = off.
	public int WingLeft, WingRight;
	/// px per px beyond the bend: how far the wing is raised (negative: lowered), and swept back, away from who sees the front.
	public float WingRise, WingSweep;
	/// A true 3D body instead of the raised picture; nothing else here matters then.
	public Solid Solid;
	/// Its moving parts kept apart, for a Poser; see Rig.
	public bool Rigged;

	public static ExtrudeOptions Body => new ExtrudeOptions { DepthScale = 0.85f, MaxHalf = 6.5f, Grounded = true, Back = BackFill.Head };

	public bool Equals(ExtrudeOptions o) => Profile == o.Profile && Back == o.Back && DepthScale == o.DepthScale && MaxHalf == o.MaxHalf
		&& Grounded == o.Grounded && DropOutline == o.DropOutline && BackOnFarSide == o.BackOnFarSide
		&& WingLeft == o.WingLeft && WingRight == o.WingRight && WingRise == o.WingRise && WingSweep == o.WingSweep && ReferenceEquals(Solid, o.Solid) && Rigged == o.Rigged;
	public override bool Equals(object o) => o is ExtrudeOptions e && Equals(e);
	public override int GetHashCode() => (int)Profile + ((int)Back << 2) + (Grounded ? 16 : 0) + (DropOutline ? 32 : 0)
		+ (BackOnFarSide ? 64 : 0) + ((int)(DepthScale * 100) << 8) + ((int)(MaxHalf * 10) << 16)
		+ WingLeft * 7919 + WingRight * 15485863 + (int)(WingRise * 100) * 104729 + (int)(WingSweep * 100) * 1299709
		+ (Rigged ? 128 : 0) + (Solid == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Solid));
}

/// 24 bytes: position in cells (origin: bottom centre of the frame, +x = right on the sheet, -z = towards a viewer who sees
/// the sprite as drawn; Unity's left-handed axes), normal, texture coordinates of the front colours and of the back-of-the-body colours.
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct VoxelVertex {
	public float X, Y, Z;
	public sbyte NX, NY, NZ, NW;
	public ushort U0, V0, U1, V1;
}

/// Reusable scratch space and output of one extrusion. Not thread safe: use one per thread.
public sealed partial class SpriteExtruder {
	public const float PxPerCell = 16f;
	public const int OpaqueAlpha = 200, MinAlpha = 30;
	const float Overlap = 0.006f;  // px; hides the hairline cracks where merged quads of different size meet
	const float Inset = 0.03f;     // texels; keeps samples on the edge of a quad inside its own texels

	// ---- output, valid until the next Build
	public VoxelVertex[] Vertices = new VoxelVertex[2048];
	public int VertexCount;
	/// Triangles of solid pixels, then of translucent ones.
	public ushort[] Indices = new ushort[3072];
	public int OpaqueIndexCount, IndexCount;
	public float MinX, MinY, MinZ, MaxX, MaxY, MaxZ;
	public bool Empty => IndexCount == 0;
	public int Triangles => IndexCount / 3;

	// ---- scratch
	int w, h, texW, texH, frameX, frameY;
	byte[] alpha = Array.Empty<byte>();   // 0 none, 1 translucent, 2 solid
	int[] half = Array.Empty<int>();      // steps in front of the centre layer; half depth is this + 0.5
	float[] radius = Array.Empty<float>(), thick = Array.Empty<float>();
	int[] back = Array.Empty<int>();      // pixel whose colour shows from behind, -1 = its own
	int[] mask = Array.Empty<int>();
	ushort[] translucent = new ushort[1024];
	int translucentCount;
	int bendL, bendR;                     // columns where the wings begin; -1 and int.MaxValue without wings
	float rise, sweep;

	/// rgba: the frame's pixels, top row first, 4 bytes each. (fx, fy) is where the frame sits on its texW x texH sheet.
	public void Build(byte[] rgba, int width, int height, int fx, int fy, int sheetW, int sheetH, in ExtrudeOptions o) {
		w = width; h = height; frameX = fx; frameY = fy; texW = sheetW; texH = sheetH;
		VertexCount = IndexCount = OpaqueIndexCount = translucentCount = 0;
		bendL = o.WingRight > 0 ? o.WingLeft : -1; bendR = o.WingRight > 0 ? o.WingRight : int.MaxValue; rise = o.WingRise; sweep = o.WingSweep;
		MinX = MinY = MinZ = float.MaxValue; MaxX = MaxY = MaxZ = float.MinValue;
		if (o.Solid != null) { BuildSolid(rgba, o.Solid, o.Rigged); return; }
		int n = w * h;
		if (alpha.Length < n) {
			alpha = new byte[n]; half = new int[n]; thick = new float[n]; back = new int[n]; mask = new int[n];
		}
		bool any = false;
		for (int i = 0; i < n; i++) {
			int a = rgba[i * 4 + 3];
			bool drop = a < MinAlpha || (o.DropOutline && a < 140 && rgba[i * 4] + rgba[i * 4 + 1] + rgba[i * 4 + 2] < 40);
			alpha[i] = drop ? (byte)0 : a >= OpaqueAlpha ? (byte)2 : (byte)1;
			any |= !drop;
			back[i] = -1;
		}
		if (!any) { MinX = MinY = MinZ = MaxX = MaxY = MaxZ = 0; return; }

		if (o.Profile == ExtrudeProfile.Box) {
			int k = Math.Max(0, (int)Math.Round(o.MaxHalf - 0.5f));
			for (int i = 0; i < n; i++) { half[i] = alpha[i] != 0 ? k : -1; thick[i] = alpha[i] != 0 ? k + 0.5f : 0; }
		} else Inflate(o);
		if (o.Back != BackFill.None) FillBack(rgba, o);

		Faces(o);
		Sides(o);

		OpaqueIndexCount = IndexCount;
		EnsureIndices(translucentCount);
		Array.Copy(translucent, 0, Indices, IndexCount, translucentCount);
		IndexCount += translucentCount;
	}

	// ------------------------------------------------------------------ depth

	/// radius(p) = distance from p to the nearest gap; the solid is the union of the balls with those radii.
	void Inflate(in ExtrudeOptions o) {
		int ground = o.Grounded ? LowestRow() : -1;
		// Below a grounded sprite the feet continue downwards, so that they are not rounded off.
		int extra = o.Grounded ? 8 : 0;
		int H = h + extra;
		if (radius.Length < w * H) radius = new float[w * H];
		for (int y = 0; y < H; y++) for (int x = 0; x < w; x++) {
			float best = float.MaxValue;
			if (Filled(x, y, ground)) {
				best = Math.Min(x + 1, w - x);
				best = Math.Min(best, y + 1);
				if (ground < 0) best = Math.Min(best, h - y);
				best *= best;
				int reach = (int)Math.Ceiling(Math.Sqrt(best));
				for (int yy = Math.Max(0, y - reach); yy <= y + reach; yy++) for (int xx = Math.Max(0, x - reach); xx <= x + reach && xx < w; xx++) {
					if (Filled(xx, yy, ground)) continue;
					float d = (xx - x) * (xx - x) + (yy - y) * (yy - y);
					if (d < best) best = d;
				}
				radius[y * w + x] = (float)Math.Sqrt(best) - 0.5f;
			} else radius[y * w + x] = 0;
		}
		for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) thick[y * w + x] = 0;
		for (int y = 0; y < H; y++) for (int x = 0; x < w; x++) {
			float r = radius[y * w + x];
			if (r <= 0) continue;
			int reach = (int)r;
			for (int yy = Math.Max(0, y - reach); yy <= y + reach && yy < h; yy++) for (int xx = Math.Max(0, x - reach); xx <= x + reach && xx < w; xx++) {
				float d2 = r * r - (xx - x) * (xx - x) - (yy - y) * (yy - y);
				if (d2 <= 0) continue;
				float t = (float)Math.Sqrt(d2);
				if (t > thick[yy * w + xx]) thick[yy * w + xx] = t;
			}
		}
		for (int i = 0; i < w * h; i++) {
			if (alpha[i] == 0) { half[i] = -1; thick[i] = 0; continue; }
			float t = Math.Min(thick[i] * o.DepthScale, o.MaxHalf);
			thick[i] = t;
			half[i] = Math.Max(0, (int)Math.Round(t - 0.5f));
		}
	}

	int LowestRow() {
		for (int y = h - 1; y >= 0; y--) for (int x = 0; x < w; x++) if (alpha[y * w + x] != 0) return y;
		return -1;
	}

	bool Filled(int x, int y, int ground) {
		if (ground >= 0 && y > ground) return alpha[ground * w + x] != 0;
		return y < h && alpha[y * w + x] != 0;
	}

	// ------------------------------------------------------------------ the unseen side

	void FillBack(byte[] rgba, in ExtrudeOptions o) {
		var mode = o.Back;
		int top = -1, low = LowestRow();
		for (int y = 0; y < h && top < 0; y++) for (int x = 0; x < w; x++) if (alpha[y * w + x] == 2) { top = y; break; }
		if (top < 0) return;
		int rows = low - top + 1;
		int end = mode != BackFill.Head ? low : top + (int)Math.Ceiling(rows * 0.55f) - 1;
		CollectBackColours(rgba, top, end);
		int limitScore = 0, last = -1;
		if (mode != BackFill.Boards) for (int k = 0; k < backCount; k++) limitScore = Math.Max(limitScore, Score(rgba, backPixels[k]));
		for (int y = top; y <= end; y++) {
			if (!Span(y, out int x0, out int x1) || x1 - x0 < 3) continue;
			int x = x0, src = y * w + x0;
			if (mode == BackFill.Boards) {
				for (x = Math.Min(x0 + 2, x1); x > x0 && alpha[y * w + x] != 2;) x--;
				src = y * w + x;
			} else {
				// Of the rear part of this row, the pixel whose colour is the most typical for the back of the head. If there is
				// none (a face without hair beside it), go on with the colour of the row above.
				int limit = x0 + 1 + (x1 - x0) * (mode == BackFill.All ? 9 : 5) / 10, best = -1;
				for (int xx = x0; xx < x1 && xx <= limit; xx++) {
					int i = y * w + xx;
					if (alpha[i] != 2) continue;
					int score = Score(rgba, i);
					if (score > best) { best = score; src = i; x = xx; }
				}
				if (last >= 0 && best * 10 < limitScore * 7) { src = last; x = x0 - 1; }
				last = src;
			}
			// the last pixel is the outline, unless the row goes on into the translucent body of a spirit
			int stop = x1 + 1 < w && alpha[y * w + x1 + 1] == 1 ? x1 + 1 : x1;
			for (int xx = x + 1; xx < stop; xx++) if (alpha[y * w + xx] == 2 && !Same(rgba, y * w + xx, src)) back[y * w + xx] = src;
		}
	}

	int Score(byte[] rgba, int i) {
		int score = 0;
		for (int k = 0; k < backCount; k++) if (Near(rgba, i, backPixels[k])) score++;
		return score;
	}

	int[] backPixels = new int[256]; int backCount;

	/// Sprites look to the right, so the left part of the head is its back, and the top is hair, hood or helmet.
	void CollectBackColours(byte[] rgba, int top, int end) {
		backCount = 0;
		int crown = top + Math.Max(2, (end - top) / 4);
		// Leave out the dark outline, unless the creature as a whole is that dark.
		int sum = 0, count = 0, darkCount = 0;
		for (int i = top * w; i < (end + 1) * w; i++) if (alpha[i] == 2) { sum += Luma(rgba, i); count++; }
		int dark = count == 0 ? 0 : sum * 35 / (count * 100);
		for (int i = top * w; i < (end + 1) * w; i++) if (alpha[i] == 2 && Luma(rgba, i) < dark) darkCount++;
		if (darkCount * 5 > count * 2) dark = 0;
		for (int y = top; y <= end; y++) {
			if (!Span(y, out int x0, out int x1)) continue;
			int stop = y < crown ? x1 : x0 + (x1 - x0) * 4 / 10;
			for (int x = x0; x <= stop; x++) if (alpha[y * w + x] == 2 && Luma(rgba, y * w + x) >= dark) {
				if (backCount == backPixels.Length) Array.Resize(ref backPixels, backCount * 2);
				backPixels[backCount++] = y * w + x;
			}
		}
	}

	bool Span(int y, out int x0, out int x1) {
		x0 = x1 = -1;
		for (int x = 0; x < w; x++) if (alpha[y * w + x] == 2) { if (x0 < 0) x0 = x; x1 = x; }
		return x0 >= 0;
	}

	static int Luma(byte[] c, int i) => (c[i * 4] * 3 + c[i * 4 + 1] * 6 + c[i * 4 + 2]) / 10;
	static bool Same(byte[] c, int a, int b) => c[a * 4] == c[b * 4] && c[a * 4 + 1] == c[b * 4 + 1] && c[a * 4 + 2] == c[b * 4 + 2];
	static bool Near(byte[] c, int a, int b) =>
		Math.Abs(c[a * 4] - c[b * 4]) + Math.Abs(c[a * 4 + 1] - c[b * 4 + 1]) + Math.Abs(c[a * 4 + 2] - c[b * 4 + 2]) < 48;

	// ------------------------------------------------------------------ geometry

	/// Front and back: the largest rectangles of equal depth that do not cross a bend. The texture supplies the colours, so they may differ inside.
	void Faces(in ExtrudeOptions o) {
		for (int i = 0; i < w * h; i++)
			mask[i] = alpha[i] == 0 ? 0 : alpha[i] + 4 * half[i] + 256 * (back[i] + 1);
		for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
			int m = mask[y * w + x];
			if (m == 0) continue;
			int x1 = x + 1, y1 = y + 1;
			while (x1 < w && mask[y * w + x1] == m && x1 != bendL && x1 != bendR) x1++;
			for (; y1 < h; y1++) {
				bool ok = true;
				for (int xx = x; xx < x1; xx++) if (mask[y1 * w + xx] != m) { ok = false; break; }
				if (!ok) break;
			}
			int i = y * w + x;
			for (int yy = y; yy < y1; yy++) for (int xx = x; xx < x1; xx++) mask[yy * w + xx] = 0;
			float z = half[i] + 0.5f;
			bool soft = alpha[i] == 1;
			int b = back[i];
			int v = Quad(soft, true);
			for (int c = 0; c < 4; c++) {
				bool right = c == 1 || c == 2, lower = c >= 2;
				float ub = b < 0 ? Tex(x, x1, right) : b % w + 0.5f, vb = b < 0 ? Tex(y, y1, lower) : b / w + 0.5f;
				Corner(v + c, right ? x1 : x, lower ? y1 : y, z, right ? 1 : -1, lower ? 1 : -1, 0, 0, 0, 1,
					o.BackOnFarSide ? ub : Tex(x, x1, right), o.BackOnFarSide ? vb : Tex(y, y1, lower), ub, vb);
			}
			v = Quad(soft, false);
			for (int c = 0; c < 4; c++) {
				bool right = c == 1 || c == 2, lower = c >= 2;
				float ub = b < 0 ? Tex(x, x1, right) : b % w + 0.5f, vb = b < 0 ? Tex(y, y1, lower) : b / w + 0.5f;
				Corner(v + c, right ? x1 : x, lower ? y1 : y, -z, right ? 1 : -1, lower ? 1 : -1, 0, 0, 0, -1,
					Tex(x, x1, right), Tex(y, y1, lower), ub, vb);
			}
		}
	}

	static float Tex(int a, int b, bool end) => end ? b - Inset : a + Inset;

	/// Half depth that hides a side face of pixel i from its neighbour, or -1 if none does.
	int Cover(int i, int x, int y) {
		if ((uint)x >= (uint)w || (uint)y >= (uint)h) return -1;
		int j = y * w + x;
		return alpha[j] == 0 || (alpha[j] == 1 && alpha[i] == 2) ? -1 : half[j];
	}

	void Sides(in ExtrudeOptions o) {
		for (int dir = 0; dir < 4; dir++) {
			int dx = dir == 0 ? 1 : dir == 1 ? -1 : 0, dy = dir == 2 ? 1 : dir == 3 ? -1 : 0;
			bool vertical = dx != 0; // the run goes along y
			int lines = vertical ? w : h, length = vertical ? h : w;
			for (int line = 0; line < lines; line++) for (int s = 0; s < length;) {
				int i = vertical ? s * w + line : line * w + s;
				int cover = alpha[i] == 0 ? 0 : Cover(i, i % w + dx, i / w + dy);
				if (alpha[i] == 0 || cover >= half[i]) { s++; continue; }
				int e = s + 1;
				for (; e < length; e++) {
					if (!vertical && (e == bendL || e == bendR)) break;
					int j = vertical ? e * w + line : line * w + e;
					if (alpha[j] != alpha[i] || half[j] != half[i] || back[j] != back[i]) break;
					if (Cover(j, j % w + dx, j / w + dy) != cover) break;
				}
				float z1 = half[i] + 0.5f;
				if (cover >= 0) {
					// The top voxel of a step shows its own colour, the ones below that of the lower pixel, so that eyes and
					// mouths are painted on the surface instead of running down the side of the head.
					float z0 = cover + 0.5f, zm = z1 - z0 > 1.5f ? z1 - 1 : z0;
					Side(i, dx, dy, vertical, line, s, e, zm, z1, 0);
					Side(i, dx, dy, vertical, line, s, e, -z1, -zm, 0);
					if (zm > z0) {
						Side(i, dx, dy, vertical, line, s, e, z0, zm, -1);
						Side(i, dx, dy, vertical, line, s, e, -zm, -z0, -1);
					}
				} else if (o.Profile == ExtrudeProfile.Box && half[i] >= 1) {
					// A box keeps its outline as a frame around the front and back; between them runs the material inside it.
					Side(i, dx, dy, vertical, line, s, e, z1 - 1, z1, 0);
					Side(i, dx, dy, vertical, line, s, e, 1 - z1, z1 - 1, 2);
					Side(i, dx, dy, vertical, line, s, e, -z1, 1 - z1, 0);
				} else if (half[i] >= 1 && back[i] >= 0) {
					// The core of a spirit ends here inside its translucent body: again keep the face on the surface.
					Side(i, dx, dy, vertical, line, s, e, z1 - 1, z1, 0);
					Side(i, dx, dy, vertical, line, s, e, 1 - z1, z1 - 1, UseBack);
					Side(i, dx, dy, vertical, line, s, e, -z1, 1 - z1, 0);
				} else Side(i, dx, dy, vertical, line, s, e, -z1, z1, 0);
				s = e;
			}
		}
	}

	const int UseBack = 99;

	/// inwards: how many px further inside to take the colour from; -1 takes it from the neighbour outside, UseBack from
	/// the back of the head.
	void Side(int i, int dx, int dy, bool vertical, int line, int s, int e, float z0, float z1, int inwards) {
		int px = i % w, py = i / w;
		int tx = px, ty = py;
		int step = inwards < 0 ? -1 : 1, steps = inwards == UseBack ? 0 : inwards * step;
		for (int k = 0; k < steps; k++) {
			int nx = tx - dx * step, ny = ty - dy * step;
			bool ok = (uint)nx < (uint)w && (uint)ny < (uint)h;
			for (int q = s; ok && q < e; q++) ok = alpha[vertical ? q * w + nx : ny * w + q] == alpha[i];
			if (!ok) break;
			tx = nx; ty = ny;
		}
		int b = inwards != 0 && inwards != UseBack ? BackOfRun(tx, ty, vertical, s, e, back[i]) : back[i];
		int paint = inwards == UseBack ? b : -1; // a single colour for the whole face
		float bu = b < 0 ? 0 : b % w + 0.5f, bv = b < 0 ? 0 : b / w + 0.5f, pu = bu, pv = bv;
		float edge = vertical ? px + (dx > 0 ? 1 : 0) : py + (dy > 0 ? 1 : 0);
		bool soft = alpha[i] == 1;
		int v = Quad(soft, reverse: vertical ? dx < 0 : dy > 0);
		for (int c = 0; c < 4; c++) {
			bool far = c == 1 || c == 2, end = c >= 2; // far: towards +z, end: end of the run
			float z = far ? z1 : z0;
			if (vertical) {
				float tv = Tex(s, e, end);
				Corner(v + c, edge, end ? e : s, z, 0, end ? 1 : -1, far ? 1 : -1, dx, 0, 0,
					paint >= 0 ? pu : tx + 0.5f, paint >= 0 ? pv : tv, b < 0 ? tx + 0.5f : bu, b < 0 ? tv : bv);
			} else {
				float tu = Tex(s, e, end);
				Corner(v + c, end ? e : s, edge, z, end ? 1 : -1, 0, far ? 1 : -1, 0, dy, 0,
					paint >= 0 ? pu : tu, paint >= 0 ? pv : ty + 0.5f, b < 0 ? tu : bu, b < 0 ? ty + 0.5f : bv);
			}
		}
	}

	/// The back column shared by a whole run of borrowed texels, or the fallback if they differ.
	int BackOfRun(int tx, int ty, bool vertical, int s, int e, int fallback) {
		int b = vertical ? back[s * w + tx] : back[ty * w + s];
		for (int q = s + 1; q < e; q++) if ((vertical ? back[q * w + tx] : back[ty * w + q]) != b) return fallback;
		return b;
	}

	/// Reserves a quad whose corners the caller fills in the order 0 1 2 3 around it.
	int Quad(bool soft, bool reverse) {
		int v = VertexCount;
		if (v + 4 > Vertices.Length) Array.Resize(ref Vertices, Vertices.Length * 2);
		VertexCount += 4;
		if (soft) {
			if (translucentCount + 6 > translucent.Length) Array.Resize(ref translucent, translucent.Length * 2);
			Wind(translucent, translucentCount, v, reverse);
			translucentCount += 6;
		} else {
			EnsureIndices(6);
			Wind(Indices, IndexCount, v, reverse);
			IndexCount += 6;
		}
		return v;
	}

	void EnsureIndices(int more) {
		if (IndexCount + more <= Indices.Length) return;
		Array.Resize(ref Indices, Math.Max(Indices.Length * 2, IndexCount + more));
	}

	static void Wind(ushort[] idx, int at, int v, bool reverse) {
		idx[at] = (ushort)v; idx[at + 3] = (ushort)v;
		idx[at + 1] = (ushort)(reverse ? v + 2 : v + 1); idx[at + 2] = (ushort)(reverse ? v + 1 : v + 2);
		idx[at + 4] = (ushort)(reverse ? v + 3 : v + 2); idx[at + 5] = (ushort)(reverse ? v + 2 : v + 3);
	}

	/// (x, y) in px of the frame with y down; gx, gy, gz: which way the corner is pushed out by the overlap.
	void Corner(int v, float x, float y, float z, int gx, int gy, int gz, int nx, int ny, int nz, float u0, float v0, float u1, float v1) {
		Smooth(x, y, nz != 0 ? nz : Math.Sign(z), out float sx, out float sy, out float sz);
		// Half of the true face direction and half of the round shape: reads as voxels, shades as a body.
		float mx = nx + sx * 0.9f, my = -ny + sy * 0.9f, mz = nz + sz * 0.9f;
		float px = x + gx * Overlap, py = h - y - gy * Overlap, pz = z + gz * Overlap;
		// Which side of the bend: that of the face, not of the corner, which may lie on the bend itself.
		float inside = x - (gx != 0 ? gx : nx) * 0.5f;
		int wing = inside < bendL ? -1 : inside > bendR ? 1 : 0;
		if (wing != 0) {
			float beyond = wing < 0 ? bendL - px : px - bendR;
			py += rise * beyond; pz += sweep * beyond;
			mx -= wing * (rise * my + sweep * mz); // the normal of the sheared face
		}
		float l = (float)Math.Sqrt(mx * mx + my * my + mz * mz);
		if (l < 1e-4f) { mx = nx; my = -ny; mz = nz; l = 1; }
		float X = (px - w * 0.5f) / PxPerCell, Y = py / PxPerCell, Z = pz / PxPerCell;
		Vertices[v] = new VoxelVertex {
			X = X, Y = Y, Z = Z,
			NX = Snorm(mx / l), NY = Snorm(my / l), NZ = Snorm(mz / l), NW = 0,
			U0 = Unorm((frameX + u0) / texW), V0 = Unorm(1 - (frameY + v0) / texH),
			U1 = Unorm((frameX + u1) / texW), V1 = Unorm(1 - (frameY + v1) / texH)
		};
		if (X < MinX) MinX = X; if (X > MaxX) MaxX = X;
		if (Y < MinY) MinY = Y; if (Y > MaxY) MaxY = Y;
		if (Z < MinZ) MinZ = Z; if (Z > MaxZ) MaxZ = Z;
	}

	/// Normal of the smooth shape at a pixel corner, y up, on the side given by the sign of sz.
	void Smooth(float x, float y, int side, out float sx, out float sy, out float sz) {
		int cx = (int)Math.Floor(x), cy = (int)Math.Floor(y);
		float a = Thick(cx - 1, cy - 1), b = Thick(cx, cy - 1), c = Thick(cx - 1, cy), d = Thick(cx, cy);
		float gx = (a + c - b - d) * 0.5f, gy = (a + b - c - d) * 0.5f;
		sx = gx; sy = -gy; sz = side;
		float l = (float)Math.Sqrt(sx * sx + sy * sy + sz * sz);
		if (l < 1e-4f) { sx = sy = sz = 0; return; }
		sx /= l; sy /= l; sz /= l;
	}

	float Thick(int x, int y) => (uint)x < (uint)w && (uint)y < (uint)h ? thick[y * w + x] : 0;

	static sbyte Snorm(float f) => (sbyte)Math.Round(Math.Max(-1f, Math.Min(1f, f)) * 127f);
	static ushort Unorm(float f) => (ushort)Math.Round(Math.Max(0f, Math.Min(1f, f)) * 65535f);
}
}
