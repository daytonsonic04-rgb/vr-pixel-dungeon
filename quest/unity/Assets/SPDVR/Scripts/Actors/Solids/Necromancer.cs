// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid necromancer = new NecromancerBody(), spectralNecromancer = new SpectralNecromancerBody();
	static readonly Moves necromancerMoves = new NecromancerMoves(), spectralNecromancerMoves = new SpectralNecromancerMoves();

	static partial void Sheet_necromancer(string key, int fx, int fy, ref CharLook l) {
		if (key != "necromancer") return;
		bool spectral = fy >= 16;
		Give(ref l, spectral ? spectralNecromancer : necromancer);
		if (fx < 9 * 16) { l.Moves = spectral ? spectralNecromancerMoves : necromancerMoves; l.RestX = 0; } // 9-12: dying, frame by frame
	}
}

/// Original (NecromancerSprite, 16 x 16 px). It never fights close up (Necromancer.canAttack is always false; "attack" is a copy of "zap"): all it does is cast.
/// Idle 0 0 0 1 0 0 0 0 1 at 1 fps (9 s): stands like a post, wrapped in its closed cloak, no arms to be seen. Twice in the nine seconds the hood comes up by a
///   pixel and the eyes with it: it slowly lifts its face out of the shadow, looks, and sinks back. Shoulders and hem stay where they are.
/// Zap 5 6 7 8 at 10 fps (0.4 s): 5 the cloak opens by a hand's breadth down the front; 6 it is thrown wide open from the shoulders, the black robe shows from side to
///   side, elbows still bent; 7 both arms shoot out level, a cross with thin hands, the body a pixel taller; 8 the same, and eyes and both hands flash white.
///   When it ends (0.4 s) the healing ray leaves for its skeleton, or, if it is summoning, the charging begins.
/// Charging 7 8 at 5 fps (0.4 s a round) until the skeleton rises, one or two turns later: stands with its arms out while eyes and hands flash on and off.
///   When the skeleton is there, it goes back to the idle at once.
/// Run 0 0 0 2 3 4 at 8 fps and die 9-12 at 10 fps stay frame by frame.
sealed class NecromancerMoves : Moves {
	readonly Motion charge = new NecromancerCharge(), charging;
	public NecromancerMoves() { Idle = new NecromancerIdle(); Attack = new NecromancerCast(); charging = new Charging(charge); }
	public override Motion For(Act a, int column, bool far) => a == Act.Other ? charging : base.For(a, column, far);
	public override System.Collections.Generic.IEnumerable<(string name, Motion m)> All() {
		yield return ("idle", Idle); yield return ("attack", Attack); yield return ("charge", charge);
	}

	/// Brings out both arms from under the cloak (0 hidden, 1 there; between: small, growing out of the shoulder). ALWAYS use this: every part of them is hidden.
	public static void Arms(Poser p, float show) {
		if (show <= 0) return;
		p["armR"].Show = Math.Max(p["armR"].Show, show); p["foreR"].Show = p["drapeR"].Show = p["handR"].Show = p["fingersR"].Show = p["thumbR"].Show = 1;
		p["armL"].Show = Math.Max(p["armL"].Show, show); p["foreL"].Show = p["drapeL"].Show = p["handL"].Show = p["fingersL"].Show = p["thumbL"].Show = 1;
	}
	/// The white light in the eyes and in both hands.
	public static void Light(Poser p, float eyes, float hands) {
		p["glareR"].Show = Math.Max(p["glareR"].Show, eyes); p["glareL"].Show = Math.Max(p["glareL"].Show, eyes);
		p["gleamR"].Show = Math.Max(p["gleamR"].Show, hands); p["gleamL"].Show = Math.Max(p["gleamL"].Show, hands);
	}
	/// The pose of frame 8, in which the cast ends its strike (at Hit) and the charging holds on; both must be exactly in it at 0.4 s, for the one goes over into the other.
	public static void Peak(Poser p) {
		Arms(p, 1); Light(p, 1, 1);
		p["torso"].Y += 0.5f; p["torso"].Pitch -= 3; p["head"].Pitch -= 3;
		p["armR"].Turn(20, -8); p["armL"].Turn(20, -8); // out to the sides, a cross, as in the original
		p["panelR"].Yaw += 62; p["panelL"].Yaw += 62; p["hemR"].Pitch -= 8; p["hemL"].Pitch -= 8;
	}
}

