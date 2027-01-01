// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid dwarfKing = new KingBody();
	static readonly Moves dwarfKingMoves = new KingMoves();

	static partial void Sheet_king(string key, int fx, int fy, ref CharLook l) {
		if (key != "king") return;
		Give(ref l, dwarfKing);
		if (fx / 16 < 12) { l.Moves = dwarfKingMoves; l.RestX = 0; } // not while he dies
	}
}

/// Original (KingSprite, DwarfKing).
/// Idle, 12 fps, 1.17 s: he stands as if cast in bronze for a second (frame 0, twelve times): sword level at his side, pointing at the enemy, the other
/// fist raised before him. Then he lifts the front foot, toes first (1), higher, and the raised fist jerks up with it (2), and down it comes: an impatient stamp.
/// Attack, 15 fps, blow lands after 0.2 s: the sword comes up slantwise before his face while the fist stays out (9), stands upright behind his shoulder,
/// sword arm drawn back, fist stretched out at the enemy, front foot forward (10), and is brought down level in front of him, a pixel further than at rest,
/// the body sunk a pixel and both feet wide (11): one heavy blow from above with one hand.
/// He only ever fights close. Summoning, life link and teleporting his subjects have no animation: he says something and stands idle, also on the throne
/// (second phase, when he never attacks). So there is one idle and one attack.
sealed class KingMoves : Moves {
	public KingMoves() { Idle = new KingIdle(); Attack = new KingAttack(); }
}

/// The King of Dwarves: a broad old dwarf with a golden crown, a white beard down to the belt, bare arms, bronze armour, red breeches and
/// a broadsword as long as himself, held at his right side and pointing forwards, the other fist raised in front of him. The original does not show
/// his back; it gets a cape in the red of his clothes with a crown on it.
/// Frames: 0-2 idle, raising a foot to stamp, 3-8 running, 9 10 drawing back, 11 striking, 12-15 dying: he turns to stone as he stands (the same
/// picture in other colours, so the colours come from there).
///
/// Parts. R is at +x, so the SWORD is in handL (his own right hand) and the raised fist is handR; the foot that stamps is footR. All axes are those of the
/// body (x to +x, y up, z forwards), also in the bent arms. At rest both forearms point forwards already: armL pitch -90 holds the sword upright beside his
/// head, armL -100 with foreL -60 lays it back over the shoulder. Only the cape, the plates and the sword have axes of their own.
/// - legR shinR footR, legL shinL footL: very short legs (hips at 4.5 px), for Plant: they stretch rather than bend, so lower "body" for wide steps
/// - torso: turns at the hips and carries all that follows
///   - cape, cape2, cape3: the cape from the shoulders down in three links; positive pitch swings them back and up
///   - chest: cuirass, belt and fur collar, carries nothing: swell it with Size to breathe
///   - plateR, plateL: shoulder plates; let them follow a lifted arm a third of the way (plateL roll +, plateR roll -)
///   - head, on it: beard (moustache and mouth stay; Y -2 with pitch -8 opens the mouth in a roar, alone pitch - lifts it forwards, + presses it into the chest),
///     beardEnd (its tip with the gold ring), brows (Y up: surprise, down: anger), lids (hidden: closed eyes, Show = 1 to blink), maw (hidden: the mouth wide open, for a roar with the beard down), crown (may slip and settle late)
///   - armR foreR handR; armL foreL handL with sword (pivot in the fist, blade along its z; negative pitch lifts the point)
///   - skirtR, skirtL: the halves of the tunic below the belt; turn them against the torso's bow, or along with the thighs (negative pitch: forwards)
sealed class KingBody : Solid {
	struct V { public float X, Y, Z; public V(float x, float y, float z) { X = x; Y = y; Z = z; } }

	struct Pose {
		public float Hips, Bow, Twist, HeadBow, Cape;
		/// Feet: forwards, and off the floor.
		public float RightZ, RightUp, LeftZ, LeftUp;
		/// Of the sword: the hand at the hilt (his own right one, at -x), where the blade points.
		public V Grip; public float Yaw, Pitch;
		/// The other hand.
		public V Other;
	}

