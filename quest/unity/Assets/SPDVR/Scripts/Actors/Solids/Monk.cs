// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid monk = new MonkBody();
	static readonly Moves monkMoves = new MonkMoves();

	static partial void Sheet_monk(string key, int fx, int fy, ref CharLook l) {
		if (key != "monk") return;
		Give(ref l, monk);
		int column = fx / 15;
		if (column < 7 || column > 10) { l.Moves = monkMoves; l.RestX = 15; } // at rest: frame 1, the upright guard with which the idle begins
	}
}

/// Original (MonkSprite, SeniorSprite; the same frames in two colours):
/// Idle 1 0 1 2 at 6 fps (a round of 0.67 s): a boxer's bounce. Upright in the guard (1), then the head, trunk and both fists sink by a pixel while
/// the feet slide apart and the trousers spread (0), up again (1), and down once more with the feet and the body a pixel further back (2). Fists never leave the beard.
/// Attack 3 4 3 4 at 12 fps (0.33 s, the blow lands at the end): one straight punch at chin height (3) while the other fist guards the beard, then the
/// other arm shoots across the chest as the shoulders turn and hide the beard (4), and both again: one, two, one, two. The feet stand still.
/// Kick 5 6 5 at 10 fps (0.3 s, half of a monk's attacks, a third of a senior's, instead of the punches, with the same damage): the far knee
/// is drawn up, the shin hanging (5); the leg shoots out level at belt height, sole first, the far fist flies up beside the head, the head stays where
/// it is (6); the knee comes back (5) and the blow counts. He stands on one straight leg meanwhile.
/// He has nothing from afar. Parrying while focused has no frames of its own. The game plays the kick as "other", so its frames tell it from the rest.
sealed class MonkMoves : Moves {
	readonly Motion kick = new MonkKick();
	public MonkMoves() { Idle = new MonkIdle(); Attack = new MonkAttack(); }
	public override Motion For(Act a, int column, bool far) =>
		a == Act.Attack || a == Act.Other ? column == 5 || column == 6 ? kick : a == Act.Attack || column == 3 || column == 4 ? Attack : Idle : base.For(a, column, far);
	public override System.Collections.Generic.IEnumerable<(string name, Motion m)> All() {
		foreach (var c in base.All()) yield return c;
		yield return ("kick", kick);
	}
}

/// The dwarf monk: stocky, pale and bare-chested, a big head sunk between the shoulders, black hair and a black full beard, orange fist
/// guards held up left and right of the beard, baggy orange trousers in a wide stance, bare grey feet. The original shows him half turned: the
/// orange blocks on both sides of the beard are the two fists, the white bulge on the left is the near shoulder and arm.
/// Second row: the senior monk with white hair, a dark grey temple, a beard as black as ever and yellower clothes.
/// Frames: 0-2 idle, 3 4 punches (one fist, then the other), 5 knee up, 6 kick, 7-10 dying, 11-16 running.
///
/// Moving parts (R at +x). Limbs have their y axis along the limb, up to the joint they hang on. As in Figure negative pitch swings them forwards
/// and up, positive roll swings their end to -x. For a longer reach slide the lower half and the end out, each up to 1.2 px (shinR.Y and footR.Y,
/// foreR.Y and handR.Y -= 1.1): they overlap enough not to gape; Size would push the shin through the sole. Right leg, shin and foot can also be led with Reach (elbow: 1).
///   hips              the pelvis and all above and below it: move this to sink, step or lean, and Plant the feet
///   legR shinR footR  thigh at the hip, shin at the knee, bare foot at the ankle (negative pitch: toes up); the same with L. The left foot stands in front.
///                     Plant turns and shortens these short legs; for a knee that really bends, turn leg and shin yourself
///   sash              the belt round the waist with its knot; sashR sashL: its two loose ends, hanging from the knot
///   torso             belly, at the hips; everything above is in it
///   chest             chest and shoulders, at the waist: breathes (Size) and twists for a punch
///   armR foreR handR  shoulder, elbow, middle of the fist guard (for Reach); the same with L. At rest the fists are beside the beard, elbows down
///   head              skull, hair, eyes, ears, nose, moustache, upper beard, at the neck; beard: the loose lower beard, at the chin
///   lids (hidden)     closed eyes: Show = 1 for a blink or a breath of calm
sealed class MonkBody : Solid {
	struct V {
		public float X, Y, Z;
		public V(float x, float y, float z) { X = x; Y = y; Z = z; }
	}