/// Original (SpectralNecromancerSprite): the same timing as the necromancer's, but it summons wraiths, and its body does other things.
/// Idle 0 0 0 1 0 0 0 0 1 at 1 fps (9 s): a shadow without arms; twice the face with its white eyes slides a pixel to the side and back: it turns its head a
///   little, without a sound. Nothing else moves.
/// Zap 5 6 7 8 at 10 fps (0.4 s): 5 two thin arms grow level out of the sides, the claws hanging limp; 6 the forearms swing up; 7 they stand upright beside the
///   head, claws curved in over the hood like horns; 8 the claws flash white. Then the charging begins.
/// Charging 7 8 at 5 fps (0.4 s a round) until the wraith is there: holds the claws up while they flash on and off. Then idle at once.
/// It never attacks by hand either, and unlike the other one it never has a skeleton to heal. Run and die stay frame by frame.
sealed class SpectralNecromancerMoves : Moves {
	readonly Motion charge = new SpectralNecromancerCharge(), charging;
	public SpectralNecromancerMoves() { Idle = new SpectralNecromancerIdle(); Attack = new SpectralNecromancerCast(); charging = new Charging(charge); }
	public override Motion For(Act a, int column, bool far) => a == Act.Other ? charging : base.For(a, column, far);
	public override System.Collections.Generic.IEnumerable<(string name, Motion m)> All() {
		yield return ("idle", Idle); yield return ("attack", Attack); yield return ("charge", charge);
	}

	/// Lets both arms grow out of the shadow (0 hidden, 1 there; between: small). ALWAYS use this: every part of them is hidden.
	public static void Arms(Poser p, float show) {
		if (show <= 0) return;
		p["armR"].Show = Math.Max(p["armR"].Show, show); p["foreR"].Show = p["handR"].Show = p["clawR1"].Show = p["clawR2"].Show = p["clawR3"].Show = p["clawR4"].Show = 1;
		p["armL"].Show = Math.Max(p["armL"].Show, show); p["foreL"].Show = p["handL"].Show = p["clawL1"].Show = p["clawL2"].Show = p["clawL3"].Show = p["clawL4"].Show = 1;
		p["tipR1"].Show = p["tipR2"].Show = p["tipR3"].Show = p["tipL1"].Show = p["tipL2"].Show = p["tipL3"].Show = 1;
	}
	/// The white light in the claws.
	public static void Light(Poser p, float show) {
		if (show <= 0) return;
		p["lightR1"].Show = show; p["lightR2"].Show = show; p["lightR3"].Show = show; p["lightR4"].Show = show;
		p["lightL1"].Show = show; p["lightL2"].Show = show; p["lightL3"].Show = show; p["lightL4"].Show = show;
	}
	/// The pose of frame 8; cast and charging must both be exactly in it at 0.4 s.
	public static void Peak(Poser p) {
		Arms(p, 1); Light(p, 1);
		p["torso"].Y += 0.5f; p["torso"].Pitch -= 4; p["skirt"].Pitch += 4; p["head"].Pitch += 6;
		p["armR"].Yaw += 32; p["armL"].Yaw += 32; // beside the head, so that the near claws do not cover the face
		p["handR"].Pitch -= 52; p["handL"].Pitch -= 52; // claws up and in over the hood like horns, as in the original
	}
}

/// What the game plays of a charge. The film shows all of it: 0-0.4 s up into the peak pose, 0.4-1.7 s holding it with a flicker that repeats EVERY 0.4 s, 1.7 s to the
/// end: down again. In the game the cast has brought the arms up already; the view starts this anew with every round of the frames 7 8, that is every 0.4 s, and when
/// the charging is over nothing starts it any more, so that it runs on into the lowering. Calm is 1, or the idle would twitch at every new start.
sealed class Charging : Motion {
	readonly Motion of;
	public Charging(Motion charge) { of = charge; Calm = 1; Length = charge.Length - 1.2f; Hit = 0.1f; Frames = new[] { 7, 8 }; Fps = 5; }
	public override void Pose(Poser p, float t) => of.Pose(p, t < 0.5f ? t + 0.4f : t + 1.2f);
}

/// A part that turns round (x, y, z) and along axes turned by yaw, while its shapes are still given in the place outside.
static class NecroPart {
	public static void Open(Sculptor s, string name, float x, float y, float z, float yaw = 0, bool hidden = false) {
		s.Push(); s.Move(x, y, z); s.Turn(yaw); s.Bone(name, hidden); s.Turn(-yaw); s.Move(-x, -y, -z);
	}
	public static void Close(Sculptor s) { s.End(); s.Pop(); }
}

