// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
//
// Skeletons for the 3D bodies. A Solid marks its moving parts with Sculptor.Bone/End; a Motion turns, moves and stretches
// those parts over time; the Poser makes one matrix per part, which the shader applies. No engine types: also runs in
// quest/tools/film.sh. See Motions/README.md.
using System;
using System.Collections.Generic;

namespace SPDVR.Actors {

/// p' = m * p + t, in px of the body.
public struct Affine {
	public float A, B, C, D, E, F, G, H, I, X, Y, Z;
	public static readonly Affine One = new Affine { A = 1, E = 1, I = 1 };
	public static Affine operator *(in Affine o, in Affine k) => new Affine {
		A = o.A * k.A + o.B * k.D + o.C * k.G, B = o.A * k.B + o.B * k.E + o.C * k.H, C = o.A * k.C + o.B * k.F + o.C * k.I,
		D = o.D * k.A + o.E * k.D + o.F * k.G, E = o.D * k.B + o.E * k.E + o.F * k.H, F = o.D * k.C + o.E * k.F + o.F * k.I,
		G = o.G * k.A + o.H * k.D + o.I * k.G, H = o.G * k.B + o.H * k.E + o.I * k.H, I = o.G * k.C + o.H * k.F + o.I * k.I,
		X = o.A * k.X + o.B * k.Y + o.C * k.Z + o.X, Y = o.D * k.X + o.E * k.Y + o.F * k.Z + o.Y, Z = o.G * k.X + o.H * k.Y + o.I * k.Z + o.Z };
	public Affine Inverse() {
		float det = A * (E * I - F * H) - B * (D * I - F * G) + C * (D * H - E * G);
		if (Math.Abs(det) < 1e-9f) return One;
		var r = new Affine {
			A = (E * I - F * H) / det, B = (C * H - B * I) / det, C = (B * F - C * E) / det,
			D = (F * G - D * I) / det, E = (A * I - C * G) / det, F = (C * D - A * F) / det,
			G = (D * H - E * G) / det, H = (B * G - A * H) / det, I = (A * E - B * D) / det };
		r.X = -(r.A * X + r.B * Y + r.C * Z); r.Y = -(r.D * X + r.E * Y + r.F * Z); r.Z = -(r.G * X + r.H * Y + r.I * Z);
		return r;
	}
	/// The same order as Sculptor.Turn: roll first, then pitch, then yaw.
	public static Affine Turn(float yaw, float pitch, float roll) {
		float s = Sculptor.Sin(yaw), c = Sculptor.Cos(yaw);
		var m = new Affine { A = c, C = s, E = 1, G = -s, I = c };
		if (pitch != 0) { s = Sculptor.Sin(pitch); c = Sculptor.Cos(pitch); m *= new Affine { A = 1, E = c, F = -s, H = s, I = c }; }
		if (roll != 0) { s = Sculptor.Sin(roll); c = Sculptor.Cos(roll); m *= new Affine { A = c, B = s, D = -s, E = c, I = 1 }; }
		return m;
	}
	/// The shortest turn that takes direction a to direction b.
	public static Affine Between(float ax, float ay, float az, float bx, float by, float bz) {
		float la = (float)Math.Sqrt(ax * ax + ay * ay + az * az), lb = (float)Math.Sqrt(bx * bx + by * by + bz * bz);
		if (la < 1e-4f || lb < 1e-4f) return One;
		ax /= la; ay /= la; az /= la; bx /= lb; by /= lb; bz /= lb;
		float vx = ay * bz - az * by, vy = az * bx - ax * bz, vz = ax * by - ay * bx, c = ax * bx + ay * by + az * bz;
		if (c < -0.9999f) return new Affine { A = 1, E = -1, I = -1 };
		float k = 1 / (1 + c);
		return new Affine { A = vx * vx * k + c, B = vx * vy * k - vz, C = vx * vz * k + vy, D = vy * vx * k + vz, E = vy * vy * k + c, F = vy * vz * k - vx,
			G = vz * vx * k - vy, H = vz * vy * k + vx, I = vz * vz * k + c };
	}
}

public struct Bone {
	public string Name;
	public int Parent;
	/// Only there when a motion shows it.
	public bool Hidden;
	/// From the bone's own place (its pivot, and the axes it was built in) to the body, at rest; and from the parent's place.
	public Affine Rest, Undo, FromParent;
}

/// The moving parts of one body. Bone 0 is "body": all that is in no other part, standing at the middle of the floor.
public sealed class Rig {
	public const int Most = 48;
	public Bone[] Bones;
	public int Count => Bones.Length;
	readonly Dictionary<string, int> names = new Dictionary<string, int>();
	/// For each part the last one that hangs on it, itself if none does: all that a turn of it can move is between the two.
	internal readonly int[] Last;
	/// For each part the room it takes up at rest, in px of the body: what Poser.KeepOff needs to know. Null until somebody has measured it.
	internal Room[] Rooms;
	internal struct Room { public float X0, Y0, Z0, X1, Y1, Z1; public bool Empty => X0 > X1; }
	internal Rig(List<Bone> bones) {
		Bones = bones.ToArray(); Last = new int[Bones.Length];
		for (int i = 0; i < Bones.Length; i++) { names[Bones[i].Name] = i; Last[i] = i; }
		for (int i = Bones.Length - 1; i > 0; i--) { int p = Bones[i].Parent; if (Last[i] > Last[p]) Last[p] = Last[i]; }
	}
	/// Whether it has the same parts, so that a pose of the one fits the other.
	internal bool Like(Rig o) {
		if (o == null || o.Count != Count) return false;
		for (int i = 0; i < Bones.Length; i++) if (Bones[i].Name != o.Bones[i].Name) return false;
		return true;
	}
	public int Find(string name) => names.TryGetValue(name, out int i) ? i : -1;
}

/// How far a part is from rest. Everything adds up, so an attack can play on top of an idle.
public struct Joint {
	/// px along the part's own axes, as it was built.
	public float X, Y, Z;
	/// Degrees round its pivot, as Sculptor.Turn: yaw: front to +x; pitch: bows forwards (a hanging arm: NEGATIVE lifts it forwards); roll: leans to +x.
	public float Yaw, Pitch, Roll;
	/// Stretch along its own axes, 1 = as built.
	public float SX, SY, SZ;
	/// 1 there, 0 gone, between: small.
	public float Show;
	public void Turn(float yaw, float pitch, float roll = 0) { Yaw += yaw; Pitch += pitch; Roll += roll; }
	public void Move(float x, float y, float z) { X += x; Y += y; Z += z; }
	public void Size(float x, float y, float z) { SX *= x; SY *= y; SZ *= z; }
	public void Size(float f) => Size(f, f, f);
	/// Taller by this factor and thinner (or flatter and wider), at the same volume.
	public void Squash(float tall) { float w = 1 / (float)Math.Sqrt(Math.Max(0.05f, tall)); Size(w, tall, w); }
}

/// The pose of one body at one moment.
public sealed class Poser {
	public Rig Rig { get; private set; }
	public Joint[] Joints = new Joint[Rig.Most];
	/// Seconds since the creature appeared; never jumps. For what goes on through idle and attack alike (flames, wings).
	public float Time;
	/// 0..1, different for each creature, so that a group does not move in step.
	public float Seed;
	/// Row of the sheet: which variant.
	public int Row;
	/// A part that a motion asked for and the body has not; for the tool.
	public string Missing;
	/// 12 numbers per part: what the shader needs.
	public readonly float[] Out = new float[Rig.Most * 12];