	static Pose PoseOf(int f) {
		var p = new Pose { Hips = 4.5f, Cape = 7, Grip = new V(-6.2f, 6.2f, 3.6f), Yaw = 2, Pitch = -5, Other = new V(5, 7.8f, 5.6f) };
		switch (f) {
			case 1: p.RightUp = 1; p.RightZ = 0.7f; break;
			case 2: p.RightUp = 2; p.RightZ = 1.4f; p.Other.Y += 0.5f; p.Pitch = -8; p.HeadBow = -4; break;
			case 3: case 4: case 5: case 6: case 7: case 8:
				float a = (f - 3) * 60;
				p.RightZ = 3.2f * Sculptor.Cos(a); p.LeftZ = -p.RightZ;
				p.RightUp = 1.8f * Math.Max(0, -Sculptor.Sin(a)); p.LeftUp = 1.8f * Math.Max(0, Sculptor.Sin(a));
				p.Twist = 7 * Sculptor.Cos(a); p.Bow = 8; p.HeadBow = -6; p.Cape = 20 + 4 * Sculptor.Sin(a * 2);
				float dip = f == 5 || f == 8 ? -0.5f : 0;
				p.Hips += dip; p.Grip.Y += dip; p.Other.Y += dip; p.Grip.Z += 0.8f; p.Other.Z += 0.8f;
				break;
			case 9:
				p.Twist = -18; p.Grip = new V(-7, 9.5f, 3.4f); p.Yaw = 4; p.Pitch = -52; p.Other = new V(4.8f, 8.2f, 6); p.LeftZ = -1; p.RightZ = 1;
				break;
			case 10:
				p.Twist = -24; p.Bow = -6; p.Grip = new V(-7.6f, 13.5f, 1.5f); p.Yaw = 8; p.Pitch = -100; p.Other = new V(4.2f, 8.5f, 6.5f);
				p.LeftZ = -1.5f; p.RightZ = 2; p.RightUp = 1.2f; p.Cape = 4;
				break;
			case 11:
				p.Twist = 26; p.Bow = 16; p.HeadBow = -14; p.Hips = 4; p.Grip = new V(-5, 7, 8.8f); p.Yaw = 3; p.Pitch = 2; p.Other = new V(5, 7.4f, 4.6f);
				p.LeftZ = 2.6f; p.RightZ = -2.4f; p.Cape = 24;
				break;
		}
		return p;
	}

	public override void Build(Sculptor s) {
		int f = s.Column;
		if (f >= 12) s.BaseX = s.FrameX;
		var p = PoseOf(f);
		// With parts, what nobody sees is left out or made plainer (s.Rigged), and tunic and legs come last: each part is a trifle thicker than the one before it.
		if (!s.Rigged) Legs(s, p);
		s.Push();
		s.Move(0, p.Hips, 0); s.Turn(p.Twist, p.Bow);
		s.Bone("torso");
		Cape(s, p);
		if (!s.Rigged) Skirt(s);
		Torso(s);
		s.Push(); s.Move(0, 4.4f, 0.5f); s.Turn(-p.Twist * 0.8f, p.HeadBow); s.Bone("head"); Head(s); s.End(); s.Pop();
		// the arms hang on the torso but are placed in the space of the body
		s.Push();
		s.Turn(0, -p.Bow); s.Turn(-p.Twist); s.Move(0, -p.Hips, 0);
		Arm(s, p, 1, p.Other);
		Arm(s, p, -1, p.Grip);
		s.Pop();
		if (s.Rigged) Skirt(s);
		s.End();
		s.Pop();
		if (s.Rigged) Legs(s, p);
	}

	/// A part that turns round (x, y, z), while its shapes keep the places they have outside it. Ends with Shut.
	static void Open(Sculptor s, string name, float x, float y, float z) { s.Push(); s.Move(x, y, z); s.Bone(name); s.Move(-x, -y, -z); }
	/// Takes a block away from the part that is being made.
	static void Cut(Sculptor s, float x, float y, float z, float w, float h, float d) { s.Carving = true; s.Box(x, y, z, w, h, d, Ink.None); s.Carving = false; }
	static void Shut(Sculptor s) { s.End(); s.Pop(); }