/// A grey hooded cloak over a black robe, with nothing but two dull eyes in the dark of the hood. The original is half turned: its light left
/// part is the side of the cloak, the dark strip right of the middle where the cloak meets in front. It carries nothing.
/// Frames: 0 1 idle, 2-4 walking, 5-8 throwing the cloak open and casting (8: eyes and hands flash white), 9-12 sinking into an empty heap.
///
/// Moving parts (R is at +x; what is named with L is built mirrored, so THE SAME numbers on both sides give the mirror image; "<" is the part it hangs on):
///   body               the lower black robe up to 4.5 px; stands still on the floor
///   torso              everything above and the whole cloak; turns at the waist (4 px up). Y up to 0.8: draws itself up. Bowing more than about 8 degrees pushes the
///                      hem into the floor on that side: turn hemB/hemR/hemL against it
///   back < torso       the back half of the cloak, hangs from the shoulders; pitch > 0 lets it blow out BACKWARDS
///   hemB < back        its lower third; pitch > 0 backwards. Drags behind the back
///   panelR < torso     the front quarter of the cloak, a door with its hinge at the side: yaw > 0 OPENS it (about 60-75 is wide open, the black robe shows). Roll < 0 swings
///                      its lower end outwards
///   hemR < panelR      its lower third; pitch < 0 swings it OUT, > 0 in. Drags behind the panel
///   collar < torso     the short cape over the shoulders with the clasp; small turns and Y (breath, shrug)
///   head < torso       the hood with the darkness and the eyes, turns at the neck; pitch < 0 looks up
///   tip < head         the drooping back of the hood; pitch > 0 lifts it away behind, always late
///   eyeR < head        the dull eyes; Size y 0.1 = a blink, up to 1.4 = wide
///   glareR < head      HIDDEN: the white eyes of frame 8 over the dull ones
///   armR < torso       HIDDEN with all that is in it: the sleeve from the shoulder to the elbow. At 0 with Show = 1 it is the arm of frame 7: stretched, half way between
///                      the front and the side. Its front is where the arm points: pitch < 0 raises it, > 0 lowers; yaw < 0 swings it to the FRONT (-48 straight
///                      ahead), > 0 to the side (42). To bring it out: start at yaw -25 pitch 55 with the elbow bent, Show from 0 to 1 within 0.1 s
///   foreR < armR       the wide end of the sleeve, turns at the elbow: yaw < 0 bends it inwards, pitch < 0 up
///   drapeR < foreR     the cloth that hangs under the cuff; pitch swings it to and fro, always late
///   handR < foreR      the palm, turns at the wrist: pitch > 0 lets it hang, < 0 bends it back (a commanding "rise!")
///   fingersR < handR, thumbR < handR     pitch > 0 curls down, < 0 spreads them up
///   gleamR < handR     HIDDEN: the ball of white light over the palm; Size for swelling
/// NecromancerMoves has helpers: Arms, Light, Peak.
sealed class NecromancerBody : Solid {
	struct Pose {
		/// Height of the neck, radius of the hem, half the gap of the cloak in degrees (top, bottom), how far the hem trails behind.
		public float Neck, Hem, OpenTop, Open, Trail;
		/// The head bows forwards, leans to +x.
		public float Bow, Lean;
		/// How far the arms are out (0 hidden under the cloak, 1 stretched), and their rise in degrees.
		public float Reach, Rise;
		/// How far the right foot is ahead of the left.
		public float Stride;
		public bool Flash, Dead;
	}

	static Pose Of(int f) {
		var p = new Pose { Neck = 8, Hem = 4.4f, OpenTop = 7, Open = 13 };
		switch (f) {
			case 1: p.Neck = 8.5f; p.Bow = -5; break;
			case 2: p.Neck = 7.25f; p.Hem = 5; p.Open = 38; p.Trail = 1.5f; p.Stride = 4; p.Bow = 5; break;
			case 3: p.Neck = 7.5f; p.Hem = 4.7f; p.Open = 26; p.Trail = 1; p.Stride = 0.5f; p.Bow = 4; break;
			case 4: p.Neck = 7.25f; p.Hem = 5; p.Open = 38; p.Trail = 1.5f; p.Stride = -4; p.Bow = 5; break;
			case 5: p.OpenTop = 14; p.Open = 30; p.Bow = 6; break;
			case 6: p.Hem = 4.9f; p.OpenTop = 40; p.Open = 60; p.Reach = 0.55f; p.Rise = -25; p.Bow = 4; break;
			case 7: case 8: p.Neck = 8.5f; p.Hem = 5.6f; p.OpenTop = 62; p.Open = 82; p.Reach = 1; p.Rise = f == 7 ? 2 : 10; p.Bow = -4; p.Flash = f == 8; break;
			case 9: p.Neck = 7; p.Hem = 5; p.Open = 24; p.Bow = 8; p.Dead = true; break;
			case 10: p.Neck = 4.5f; p.Hem = 6; p.Open = 24; p.Bow = 14; p.Lean = 5; p.Dead = true; break;
			case 11: p.Neck = 2.5f; p.Hem = 7; p.Open = 26; p.Bow = 22; p.Lean = 10; p.Dead = true; break;
			case 12: p.Neck = 0.5f; p.Hem = 8; p.Open = 26; p.Bow = 38; p.Lean = 16; p.Dead = true; break;
		}
		return p;
	}

