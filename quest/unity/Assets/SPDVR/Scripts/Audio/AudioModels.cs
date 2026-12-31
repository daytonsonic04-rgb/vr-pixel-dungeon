// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Audio {

/// Decides which of a fixed number of voices plays a sound. Pure logic.
public sealed class VoiceAllocator {
	struct Voice { public string Asset; public float Start, End, Volume; public bool Ambient; }

	/// So many of the same sound at once; more only adds loudness, for example when a bomb hits ten rats.
	public const int PerSound = 4;
	/// The same sound started this shortly after the last one is the same event to the ear.
	public const float Together = 0.02f;
	const int StartsTogether = 2;

	readonly Voice[] voices;
	public VoiceAllocator(int count) { voices = new Voice[count]; }
	public int Count => voices.Length;

	public int Playing(float now) {
		int n = 0;
		for (int i = 0; i < voices.Length; i++) if (voices[i].End > now) n++;
		return n;
	}

	/// The voice to use, which may have to be cut off, or -1 to leave the sound out.
	public int Take(string asset, float now, float length, float volume, bool ambient = false) {
		int free = -1, same = 0, together = 0, oldestSame = -1, weakest = -1;
		for (int i = 0; i < voices.Length; i++) {
			var v = voices[i];
			if (v.End <= now) { if (free < 0) free = i; continue; }
			if (v.Asset == asset) {
				same++;
				if (now - v.Start < Together) together++;
				if (oldestSame < 0 || v.Start < voices[oldestSame].Start) oldestSame = i;
			}
			if (weakest < 0 || Worth(v, now) < Worth(voices[weakest], now)) weakest = i;
		}
		if (together >= StartsTogether) return -1;
		int take = same >= PerSound ? oldestSame : free >= 0 ? free : weakest;
		if (ambient && (take != free || free < 0)) return -1; // ambience never displaces anything
		voices[take] = new Voice { Asset = asset, Start = now, End = now + length, Volume = volume, Ambient = ambient };
		return take;
	}

	/// What would be lost by cutting it off: loud sounds with much still to come.
	static float Worth(in Voice v, float now) {
		float total = v.End - v.Start, left = total > 0 ? (v.End - now) / total : 0;
		return (v.Ambient ? 0 : 1) + v.Volume * left;
	}

	public void Clear() { for (int i = 0; i < voices.Length; i++) voices[i] = default; }
}

/// What the music should be doing, following the orders of the game. The game itself does the fades, the order of the
/// tracks and the tense music (as many volume and play orders), so this only has to follow exactly. Pure logic.
public sealed class MusicModel {
	/// Steps in volume are spread over about this long, so that a fade in 60 steps a second has no steps.
	const float Slew = 0.06f;
	const float StopFade = 0.08f;

	public string Asset { get; private set; } = "";
	public bool Loop { get; private set; }
	public bool Paused { get; private set; }
	public float Target { get; private set; }
	/// What the source must be set to now.
	public float Volume { get; private set; }
	/// How long the track has been running, whether or not it could be loaded in time.
	public float Elapsed { get; private set; }
	/// Counts up when a track must start from its beginning.
	public int Start { get; private set; }
	public bool Stopping { get; private set; }

	public void Apply(Net.MusicCue c, bool stillPlaying) {
		switch (c.Op) {
			case Net.MusicOp.Play:
				// after a reconnection the game names the track that is already playing: let it play on
				bool same = !Stopping && c.Asset == Asset && stillPlaying;
				Asset = c.Asset ?? ""; Loop = c.Loop; Target = c.Volume; Paused = false; Stopping = false;
				if (!same) { Start++; Elapsed = 0; Volume = Target; }
				break;
			case Net.MusicOp.Stop: Stopping = Asset != ""; break;
			case Net.MusicOp.Pause: Paused = true; break;
			case Net.MusicOp.Resume: Paused = false; Target = c.Volume; Loop = c.Loop; break;
			case Net.MusicOp.Volume: Target = c.Volume; Loop = c.Loop; break;
		}
	}

	public void Update(float dt) {
		if (Stopping) {
			Volume -= dt / StopFade * (Target > 0.05f ? Target : 0.05f);
			if (Volume <= 0) { Volume = 0; Asset = ""; Stopping = false; }
			return;
		}
		if (!Paused) Elapsed += dt;
		float k = dt / Slew;
		Volume += (Target - Volume) * (k > 1 ? 1 : k);
		if (Target == 0 && Volume < 0.003f) Volume = 0;
	}

	/// The tracks likely to follow: those of the same region, so that a boss's music starts at once.
	public static void Siblings(string asset, System.Collections.Generic.List<string> into) {
		into.Clear();
		int slash = asset.LastIndexOf('/') + 1, bar = asset.IndexOf('_', slash);
		if (bar < 0) return;
		foreach (var m in SoundList.Music)
			if (m != asset && string.CompareOrdinal(m, 0, asset, 0, bar + 1) == 0) into.Add(m);
	}
}
}
