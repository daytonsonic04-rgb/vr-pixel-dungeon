// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Half asleep and bitterly cold. It rises slowly with a long breath in, turning a little to one side; at the top the heavy eyes close, and it sinks
/// and bows with a sigh: the mouth opens a little and a cloud of cold rolls out. Then the eyes drag open again.
/// The icicles are stiff pendulums: they keep the direction that the ball had a moment ago, spread when it sinks and close when it rises.
/// Their lengths grow and melt in a wave that runs round the beard, as in the original. Splinters circle it on a tilted path, low in front of the
/// face and high behind; snow sinks round it, turning, and is gone before the floor. Ice: p.Time.
sealed class VaultBossFrostIdle : Motion {
	public VaultBossFrostIdle() { Length = 4.0f; Frames = new[] { 0, 1, 2, 3 }; Fps = 10; }

	static readonly string[] ice = { "ice0", "ice1", "ice2", "ice3", "ice4", "ice5", "ice6", "ice7", "ice8", "ice9", "ice10", "ice11", "ice12", "ice13" };
	static readonly string[] inner = { "in0", "in1", "in2", "in3", "in4", "in5", "in6" };
	static readonly string[] shard = { "shard0", "shard1", "shard2", "shard3", "shard4", "shard5" };
	static readonly string[] flake = { "flake0", "flake1", "flake2", "flake3" };
	/// So far round from their places, to leave the face free.
	static readonly float[] aside = { 32, 12, -12, -32 };
	/// How much longer than the middle length the icicles are as built (VaultBossElementalBody.Lick in the first frame), by number % 4.
	static readonly float[] lick = { -1.4f, 0.3f, 2, 0.3f };

	static readonly Curve height = new Curve(0, 1.8f, 0.6f, 1.5f, 1.95f, 4.0f, 2.2f, 3.9f, 3.45f, 1.1f, 4, 1.8f);
	static readonly Curve bow = new Curve(0, -2, 0.6f, 0.5f, 1.9f, -7, 2.2f, -6, 3.0f, 10, 3.3f, 9, 4, -2);
	static readonly Curve swell = new Curve(0, 0.99f, 0.6f, 0.98f, 1.95f, 1.05f, 2.2f, 1.045f, 3.1f, 0.965f, 4, 0.99f);
	static readonly Curve lids = new Curve(0, 1.5f, 0.8f, 1.45f, 1.6f, 0.9f, 2.1f, 0.3f, 3.1f, 0.3f, 3.5f, 0.7f, 4, 1.5f);
	static readonly Curve mouth = new Curve(2.1f, 0, 2.5f, 0.8f, 2.8f, 0.75f, 3.3f, 0);
	static readonly string[] puff = { "breath2", "breath1", "breath3", "breath0", "breath4" };
	static readonly Curve cloud = new Curve(0, 0, 0.3f, 0.5f, 0.6f, 0.55f, 1.25f, 0), cloudOut = new Curve(0, -2.5f, 0.3f, 2, 1.25f, 7);

	float Back(float t, float late) { t -= late; return t < 0 ? t + Length : t; }
	float Yaw(float t) => Wave.Of(t, Length, 1, 0.05f) * 9;
	float Roll(float t) => Wave.Of(t, Length, 1, 0.3f) * 4;