	public override void Build(Sculptor s) {
		if (s.Column > 12 || s.Row > 0) return; // empty in the original
		var p = Of(s.Column);
		Ink cloth = s.At(5, 9), fold = s.At(4, 9), light = s.At(6, 1), edge = s.At(4, 12), hem = s.At(4, 15), black = s.At(9, 4), eye = s.At(8, 3), white = new Ink(8 * 16 + 8, 2);

		if (p.Stride != 0) for (int side = -1; side <= 1; side += 2) {
			float z = side * p.Stride * 0.8f + 0.8f;
			s.Limb(side * 1.5f, 4.5f, 0.5f, side * 1.5f, 1.2f, z, 1.6f, 1.2f, black);
			s.Box(side * 1.5f, 0.75f, z + 0.7f, 2.2f, 1.5f, 3.5f, edge, 0.7f);
		}
		Cloak(s, p, 0, cloth, fold, edge, hem, black);
		s.Push();
		NecroPart.Open(s, "torso", 0, 4, 0);
		Cloak(s, p, 1, cloth, fold, edge, hem, black);
		float top = p.Neck - 1, low = (p.Neck + 0.5f) * 0.42f;
		s.Push();
		NecroPart.Open(s, "back", 0, top, -2.5f);
		Cloak(s, p, 2, cloth, fold, edge, hem, black);
		NecroPart.Open(s, "hemB", 0, low, -3.3f);
		Cloak(s, p, 3, cloth, fold, edge, hem, black);
		NecroPart.Close(s); NecroPart.Close(s);
		s.Pop();
		for (int side = 1; side >= -1; side -= 2) {
			string k = side > 0 ? "R" : "L";
			s.Push();
			if (side < 0) s.Mirror();
			NecroPart.Open(s, "panel" + k, 3.6f, top, -0.5f);
			Cloak(s, p, 4, cloth, fold, edge, hem, black);
			NecroPart.Open(s, "hem" + k, 3.1f, low, 2, 55);
			Cloak(s, p, 5, cloth, fold, edge, hem, black);
			NecroPart.Close(s); NecroPart.Close(s);
			s.Pop();
		}
		for (int side = -1; side <= 1; side += 2) Arm(s, p, side, cloth, fold, edge, hem, black, light, white);

		// ---- head
		s.Push();
		s.Move(0, p.Neck, 0);
		s.Turn(0, p.Bow, p.Lean);
		Hood(s, cloth, fold, light, edge, black, p.Dead ? Ink.None : p.Flash ? white : eye, white);
		s.Pop();
		NecroPart.Close(s);
		s.Pop();
	}

	/// piece: 0 the robe below the waist, 1 above it; of the cloak: 2 3 the back half, above and below, 4 5 a front quarter (at +x), above and below.
	static void Cloak(Sculptor s, Pose p, int piece, Ink cloth, Ink fold, Ink edge, Ink hem, Ink black) {
		float height = Math.Max(2.5f, p.Neck + 0.5f), top = 3.9f, slump = Math.Max(0, (7.5f - p.Neck) / 4), flat = 0.88f;
		float wave = 0.35f + Math.Max(0, p.Hem - 5) * 0.12f;
		// 0 outside, 1 the black robe, 2 the cloak, 3 its edge in front
		int Part(float x, float y, float z, out float crest) {
			float t = Math.Max(0, Math.Min(1, y / height + 0.5f)), down = 1 - t;
			z = (z + p.Trail * down) / flat;
			float a = (float)(Math.Atan2(x, z) * 180 / Math.PI), d = (float)Math.Sqrt(x * x + z * z), side = Math.Abs(a);
			crest = Sculptor.Cos(a * 9 + 180);
			float r = top + (p.Hem - top) * (float)Math.Pow(down, 1 + slump * 0.7f) + crest * wave * down;
			if (t > 0.78f) r -= (t - 0.78f) * (t - 0.78f) * 22; // the shoulders
			if (d > r) return 0;
			if (d < r - 1.1f) return 1;
			float gap = p.OpenTop + (p.Open - p.OpenTop) * down;
			return side < gap ? 0 : side < gap + 9 ? 3 : 2;
		}
		float cut = height * 0.42f;
		bool Mine(float x, float y, float z) {
			int part = Part(x, y, z, out _); float up = y + height / 2;
			if (part == 0) return false;
			if (part == 1) return piece == 0 ? up < 4.5f : piece == 1 && up > 3.5f;
			if (piece < 2) return false;
			// the pieces overlap a little, so that no crack opens when they turn
			if (piece % 2 == 0 ? up < cut - 0.4f : up > cut + 0.4f) return false;
			float side = (float)(Math.Atan2(x, z + p.Trail * (0.5f - y / height)) * 180 / Math.PI);
			return piece < 4 ? Math.Abs(side) > 92 : side > -1 && side < 104;
		}
		s.Fill(0, height / 2, 0, p.Hem + 1.2f, height / 2, p.Hem + 1.2f + p.Trail, Mine, (x, y, z) => {
			int part = Part(x, y, z, out float crest);
			if (part == 1) return Math.Abs(x) < 0.5f && p.Open > 20 ? hem : black;
			if (part == 3) return edge;
			float up = y + height / 2;
			return up < 1 ? hem : crest < -0.45f && up < height * 0.72f ? fold : cloth;
		});
	}

