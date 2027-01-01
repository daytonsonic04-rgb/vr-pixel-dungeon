// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original: a slow gape, once a second. 0.6 s with the lid a little open and the tip of the tongue over the rim, then 0.4 s with the lid, its bands
/// and the lock 1 px higher, the dark gap twice as wide and the tongue hanging 1 px lower. The box stands still.
/// Here: a hungry chest that pants. Each gape is a little different; the chest swells with it, the lock swings out late, and the tongue slides out and sags
/// link by link, then curls up as the lid sinks. At the third gape it smells its prey: it turns to one side with the mouth held wide, lifts the tongue and
/// licks along the front rim, under the lock and back; then it smacks the lid twice and pants on. The lid never shuts and the bottom never leaves the floor.
sealed class MimicIdle : Motion {
	public MimicIdle() { Length = 4; Frames = new[] { 3, 3, 3, 4, 4 }; Fps = 5; }

	/// Degrees the lid is further open than at rest.
	static readonly Curve gape = new Curve(0, 0, 0.18f, 0.5f, 0.5f, 11, 0.68f, 11, 1, 0.5f, 1.16f, 1, 1.46f, 9, 1.6f, 9, 1.86f, 2, 2.2f, 15, 2.82f, 16,
		3.14f, 2.5f, 3.28f, 11, 3.43f, 2, 3.58f, 9, 3.82f, 0.5f, 4, 0);
	/// The chest turns after its prey.
	static readonly Curve turn = new Curve(0, 0, 1.6f, 0, 1.85f, -2, 2.25f, 9, 2.6f, 8, 3.1f, -1.5f, 3.5f, 0, 4, 0);
	/// The tongue lifts for the lick, and goes along the rim: 1 is out to +x, -1 past the lock.
	static readonly Curve lift = new Curve(0, 0, 1.85f, 0, 2.15f, 1, 2.6f, 1, 2.95f, 0, 4, 0);
	static readonly Curve lick = new Curve(0, 0, 1.8f, 0, 2.15f, 0.8f, 2.58f, -1, 2.95f, 0.25f, 3.25f, 0, 4, 0);

	/// At the end of the lick the tip flicks up.
	static readonly Curve flick = new Curve(0, 0, 2.3f, 0, 2.55f, 4, 2.75f, -26, 2.9f, -8, 3.15f, 0, 4, 0);

	static float Late(Curve c, float t, float by) { t -= by; return c.At(t < 0 ? t + 4 : t); }

	public override void Pose(Poser p, float t) {
		float open = gape.At(t);
		p["body"].Squash(1 + (Late(gape, t, 0.06f) - 5) * 0.0032f);
		p["body"].Yaw += turn.At(t);
		p["lid"].Pitch -= MimicBody.Open + open;
		MimicBody.Alive(p, 1);
		// the lock lags behind the lid: out when the lid stops or falls
		p["lock"].Pitch -= 3 + (Late(gape, t, 0.14f) - open) * 1.6f + Wave.Of(t, Length, 3, 0.3f) * 2;

		Link(ref p["tongue1"], t, 0.04f, 0.25f, 0, 0, -3, 3);
		Link(ref p["tongue2"], t, 0.08f, 0.35f, 0, 1, -5, 9);
		Link(ref p["tongue3"], t, 0.12f, 0.4f, 1, 2, -8, 14);
		Link(ref p["tongue4"], t, 0.17f, 0.4f, -2, 4, -14, 18);
		Link(ref p["tongue5"], t, 0.23f, 0.55f, -9, 5, -16, 18);
		Link(ref p["tongue6"], t, 0.29f, 0.55f, -18, 7, -18, 16);
		p["tongue5"].Pitch += flick.At(t) * 0.7f; p["tongue6"].Pitch += Late(flick, t, 0.05f);
	}

	/// out: px it slides out with a gape; curl: degrees with the lid low (gone when it is open); sway, raise, side: degrees.
	static void Link(ref Joint j, float t, float late, float @out, float curl, float sway, float raise, float side) {
		float g = Late(gape, t, late) / 11, up = Late(lift, t, late);
		j.Move(0, 0, g * @out);
		j.Turn(Wave.Of(t - late * 1.5f, 4, 3) * sway * (1 - up) + Late(lick, t, late) * side, curl * (1 - g) * (1 - up) + raise * up);
	}
}
}
