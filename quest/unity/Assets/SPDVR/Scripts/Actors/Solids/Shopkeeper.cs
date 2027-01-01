// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid shopkeeper = new ShopkeeperBody();
	static readonly Moves shopkeeperMoves = new ShopkeeperMoves();

	static partial void Sheet_shopkeeper(string key, int fx, int fy, ref CharLook l) {
		if (key == "shopkeeper") { Give(ref l, shopkeeper); l.Moves = shopkeeperMoves; l.RestX = 0; }
	}
}

/// Original (ShopkeeperSprite): idle 1 1 1 1 1 0 0 0 0 at 10 fps, 0.9 s, for ever: only the hand that he holds out (+x) moves. It is up by one pixel
/// for 0.5 s, then down for 0.4 s. Each time it starts to come up again a yellow coin of one pixel leaves it, rises 5 px, and falls back (0.5 s).
/// The fist on the hip, the head, the body and the legs stand still. He never walks, strikes or casts: attack and run are copies of the idle that
/// nothing in the game plays (Shopkeeper is an NPC: when harmed he warns, then vanishes in green smoke). So there is an idle only.
sealed class ShopkeeperMoves : Moves {
	public ShopkeeperMoves() { Idle = new ShopkeeperIdle(); }
	/// All his animations are the idle.
	public override Motion For(Act a, int column, bool far) => a == Act.Run || a == Act.Die ? null : Idle;
}