	struct Chain { public int Up, Mid, End; public float X, Y, Z, Hint; public bool Level; }
	readonly Chain[] chains = new Chain[12];
	int chainCount;
	Joint none;
	readonly Affine[] world = new Affine[Rig.Most], extra = new Affine[Rig.Most];
	readonly bool[] level = new bool[Rig.Most];
	readonly float[] stretch = new float[Rig.Most];

	public void Begin(Rig rig, float time, float seed, int row) {
		Rig = rig; Time = time; Seed = seed; Row = row; chainCount = 0;
		for (int i = 0; i < rig.Count; i++) Joints[i] = new Joint { SX = 1, SY = 1, SZ = 1, Show = rig.Bones[i].Hidden ? 0 : 1 };
	}
	public bool Has(string bone) => Rig.Find(bone) >= 0;
	public ref Joint this[string bone] {
		get { int i = Rig.Find(bone); if (i >= 0) return ref Joints[i]; Missing = bone; return ref none; }
	}
	/// Whether anything was posed since Begin; also true for a motion of parts that this body has not.
	public bool Moved {
		get {
			if (chainCount > 0 || Missing != null) return true;
			for (int i = 0; i < Rig.Count; i++) {
				ref var j = ref Joints[i];
				if (j.X != 0 || j.Y != 0 || j.Z != 0 || j.Yaw != 0 || j.Pitch != 0 || j.Roll != 0 || j.SX != 1 || j.SY != 1 || j.SZ != 1 || j.Show != (Rig.Bones[i].Hidden ? 0 : 1)) return true;
			}
			return false;
		}
	}
	/// The same direction by the shorter way round: a skull that has rolled over once (-360) is back at rest.
	static float Wrapped(float a) => a > 180 || a < -180 ? a - 360 * (float)Math.Round(a / 360) : a;