	/// Everything that moves. Right is +x. Fists, feet (the ankle's spot on the sole) and hips are places in the room.
	struct Pose {
		public V Hips, RightFist, LeftFist, RightFoot, LeftFoot;
		/// Of the upper body, as in Sculptor.Turn; Nod and Look: the head, in the room, not on top of that.
		public float Bow, Twist, Nod, Look;
		/// The toes: up (negative) or down.
		public float RightToes, LeftToes;
		/// How far the elbows and the knees point outwards, 0..1.
		public float Elbows, Knees;
	}

	static Pose PoseOf(int f) {
		// the guard: left side leading, fists next to the beard
		var p = new Pose {
			Hips = new V(0, 5.2f, 0), RightFist = new V(3.9f, 8.6f, 4.2f), LeftFist = new V(-3.9f, 9, 5.4f),
			RightFoot = new V(3.9f, 0, -1.8f), LeftFoot = new V(-3.9f, 0, 1.4f), Bow = 6, Twist = 8, Nod = 0, Elbows = 0.3f, Knees = 0.7f
		};
		switch (f) {
			case 0: case 2: // sinking into the knees
				p.Hips.Y = 4.3f; p.RightFist.Y -= 0.9f; p.LeftFist.Y -= 0.9f; p.RightFoot.X = 4.3f; p.LeftFoot.X = -4.3f; p.Bow = 8;
				if (f == 2) { p.RightFist.Z += 0.7f; p.LeftFist.Z -= 0.7f; p.Twist = 2; }
				break;
			case 3: p.Hips.Z = 0.8f; p.LeftFist = new V(-1.6f, 9, 11); p.RightFist = new V(4, 8.4f, 3); p.Twist = 28; p.Bow = 10; break;
			case 4: p.Hips.Z = 1.2f; p.RightFist = new V(1.6f, 9, 11.5f); p.LeftFist = new V(-4, 8.4f, 3); p.Twist = -32; p.Bow = 12; p.RightFoot.Z = -2.4f; break;
			case 5:
				p.Hips = new V(-0.8f, 5.3f, 0); p.LeftFoot = new V(-1.7f, 0, 0); p.RightFoot = new V(1.8f, 3.4f, 4); p.RightToes = 15; p.Bow = -2; p.Twist = -8; p.Knees = 0.2f;
				break;
			case 6:
				p.Hips = new V(-0.8f, 5.6f, 0.5f); p.LeftFoot = new V(-1.8f, 0, -0.8f); p.RightFoot = new V(1, 7.6f, 10.6f); p.RightToes = -80; p.Bow = -14; p.Twist = -14; p.Nod = -2;
				p.LeftFist = new V(-5.2f, 11.5f, 3.4f); p.RightFist = new V(5.6f, 7.2f, -1.6f); p.Knees = 0.2f;
				break;
			case 7: // the knees give way
				p.Hips = new V(0, 3.9f, -0.5f); p.Bow = 16; p.Nod = 22; p.Twist = 4; p.RightFist = new V(5.2f, 4.6f, 2.6f); p.LeftFist = new V(-5.2f, 5, 3); p.Knees = 0.5f;
				break;
			case 8: // on his knees
				p.Hips = new V(0, 2.9f, -1.5f); p.Bow = 24; p.Nod = 32; p.Twist = 0; p.RightFoot = new V(2.6f, 0.6f, -4.6f); p.LeftFoot = new V(-2.6f, 0.6f, -4.6f);
				p.RightToes = p.LeftToes = 65; p.RightFist = new V(5.4f, 2, 2.4f); p.LeftFist = new V(-5.4f, 2, 2.8f); p.Knees = 0.3f;
				break;
			case 9: // folding forwards
				p.Hips = new V(0, 2.6f, -2.5f); p.Bow = 54; p.Nod = 58; p.Twist = 0; p.RightFoot = new V(2.8f, 0.6f, -6.4f); p.LeftFoot = new V(-2.8f, 0.6f, -6.4f);
				p.RightToes = p.LeftToes = 75; p.RightFist = new V(5.6f, 1.5f, 4.4f); p.LeftFist = new V(-5.6f, 1.5f, 5); p.Knees = 0.3f;
				break;
			case 10: // flat on his face
				p.Hips = new V(0, 2.1f, -3.2f); p.Bow = 84; p.Nod = 78; p.Look = 0; p.Twist = 0; p.RightFoot = new V(3.4f, 0.6f, -9); p.LeftFoot = new V(-2.6f, 0.6f, -9.3f);
				p.RightToes = p.LeftToes = 85; p.RightFist = new V(6.4f, 1.5f, 5.5f); p.LeftFist = new V(-6.2f, 1.5f, 3); p.Elbows = 1; p.Knees = 0.6f;
				break;
		}
		if (f >= 11) {
			float turn = (f - 11) * 60, c = Sculptor.Cos(turn), n = Sculptor.Sin(turn);
			p.Hips = new V(0, 5.1f + 0.5f * Math.Abs(n), 0); p.Bow = 16; p.Nod = 6; p.Twist = -10 * c; p.Knees = 0;
			p.RightFoot = new V(1.9f, 3 * Math.Max(0, -n), 4.2f * c); p.LeftFoot = new V(-1.9f, 3 * Math.Max(0, n), -4.2f * c);
			p.RightToes = -20 * c + 30 * Math.Max(0, -n); p.LeftToes = 20 * c + 30 * Math.Max(0, n);
			p.RightFist.Z = 5.2f - 1.5f * c; p.LeftFist.Z = 5.2f + 1.5f * c;
		}
		return p;
	}

