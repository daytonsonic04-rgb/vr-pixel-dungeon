// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using SPDVR.App;
using SPDVR.Fx;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Audio {

/// Options of the audio area; get the shared object with GameContext.Get<AudioSettingsVr>(). The volumes of music and
/// sound are options of the game itself and already part of what it sends.
[Serializable]
public sealed class AudioSettingsVr {
	/// Quiet dripping and crackling from water and fire that can be seen. 0 off.
	public float Ambience = 0.5f;
}

/// Plays the game's sounds and music with the game's own files.
public sealed class AudioSystem : GameSystem {
	public override int Order => 500;

	const int Voices = 24;
	public readonly AudioSettingsVr Settings = new AudioSettingsVr();
	public readonly MusicModel Music = new MusicModel();
	readonly VoiceAllocator allocator = new VoiceAllocator(Voices);
	readonly AudioSource[] voices = new AudioSource[Voices];
	readonly List<SoundCue> late = new List<SoundCue>();   // cues whose file is not there yet
	readonly List<float> lateSince = new List<float>();
	readonly List<string> siblings = new List<string>();
	AudioBank bank;
	AudioSource music;
	Transform root;
	IWorldSpace world;
	IRig rig;
	Ambience ambience;
	int musicStarted;
	string prefetchedFor = "";
	float now;

	/// For tests and tools.
	public AudioBank Bank => bank;
	public int PlayingVoices => allocator.Playing(now);
	public AudioSource MusicSource => music;

	public override void Init() {
		bank = new AudioBank();
		root = new GameObject("Audio").transform;
		root.SetParent(Ctx.Scene, false);
		for (int i = 0; i < Voices; i++) voices[i] = Source("Voice " + i, 128);
		music = Source("Music", 0);
		music.ignoreListenerPause = false;
		ambience = new Ambience();
		Ctx.Provide(Settings);
		foreach (var s in SoundList.Sounds) bank.Request(s, false, false);
		State.SoundPlayed.Add(OnSound);
		State.MusicCommand.Add(OnMusic);
		State.Reset.Add(OnReset);
	}

	public override void Start() { world = Ctx.Get<IWorldSpace>(); rig = Ctx.Get<IRig>(); }

	AudioSource Source(string name, int priority) {
		var o = new GameObject(name);
		o.transform.SetParent(root, false);
		var s = o.AddComponent<AudioSource>();
		s.playOnAwake = false;
		s.priority = priority;
		s.dopplerLevel = 0; // walking and teleporting must not bend the pitch
		s.reverbZoneMix = 0;
		s.spatialBlend = 0;
		return s;
	}

	void OnReset() { late.Clear(); lateSince.Clear(); ambience.Reset(); }

	void OnMusic(MusicCue c) {
		Music.Apply(c, music.isPlaying || Music.Paused || Music.Elapsed < 1);
		if (c.Op == MusicOp.Play) bank.Request(c.Asset, true, true);
	}

	void OnSound(SoundCue c) {
		ambience.Heard(c.Volume);
		if (!Play(c, false)) {
			if (bank.HasFailed(c.Asset)) return;
			bank.Request(c.Asset, false, true);
			late.Add(c); lateSince.Add(now);
		}
	}

	bool Play(in SoundCue c, bool ambient) {
		var clip = bank.Get(c.Asset);
		if (clip == null) return false;
		float pitch = Mathf.Clamp(c.Pitch, 0.1f, 3);
		int i = allocator.Take(c.Asset, now, clip.length / pitch, c.Volume, ambient);
		if (i < 0) return true;
		var s = voices[i];
		s.Stop();
		s.clip = clip;
		s.pitch = pitch;
		s.volume = Mathf.Clamp01(c.Volume);
		bool placed = c.Cell >= 0 && State.Level != null && State.Level.Valid(c.Cell) && world != null;
		if (placed) {
			Vector3 at = Coords.CellCentre(c.Cell, State.Level.Width, 0.4f);
			s.transform.position = world.Root.TransformPoint(at);
			s.spatialBlend = 1;
			s.panStereo = 0;
			s.rolloffMode = AudioRolloffMode.Logarithmic;
			// at full strength within three cells and still clear at the edge of sight: the original has no distance at all
			s.minDistance = Mathf.Max(world.CellSize * (ambient ? 1.2f : 3), ambient ? 0.3f : 1.2f);
			s.maxDistance = s.minDistance * 40;
		} else {
			s.spatialBlend = 0;
			s.panStereo = Mathf.Clamp(c.Pan, -1, 1);
		}
		s.Play();
		return true;
	}

	public override void Update(float dt) {
		now += dt;
		bank.Update();
		for (int i = late.Count - 1; i >= 0; i--) {
			// a sound that comes much too late would only confuse
			if (Play(late[i], false) || now - lateSince[i] > 0.4f) { late.RemoveAt(i); lateSince.RemoveAt(i); }
		}
		UpdateMusic(dt);
		if (Settings.Ambience > 0 && State.Scene.WorldVisible && State.Level != null && rig != null && rig.Camera != null) {
			Vector3 head = world.Root.InverseTransformPoint(rig.Camera.transform.position);
			if (world.Mode == ViewMode.Diorama && State.Hero != null) head = FxPlacer.Middle(State.Hero);
			if (ambience.Update(dt, State.Level, State.Visuals, head, Settings.Ambience, out var cue)) Play(cue, true);
		}
	}

	bool held; // paused by the game, perhaps before its first note
	void UpdateMusic(float dt) {
		Music.Update(dt);
		if (Music.Asset == "") {
			if (music.isPlaying || music.clip != null) { music.Stop(); music.clip = null; }
			musicStarted = Music.Start;
			return;
		}
		music.volume = Mathf.Clamp01(Music.Volume);
		music.loop = Music.Loop;
		if (musicStarted != Music.Start) {
			var clip = bank.Get(Music.Asset);
			if (clip == null) { if (music.isPlaying) music.Stop(); return; }
			musicStarted = Music.Start;
			music.Stop();
			music.clip = clip;
			float at = Music.Elapsed;
			if (at < 0.25f) at = 0; // as good as in time: do not cut off the first note
			if (Music.Loop) at %= clip.length;
			if (at >= clip.length) return; // it would be over by now
			music.time = at;
			music.Play();
			held = Music.Paused;
			if (held) music.Pause();
			Prefetch();
		} else if (Music.Paused) { if (music.isPlaying) { music.Pause(); held = true; } }
		else if (held) { held = false; music.UnPause(); }
	}

	void Prefetch() {
		if (prefetchedFor == Music.Asset) return;
		prefetchedFor = Music.Asset;
		MusicModel.Siblings(Music.Asset, siblings);
		foreach (var s in siblings) bank.Request(s, true, false);
		foreach (var m in SoundList.Music) if (m != Music.Asset && !siblings.Contains(m)) bank.Drop(m);
	}

	public override void Dispose() {
		State.SoundPlayed.Remove(OnSound);
		State.MusicCommand.Remove(OnMusic);
		State.Reset.Remove(OnReset);
		bank.Dispose();
		if (root != null) UnityEngine.Object.Destroy(root.gameObject);
	}
}

/// Now and then a drip from water or a crackle from fire that is in view. Only what the player can see makes a noise,
/// so it never gives anything away. Pure logic; the caller plays the cue.
public sealed class Ambience {
	const string Water = "sounds/water.mp3", Fire = "sounds/burning.mp3";
	const float Reach = 6;
	readonly float[] recent = new float[16];
	int heard;
	float nextWater = 4, nextFire = 1.5f;
	uint seed = 1;

	public void Reset() { nextWater = 4; nextFire = 1.5f; }

	/// Volumes of the game's sounds, which tell how loud the player wants them (0 heard so far: silence).
	public void Heard(float volume) { recent[heard++ & 15] = volume; }
	float Loudness { get { float m = 0; for (int i = 0; i < recent.Length; i++) m = Mathf.Max(m, recent[i]); return Mathf.Min(m, 1); } }

	float Random() => FxMath.Hash(seed++, 77);

	public bool Update(float dt, LevelState level, List<VisualState> visuals, Vector3 ear, float strength, out SoundCue cue) {
		cue = default;
		nextWater -= dt; nextFire -= dt;
		if (nextFire <= 0) {
			nextFire = 2.2f + 2.5f * Random();
			int cell = FindFire(level, visuals, ear);
			if (cell >= 0) { cue = Make(Fire, cell, 0.16f * strength, 0.7f + 0.25f * Random()); return cue.Volume > 0.005f; }
		}
		if (nextWater <= 0) {
			nextWater = 4 + 7 * Random();
			int cell = FindWater(level, ear);
			if (cell >= 0) { cue = Make(Water, cell, 0.13f * strength, 1.25f + 0.5f * Random()); return cue.Volume > 0.005f; }
		}
		return false;
	}

	SoundCue Make(string asset, int cell, float volume, float pitch) =>
		new SoundCue { Asset = asset, Cell = cell, Volume = volume * Loudness, Pitch = pitch };

	/// Tries a few random places instead of looking at every cell.
	int FindWater(LevelState level, Vector3 ear) {
		for (int i = 0; i < 12; i++) {
			int x = Mathf.FloorToInt(ear.x + (Random() * 2 - 1) * Reach), y = Mathf.FloorToInt(-ear.z + (Random() * 2 - 1) * Reach);
			if (!level.Inside(x, y)) continue;
			int c = level.Cell(x, y);
			if (level.Visible(c) && (level.Flags[c] & CellFlags.Water) != 0) return c;
		}
		return -1;
	}

	static int FindFire(LevelState level, List<VisualState> visuals, Vector3 ear) {
		int best = -1;
		float bestD = Reach * Reach;
		for (int i = 0; i < visuals.Count; i++) {
			if (!(visuals[i].View is FxTrack t) || t.Id.Kind != FxKind.Halo || t.Owner >= 0) continue; // wall torches
			var p = new Vector3(t.GroundX * FxPlacer.Px, ear.y, -t.GroundY * FxPlacer.Px);
			int c = Coords.LocalToCell(p, level);
			float d = (p - ear).sqrMagnitude;
			if (c >= 0 && d < bestD && level.Visible(c)) { bestD = d; best = c; }
		}
		return best;
	}
}
}