	/// The joint between a and b of two bones of this length, pushed out to where k points.
	static V Joint(V a, ref V b, float bone, V k) {
		float x = b.X - a.X, y = b.Y - a.Y, z = b.Z - a.Z, l = (float)Math.Sqrt(x * x + y * y + z * z), most = bone * 1.96f;
		if (l > most) { x *= most / l; y *= most / l; z *= most / l; l = most; b = new V(a.X + x, a.Y + y, a.Z + z); }
		float d = (k.X * x + k.Y * y + k.Z * z) / Math.Max(0.01f, l * l);
		k.X -= d * x; k.Y -= d * y; k.Z -= d * z;
		float n = (float)Math.Sqrt(k.X * k.X + k.Y * k.Y + k.Z * k.Z), h = (float)Math.Sqrt(Math.Max(0, bone * bone - l * l / 4)) / Math.Max(0.01f, n);
		return new V(a.X + x / 2 + k.X * h, a.Y + y / 2 + k.Y * h, a.Z + z / 2 + k.Z * h);
	}

	static void Legs(Sculptor s, Pose p) {
		Ink red = s.At(4, 12), deep = s.At(7, 12), dark = s.At(6, 12), boot = s.At(3, 15), sole = s.At(2, 15), strap = s.At(11, 6), gold = s.At(6, 1);
		for (int side = -1; side <= 1; side += 2) {
			float fz = side > 0 ? p.RightZ : p.LeftZ, up = side > 0 ? p.RightUp : p.LeftUp;
			var hip = new V(side * 2.3f, p.Hips, 0);
			var ankle = new V(side * 3.3f, 1.8f + up, fz);
			var knee = Joint(hip, ref ankle, 2.3f, new V(side * 0.5f, 0, 1));
			Skin cloth = (x, y, z) => x * side < -0.9f ? dark : deep;
			string k = side > 0 ? "R" : "L";
			Open(s, "leg" + k, hip.X, hip.Y, hip.Z);
			s.Limb(hip.X, hip.Y, hip.Z, knee.X, knee.Y, knee.Z, 2.3f, 2, red);
			if (s.Rigged) { Cut(s, hip.X, 4, -3.1f, 6, 8, 5); Cut(s, hip.X, 1, 0, 6, 4, 9); Cut(s, hip.X, 7.5f, 0, 6, 3, 9); } // flat behind, under the cape, and inside boot and belt
			Open(s, "shin" + k, knee.X, knee.Y, knee.Z);
			s.Limb(knee.X, knee.Y, knee.Z, ankle.X, ankle.Y, ankle.Z, 2, 1.6f, red);
			if (s.Rigged) { Cut(s, knee.X, 4, -3.1f, 6, 8, 5); Cut(s, knee.X, 0, 0, 6, 4, 9); }
			s.Push();
			s.Move(ankle.X, ankle.Y - 1.8f, ankle.Z);
			s.Turn(side * 10, up * 8);
			Open(s, "foot" + k, 0, 1.8f, 0);
			s.Drum(0, 2.2f, 0, 1.6f, 1.9f, 2.1f, boot);
			s.Drum(0, 3, 0, 0.9f, 2.4f, 2.4f, gold);
			s.Box(0, 1.1f, 0.8f, 3.6f, 2.2f, 5.4f, (x, y, z) => y < -0.6f ? sole : z > 1.2f ? strap : boot, 0.9f);
			Shut(s);
			s.Pop();
			Shut(s); Shut(s);
		}
	}

	static void Skirt(Sculptor s) {
		Ink dull = s.At(9, 1), red = s.At(4, 12), deep = s.At(7, 12); bool plain = s.Rigged;
		// tunic below the belt, open in front and behind
		for (int side = -1; side <= 1; side += 2) {
			int k = side;
			Open(s, side > 0 ? "skirtR" : "skirtL", side * 2.5f, 0.6f, 0);
			s.Drum(0, -0.5f, 0, 3, 5, 4.3f, (x, y, z) => x * k < 0 || plain && (y > 1 || z < -1.5f) || Math.Abs(x) < 0.8f && y < 0.6f ? Ink.None : y < -0.9f ? dull :  ((int)Math.Floor(Math.Atan2(z, x) * 3.2 + 20) & 1) == 0 ? red : deep, 0.8f);
			Shut(s);
		}
	}