	public override void Build(Sculptor s) {
		var p = PoseOf(s.Column);
		Ink light = s.At(1, 4), skin = s.At(6, 4), brow = s.At(5, 2), shade = s.At(2, 7), dim = s.At(7, 8), grey = s.At(1, 7), toe = s.At(2, 13),
			red = s.At(4, 4), orange = s.At(4, 5), amber = s.At(5, 6), rust = s.At(6, 6),
			hair = s.At(4, 1), crown = s.At(4, 2), temple = s.At(3, 3), beard = s.At(8, 5), tache = s.At(7, 5), eye = s.At(6, 3);

		void Trunk() { s.Push(); s.Move(p.Hips.X, p.Hips.Y, p.Hips.Z); s.Turn(p.Twist, p.Bow); }
		V On(float x, float y, float z) => Turned(new V(x, y, z), p.Twist, p.Bow, p.Hips);
		const string spine = ".....mm...../mm...mm...mm/.mm..mm..mm./..mmmmmmmm../.....mm...../.....mm....."; // shoulder blades and spine
		s.Name('s', shade); s.Name('d', dim); s.Name('m', grey);

		void Pelvis() { Trunk(); s.Ball(0, 0.2f, 0, 3.3f, 1.9f, 2.5f, (x, y, z) => z < -1.2f ? amber : orange); s.Pop(); }
		void Belly() { Trunk(); s.Ball(0, 2.3f, 0.1f, 3.3f, 2.4f, 2.5f, (x, y, z) => z < -1 ? shade : skin); if (s.Rigged) s.Draw(Face.Back, spine, -3, 4.5f, 0.5f); s.Pop(); }

		// Later shapes cover earlier ones where they overlap. A body with parts has no such overlaps, but the more parts come before a part, the
		// more the mesh pads it: there legs and sash go last, so that fists and face stay as crisp as in the still picture, and where the thighs
		// share their space with the pelvis they are painted like it.
		Open(s, "hips", p.Hips);
		if (!s.Rigged) Legs();
		Pelvis();
		Open(s, "torso", p.Hips, p.Twist, p.Bow);
		Belly();
		Open(s, "chest", On(0, 2.4f, 0), p.Twist, p.Bow);
		Trunk();
		s.Ball(0, 3.9f, 0, 4, 2.2f, 2.7f, (x, y, z) => y > 0.6f ? light : z < -1.6f || y < -1.2f ? shade : skin); // chest and shoulders
		if (!s.Rigged) { s.Pop(); Sash(); Trunk(); }
		s.Draw(Face.Back, spine, -3, 4.5f, 0.5f);
		s.Pop();
		Arms(); Head();
		Shut(s); Shut(s); // chest, torso
		if (s.Rigged) { Legs(); Sash(); }
		Shut(s);

		void Legs() {
			for (int side = -1; side <= 1; side += 2) {
				int k = side;
				var hip = Turned(new V(side * 1.7f, 0.2f, 0), p.Twist * 0.4f, 0, p.Hips);
				var foot = side > 0 ? p.RightFoot : p.LeftFoot;
				float toes = side > 0 ? p.RightToes : p.LeftToes;
				// the ankle is 1.4 above the sole, whichever way that looks
				var ankle = new V(foot.X, foot.Y + 1.4f * Sculptor.Cos(toes), foot.Z + 1.4f * Sculptor.Sin(toes));
				var knee = Joint(hip, ankle, new V(side * p.Knees, 0.2f, 1), 2.7f);
				Skin cloth = (x, y, z) => x * k < -0.55f ? rust : x * k > 0.5f ? red : z < -0.5f || y < -0.6f ? amber : orange;
				string name = side > 0 ? "R" : "L";
				Hang(s, "leg" + name, hip, ankle); // along the whole leg: Plant stretches it that way
				Rod(s, hip, knee, 2.1f, 1.9f, cloth);
				if (s.Rigged) { s.Painting = true; Pelvis(); s.Painting = false; }
				Hang(s, "shin" + name, knee, ankle);
				Rod(s, knee, ankle, 1.9f, 1.5f, cloth);
				Open(s, "foot" + name, ankle, side * p.Knees * 28, toes);
				s.Push();
				s.Move(foot.X, foot.Y, foot.Z);
				s.Turn(side * p.Knees * 28, toes);
				s.Box(0, 0.75f, 0.7f, 2.5f, 1.5f, 4, (x, y, z) => z > 1 ? toe : grey, 0.6f);
				s.Pop();
				Shut(s); Shut(s); Shut(s);
			}
		}

		void Sash() {
			Open(s, "sash", On(0, 1.1f, 0), p.Twist, p.Bow);
			Trunk();
			s.Drum(0, 1.1f, 0.05f, 1, 3.45f, 3.45f, rust, 0.78f);                                                   // the sash, its knot in front, its ends
			s.Box(0.9f, 1.1f, 2.7f, 1.5f, 1.5f, 1, red, 0.3f);
			s.Pop();
			for (int side = 1; side >= -1; side -= 2) {
				Open(s, side > 0 ? "sashR" : "sashL", On(0.9f, 0.8f, 2.9f), p.Twist, p.Bow);
				Trunk();
				if (side > 0) s.Limb(0.9f, 0.8f, 2.9f, 1.5f, -1.5f, 2.9f, 0.6f, 0.6f, rust); else s.Limb(0.9f, 0.8f, 2.9f, 0.2f, -1, 3, 0.6f, 0.6f, red);
				s.Pop();
				Shut(s);
			}
			Shut(s);
		}

		void Arms() {
			for (int side = -1; side <= 1; side += 2) {
				int k = side;
				var fist = side > 0 ? p.RightFist : p.LeftFist;
				var a = Turned(new V(side * 3.9f, 3.8f, 0), p.Twist, p.Bow, p.Hips);
				var e = Joint(a, fist, new V(side * p.Elbows, p.Elbows >= 1 ? 0.3f : -1, -0.3f), 2.7f);
				string name = side > 0 ? "R" : "L";
				Hang(s, "arm" + name, a, e);
				s.Ball(a.X, a.Y, a.Z, 2, 2, 2, (x, y, z) => y < -0.9f ? shade : y > 0.4f || x * k > 1 ? light : skin);
				Rod(s, a, e, 1.7f, 1.4f, (x, y, z) => y < -0.5f ? shade : skin);
				Hang(s, "fore" + name, e, fist);
				Rod(s, e, fist, 1.4f, 1.2f, (x, y, z) => y < -0.5f ? dim : y > 0.6f ? light : skin);
				Hang(s, "hand" + name, fist, new V(2 * fist.X - e.X, 2 * fist.Y - e.Y, 2 * fist.Z - e.Z));
				// the fist guard: a cuff and a round-edged block with knuckles and a thumb inside
				float dx = fist.X - e.X, dy = fist.Y - e.Y, dz = fist.Z - e.Z, flat = (float)Math.Sqrt(dx * dx + dz * dz);
				s.Push();
				s.Move(fist.X, fist.Y, fist.Z);
				s.Turn((float)(Math.Atan2(dx, dz) * 180 / Math.PI), (float)(-Math.Atan2(dy, flat) * 180 / Math.PI));
				s.Limb(0, 0, -1.7f, 0, 0, -1.3f, 1.4f, 1.4f, rust);
				s.Box(0, 0, 0.1f, 3, 3, 3, (x, y, z) => y > 0.7f ? red : y < -0.9f ? amber : orange, 0.8f);
				s.Box(-side * 1.3f, 0.3f, 0.2f, 1, 1.2f, 2, amber, 0.3f);
				s.Name('r', rust);
				s.Draw(Face.Front, "r.r.r/r.r.r", -1.25f, 1, 0.5f);
				s.Pop();
				Shut(s); Shut(s); Shut(s);
			}
		}

		void Head() {
			var neck = Turned(new V(0, 4.6f, 0.4f), p.Twist, p.Bow, p.Hips);
			neck = new V(Half(neck.X), Half(neck.Y), Half(neck.Z)); // on the grid, so that the face stays crisp
			float size = s.Row == 0 ? 0.8f : 1; // the senior's head is right as it is
			Open(s, "head", neck, p.Look, p.Nod);
			s.Push();
			s.Move(neck.X, neck.Y, neck.Z);
			s.Turn(p.Look, p.Nod);
			s.Size(size);
			s.Box(0, 2, 0.25f, 6, 6, 5.5f, (x, y, z) => y > 1.9f ? hair : y > 0.9f ? brow : z < -1 ? shade : skin, 1.5f);
			// hair: a round cap over the crown, down the back to the nape and in front of the ears
			s.Box(0, 2.25f, -0.25f, 7, 6.5f, 6.5f, (x, y, z) => {
				bool side = Math.Abs(x) > 2.4f;
				if (z > (side ? 1.5f : -1) && y < 1.6f) return Ink.None;
				if (side && z > -1 && y < 0.5f) return z > 0.5f && y > -1.6f ? temple : Ink.None;
				if (z < 0 && (Math.Abs(x) - z > 5.3f || y < -2 || y < -1.5f && Math.Abs(x) > 2)) return Ink.None; // round behind, shorn at the nape
				return y < -1 && z < 0 ? temple : y > 2.7f ? crown : hair;
			}, 2);
			// beard: round the jaw and down onto the chest, the moustache over it
			s.Box(0, 0, 1, 6.5f, 2.5f, 5, beard, 1);
			s.Push();
			s.Move(0, -0.2f, 2);
			s.Size(1 / size); s.Bone("beard"); Return(s); // parts measure in whole px
			s.Box(0, -1, 2.5f, 5, 2, 3, beard, 0.9f);
			s.Box(0, -2, 2.75f, 3, 1.5f, 2, beard, 0.7f);
			s.End();
			s.Pop();
			for (int side = -1; side <= 1; side += 2) {
				s.Ball(side * 3.4f, 2, -0.25f, 0.8f, 1.1f, 0.9f, skin);
				s.Limb(side * 0.5f, 1, 3.5f, side * 1.9f, 0.3f, 3.2f, 0.7f, 0.6f, tache);
			}
			s.Box(0, 1.75f, 3.25f, 1, 1.5f, 1.5f, (x, y, z) => y < -0.25f ? shade : light);
			s.Name('#', eye);
			s.Draw(Face.Front, "##....##/##....##", -2, 3, 0.5f);
			s.Push();
			s.Move(0, 2.5f, 3.2f);
			s.Size(1 / size); s.Bone("lids", true); Return(s);
			for (int side = -1; side <= 1; side += 2) s.Box(side * 1.75f, 2.5f, 2.6f, 1.75f, 1.25f, 1.3f, (x, y, z) => y < (s.Row == 0 ? -0.3f : -0.1f) ? grey : brow); // round the corner of the face, as far as the eyes go
			s.End();
			s.Pop();
			s.Pop();
			Shut(s);
		}
	}