	/// A wide hanging sleeve: cloak outside, black inside, and a thin dark hand.
	static void Arm(Sculptor s, Pose p, int side, Ink cloth, Ink fold, Ink edge, Ink hem, Ink black, Ink light, Ink white) {
		float length = 3.5f + 3 * p.Reach;
		string k = side > 0 ? "R" : "L";
		bool hidden = p.Reach == 0;
		if (hidden) { p.Reach = 1; p.Rise = 2; length = 6.5f; }
		float half = length / 2;
		s.Push();
		if (side < 0) s.Mirror();
		s.Move(2.6f, p.Neck - 1.9f, 0.3f);
		s.Turn(48, -p.Rise);
		s.Bone("arm" + k, hidden);
		// grows from the shoulder to the cuff, and hangs down from the arm
		bool In(float x, float y, float z, float less) {
			float t = (z + length / 2) / length, w = 1.4f + 0.7f * t - less, h = 1.5f + 1.5f * t - less;
			y += 1.5f * t;
			return x * x / (w * w) + y * y / (h * h) <= 1;
		}
		Ink Sleeve(float x, float y, float z) => z > length / 2 - 0.6f ? In(x, y, z, 0.7f) ? black : edge : x < -0.5f && y < 0.6f ? black : z > length / 2 - 1.6f ? fold : cloth;
		s.Fill(0, 0, half, 2.2f, 4.6f, half, (x, y, z) => z < 0.5f && In(x, y, z, 0), Sleeve);
		s.Ball(0, -0.2f, 0.3f, 1.3f, cloth); // the shoulder, inside the body
		NecroPart.Open(s, "fore" + k, 0, -0.75f, half, 0, hidden);
		// what hangs lower than the arm itself is the drape
		float hang = -2.1f;
		s.Fill(0, 0, half, 2.2f, 4.6f, half, (x, y, z) => z > -0.5f && y > hang - 0.4f && In(x, y, z, 0), Sleeve);
		s.Ball(0, -0.75f, half, 1.6f, 1.9f, 1.4f, (x, y, z) => x < 0.3f ? black : cloth); // the elbow, inside the sleeve
		void Hollow() {
			s.Carving = true;
			s.Fill(0, 0, length - 0.5f, 2.2f, 4.6f, 1, (x, y, z) => In(x, y, z + half - 0.5f, 0.75f), (x, y, z) => black);
			s.Carving = false;
		}
		Hollow();
		NecroPart.Open(s, "drape" + k, 0, hang, length - 1.6f, 0, hidden);
		s.Fill(0, 0, half, 2.2f, 4.6f, half, (x, y, z) => z > -0.5f && y <= hang + 0.4f && In(x, y, z, 0), Sleeve);
		Hollow();
		NecroPart.Close(s);
		// the hand, with the fingers spread
		float wrist = length - 1;
		NecroPart.Open(s, "hand" + k, 0, -0.4f, wrist + 0.4f, 0, hidden);
		s.Limb(0, -0.5f, wrist - 1, 0, -0.3f, wrist + 1, 0.9f, 0.8f, fold);
		s.Ball(0, -0.3f, wrist + 1.6f, 1.1f, 0.7f, 0.9f, light);
		NecroPart.Open(s, "fingers" + k, 0, -0.3f, wrist + 1.8f, 0, hidden);
		for (int i = -1; i <= 1; i++) s.Limb(i * 0.9f, -0.3f, wrist + 1.8f, i * 1.7f, 0.2f, wrist + 3.8f, 0.5f, 0.45f, light);
		NecroPart.Close(s);
		NecroPart.Open(s, "thumb" + k, -0.7f, 0, wrist + 1.3f, 0, hidden);
		s.Limb(-0.7f, 0, wrist + 1.3f, -1.6f, 1.1f, wrist + 2, 0.5f, 0.45f, light);
		NecroPart.Close(s);
		s.Move(0, 1.6f, wrist + 3); s.Bone("gleam" + k, !p.Flash);
		s.Ball(0, 0, 0, 1.3f, white);
		s.End();
		NecroPart.Close(s); NecroPart.Close(s); s.End();
		s.Pop();
	}

