// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid wandmaker = new WandmakerBody();
	static readonly Moves wandmakerMoves = new WandmakerMoves();

	static partial void Sheet_wandmaker(string key, int fx, int fy, ref CharLook l) { if (key == "wandmaker") { Give(ref l, wandmaker); l.Moves = wandmakerMoves; l.RestX = 0; } }
}

/// Original (WandmakerSprite): idle at 10 fps, 2.4 s in all: 0 for 1.4 s, 1 2, 3 for 0.6 s, 2 1. Standing quite still, he looks to one side (the viewer's right);
/// then the chin comes up a pixel (1), the head goes over to the other side while it is up (2), and sinks again (3); there he looks for a good half second,
/// and comes back the same way. Only the head moves: one hand stays before the belly, the other hangs. He never walks, and dies (burns away) in frame 0.
/// He cannot be hurt and never attacks, zaps or operates anything; being spoken to has no animation either. So there is only an idle.
sealed class WandmakerMoves : Moves {
	public WandmakerMoves() { Idle = new WandmakerIdle(); }
}

/// The old wandmaker: a big bald head with wild grey tufts over the ears, bushy brows and a walrus moustache (the original has no beard), a red
/// frock coat with orange facings, open over a white shirt and a yellow waistcoat, knee breeches, white stockings and dark shoes.
/// Frames: 0 standing, 1 2 3 looking round: the original turns its head from one side to the other and lifts the chin on the way. Here
/// frame 0 looks straight ahead, since the body faces the player already.
/// Parts: those of Figure: legR shinR footR (stubby: use Plant), torso (coat, waistcoat, neckcloth; Size its Z to breathe), armR foreR handR, head, and L.
/// armL (-x, the viewer's left) has its hand before the belly, armR hangs. Besides, in the torso: skirt (the coat's skirt, hangs from the waist: a few
/// degrees of Pitch, Roll and Yaw, late after the body). In the head: tuftR/L (wild hair over the ears, turns at its root: Roll flaps it up and down),
/// browR/L (bushy: Y lifts up to 0.8, Roll slants), moustache (turns under the nose: Roll twitches, Y up sniffs), jaw (the chin: Y down to -0.5 mutters),
/// lidR/L (hidden: Show = 1 shuts the eye). pocketR/L (hidden, in the torso: the edge of the pocket a hand is in). Few on purpose: every part stands out 0.003 px more than the one before, and with more the look at rest suffers.
sealed class WandmakerBody : Solid {
	public override void Build(Sculptor s) {
		// ---- pose
		int f = s.Column; if (f > 3) f = 0;
		float turn = f == 1 ? -12 : f == 2 ? -26 : f == 3 ? -36 : 0, nod = f == 1 || f == 2 ? -7 : 2;
		var fig = new Figure {
			LegLength = 4, HipGap = 1.8f, TorsoHeight = 4.4f, ShoulderWidth = 3.1f, ArmLength = 4.6f, NeckHeight = 0.1f,
			LeftArm = new Figure.Arm(8, 24, 78), RightArm = new Figure.Arm(2, 20, 22),
			LeftLeg = new Figure.Leg(0, 5), RightLeg = new Figure.Leg(0, 5),
			HeadTurn = turn, HeadBow = nod,
		};

		Ink red = s.At(5, 7), dim = s.At(5, 8), deep = s.At(4, 7), wine = s.At(10, 7), trim = s.At(6, 7), fold = s.At(9, 7), white = s.At(7, 7),
			linen = s.At(8, 7), yellow = s.At(7, 9), tan = s.At(7, 10), breeches = s.At(8, 11), brown = s.At(7, 11), sock = s.At(8, 12), sockShade = s.At(7, 12),
			skin = s.At(5, 4), skinShade = s.At(4, 3);

		// ---- legs
		fig.Thigh = (k, side, n) => k.Limb(0, 0.3f, 0, 0, -n, 0, 1.5f, 1.3f, breeches);
		fig.Shin = (k, side, n) => {
			k.Limb(0, 0, 0, 0, -n, 0, 1.4f, 1.25f, (x, y, z) => y > -0.5f ? sock : sockShade);
		};
		fig.Foot = (k, side) => {
			k.Turn(side * 12);
			k.Box(0, 0.5f, 0.7f, 2.6f, 1, 4, brown, 0.4f);
		};

		// ---- coat
		fig.Torso = k => {
			Skin cloth = (x, y, z) => z < 0 && Math.Abs(x) < 0.3f ? deep : Math.Abs(x) > 2.6f ? dim : red;
			// shirt and waistcoat, seen where the coat is open
			// (lined with red where the coat covers it, for when the skirt swings)
			k.Drum(0, 1.6f, 0.4f, 5.6f, 2.9f, 2.6f, (x, y, z) => z < 0 || Math.Abs(x) > 2 ? deep : y > 0.9f ? linen : y > -1.3f ? yellow : tan, 0.85f);
			// the coat: a body, and a skirt that flares and hangs lower behind
			Func<float, float, float, bool> open = (x, y, z) => z > 0 && Math.Abs(x) < 1.3f + Math.Max(0, -y) * 0.25f;
			k.Fill(0, 2.3f, 0, 3.5f, 2.3f, 2.7f, (x, y, z) => {
				float r = y > 1.3f ? 3.4f - (y - 1.3f) * 0.7f : 3.1f + (y + 2.3f) * 0.08f;
				return !open(x, y, z) && x * x + z * z / 0.6f <= r * r;
			}, cloth);
			Part(k, "skirt", 0, 0.3f, 0, c => c.Fill(0, -1, 0, 4.4f, 1.5f, 3.6f, (x, y, z) => {
				float r = 3.2f + (1.5f - y) * 0.36f;
				return !open(x, y - 2, z) && y > (z > 0 ? 0 : -1) && !(z < 0 && Math.Abs(x) < 0.3f && y < 0.4f) && x * x + z * z / 0.64f <= r * r;
			}, (x, y, z) => y < (z > 0 ? 0.5f : -0.5f) ? wine : cloth(x, y, z)));

			// pockets in the coat's sides, for the hands: a dark slit with a yellow edge
			for (int i = -1; i <= 1; i += 2) {
				int side = i;
				Part(k, side > 0 ? "pocketR" : "pocketL", side * 3.4f, 0.4f, 1.3f, c => { c.Turn(side * 50); c.Box(0, 0.4f, 0.2f, 3.4f, 0.9f, 1.2f, wine, 0.3f); c.Box(0, 0, 0.35f, 3.6f, 0.6f, 1.3f, yellow, 0.2f); }, true);
			}
			// facings down both edges, lapels, the collar round the neck
			for (int side = -1; side <= 1; side += 2) {
				k.Limb(side * 1.7f, 4, 1.9f, side * 1.6f, 0.4f, 2.5f, 0.85f, 0.7f, side > 0 ? fold : trim);
				k.Limb(side * 1.6f, 0.4f, 2.5f, side * 1.9f, -0.5f, 2.6f, 0.7f, 0.7f, side > 0 ? fold : trim);
				k.Ball(side * 1.5f, 0.6f, -2.6f, 0.6f, yellow); // buttons behind
			}
			k.Fill(0, 4.5f, -0.2f, 2.9f, 0.9f, 2.6f, (x, y, z) => x * x + z * z <= 2.8f * 2.8f && (z < 0.6f || Math.Abs(x) > 1.6f), (x, y, z) => trim);
			// neckcloth
			k.Ball(0, 4, 1.9f, 1.3f, 0.9f, 1, white);
			k.Ball(0, 3, 2.3f, 0.8f, 1, 0.7f, white);
			k.Name('b', brown); k.Draw(Face.Front, "bb/../../bb", -0.5f, 1.5f, 0.5f);
		};

		// ---- arms
		fig.UpperArm = (k, side, n) => k.Limb(0, 0, 0, 0, -n, 0, 1.6f, 1.45f, (x, y, z) => z < 0.9f ? red : dim);
		fig.Forearm = (k, side, n) => {
			k.Limb(0, 0, 0, 0, -n + 1.4f, 0, 1.45f, 1.4f, dim);
			k.Drum(0, -n + 0.4f, 0, 1.2f, 1.9f, 1.8f, trim);
		};
		fig.Hand = (k, side) => {
			k.Ball(0, -0.7f, 0, 1.1f, 1.2f, 1.2f, skin);
			k.Limb(-side * 0.7f, -0.3f, 0.6f, -side * 0.9f, -1, 1.2f, 0.6f, 0.6f, skinShade);
		};

		fig.Head = Head;
		fig.Build(s);
	}

