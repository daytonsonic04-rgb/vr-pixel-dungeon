// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid fungalSentry = new FungalSentryBody();
	static readonly Moves fungalSentryMoves = new FungalSentryMoves();

	static partial void Sheet_fungal_sentry(string key, int fx, int fy, ref CharLook l) {
		if (key == "fungal_sentry") { Give(ref l, fungalSentry); l.Moves = fungalSentryMoves; l.RestX = 0; }
	}
}

/// Original (FungalSentrySprite): one single picture for idle, run, attack, zap and death, so nothing in it ever moves; it does not even turn round.
/// It is rooted and never walks. Attack and zap are that one frame at 24 fps (0.04 s). Next to it (attack): a blow that lands at once and poisons.
/// From afar (zap, whenever the target is not in a neighbouring cell): a bolt of poison leaves the cap after that frame, and hurts when it arrives.
/// So two attacks: the cap as a club when close, a spat spore when far. What they look like follows from the body: a heavy springy cap with
/// a muzzle on a thin crooked stem.
sealed class FungalSentryMoves : Moves {
	// Attack, far: Zap, as in the base class
	public FungalSentryMoves() { Idle = new FungalSentryIdle(); Attack = new FungalSentryAttack(); Zap = new FungalSentryZap(); }
}

/// A living turret: a fat lime cap with green warts on a thin crooked stem. The dark pixel under the middle of the original's cap is
/// its muzzle, a puckered pore in front that the spores fly out of; two of the warts sit above it.
/// The sheet has a single picture for everything it does.
/// Parts (+x is R, on the right of someone who looks at the muzzle):
///   body            the swollen foot in the ground, never moves
///   stem > stem2    lower and upper half of the stem; turn at the ground and at the crook
///   cap             on stem2: the whole head, turns where it sits on the stem; Squash it for weight and spring
///   crown           on cap: the dome; Size it to fill it with air (0.97 to about 1.1; smaller bares the inside of the brim: Squash the cap for that), sits on the brim
///   brim            on cap: the lower edge with the gills; flares and droops with Size, tilts a little
///   wart0..wart8    on crown, z points out of the cap: 0 front L, 1 front R, 2 top front (bright), 3 R, 4 R high (bright), 5 L (bright), 6 back L low, 7 back R (bright), 8 back
///   muzzle          on cap: the tube of the pore, z along the barrel; recoils (Z -1.5) and pushes out (Z up to 3)
///   lips            on muzzle: the ring of lips as a whole; Size x and y opens or puckers it
///   lip0..lip7      on lips, clockwise from the top, y points outwards from the middle of the pore
///   glow            hidden, on muzzle: light deep in the throat while it loads
///   spore           hidden, on muzzle: the glob in the mouth that is spat out, z forwards
///   puff0 puff1     hidden, on muzzle: small spores that fly after it
///   cloud0..cloud3  hidden, on cap under the brim: spore dust shaken out of the gills (front L, front R, back R, back L), z points outwards
///   root0..root4    the roots, on the floor: 0 and 4 front (R, L), 1 and 3 sides (R, L), 2 back; z points along the root
/// Tried out without gaps: stem, stem2 and cap bowed 36 degrees together (the muzzle then touches the floor) or 42 back; crown and brim 4 degrees
/// against each other; muzzle 15 degrees; lips 0.75 to 1.25; warts 1.3; roots lifted 8. The body is close to the limit of 10000 triangles.
sealed class FungalSentryBody : Solid {
	const float Wide = 8.9f, High = 8.6f, Under = 3.4f; // the cap: radius, height above its rim, depth below it
	const float Seam = 1.2f; // where the crown sits on the brim

	/// Turn from the front, height (-1 rim .. 1 top), size, and whether it is the bright one.
	static readonly (float Turn, float Up, float Size, bool Bright)[] Warts = {
		(-33, 0.45f, 1.7f, false), (33, 0.45f, 1.7f, false), (-8, 0.86f, 2.0f, true), (82, 0.3f, 1.9f, false), (100, 0.76f, 1.5f, true),
		(-88, 0.42f, 1.6f, true), (-128, 0.16f, 1.8f, false), (146, 0.4f, 1.8f, true), (-162, 0.62f, 2.1f, false),
	};