	/// From y = 0 up to 8: a deep hood with a drooping tip behind.
	static void Hood(Sculptor s, Ink cloth, Ink fold, Ink light, Ink edge, Ink black, Ink eye, Ink white) {
		Skin skin = (x, y, z) => z > 2.1f ? edge : y > 2.9f && Math.Abs(x) < 1.6f ? light : cloth;
		void Seam() { s.Painting = true; s.Box(0, 3.5f, -5, 0.9f, 7, 6, fold); s.Painting = false; } // down the back
		void Opening() { s.Carving = true; s.Ball(0, 3.5f, 3.6f, 2.8f, 3.2f, 2.6f, black); s.Carving = false; }
		// it falls over the shoulders in a short cape
		s.Bone("collar");
		s.Drum(0, 0, 0, 3.5f, 4.3f, 3.5f, (x, y, z) => y < -1.2f ? fold : cloth, 0.95f);
		Seam(); Opening();
		s.Ball(0, -0.6f, 3.6f, 1, 1, 0.9f, light); // the clasp
		s.End();
		s.Bone("head");
		NecroPart.Open(s, "tip", 0, 5, -1.9f);
		s.Limb(0, 5, -1.9f, 0, 1, -3.9f, 2.9f, 1.3f, cloth);
		s.Painting = true; s.Ball(0, 3.9f, 0, 4, 4.1f, 4, skin); s.Painting = false;
		Seam(); Opening();
		NecroPart.Close(s);
		s.Ball(0, 3.9f, 0, 4, 4.1f, 4, skin);
		Seam(); Opening();
		s.Ball(0, 3.5f, 0.6f, 3, 3.3f, 1.9f, black);
		if (eye.Kind != 0) for (int side = -1; side <= 1; side += 2) {
			string k = side > 0 ? "R" : "L";
			s.Move(side, 4.5f, 2.25f);
			s.Bone("eye" + k); s.Box(0, 0, 0, 0.95f, 0.95f, 1, eye); s.End();
			s.Bone("glare" + k, true); s.Box(0, 0, 0.25f, 0.95f, 0.95f, 1.5f, white); s.End();
			s.Move(-side, -4.5f, -2.25f);
		}
		s.End();
	}
}

/// The spectral one: a shadow one can see through, in the same hood, with a pitch black face and white eyes.
/// Frames: 0 1 idle, 2-4 gliding, 5-8 raising its claws to cast (8: they flash white), 9-12 dissolving from the hem up.
///
/// Moving parts (R is at +x; arms with L are built mirrored, so THE SAME numbers on both sides give the mirror image; "<" is the part it hangs on):
///   torso              all of it, turns at the waist 5 px up: hovering (Y 0..1.5), swaying, leaning, lunging. To bend only the upper half, turn skirt back by as much
///   skirt < torso      the shadow from the waist to the rags, turns at the waist (5 px up); pitch > 0 trails BACK, roll > 0 swings its lower end to -x
///   rag1..rag7 < skirt the torn hem, seven tongues all round: 1 in front, 2 3 4 on at +x towards the back, 5 6 7 on from the back at -x to the front. Each turns at its top
///                      with its front outwards: pitch < 0 swings it OUT, > 0 in; Size y for longer or shorter. Let a wave run round them, like smoke
///   chest < torso      the cloth of the breast, without head and arms; small turns, Size for breathing (1 to 1.05)
///   collar < torso     the cloth over the shoulders; small turns, Y (breath)
///   head < torso       the hood with the black face, at the neck;  tip < head: its drooping back, pitch > 0 lifts it away behind, always late
///   eyeR < head        the white eyes; Size y 0.1 = a blink, Size 1.3 = flaring
///   armR < torso       HIDDEN with all that is in it: the upper arm. At 0 with Show = 1 all of the arm is as in frame 7: claws up beside the head. Its front is where the
///                      arm points (55 degrees to the side of the front, 18 up): pitch > 0 lowers, < 0 raises; yaw < 0 swings it to the FRONT (-55 straight ahead)
///   foreR < armR       the forearm, stands up at 0 (62 degrees more): pitch > 0 lowers it (87: hangs a little, as in frame 5 with armR pitch 18; 62: in line with the arm)
///   handR < foreR      the palm, turns at the wrist: pitch > 0 bends it over forwards
///   clawR1 clawR2 clawR3 < handR    the three claws at their roots, 1 the inner one;  tipR1 tipR2 tipR3: their outer halves; clawR4: the thumb. pitch > 0 curls, < 0 spreads
///   lightR1..R4        HIDDEN, in tipR1..3 and clawR4: the same claws white as in frame 8
/// SpectralNecromancerMoves has helpers: Arms, Light, Peak.
sealed class SpectralNecromancerBody : Solid {
	struct Pose {
		/// Height of the hem and of the neck, radius of the hem and of the shoulders, how far the hem trails behind and how ragged it is.
		public float Floor, Neck, Hem, Top, Trail, Rags;
		public float Bow, Sway;
		/// Whether the arms are out, and the rise of the upper and lower arm in degrees.
		public bool Arms;
		public float Rise, Bend, Claws;
		public bool Flash, Blind;
	}

