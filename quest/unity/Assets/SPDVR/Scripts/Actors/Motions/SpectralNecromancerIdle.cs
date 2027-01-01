// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 9 s, a shadow that does not stir; twice its face with the white eyes slides a pixel to the side for a second and back: it turns its head.
/// Here (4.5 s): it has no weight and no breath. It hovers slowly up and down and drifts from side to side, the skirt trails late behind, and a wave runs round
/// the seven rags like smoke. At 1.5 s the eyes slide to the side, the head glides after them, evenly and with a slight tilt, stands dead still with narrowed
/// eyes while the cloth drifts on below, and glides back; the tip of the hood comes late each time.
/// Parts and what they do: see SpectralNecromancerBody in Solids/Necromancer.cs. The arms stay hidden. All of it goes on under the cast (Calm = 1), so stay moderate.
sealed class SpectralNecromancerIdle : Motion {
	public SpectralNecromancerIdle() { Length = 4.5f; Frames = new[] { 0, 0, 1, 0 }; Fps = 0.89f; }
	static readonly string[] rags = { "rag1", "rag2", "rag3", "rag4", "rag5", "rag6", "rag7" };
	/// 0..1: how far the head is turned; the eyes go first.
	static readonly Curve turn = new Curve(1.55f, 0, 2.15f, 1, 2.95f, 1, 3.7f, 0), look = new Curve(1.4f, 0, 1.7f, 1, 2.85f, 1, 3.2f, 0),
		narrow = new Curve(1.95f, 0, 2.2f, 1, 2.9f, 1, 3.2f, 0);

	public override void Pose(Poser p, float t) {
		float hover = Wave.Of(t, Length, 1, -0.2f), sway = Wave.Of(t, Length, 1, 0.07f), nod = Wave.Of(t, Length, 1, 0.4f);
		ref var torso = ref p["torso"];
		torso.Move(sway * 0.7f, 0.95f + hover * 0.55f, nod * 0.25f);
		torso.Turn(0, nod * 1.5f, sway * 3);

		// hangs from the waist: straightens what the torso leans, and is dragged behind the drift and the rise
		float drag = Wave.Of(t, Length, 1, 0.07f + 0.25f - 0.1f);
		p["skirt"].Turn(Wave.Of(t, Length, 1, -0.15f) * 4, 2 + Wave.Of(t, Length, 1, 0.25f) * 3, -sway * 2.5f + drag * 7);
		p["skirt"].Size(1, 1 + Wave.Of(t, Length, 1, -0.05f) * 0.03f, 1);
		for (int i = 0; i < 7; i++) {
			float at = -i / 7f;
			ref var rag = ref p[rags[i]];
			rag.Turn(Wave.Of(t, Length, 2, at - 0.25f) * 6, -8 + Wave.Of(t, Length, 2, at) * 11);
			rag.Size(1, 1 + Wave.Of(t, Length, 2, at - 0.2f) * 0.13f, 1);
		}

		float swell = 1.02f + Wave.Of(t, Length, 2, 0.1f) * 0.02f;
		p["chest"].Size(swell, 1, swell);
		p["chest"].Turn(Wave.Of(t, Length, 1, -0.1f) * 2, 0, drag * 1.2f);
		p["collar"].Move(0, 0.1f + Wave.Of(t, Length, 2, 0.02f) * 0.15f, 0);

		// the head keeps level in the drift, as if it hung on a thread of its own
		float head = turn.At(t), late = turn.At(t - 0.22f) - head;
		p["head"].Turn(head * 14, -nod * 1.2f + head * 2, -sway * 2.2f + head * 6);
		p["head"].Move((-0.78f - sway) * 0.7f * head, 0, 0); // while it stares it stays on its spot, and the body drifts on under it
		p["tip"].Turn(late * 30, 6 + Wave.Of(t, Length, 1, 0.05f) * 6 + late * 8);
		float shut = 1 - narrow.At(t) * 0.5f, slide = look.At(t) * 0.4f;
		p["eyeR"].Move(slide, 0, slide * 0.3f); p["eyeL"].Move(slide, 0, slide * 0.6f); // the face bulges in the middle
		p["eyeR"].Size(1, shut, 1); p["eyeL"].Size(1, shut, 1);
	}
}
}