	/// Begins a moving part at a place in the room with these axes; what follows is still measured in the room.
	static void Open(Sculptor s, string name, V at, float yaw = 0, float pitch = 0, float roll = 0) {
		s.Push();
		s.Move(at.X, at.Y, at.Z);
		s.Turn(yaw, pitch, roll);
		s.Bone(name);
		Return(s);
	}
	/// After Push, a few moves and Bone: back to the place before Push, to the last digit (the kit keeps places on a stack; End and Pop still match).
	static void Return(Sculptor s) { s.Pop(); s.Pop(); s.Push(); s.Push(); }
	static void Shut(Sculptor s) { s.End(); s.Pop(); }
	/// The same for a limb that goes from a to b: y along it, as if it hung down from a and was swung sideways and then forwards.
	static void Hang(Sculptor s, string name, V a, V b) {
		float x = b.X - a.X, y = b.Y - a.Y, z = b.Z - a.Z, l = Math.Max(0.01f, (float)Math.Sqrt(x * x + y * y + z * z));
		Open(s, name, a, 0, (float)(Math.Atan2(-z, -y) * 180 / Math.PI), (float)(-Math.Asin(Math.Max(-1, Math.Min(1, x / l))) * 180 / Math.PI));
	}

	static float Half(float x) => (float)Math.Round(x * 2) / 2;