	public override void Pose(Poser p, float t) {
		float yaw = Yaw(t), roll = Roll(t), pitch = bow.At(t);
		ref var ball = ref p["ball"];
		ball.Move(Wave.Of(t, Length, 1, 0.3f) * 0.6f, height.At(t), 0);
		ball.Turn(yaw, pitch, roll);
		ball.Squash(swell.At(t)); ball.Size(1 + (swell.At(t) - 1) * 0.5f);

		float lid = lids.At(t);
		p["eyeR"].Move(0, (1 - lid) * 0.5f, 0.3f); p["eyeR"].Size(1, lid, 1); // the lower edge stays
		lid = lids.At(Back(t, 0.06f));
		p["eyeL"].Move(0, (1 - lid) * 0.5f, 0.3f); p["eyeL"].Size(1, lid, 1); // the lower edge stays
		p["maw"].Show = mouth.At(t);
		for (int i = 0; i < 5; i++) { // small clouds, one after another, that roll out, spread and sink
			float k = t - 2.2f - i * 0.11f; if (k <= 0) continue;
			ref var b = ref p[puff[i]];
			b.Show = cloud.At(k) * (1 - i * 0.07f); b.Move(0, 0.3f - 3 * k * k + i % 2 * 0.6f, cloudOut.At(k));
			b.Turn(0, 0, 50 * k * (i % 2 * 2 - 1)); b.Size(1.15f, 1, 0.55f);
		}

		float time = p.Time + p.Seed * 20;
		for (int i = 0; i < 14; i++) {
			bool front = i < 3 || i > 10;
			float middle = front ? 3.5f : 5, built = middle + lick[i % 4];
			Hang(p, ice[i], (i + 0.5f) * 360 / 14, t, 0.3f + i % 3 * 0.05f, 1.6f);
			p[ice[i]].Size(1, (middle + 0.3f + 1.7f * Wave.Free(time, 0.5f, -i * 3 / 14f)) / built, 1);
		}
		for (int i = 0; i < 7; i++) {
			Hang(p, inner[i], i * 360 / 7f, t, 0.4f + i % 2 * 0.06f, 1.2f);
			p[inner[i]].Size(1, (4 + 1.4f * Wave.Free(time, 0.4f, -i * 2 / 7f)) / (4 + lick[((i + 1) * 3) % 4]), 1);
		}
		Hang(p, "drip", 0, t, 0.5f, 1.2f);
		p["drip"].Size(1, 1.05f + 0.3f * Wave.Free(time, 0.35f), 1);

		for (int i = 0; i < 6; i++) {
			float w = time * 22 % 360, a = i * 60 + 30 + w;
			ref var s = ref p[shard[i]];
			s.Show = 0.85f;
			// along a circle, in the axes of its place; the path leans: low in front
			s.Move(Sculptor.Sin(w) * 13, -i % 3 * 3 + 3 - 5.5f * Sculptor.Cos(a) + 1.2f * Wave.Free(time, 0.31f + i * 0.03f, i * 0.37f), Sculptor.Cos(w) * 13 - 12.5f);
			s.Turn(w, 12 * Wave.Free(time, 0.23f, i * 0.21f), 14 * Wave.Free(time, 0.27f, i * 0.43f));
		}
		for (int i = 0; i < 4; i++) {
			float k = time / 4.4f + i * 0.29f; k -= (float)System.Math.Floor(k);
			ref var s = ref p[flake[i]];
			float show = System.Math.Min(k / 0.15f, (1 - k) / 0.35f); s.Show = show > 1 ? 0.8f : 0.8f * show;
			float w = aside[i] + 8 * Wave.Free(time, 0.4f, i * 0.3f);
			s.Move(Sculptor.Sin(w) * 15.5f, 5 - 17 * k, Sculptor.Cos(w) * 15.5f - 11.5f);
			s.Turn(time * 70 % 360, 0, time * 45 % 360);
		}
	}

	/// An icicle at this angle round the ball hangs the way the ball stood a moment ago.
	void Hang(Poser p, string name, float angle, float t, float late, float much) {
		float b = Back(t, late), sin = Sculptor.Sin(angle), cos = Sculptor.Cos(angle);
		float yaw = Yaw(b) - Yaw(t), roll = Roll(b) - Roll(t), pitch = bow.At(b) - bow.At(t), rise = height.At(t) - height.At(b);
		float inwards = (roll * sin + pitch * cos + rise * 7) * much - 3;
		if (inwards > 0) inwards *= 5 / (5 + inwards); // the ball is in the way
		p[name].Turn(0, inwards, (roll * cos - pitch * sin - yaw) * much);
	}
}
}