/// A stout bald merchant: a wreath of brown hair, whiskers that run into his moustache, a black waistcoat over a white shirt with wide
/// sleeves, blue trousers. One fist rests on his hip, the other hand (+x) is held out and tosses a coin.
/// Frames: 0 the hand is down, 1 it is up. The game's own coin is a particle.
/// Parts (R is +x, the side of the open hand; the axes of all but the head are upright: x to +x, y up, z forwards):
/// hips: the seat of the trousers, and in it everything else: move or lean it to shift his weight, and Plant the feet. Sink at most 0.6 px: his legs are short.
///   legR shinR footR, legL shinL footL: thigh, lower leg, shoe.
///   torso: turns at the waist; has no shape of its own. Not more than about 8 degrees against the hips, or the seat shows through the waistcoat; turn the hips too. In it:
///     belly: shirt, collar, waistcoat, buttons and buckle, without arms and head: swell it to breathe (Size 1.02-1.04), or let it shake when he chuckles.
///     armR foreR handR: shoulder with upper sleeve, lower sleeve with cuff, open palm up; fingersR curl up round the coin with NEGATIVE
///       pitch, thumbR closes over it with positive roll and flicks back to 0 or a little beyond.
///     coin (hidden): lies on the palm, turns round its own middle. It belongs to handR, so keep that level while the coin flies: Move(0, up, 0), Turn(0, flips * 360).
///     armL foreL handL: the same of the arm with its fist on the hip; if the shoulder moves, Reach keeps the fist on the hip.
///     head: skull, ears, wreath of hair, whiskers, nose. In it: browR browL (up 0.5-1 px: friendly surprise), eyeR eyeL (Size(1, 0.2f, 1) is a blink), moustache.
sealed class ShopkeeperBody : Solid {
	public override void Build(Sculptor s) {
		// ---- pose
		bool up = s.Column == 1;
		float toss = up ? 1.3f : 0, look = up ? 10 : 6, nod = up ? -2 : 2;

		Ink skin = s.At(6, 1), shade = s.At(5, 2), glow = s.At(5, 0), ear = s.At(3, 4), dim = s.At(2, 4),
			hair = s.At(4, 2), deep = s.At(3, 1), beard = s.At(4, 6), black = s.At(6, 3),
			vest = s.At(4, 7), light = s.At(3, 7), lining = s.At(10, 7),
			shirt = s.At(7, 8), white = s.At(1, 7), fold = s.At(1, 8), cuff = s.At(0, 9),
			copper = s.At(10, 1), blue = s.At(7, 10), mid = s.At(2, 10), navy = s.At(2, 11);

		// ---- hips and legs
		s.Move(0, 4.2f, 0);
		s.Bone("hips");
		const float half = 2.1f, outwards = 5;
		for (int side = -1; side <= 1; side += 2) {
			int k = side; string r = side > 0 ? "R" : "L";
			s.Push();
			s.Move(side * 2.3f, 0, 0); s.Turn(0, 0, -side * outwards);
			s.Bone("leg" + r);
			s.Limb(0, 0.3f, 0, 0, -half, 0, 2.1f, 1.8f, (x, y, z) => x * k < -0.9f ? navy : blue);
			s.Move(0, -half, 0);
			s.Bone("shin" + r);
			s.Limb(0, 0, 0, 0, -half + 1.6f, 0, 1.75f, 1.6f, (x, y, z) => x * k < -0.9f ? navy : blue);
			s.Move(0, -half, 0);
			s.Bone("foot" + r);
			s.Box(0, 0.75f, 0.7f, 3.4f, 1.5f, 4.8f, black, 0.7f);
			s.End(); s.End(); s.End();
			s.Pop();
		}
		s.Ball(0, 0.4f, 0, 4.3f, 1.9f, 3.1f, (x, y, z) => x * x < 0.3f ? navy : mid);

		// ---- torso
		s.Bone("torso");
		{
			var q = s;
			q.Move(0, 1.5f, 0); q.Bone("belly"); q.Move(0, -1.5f, 0);
			// shirt and belly, then the open waistcoat round it
			q.Ball(0, 2, 0.5f, 3.9f, 2.9f, 3.3f, (x, y, z) => shirt);
			q.Fill(0, 2.1f, 0, 4.7f, 2.2f, 4, (x, y, z) => {
				float w = y > 1.3f ? 4.5f - (y - 1.3f) * 0.9f : 4.5f, d = (y > 1 ? 3.3f - (y - 1) * 0.6f : 3.4f) + (z > 0 ? 0.4f : 0);
				if (x * x / (w * w) + z * z / (d * d) > 1) return false;
				return z < 0 || Math.Abs(x) > 1.1f + Math.Max(0, y) * 0.35f;
			}, (x, y, z) => {
				if (z > 0 && Math.Abs(x) < 1.9f + Math.Max(0, y) * 0.35f) return light; // the lapels
				if (y < -1.7f) return lining;
				if (z < 0 && Math.Abs(y + 0.9f) < 0.5f) return light;              // the strap behind
				if (z < 0 && Math.Abs(x) < 0.3f) return lining;                    // and the seam
				return vest;
			});
			q.Box(0, 1.2f, -3.3f, 1.5f, 1.5f, 0.8f, cuff); q.Box(0, 1.2f, -3.7f, 0.5f, 0.5f, 0.5f, black); // its buckle
			for (int i = 0; i < 2; i++) q.Ball(0, 1.2f + i * 1.5f, 3.75f - i * 0.35f, 0.5f, cuff);          // shirt buttons
			q.Drum(0, 4.5f, 0, 1, 2.8f, 2.4f, white);                                                       // the collar
			q.End(); q.Move(0, -1.5f, 0);
		}

		// ---- head
		s.Push(); s.Move(0, 4, 0); s.Turn(look, nod);
		s.Bone("head");
		{
			var q = s;
			q.Ball(0, 3.6f, 0, 3.9f, 3.7f, 3.8f, (x, y, z) => {
				if (y > 3.2f) return glow;
				return y > -0.8f ? skin : shade;
			});
			// the wreath of hair, from ear to ear behind
			q.Fill(0, 3.4f, -0.2f, 4.3f, 2.6f, 4, (x, y, z) => {
				float r = x * x / (4.3f * 4.3f) + z * z / 16 + y * y / 13;
				return r <= 1 && z < 0.4f + y * 0.1f && y < 1.7f - Math.Max(0, z + 1) * 0.3f;
			}, (x, y, z) => y < -1.6f ? deep : y < 0.6f && z < -1 && ((int)(Math.Abs(x) + 1.5f) & 1) == 0 ? beard : hair);
			for (int side = -1; side <= 1; side += 2) {
				q.Ball(side * 4.1f, 3.2f, 0.5f, 0.9f, 1.2f, 0.9f, (x, y, z) => x * side > 0.3f && Math.Abs(y) < 0.5f ? dim : ear);
				// whiskers down the jaw to the moustache
				q.Limb(side * 3.6f, 2.3f, 0.8f, side * 2.6f, 1, 2.4f, 0.9f, 1, beard);
				string r = side > 0 ? "R" : "L";
				q.Push(); q.Move(side * 1.6f, 4.1f, 3.5f); q.Bone("eye" + r); q.Box(0, 0, 0, 1, 1.5f, 1, black); q.End(); q.Pop();
				q.Push(); q.Move(side * 1.75f, 5.75f, 3.2f); q.Bone("brow" + r); q.Box(0, 0, 0, 1.5f, 0.5f, 1, hair); q.End(); q.Pop(); // raised in a friendly way
			}
			q.Push(); q.Move(0, 2, 3); q.Bone("moustache");
			for (int side = -1; side <= 1; side += 2) q.Limb(side * 0.5f, 0.2f, 0.6f, side * 2.3f, -0.4f, 0, 0.8f, 0.75f, hair);
			q.End(); q.Pop();
			q.Ball(0, 3.1f, 3.9f, 0.8f, 0.8f, 0.9f, s.At(7, 3));
		}
		s.End(); s.Pop();

		// ---- arms
		{
			var q = s;
			for (int side = -1; side <= 1; side += 2) {
				float ex = side > 0 ? 6.3f : -6.5f, ey = side > 0 ? 1.1f : 1.9f, ez = side > 0 ? 0.2f : -0.9f;
				float hx = side > 0 ? 7.2f : -4.7f, hy = side > 0 ? 1.7f + toss : 0.7f, hz = side > 0 ? 4.1f : 1.7f;
				string r = side > 0 ? "R" : "L";
				// each part is built in the axes of the torso, round its own joint
				At(4.1f * side, 3.3f, 0, "arm" + r);
				q.Ball(side * 4, 3.4f, 0, 1.7f, white);
				q.Limb(side * 4.1f, 3.3f, 0, ex, ey, ez, 1.5f, 1.55f, (x, y, z) => y < -0.9f ? fold : white);
				At(ex, ey, ez, "fore" + r);
				q.Limb(ex, ey, ez, ex + (hx - ex) * 0.6f, ey + (hy - ey) * 0.6f, ez + (hz - ez) * 0.6f, 1.55f, 1.4f, fold);
				float cx = ex + (hx - ex) * 0.7f, cy = ey + (hy - ey) * 0.7f, cz = ez + (hz - ez) * 0.7f;
				q.Ball(cx, cy, cz, 1.45f, cuff);
				At(cx, cy, cz, "hand" + r);
				if (side < 0) { q.Ball(hx, hy, hz, 1.3f, shade); q.Limb(hx, hy, hz, hx + 1, hy - 0.3f, hz + 1, 0.8f, 0.7f, shade); }
				else {
					// an open palm, thumb inwards
					q.Box(hx, hy, hz + 0.3f, 2.4f, 1.1f, 2.6f, shade, 0.5f);
					At(hx, hy + 0.2f, hz + 1.3f, "fingersR");
					q.Limb(hx, hy + 0.2f, hz + 1.3f, hx, hy + 0.7f, hz + 2, 0.7f, 0.6f, skin);
					Done();
					At(hx - 1, hy + 0.2f, hz, "thumbR");
					q.Limb(hx - 1, hy + 0.2f, hz, hx - 1.3f, hy + 1, hz + 0.6f, 0.65f, 0.6f, skin);
					Done();
					// a copper: there is no gold on his sheet
					At(hx, hy + 1, hz + 0.5f, "coin", true);
					q.Drum(hx, hy + 1, hz + 0.5f, 0.6f, 1.2f, 1.2f, (x, y, z) => x * x + z * z > 0.9f && x < z ? hair : x * x + z * z < 0.3f ? skin : copper);
					Done();
				}
				Done(); Done(); Done();
			}
			// a part with its joint at (x, y, z) of the torso, whose shapes are still placed from the torso
			void At(float x, float y, float z, string name, bool hidden = false) { q.Push(); q.Move(x, y, z); q.Bone(name, hidden); q.Move(-x, -y, -z); }
			void Done() { q.End(); q.Pop(); }
		}

		s.End(); // torso
		s.End(); // hips
	}
}
}