	public override void Build(Sculptor s) {
		// ---- pose: height of the cap against its width, how far it nods forwards, how far the muzzle is pushed out
		float squash = 1, nod = 0, pout = 0;

		Ink lime = s.At(6, 0), olive = s.At(8, 6), rim = s.At(4, 10), edge = s.At(2, 0), bright = s.At(6, 2), green = s.At(10, 4), deep = s.At(8, 8),
			black = s.At(8, 12), bark = s.At(8, 14), foot = s.At(8, 16);

		// ---- the foot stays in the ground; the stem, thin and a little crooked, bends above it
		s.Box(0, 0.75f, -0.6f, 2.5f, 1.5f, 2.5f, foot);
		s.Push(); s.Move(0, 0.8f, -0.6f); s.Bone("stem"); s.Move(0, -0.8f, 0.6f);
		s.Limb(0, 0.8f, -0.6f, 0.4f, 3.6f, -1, 2.1f, 1.3f, (x, y, z) => z < 1.6f ? foot : bark);
		s.Move(0.4f, 3.6f, -1); s.Bone("stem2"); s.Move(-0.4f, -3.6f, 1);
		s.Limb(0.4f, 3.6f, -1, 0, 8, 0, 1.3f, 1.6f, (x, y, z) => z < 0.9f ? bark : black);

		// ---- cap
		s.Move(0, 8, 0); s.Bone("cap");
		s.Move(0, 1.2f, 0);
		s.Turn(0, nod);
		s.Size(1 / (float)Math.Sqrt(squash), squash, 1 / (float)Math.Sqrt(squash));
		Skin skin = (x, y, z) => {
			float out2 = x * x + z * z, turn = (float)(Math.Atan2(x, z) * 180 / Math.PI);
			if (y < -1 && out2 < Wide * Wide * 0.6f) return ((int)Math.Floor(turn / 15 + 40) & 1) == 0 ? black : edge;
			if (y < -0.9f) return rim;
			// the lime runs down in broad drops, in steps of the original's pixels
			int drop = (int)Math.Floor(Math.Abs(turn) / 20 + 0.5f);
			float low = drop % 3 == 0 ? 3.9f : drop % 3 == 1 ? 2.4f : 0.9f;
			return y > low ? lime : olive;
		};
		// brim and crown each go on a little way inside the other, so that nothing gapes when one of them moves
		for (int half = 0; half < 2; half++) {
			bool top = half == 1;
			s.Push(); s.Move(0, Seam, 0); s.Bone(top ? "crown" : "brim"); s.Move(0, -Seam, 0);
			s.Fill(0, 0, 0, Wide, High, Wide, (x, y, z) => {
				float r = (x * x + z * z) / (Wide * Wide), h = y >= 0 ? High : Under;
				if (y > Seam != top) return top ? r < 0.88f && y > -0.8f : r + y * y / (h * h) < 0.9f && y < Seam + 1; // the hidden plug
				if (r + y * y / (h * h) > 1) return false;
				return r > 0.62f || y > -1.4f; // hollow below, where the gills are
			}, (x, y, z) => y > Seam != top ? olive : skin(x, y, z));
			s.Push(); s.Move(0, 1, Wide - 1); Bore(s, pout, deep); s.Pop();
			if (top) for (int i = 0; i < Warts.Length; i++) {
				var w = Warts[i];
				s.Push();
				s.Turn(w.Turn);
				float around = (float)Math.Sqrt(1 - w.Up * w.Up);
				s.Move(0, High * w.Up, Wide * around);
				s.Turn(0, -(float)(Math.Atan2(w.Up / High, around / Wide) * 180 / Math.PI));
				s.Bone("wart" + i);
				Ink wart = w.Bright ? bright : green;
				s.Ball(0, 0, 0, w.Size, w.Size, 0.9f, (x, y, z) => z > -0.5f ? wart : Ink.None);
				s.End();
				s.Pop();
			}
			s.End(); s.Pop();
		}

		// ---- muzzle
		s.Push();
		s.Move(0, 1, Wide - 1);
		s.Bone("muzzle");
		s.Box(0, 0.5f, -3, 4, 4, 5, olive); // inside the cap, seen only when the muzzle is pushed out
		s.Limb(0, 0, -2, 0, 0, 0.2f + pout, 3.5f, 2.6f, (x, y, z) => z < 0 && y > -0.5f ? Ink.None : olive);
		Bore(s, pout, deep);
		s.Push(); s.Move(0, 0, 1.4f + pout); s.Bone("lips"); s.Move(0, 0, -1.4f - pout);
		for (int i = 0; i < 8; i++) { // swollen lips all round
			float x = 2.1f * Sculptor.Sin(i * 45), y = 2.1f * Sculptor.Cos(i * 45), x2 = 2.1f * Sculptor.Sin(i * 45 + 45), y2 = 2.1f * Sculptor.Cos(i * 45 + 45);
			float mx = (x + x2) / 2, my = (y + y2) / 2, a = i * 45 + 22.5f;
			s.Push();
			s.Move(mx, my, 1.4f + pout); s.Turn(0, 0, a); s.Bone("lip" + i); s.Turn(0, 0, -a); s.Move(-mx, -my, -1.4f - pout);
			s.Limb(x, y, 1.4f + pout, x2, y2, 1.4f + pout, 0.95f, 0.95f, rim);
			Bore(s, pout, deep);
			s.End();
			s.Pop();
		}
		s.End(); s.Pop();
		s.Push(); s.Move(0, 0, 0.4f); s.Bone("glow", true); s.Ball(0, 0, 0, 1.6f, 1.6f, 0.5f, lime); s.End(); s.Pop();
		s.Push(); s.Move(0, 0, 1.6f); s.Bone("spore", true);
		s.Ball(0, 0, 0, 1.5f, 1.5f, 1.9f, (x, y, z) => x + y > 1 ? lime : bright);
		s.End(); s.Pop();
		for (int i = 0; i < 2; i++) {
			s.Push(); s.Move(0.8f * Sculptor.Sin(i * 180 + 60), 0.8f * Sculptor.Cos(i * 180 + 60), 1.4f); s.Bone("puff" + i, true); s.Ball(0, 0, 0, 0.9f - i * 0.1f, i == 1 ? lime : bright); s.End(); s.Pop();
		}
		s.End();
		s.Pop();

		for (int i = 0; i < 4; i++) {
			s.Push(); s.Turn(-40 + i * 80 + i / 2 * 20); s.Move(0, -2, 6); s.Bone("cloud" + i, true);
			s.Ball(0, 0, 0, 1, i % 2 == 0 ? lime : bright);
			s.End(); s.Pop();
		}
		s.End(); s.End(); s.End(); // cap, stem2, stem
		s.Pop();

		// ---- a few roots
		for (int i = 0; i < 5; i++) {
			s.Push();
			s.Move(0, 0, -0.6f); s.Turn(36 + i * 72);
			s.Move(0, 1.1f, 1); s.Bone("root" + i); s.Move(0, -1.1f, -1);
			s.Limb(0, 1.1f, 1, 0, 0.5f, 3.6f + i % 2 * 0.8f, 1.2f, 0.7f, foot);
			s.End();
			s.Pop();
		}
	}

	/// The hole of the muzzle, in everything it goes through.
	static void Bore(Sculptor s, float pout, Ink deep) {
		s.Carving = true; s.Fill(0, 0, 3 + pout, 1.7f, 1.7f, 3, (x, y, z) => x * x + y * y < 2.7f, (x, y, z) => deep); s.Carving = false;
		s.Painting = true; s.Fill(0, 0, 0.5f + pout, 1.7f, 1.7f, 1.3f, (x, y, z) => x * x + y * y < 2.7f, (x, y, z) => deep); s.Painting = false;
	}
}
}