	/// Keeps this much of what was posed so far.
	public void Keep(float f) {
		for (int i = 0; i < Rig.Count; i++) {
			ref var j = ref Joints[i]; float rest = Rig.Bones[i].Hidden ? 0 : 1;
			j.X *= f; j.Y *= f; j.Z *= f; j.Yaw = Wrapped(j.Yaw) * f; j.Pitch = Wrapped(j.Pitch) * f; j.Roll = Wrapped(j.Roll) * f;
			j.SX = 1 + (j.SX - 1) * f; j.SY = 1 + (j.SY - 1) * f; j.SZ = 1 + (j.SZ - 1) * f; j.Show = rest + (j.Show - rest) * f;
		}
	}

	/// Bends a leg (a stubby one of less than 7 px gets shorter or longer instead) (thigh, shin, foot) so that the foot stays where it stands at rest, moved by (x, y, z) px, and level, whatever the body does.
	public void Plant(string thigh, string shin, string foot, float x = 0, float y = 0, float z = 0) {
		int e = Rig.Find(foot); if (e < 0) { Missing = foot; return; }
		var r = Rig.Bones[e].Rest; Chained(thigh, shin, foot, r.X + x, r.Y + y, r.Z + z, 1, true);
	}
	/// Bends an arm so that the hand is at (x, y, z) of the body, in px. elbow: -1 the elbow points back, 1 forwards, when the arm was straight.
	public void Reach(string arm, string fore, string hand, float x, float y, float z, float elbow = -1) => Chained(arm, fore, hand, x, y, z, elbow, false);
	void Chained(string up, string mid, string end, float x, float y, float z, float hint, bool flat) {
		var c = new Chain { Up = Rig.Find(up), Mid = Rig.Find(mid), End = Rig.Find(end), X = x, Y = y, Z = z, Hint = hint, Level = flat };
		if (c.Up < 0 || c.Mid < 0 || c.End < 0) { Missing = c.Up < 0 ? up : c.Mid < 0 ? mid : end; return; }
		for (int i = 0; i < chainCount; i++) if (chains[i].End == c.End) { chains[i] = c; return; }
		if (chainCount < chains.Length) chains[chainCount++] = c;
	}
	/// Where a part's pivot is now, in px of the body; after Solve.
	public (float x, float y, float z) Where(string bone) { int i = Math.Max(0, Rig.Find(bone)); return (world[i].X, world[i].Y, world[i].Z); }

	/// Places a part and all that hangs on it.
	void Forward(int from) {
		for (int i = from, last = Rig.Last[from]; i <= last; i++) {
			ref var b = ref Rig.Bones[i]; ref var j = ref Joints[i];
			var m = i == 0 ? Affine.One : world[b.Parent] * b.FromParent;
			m = m * new Affine { A = 1, E = 1, I = 1, X = j.X, Y = j.Y, Z = j.Z };
			if (level[i]) { var r = b.Rest; r.X = m.X; r.Y = m.Y; r.Z = m.Z; m = r; }
			else { var q = extra[i]; var t = m; t.X = t.Y = t.Z = 0; t = q * t; t.X = m.X; t.Y = m.Y; t.Z = m.Z; m = t; }
			if (j.Yaw != 0 || j.Pitch != 0 || j.Roll != 0) {
				m = m * Affine.Turn(j.Yaw, j.Pitch, j.Roll);
			}
			float s = Math.Max(0.001f, j.Show);
			if (s != 1 || j.SX != 1 || j.SY != 1 || j.SZ != 1 || stretch[i] != 1) m = m * new Affine { A = j.SX * s, E = j.SY * s * stretch[i], I = j.SZ * s };
			world[i] = m;
		}
	}