	static Pose Of(int f) {
		var p = new Pose { Neck = 8.5f, Hem = 4.2f, Top = 3.9f, Rags = 1.6f };
		switch (f) {
			case 1: p.Neck = 9; p.Bow = -4; break;
			case 2: p.Neck = 7.75f; p.Hem = 5; p.Trail = 2; p.Bow = 7; p.Sway = 1; break;
			case 3: p.Neck = 8; p.Hem = 4.7f; p.Trail = 1.5f; p.Bow = 6; break;
			case 4: p.Neck = 7.75f; p.Hem = 4.4f; p.Trail = 1; p.Bow = 5; p.Sway = -1; break;
			case 5: p.Arms = true; p.Rise = 0; p.Bend = -25; p.Claws = 1; break;
			case 6: p.Arms = true; p.Rise = 10; p.Bend = 45; p.Claws = 1; break;
			case 7: case 8: p.Arms = true; p.Rise = 18; p.Bend = f == 7 ? 62 : 54; p.Claws = 1.35f; p.Bow = 4; p.Flash = f == 8; break;
			case 10: p.Floor = 1; p.Hem = 2.8f; p.Rags = 2.5f; p.Bow = -5; p.Blind = true; break;
			case 11: p.Floor = 2.5f; p.Hem = 1.8f; p.Top = 3.3f; p.Rags = 3; p.Bow = -9; p.Blind = true; break;
			case 12: p.Floor = 4; p.Hem = 0.8f; p.Top = 2.7f; p.Rags = 3.5f; p.Bow = -13; p.Blind = true; break;
		}
		return p;
	}

	public override void Build(Sculptor s) {
		if (s.Column > 12 || s.Row > 1) return;
		var p = Of(s.Column);
		Ink shade = Sculptor.Glass(s.At(5, 9)), black = s.At(8, 3), white = s.At(7, 2), lining = new Ink(5, 9);

		float height = p.Neck + 0.5f - p.Floor, rag = p.Floor + height * 0.36f, waist = p.Floor + height * 0.55f;
		// the shadow between two heights; of the lowest part only the tongue round one of the seven crests (-1: all round)
		// where two parts meet, the lower one is drawn later, and one reaches into the other, but inside it, so that the see-through cloth is never doubled at the surface
		void Shadow(float from, float to, int tongue) => s.Fill(0, p.Floor + height / 2, 0, 6, height / 2, 7.5f, (x, y, z) => {
			float t = y / height + 0.5f, down = 1 - t, h = p.Floor + height * t;
			if (h < from - 1 || h > to + 1) return false;
			bool inner = h < from || h > to; if (inner && !(tongue >= 0 ? h > to : from == waist && h < from)) return false;
			x -= p.Sway * down; z = (z + p.Trail * down) / 0.88f;
			float a = (float)(Math.Atan2(x, z) * 180 / Math.PI), d = (float)Math.Sqrt(x * x + z * z), crest = Sculptor.Cos(a * 7);
			if (tongue >= 0) { float off = a - tongue * 360 / 7f; off -= 360 * (float)Math.Round(off / 360); if (Math.Abs(off) > 25.8f) return false; }
			float r = p.Top + (p.Hem - p.Top) * down + crest * 0.5f * down;
			if (t > 0.78f) r -= (t - 0.78f) * (t - 0.78f) * 22;
			return d <= (inner ? r - 0.8f : r) && y + height / 2 >= p.Rags * (0.5f - crest * 0.5f);
		}, (x, y, z) => shade);

		// the order matters for the see-through cloth: from above to below, and the arms last
		s.Push();
		NecroPart.Open(s, "torso", 0, waist, 0);

		s.Push();
		s.Move(0, p.Neck, 0);
		s.Turn(0, p.Bow);
		s.Size(p.Top / 3.9f);
		// the face narrows to the chin; light behind, or it would show through the back of the hood
		bool Face(float x, float y, float z) {
			float w = y > -0.5f ? 3.1f : 3.1f + (y + 0.5f) * 0.6f;
			return x * x / (w * w) + y * y / 9.6f + z * z / 3.6f <= 1;
		}
		void Opening() {
			s.Carving = true;
			s.Fill(0, 3.5f, 3.6f, 3.1f, 3.1f, 1.9f, (x, y, z) => Face(x, y, z * 0.8f), (x, y, z) => shade);
			s.Carving = false;
		}
		s.Bone("head");
		NecroPart.Open(s, "tip", 0, 5, -1.9f);
		s.Limb(0, 5, -1.9f, 0, 1, -3.9f, 2.7f, 1.2f, shade);
		Opening();
		NecroPart.Close(s);
		s.Ball(0, 3.7f, 0, 4, 3.8f, 4, shade);
		Opening();
		s.Fill(0, 3.5f, 0.8f, 3.1f, 3.1f, 1.9f, Face, (x, y, z) => z < -0.3f ? lining : black);
		if (!p.Blind) for (int side = -1; side <= 1; side += 2) {
			s.Push();
			s.Move(side * 1.5f, 4.5f, 2.25f); s.Bone(side > 0 ? "eyeR" : "eyeL");
			s.Box(0, 0, 0, 0.95f, 0.95f, 1, white);
			s.End();
			s.Pop();
		}
		s.End();
		s.Bone("collar");
		s.Drum(0, 0, 0, 3.5f, 4.2f, 3.6f, (x, y, z) => Face(x, y - 3.5f, z - 0.8f) || Math.Abs(z - 3.6f) < 1.9f && Face(x, y - 3.5f, (z - 3.6f) * 0.8f) ? Ink.None : shade, 0.95f); // never over the face
		s.End();
		s.Pop();
		NecroPart.Open(s, "chest", 0, waist, 0);
		Shadow(waist, s.Column == 0 ? p.Neck - 1.75f : 99, -1);
		NecroPart.Close(s);
		s.Push();
		NecroPart.Open(s, "skirt", 0, waist, 0);
		Shadow(rag, waist, -1);
		foreach (int i in new[] { 0, 1, 6, 2, 5, 3, 4 }) {
			float a = i * 360 / 7f, x = Sculptor.Sin(a) * 2.6f, z = Sculptor.Cos(a) * 2.3f;
			s.Push();
			NecroPart.Open(s, "rag" + (i + 1), x, rag, z, a);
			Shadow(-1, rag, i);
			NecroPart.Close(s);
			s.Pop();
		}
		NecroPart.Close(s);
		s.Pop();
		for (int side = -1; side <= 1; side += 2) Arm(s, p, side, shade, black, white);
		NecroPart.Close(s);
		s.Pop();
	}