	static void Head(Sculptor s) {
		Ink pink = s.At(5, 0), pale = s.At(5, 1), skin = s.At(5, 4), shade = s.At(4, 3), rim = s.At(4, 0), ear = s.At(2, 4),
			hair = s.At(3, 2), ash = s.At(2, 0), dark = s.At(2, 2), brow = s.At(6, 2), whisker = s.At(6, 5), black = s.At(6, 3);
		// skull and jaw
		s.Ball(0, 3.8f, 0, 3.9f, 3.4f, 3.7f, (x, y, z) => y > 2.4f ? pink : y > 0.6f ? pale : skin);
		s.Box(0, 2, 0.5f, 5.8f, 4, 5.8f, (x, y, z) => y < -1.4f ? shade : skin, 1.8f);
		// sockets, eyes, nose, cheeks
		s.Name('s', shade);
		s.Draw(Face.Front, "ssssss", -3, 4.1f);
		for (int side = -1; side <= 1; side += 2) {
			s.Box(side * 1.5f, 3.6f, 3, 0.95f, 1.1f, 1.2f, black);
			s.Ball(side * 2.1f, 2.5f, 2.5f, 1, 0.8f, 0.9f, skin);
			s.Ball(side * 3.9f, 3, 0.2f, 0.9f, 1.3f, 1, (x, y, z) => z > 0.3f && Math.Abs(y) < 0.6f ? ear : rim);
		}
		s.Ball(0, 2.9f, 3.9f, 0.9f, 1, 1.1f, (x, y, z) => y > 0 ? pale : skin);
		// the ring of hair behind, with locks over the collar
		s.Fill(0, 3.1f, -1.6f, 4, 2.2f, 3, (x, y, z) => z < 0.6f && x * x / 15 + z * z / 7.6f + y * y / 9 <= 1, (x, y, z) => y < -1 ? dark : y < 0.3f ? ash : hair);
		for (int i = -1; i <= 1; i++) s.Limb(i * 1.9f, 2.6f, -3.4f, i * 2.2f, i == 0 ? 0.8f : 1.3f, -4.1f, 1.1f, 0.7f, ash);
		// ---- moving parts. Each later one stands out a hair more, so those at the outline come first
		for (int i = -1; i <= 1; i += 2) {
			int side = i; string n = side > 0 ? "R" : "L";
			// the tufts stand off over the ears: soft puffs, not horns
			Part(s, "tuft" + n, side * 3.1f, 4.2f, -1.1f, k => {
				k.Ball(side * 3.7f, 4.7f, -0.9f, 1.5f, 1.3f, 1.9f, hair);
				k.Ball(side * 4.3f, 5.5f, -1.2f, 1.2f, 1.1f, 1.4f, (x, y, z) => y > 0 ? hair : ash);
				k.Limb(side * 4.2f, 4.5f, -1.8f, side * 5.2f, 4.9f, -2.6f, 1.1f, 0.6f, ash);
				k.Limb(side * 3.2f, 3.2f, -2.2f, side * 4, 2.2f, -3, 1.2f, 0.7f, ash);
			});
		}
		for (int i = -1; i <= 1; i += 2) {
			int side = i; string n = side > 0 ? "R" : "L";
			Part(s, "brow" + n, side * 1.6f, 4.9f, 2.9f, k => k.Limb(side * 1.1f, 5.1f, 3.3f, side * 2.8f, 4.7f, 2.6f, 0.7f, 0.6f, brow));
		}
		// moustache: from under the nose down to the sides
		Part(s, "moustache", 0, 2, 3.2f, k => {
			for (int side = -1; side <= 1; side += 2) {
				k.Limb(side * 0.6f, 1.9f, 3.6f, side * 1.9f, 1.6f, 3.2f, 0.7f, 0.6f, whisker);
				k.Ball(side * 2.5f, 1.3f, 2.9f, 0.6f, whisker);
			}
		});
		Part(s, "jaw", 0, 1.6f, 0, k => k.Box(0, 2, 0.5f, 5.8f, 4, 5.8f, (x, y, z) => y > -0.9f ? Ink.None : y < -1.4f ? shade : skin, 1.8f)); // the same once more, its lower end
		for (int i = -1; i <= 1; i += 2) {
			int side = i; string n = side > 0 ? "R" : "L";
			Part(s, "lid" + n, side * 1.5f, 4.2f, 3, k => k.Box(side * 1.5f, 3.6f, 3.05f, 1.3f, 1.3f, 1.4f, shade), true);
		}
	}

	/// A moving part that turns round (x, y, z), drawn in the place where we are.
	static void Part(Sculptor s, string name, float x, float y, float z, Action<Sculptor> draw, bool hidden = false) {
		s.Push(); s.Move(x, y, z); s.Bone(name, hidden); s.Move(-x, -y, -z); draw(s); s.End(); s.Pop();
	}
}
}