	/// An idle creature looks straight at the player: whatever the idle did to body and neck, the face turns and tilts aside by no more than a hint. Nodding stays.
	public void FaceAhead() {
		int head = Rig.Find("head"); if (head < 0) head = Rig.Find("hull"); if (head < 0) head = Rig.Find("eye"); if (head < 0) head = Rig.Find("ball"); if (head < 0) return;
		float yaw = 0, roll = 0;
		for (int i = Rig.Bones[head].Parent; i > 0; i = Rig.Bones[i].Parent) { yaw += Joints[i].Yaw; roll += Joints[i].Roll; }
		const float Hint = 0.12f; ref var j = ref Joints[head];
		j.Yaw = (yaw + j.Yaw) * Hint - yaw; j.Roll = (roll + j.Roll) * Hint - roll;
	}

	/// Ends the pose: fills Out.
	public void Solve() {
		for (int i = 0; i < Rig.Count; i++) { extra[i] = Affine.One; level[i] = false; stretch[i] = 1; }
		Forward(0);
		for (int n = 0; n < chainCount; n++) {
			ref var c = ref chains[n];
			Affine a = world[c.Up], e = world[c.Mid], t = world[c.End];
			float ux = e.X - a.X, uy = e.Y - a.Y, uz = e.Z - a.Z, lx = t.X - e.X, ly = t.Y - e.Y, lz = t.Z - e.Z;
			float l1 = (float)Math.Sqrt(ux * ux + uy * uy + uz * uz), l2 = (float)Math.Sqrt(lx * lx + ly * ly + lz * lz);
			float dx = c.X - a.X, dy = c.Y - a.Y, dz = c.Z - a.Z, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
			if (d < 1e-3f || l1 < 1e-3f || l2 < 1e-3f) continue;
			if (c.Level && l1 + l2 < 7) { // stubby legs would fold into themselves: they turn and get shorter or longer instead
				for (int k2 = 0; k2 < 2; k2++) {
					t = world[c.End]; float nx = t.X - a.X, ny = t.Y - a.Y, nz = t.Z - a.Z, n2 = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
					if (k2 == 0) stretch[c.Up] = Math.Max(0.35f, Math.Min(1.25f, d / Math.Max(0.1f, n2)));
					extra[c.Up] = Affine.Between(nx, ny, nz, dx, dy, dz) * extra[c.Up]; Apply(c.Up);
				}
				level[c.End] = true; Forward(c.End); continue;
			}
			dx /= d; dy /= d; dz /= d;
			d = Math.Max(Math.Abs(l1 - l2) + 0.01f, Math.Min(l1 + l2 - 0.01f, d));
			// the middle joint goes to the side where it is, or, with a straight limb, to the hinted one
			float k = ux * dx + uy * dy + uz * dz, px = ux - k * dx, py = uy - k * dy, pz = uz - k * dz;
			pz += c.Hint * l1 * 0.15f; k = px * dx + py * dy + pz * dz; px -= k * dx; py -= k * dy; pz -= k * dz;
			float pl = (float)Math.Sqrt(px * px + py * py + pz * pz);
			if (pl < 1e-3f) { px = 1; py = pz = 0; pl = 1; }
			float along = (l1 * l1 - l2 * l2 + d * d) / (2 * d), off = (float)Math.Sqrt(Math.Max(0, l1 * l1 - along * along)) / pl;
			extra[c.Up] = Affine.Between(ux, uy, uz, dx * along + px * off, dy * along + py * off, dz * along + pz * off);
			// turns of the joint itself come after the extra one in Forward, so take the extra turn into account as a whole: it acts on the posed limb
			Apply(c.Up); e = world[c.Mid]; t = world[c.End];
			extra[c.Mid] = Affine.Between(t.X - e.X, t.Y - e.Y, t.Z - e.Z, a.X + dx * d - e.X, a.Y + dy * d - e.Y, a.Z + dz * d - e.Z);
			Apply(c.Mid);
			if (c.Level) { level[c.End] = true; Forward(c.End); }
		}
		for (int i = 0; i < Rig.Count; i++) Write(i);
	}
	void Write(int bone) {
		var m = world[bone] * Rig.Bones[bone].Undo; int o = bone * 12;
		// into the axes of the mesh: cells instead of px, z the other way round
		Out[o] = m.A; Out[o + 1] = m.B; Out[o + 2] = -m.C; Out[o + 3] = m.X / 16;
		Out[o + 4] = m.D; Out[o + 5] = m.E; Out[o + 6] = -m.F; Out[o + 7] = m.Y / 16;
		Out[o + 8] = -m.G; Out[o + 9] = -m.H; Out[o + 10] = m.I; Out[o + 11] = -m.Z / 16;
	}