	static void Arm(Sculptor s, Pose p, int side, Ink shade, Ink black, Ink white) {
		string k = side > 0 ? "R" : "L";
		bool hidden = !p.Arms;
		if (hidden) { p.Rise = 18; p.Bend = 62; p.Claws = 1.35f; }
		s.Push();
		if (side < 0) s.Mirror();
		s.Move(2.8f, p.Neck - 1.8f, 0.2f);
		s.Turn(55, -p.Rise);
		s.Bone("arm" + k, hidden);
		s.Limb(0, 0, 0, 0, 0, 3.6f, 1.5f, 1.2f, shade);
		s.Move(0, 0, 3.6f);
		s.Turn(-12, -p.Bend);
		s.Bone("fore" + k, hidden);
		s.Limb(0, 0, 0, 0, 0, 2.8f, 1.2f, 1, shade);
		s.Move(0, 0, 3.4f);
		s.Turn(0, 25);
		s.Size(p.Claws);
		s.Bone("hand" + k, hidden);
		s.Ball(0, 0, 0, 1.2f, 0.7f, 1, black);
		for (int i = -1; i <= 1; i++) {
			int n = i + 2;
			NecroPart.Open(s, "claw" + k + n, i * 0.9f, 0, 0.3f, 0, hidden);
			s.Limb(i * 0.9f, 0, 0.3f, i * 2, 0.6f, 1.8f, 0.55f, 0.5f, black);
			s.Move(i * 2, 0.6f, 1.8f); s.Bone("tip" + k + n, hidden);
			s.Limb(0, 0, 0, i * 0.1f, -1.1f, 1.7f, 0.5f, 0.45f, p.Flash ? white : black);
			s.Bone("light" + k + n, true); s.Limb(0, 0, 0, i * 0.1f, -1.1f, 1.7f, 0.55f, 0.5f, white); s.End();
			s.End(); NecroPart.Close(s);
		}
		s.Move(-0.8f, 0, 0); s.Bone("claw" + k + 4, hidden);
		s.Limb(0, 0, 0, -1.2f, -0.3f, 0.8f, 0.6f, 0.5f, p.Flash ? white : black);
		s.Bone("light" + k + 4, true); s.Limb(0, 0, 0, -1.2f, -0.3f, 0.8f, 0.65f, 0.55f, white); s.End();
		s.End();
		s.End(); s.End(); s.End();
		s.Pop();
	}
}
}