	/// Like Sculptor.Limb, but the skin gets the direction away from the middle line in the room (-1..1), so light and shade
	/// stay where they belong whichever way the limb points.
	static void Rod(Sculptor s, V a, V b, float ra, float rb, Skin skin) {
		float dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z, d = Math.Max(0.01f, dx * dx + dy * dy + dz * dz), r = Math.Max(ra, rb);
		float At(float x, float y, float z) => Math.Max(0, Math.Min(1, (x * dx + y * dy + z * dz) / d + 0.5f));
		s.Fill(a.X + dx / 2, a.Y + dy / 2, a.Z + dz / 2, Math.Abs(dx) / 2 + r, Math.Abs(dy) / 2 + r, Math.Abs(dz) / 2 + r, (x, y, z) => {
			float t = At(x, y, z), k = ra + (rb - ra) * t; t -= 0.5f;
			x -= t * dx; y -= t * dy; z -= t * dz;
			return x * x + y * y + z * z <= k * k;
		}, (x, y, z) => {
			float t = At(x, y, z), k = ra + (rb - ra) * t; t -= 0.5f;
			return skin((x - t * dx) / k, (y - t * dy) / k, (z - t * dz) / k);
		});
	}

	static V Turned(V v, float yaw, float pitch, V at) {
		float s = Sculptor.Sin(pitch), c = Sculptor.Cos(pitch), y = c * v.Y - s * v.Z, z = s * v.Y + c * v.Z;
		s = Sculptor.Sin(yaw); c = Sculptor.Cos(yaw);
		return new V(at.X + c * v.X + s * z, at.Y + y, at.Z - s * v.X + c * z);
	}

	/// The elbow or knee between a and b, pushed out towards `to`. Both halves are `half` long, longer if b is out of reach.
	static V Joint(V a, V b, V to, float half) {
		float x = b.X - a.X, y = b.Y - a.Y, z = b.Z - a.Z, d = x * x + y * y + z * z;
		float k = d < 0.01f ? 0 : (to.X * x + to.Y * y + to.Z * z) / d;
		float px = to.X - k * x, py = to.Y - k * y, pz = to.Z - k * z, l = (float)Math.Sqrt(px * px + py * py + pz * pz);
		float o = (float)Math.Sqrt(Math.Max(0, half * half - d / 4)) / Math.Max(l, 0.01f);
		return new V(a.X + x / 2 + px * o, Math.Max(1.5f, a.Y + y / 2 + py * o), a.Z + z / 2 + pz * o);
	}
}
}