	/// After Solve, for the player's own eyes at (ex, ez), in px of the body: a shot that is a part of the body (one of those that are only there while
	/// a motion shows them) ends before the eyes. Motions are made without knowing how far away the target is. What would come nearer than 'clear' px,
	/// or so near that it fills the view, is made smaller, its way included, round the place where it leaves the body.
	internal void KeepOff(float ex, float ez, float clear) {
		const float Air = 0.8f; // from the eyes, as a share of half its width
		float far = (float)Math.Sqrt(ex * ex + ez * ez); if (Rig.Rooms == null || far < 1) return;
		float ux = ex / far, uz = ez / far;
		for (int i = 1, last; i < Rig.Count; i = last + 1) {
			last = i; if (!Rig.Bones[i].Hidden) continue;
			last = Rig.Last[i]; if (Joints[i].Show < 0.02f) continue;
			var b = new Seen { Near = float.MinValue, Low = float.MaxValue, High = float.MinValue, Left = float.MaxValue, Right = float.MinValue };
			for (int k = i; k <= last; k++) if (Joints[k].Show >= 0.02f) See(k, ux, uz, ref b);
			if (b.Near == float.MinValue) continue;
			int on = Rig.Bones[i].Parent; var from = world[on] * Rig.Bones[i].FromParent;
			float root = from.X * ux + from.Z * uz, reach = b.Near - root, room = Math.Max(0, far - root); if (reach <= 0) continue;
			float f = Math.Max(0, room - clear) / reach;
			// what only makes a part of the body glow lies on that part: it is no shot, and no bigger than what it covers
			var under = new Seen { Near = float.MinValue, Low = float.MaxValue, High = float.MinValue, Left = float.MaxValue, Right = float.MinValue }; See(on, ux, uz, ref under);
			if (b.Near > under.Near + 3) f = Math.Min(f, room / (reach + Air / 2 * (float)Math.Sqrt((b.High - b.Low) * (b.Right - b.Left))));
			if (f >= 1) continue;
			var less = new Affine { A = f, E = f, I = f, X = from.X * (1 - f), Y = from.Y * (1 - f), Z = from.Z * (1 - f) };
			for (int k = i; k <= last; k++) { world[k] = less * world[k]; Write(k); }
		}
	}
	/// What one sees of a part from a direction: how far it comes towards the eyes, and its outline.
	struct Seen { public float Near, Low, High, Left, Right; }
	void See(int part, float ux, float uz, ref Seen s) {
		ref var r = ref Rig.Rooms[part]; if (r.Empty) return;
		var m = world[part] * Rig.Bones[part].Undo;
		for (int c = 0; c < 8; c++) {
			float x = (c & 1) == 0 ? r.X0 : r.X1, y = (c & 2) == 0 ? r.Y0 : r.Y1, z = (c & 4) == 0 ? r.Z0 : r.Z1;
			float px = m.A * x + m.B * y + m.C * z + m.X, py = m.D * x + m.E * y + m.F * z + m.Y, pz = m.G * x + m.H * y + m.I * z + m.Z, aside = px * uz - pz * ux;
			s.Near = Math.Max(s.Near, px * ux + pz * uz); s.Low = Math.Min(s.Low, py); s.High = Math.Max(s.High, py); s.Left = Math.Min(s.Left, aside); s.Right = Math.Max(s.Right, aside);
		}
	}
	void Apply(int bone) => Forward(bone);
}

/// What a creature does with its body: one idle, one attack, one spell. Has no state; one object serves all creatures of a kind.
public abstract class Motion {
	/// Seconds. An idle repeats after this; its pose at 0 and at Length must be the same.
	public float Length = 2;
	/// An attack: the moment the blow lands or the shot leaves, in seconds: what the original needs until then.
	public float Hit;
	/// How much of the idle goes on under an attack, 0..1. Flames and wings: 1.
	public float Calm = 0.3f;
	/// The original's frames (columns of the sheet, counted from the left) and their speed, shown beside the film.
	public int[] Frames = { 0 };
	public float Fps = 1;
	/// An idle: may turn its face away from the player. Only those that the user has approved like that.
	public bool Glances;
	/// An idle as it is shown.
	public void Idle(Poser p, float t) { Pose(p, t); if (!Glances) p.FaceAhead(); }
	/// Adds the pose at t seconds (0..Length) to the joints of p. An attack begins and ends at rest: it is played on top of the idle.
	public abstract void Pose(Poser p, float t);
}

public enum Act : byte { Idle, Run, Attack, Operate, Zap, Die, Other }

/// All motions of a creature. What is null is shown as the still frames of the original.
public class Moves {
	public Motion Idle, Attack, Zap, Operate;
	/// column: the frame of the sheet that the game shows, from the left of the sheet; far: whom it is meant for is further than one cell away.
	public virtual Motion For(Act a, int column, bool far) => a == Act.Idle ? Idle : a == Act.Attack ? far && Zap != null ? Zap : Attack : a == Act.Zap ? Zap ?? Attack : a == Act.Operate ? Operate : null;
	/// For the tool: every motion with its name.
	public virtual IEnumerable<(string name, Motion m)> All() {
		if (Idle != null) yield return ("idle", Idle); if (Attack != null) yield return ("attack", Attack); if (Zap != null) yield return ("zap", Zap); if (Operate != null) yield return ("operate", Operate);
	}
}

/// A value over time through the given points, eased: it comes to rest at every turning point and runs smoothly through the others.
/// new Curve(0,0, 0.12f,-40, 0.25f,90, 0.35f,90, 0.8f,0): time, value, time, value...
public sealed class Curve {
	readonly float[] t, v, s;
	public Curve(params float[] points) {
		int n = points.Length / 2; t = new float[n]; v = new float[n]; s = new float[n];
		for (int i = 0; i < n; i++) { t[i] = points[i * 2]; v[i] = points[i * 2 + 1]; }
		for (int i = 1; i < n - 1; i++) {
			float a = (v[i] - v[i - 1]) / Math.Max(1e-5f, t[i] - t[i - 1]), b = (v[i + 1] - v[i]) / Math.Max(1e-5f, t[i + 1] - t[i]);
			s[i] = a * b <= 0 ? 0 : 2 * a * b / (a + b);
		}
	}
	public float At(float x) {
		int n = t.Length; if (x <= t[0]) return v[0]; if (x >= t[n - 1]) return v[n - 1];
		int i = 1; while (x > t[i]) i++;
		float w = t[i] - t[i - 1], k = (x - t[i - 1]) / w, k2 = k * k, k3 = k2 * k;
		return v[i - 1] * (2 * k3 - 3 * k2 + 1) + v[i] * (3 * k2 - 2 * k3) + s[i - 1] * w * (k3 - 2 * k2 + k) + s[i] * w * (k3 - k2);
	}
}

public static class Wave {
	/// A sine with this many whole swings per length, so that a loop closes. shift: 0..1 of a swing.
	public static float Of(float t, float length, int swings = 1, float shift = 0) => (float)Math.Sin((t / length * swings + shift) * 2 * Math.PI);
	/// For p.Time: a sine with this many swings per second.
	public static float Free(float time, float perSecond, float shift = 0) => (float)Math.Sin((time * perSecond + shift) * 2 * Math.PI);
	/// Lively and never quite the same, -1..1 (flames, trembling), for p.Time. which: another number, another course.
	public static float Flicker(float time, float speed, float which) {
		float a = time * speed;
		return 0.5f * (float)Math.Sin(a * 6.3f + which * 12.9f) + 0.3f * (float)Math.Sin(a * 10.7f + which * 78.2f) + 0.2f * (float)Math.Sin(a * 17.9f + which * 37.7f);
	}
}
}