	static void Torso(Sculptor s) {
		Ink bronze = s.At(1, 6), shade = s.At(11, 5), gold = s.At(6, 1), dull = s.At(9, 1), red = s.At(4, 12), deep = s.At(7, 12), dark = s.At(6, 12),
			fur = s.At(11, 6), shine = s.At(5, 0);
		bool plain = s.Rigged;
		// cuirass
		Open(s, "chest", 0, 2.5f, 0);
		s.Box(0, 3.2f, 0, 9.4f, 5.4f, 7, (x, y, z) => Math.Abs(x) < 0.5f && !(plain && z < 0) || y > 1.9f ? gold : y < -1 ? shade : bronze, 2.4f);
		if (plain) { Cut(s, 0, -0.5f, 0, 12, 3, 9); Cut(s, 0, 3, -4.3f, 12, 7, 4); } // flat under the belt and under the cape
		// fur round the neck
		s.Fill(0, 5.3f, -0.2f, 5, 1.5f, 4.2f, (x, y, z) => {
			double r = Math.Sqrt(x * x + z * z * 1.5), e = r - 3.3;
			return e * e + y * y < 1.9f || plain && r < 3.3 && y < 0.5f && y > -1;
		}, (x, y, z) => fur);
		// belt
		s.Drum(0, 1, 0, 1.4f, 4.7f, 4.7f, shade, 0.78f);
		s.Box(0, 1, 3.7f, 2.6f, 2, 1, gold, 0.4f); s.Box(0, 1, 4.2f, 1, 1, 0.6f, red);
		if (plain) Cut(s, 0, 1, -4.3f, 12, 2, 4);
		Shut(s);
		// shoulder plates, two on each side, one over the other
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			s.Move(side * 4.9f, 4.1f, 0); s.Turn(0, 0, side * 22);
			s.Bone(side > 0 ? "plateR" : "plateL");
			s.Ball(side * 0.4f, -1.1f, 0, 2.5f, 2.4f, 2.7f, (x, y, z) => y < -0.9f || plain && y > 0.8f ? Ink.None : y < -0.3f ? dull : shade);
			s.Ball(0, 0, 0, 2.9f, 2.5f, 3.1f, (x, y, z) => y < -0.6f ? Ink.None : y < 0.3f || Math.Abs(z) < 0.5f ? gold : bronze);
			s.Ball(0, 2.5f, 0, 1.1f, shine);
			if (plain) Cut(s, side * -2.9f, 0, 0, 4, 8, 8); // flat inside the neck
			s.End();
			s.Pop();
		}
	}

	static void Cape(Sculptor s, Pose p) {
		Ink red = s.At(4, 12), deep = s.At(7, 12), dark = s.At(6, 12), lining = s.At(10, 13), gold = s.At(6, 1);
		const float Long = 9.2f; bool plain = s.Rigged;
		s.Push();
		s.Move(0, 5.2f, -0.8f);
		s.Turn(0, p.Cape - p.Bow);
		s.Name('a', s.At(5, 0)); s.Name('b', s.At(9, 1));
		for (int i = 0; i < 3; i++) { // each link reaches a little into the one above it
			float from = i == 0 ? plain ? 0.06f : -1 : i * 0.34f - 0.06f, to = i == 2 ? 2 : (i + 1) * 0.34f; int link = i;
			Open(s, i == 0 ? "cape" : i == 1 ? "cape2" : "cape3", 0, -i * 0.34f * Long, i == 0 ? 0 : -2);
			s.Fill(0, -Long / 2, 0, 9, Long / 2, 6, (x, y, z) => {
				float t = 0.5f - y / Long;
				if (z > 0.3f || t < from || t > to) return false;
				float rx = 4.7f + 2.4f * t, rz = 3 + 1.2f * t;
				float r = (float)Math.Sqrt(x * x / (rx * rx) + z * z / (rz * rz)), fold = 0.09f * t * (float)Math.Cos(Math.Atan2(x, -z) * 7);
				if (!plain) return r < 1 + fold && r > 0.74f + fold;
				float ix = (float)Math.Round(x / 3) * 3, iz = (float)Math.Round(z / 1.5) * 1.5f; rx = 4.7f + 0.8f * link; rz = 3 + 0.4f * link; // the inside: in large steps
				return r < 1 + fold && ix * ix / (rx * rx) + iz * iz / (rz * rz) > 0.4f;
			}, (x, y, z) => {
				float t = 0.5f - y / Long, rx = 4.7f + 2.4f * t, rz = 3 + 1.2f * t, r = (float)Math.Sqrt(x * x / (rx * rx) + z * z / (rz * rz));
				if (r < 0.85f) return lining;
				if (t > 0.9f) return gold;
				return Math.Cos(Math.Atan2(x, -z) * 7) < -0.35 && t > 0.15f ? deep : red;
			});
			s.Draw(Face.Back, "a.a.a/aaaaa/bbbbb", -2.5f, -2.6f);
		}
		for (int i = 0; i < 3; i++) Shut(s);
		s.Pop();
	}

	static void Head(Sculptor s) {
		Ink skin = s.At(5, 3), light = s.At(7, 2), shade = s.At(9, 2), white = s.At(6, 5), pale = s.At(4, 3), grey = s.At(5, 2), black = s.At(7, 3), gold = s.At(6, 1),
			bright = s.At(5, 0), dull = s.At(9, 1), velvet = s.At(4, 12);
		bool plain = s.Rigged;
		s.Ball(0, 3, 0, 3.4f, 3.3f, 3.2f, (x, y, z) => plain && (y > 2.3f || y < -2.3f) ? Ink.None : z > 0.4f && Math.Abs(x) < 2.8f ? skin : y < 0 ? pale : grey);
		// the mouth, behind the beard until that opens
		s.Box(0, 1, 2.75f, 2.5f, 1.5f, 2.5f, black);
		// hair down to the collar
		s.Ball(0, 1.6f, -1.4f, 3.5f, 2.8f, 2.4f, (x, y, z) => plain && y < -1.4f ? Ink.None : Math.Abs(x) < 0.5f || Math.Abs(x) > 2 ? pale : grey);
		for (int side = -1; side <= 1; side += 2) {
			s.Ball(side * 3.4f, 2.8f, 0.2f, 0.9f, 1.2f, 0.9f, skin);
			s.Limb(side * 3, 2, 1, side * 2.8f, 0, 1.8f, 1, 1.3f, pale);
		}
		// beard
		Open(s, "beard", 0, 2, 0.6f);
		s.Fill(0, -1.3f, 2.4f, 3.6f, 3.6f, 2.6f, (x, y, z) => {
			float t = (3.6f - y) / 7.2f, w = t < 0.35f ? 2.9f + t * 1.6f : 3.46f * (float)Math.Sqrt(Math.Max(0, 1 - (t - 0.35f) / 0.68f)), d = 2.3f - t * 0.7f;
			return w > 0.3f && x * x / (w * w) + z * z / (d * d) < 1;
		}, (x, y, z) => Math.Abs(Math.Abs(x) - 1.5f) < 0.3f && y < 1.6f ? pale : white);
		s.Carving = true; Moustache(s, white); s.Carving = false; // that belongs to the head
		if (plain) Cut(s, 0, -1, -0.5f, 8, 8, 3.6f); // flat against the throat
		// its end is bound with a gold ring
		Open(s, "beardEnd", 0, -3.9f, 2.7f);
		s.Limb(0, -4.4f, 2.9f, 0, -5.8f, 3.1f, 1, 0.8f, white);
		s.Drum(0, -4.5f, 2.9f, 1, 1.4f, 1.4f, gold);
		Shut(s); Shut(s);
		// face
		s.Name('#', black);
		s.Draw(Face.Front, "##....##/##....##", -2f, 3.9f, 0.5f);
		s.Ball(0, 2.3f, 3.6f, 1, 1, 1.1f, light);
		Moustache(s, white);
		s.Bone("maw", true); s.Box(0, -0.4f, 2.6f, 2.5f, 1.8f, 3, black); s.End();
		s.Push(); s.Move(0, 3.2f, 0); s.Bone("lids", true);
		s.Ball(0, -0.2f, 0, 3.7f, 3.6f, 3.5f, (x, y, z) => z > 1.5f && Math.Abs(x) > 0.9f && Math.Abs(x) < 2.1f && y > -1 && y < 1 ? shade : Ink.None);
		s.End(); s.Pop();
		Open(s, "brows", 0, 4.3f, 2.7f);
		for (int side = -1; side <= 1; side += 2) s.Limb(side * 0.9f, 4.1f, 3.1f, side * 2.7f, 4.6f, 2.3f, 0.6f, 0.6f, white);
		Shut(s);
		// crown: hollow, lined with red, eight points
		Open(s, "crown", 0, 5, 0);
		s.Drum(0, 5.8f, 0, 1.8f, 3.3f, 3.5f, (x, y, z) => y < -0.4f ? dull : gold);
		s.Carving = true; s.Drum(0, 6.4f, 0, 1.2f, 2.5f, 2.6f, gold); s.Carving = false;
		s.Ball(0, 5.9f, 0, 2.6f, 1.1f, 2.6f, velvet);
		if (plain) Cut(s, 0, 4, 0, 8, 1.9f, 8);
		for (int i = 0; i < 8; i++) {
			s.Push(); s.Turn(i * 45);
			bool big = (i & 1) == 0;
			s.Limb(0, 6.4f, 3, 0, big ? 8.2f : 7.3f, 3.2f, 0.8f, 0.6f, big ? bright : gold);
			s.Pop();
		}
		s.Ball(0, 6, 3.4f, 0.8f, 0.8f, 0.6f, velvet);
		Shut(s);
	}

	static float Far(V a, V b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) + (a.Z - b.Z) * (a.Z - b.Z));

	static void Moustache(Sculptor s, Ink white) {
		for (int side = -1; side <= 1; side += 2) s.Limb(side * 0.5f, 1.3f, 4.3f, side * 2.8f, 0.2f, 3.5f, 0.9f, 0.6f, white);
	}

	static void Arm(Sculptor s, Pose p, int side, V hand) {
		Ink skin = s.At(2, 6), shade = s.At(1, 6), glove = s.At(3, 10), plate = s.At(11, 6), gold = s.At(6, 1);
		// the shoulder turns with the body
		float x = side * 4.9f, y = 3.7f, sb = Sculptor.Sin(p.Bow), cb = Sculptor.Cos(p.Bow), st = Sculptor.Sin(p.Twist), ct = Sculptor.Cos(p.Twist), z = sb * y;
		var from = new V(ct * x + st * z, p.Hips + cb * y, -st * x + ct * z);
		var elbow = Joint(from, ref hand, 3.7f, new V(side * 1.1f, -0.8f, -0.5f));
		string k = side > 0 ? "R" : "L";
		// the round ends that are inside the next part are left out
		bool plain = s.Rigged; float upper = Far(from, elbow), lower = Far(elbow, hand) - 0.3f;
		Open(s, "arm" + k, from.X, from.Y, from.Z);
		s.Limb(from.X, from.Y, from.Z, elbow.X, elbow.Y, elbow.Z, 1.9f, 1.7f, (a, b, c) => plain && side < 0 && c > upper ? Ink.None : skin);
		Open(s, "fore" + k, elbow.X, elbow.Y, elbow.Z);
		s.Limb(elbow.X, elbow.Y, elbow.Z, hand.X, hand.Y, hand.Z, 1.7f, 1.6f, (a, b, c) => plain && c > lower ? Ink.None : c < 0.6f ? skin : c < 1.3f ? gold : plate);
		Open(s, "hand" + k, hand.X, hand.Y, hand.Z);
		s.Ball(hand.X, hand.Y, hand.Z, 1.7f, glove);
		if (side < 0) { s.Push(); s.Move(p.Grip.X, p.Grip.Y, p.Grip.Z); s.Turn(p.Yaw, p.Pitch); s.Bone("sword"); Sword(s); s.End(); s.Pop(); }
		Shut(s); Shut(s); Shut(s);
	}

	/// From the fist: the blade along z, its edges up and down.
	static void Sword(Sculptor s) {
		Ink edge = s.At(7, 8), steel = s.At(7, 9), dark = s.At(7, 10), gold = s.At(6, 1), bright = s.At(5, 0), dull = s.At(9, 1), leather = s.At(3, 7), gem = s.At(4, 12);
		s.Limb(0, 0, -2.2f, 0, 0, 2, 0.8f, 0.8f, leather);
		s.Ball(0, 0, -2.9f, 1.2f, dull);
		s.Box(0, 0, 2.3f, 1.8f, 5, 1.2f, (x, y, z) => y > 1.5f ? bright : y < -1.5f ? dull : gold, 0.5f);
		s.Ball(0, 0, 2.4f, 1.3f, 0.9f, 0.9f, gem);
		const float Long = 11.5f;
		s.Fill(0, 0, 2.6f + Long / 2, 0.9f, 1.6f, Long / 2, (x, y, z) => {
			float tip = Math.Min(1, (Long / 2 - z) / 2.2f), h = 1.6f * tip;
			return Math.Abs(y) <= h && Math.Abs(x) <= 0.9f - 0.4f * Math.Abs(y) / 1.6f;
		}, (x, y, z) => y > 0.5f ? edge : y < -0.5f ? dark : steel);
	}
}
}
