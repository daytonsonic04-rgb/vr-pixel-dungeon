// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Fx {

/// How 2D movement is read. The game draws height and depth on the same axis: a flame that "rises" and a gas cloud that
/// drifts north both move up the screen. In 3D they must differ.
public enum MotionStyle : byte {
	Unknown,
	Vertical,   // screen y is height: flames, blood, sparks, anything with gravity or lift
	Planar,     // screen y is depth: things that slide over the floor or gather towards a point
	Projectile  // a thrown or shot thing: planar, with an arc added
}

/// Where the ground point of a visual comes from.
public enum FxAnchor : byte {
	Ground,     // the point of the floor where it appeared
	Body,       // a character: x around the body, y up the body
	Wall,       // the face of a wall
	Front       // the hero in first person: a fixed point in front of the eyes, for text and icons
}

/// What Fx remembers about one visual between ticks. Pooled; lives in VisualState.View.
public sealed class FxTrack {
	public FxIdentity Id;
	public uint Seed;
	public FxAnchor Anchor;
	public MotionStyle Style;
	public int Owner;

	// 2D history
	public float SpawnX, SpawnY, Vx, Vy, Ax, Ay, AngularSpeed, Age;
	float lastX, lastY, lastW, lastAlpha, lastAngle, since;
	public int Samples;

	// placement, set when it appears
	public float GroundX, GroundY;   // px on the floor plane below the spawn point
	public float Base;               // cells above the floor at the spawn point
	public float Cos, Sin;           // turns the 2D sideways movement into a random horizontal direction
	public bool OverPit;
	public bool Trail;               // part of a magic bolt
	public Vector3 WallOut;          // unit vector out of the wall
	public Vector3 Fixed;            // Front: the point in front of the eyes
	public float PathLength;         // Projectile: expected length in cells
	public Vector2 PathDir;          // Projectile: unit direction in px space
	public bool FromHero;

	const float SettleTime = 0.12f;  // a visual that has not changed for this long is standing still

	public void Begin(VisualState v, FxIdentity id, uint seed) {
		Id = id; Seed = seed;
		Anchor = FxAnchor.Ground; Style = MotionStyle.Unknown; Owner = -1;
		SpawnX = lastX = v.X; SpawnY = lastY = v.Y;
		lastW = v.W; lastAlpha = (v.Mul & 255) / 255f; lastAngle = v.Angle;
		Vx = Vy = Ax = Ay = AngularSpeed = Age = since = 0;
		Samples = 0;
		GroundX = v.X; GroundY = v.Y; Base = 0;
		float a = FxMath.Hash(seed, 1) * 6.2831853f;
		Cos = Mathf.Cos(a); Sin = Mathf.Sin(a);
		OverPit = Trail = FromHero = false;
		PathLength = 0;
	}

	/// Takes the state of a new tick. Returns true when the game has reused the object for a new particle, which must be
	/// placed afresh. (The game recycles dead particles, and their ids may stay the same.)
	public bool Advance(VisualState v, float dt) {
		since += dt; Age += dt;
		float alpha = (v.Mul & 255) / 255f;
		bool moved = v.X != lastX || v.Y != lastY;
		if (!moved && v.W == lastW && alpha == lastAlpha && v.Angle == lastAngle && since < SettleTime) return false;
		if (since <= 1e-5f) return false;

		float dx = v.X - lastX, dy = v.Y - lastY;
		if (Id.Kind == FxKind.Pixel || Id.Kind == FxKind.Speck) {
			float grown = v.W - lastW, lit = alpha - lastAlpha;
			float slack = Samples == 0 ? 3 + 140 * since : 3;
			float rx = dx - Vx * since, ry = dy - Vy * since;
			float miss = Mathf.Sqrt(rx * rx + ry * ry);
			if (miss > slack + 8 || miss > slack && (Mathf.Abs(grown) > 1 || Mathf.Abs(lit) > 0.3f) || lastW < 1 && v.W > 2.5f) return true;
		}

		float vx = dx / since, vy = dy / since;
		if (Samples > 0) { Ax = (vx - Vx) / since; Ay = (vy - Vy) / since; }
		Vx = vx; Vy = vy;
		float turn = v.Angle - lastAngle;
		turn -= 360 * Mathf.Round(turn / 360);
		AngularSpeed = turn / since;
		Samples++;
		lastX = v.X; lastY = v.Y; lastW = v.W; lastAlpha = alpha; lastAngle = v.Angle;
		since = 0;
		return false;
	}

	/// Reads speed and acceleration (px, seconds, y down) of a particle.
	public static MotionStyle Classify(float vx, float vy, float ax, float ay) {
		if (Mathf.Abs(ay) > 15 && Mathf.Abs(ay) >= 0.8f * Mathf.Abs(ax)) return MotionStyle.Vertical; // gravity or lift
		if (Mathf.Abs(vx) < 3 && Mathf.Abs(vy) < 3) return MotionStyle.Vertical;                      // as good as still
		if (vy < 0 && Mathf.Abs(vx) <= 0.6f * -vy) return MotionStyle.Vertical;                       // steadily up
		if (vy > 0 && Mathf.Abs(vx) <= 0.3f * vy) return MotionStyle.Vertical;                        // steadily down: snow
		return MotionStyle.Planar;
	}
}
}
