// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;
using UnityEngine.Networking;

namespace SPDVR.Audio {

/// Loads the game's audio files in the background and keeps them. Nothing here ever waits for a file.
public sealed class AudioBank : IDisposable {
	sealed class Job { public string Path; public bool Music; public UnityWebRequest Web; }

	const int Parallel = 3;
	readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
	readonly HashSet<string> failed = new HashSet<string>();
	readonly List<Job> waiting = new List<Job>(), running = new List<Job>();

	public int Pending => waiting.Count + running.Count;
	public int Loaded => clips.Count;
	public int Failed => failed.Count;

	/// The clip, or null while it is loading or when it does not exist.
	public AudioClip Get(string path) => clips.TryGetValue(path, out var c) ? c : null;
	public bool HasFailed(string path) => failed.Contains(path);

	public void Request(string path, bool music, bool urgent) {
		if (string.IsNullOrEmpty(path) || clips.ContainsKey(path) || failed.Contains(path)) return;
		for (int i = 0; i < running.Count; i++) if (running[i].Path == path) return;
		for (int i = 0; i < waiting.Count; i++) {
			if (waiting[i].Path != path) continue;
			if (urgent && i > 0) { var j = waiting[i]; waiting.RemoveAt(i); waiting.Insert(0, j); }
			return;
		}
		var job = new Job { Path = path, Music = music };
		if (urgent) waiting.Insert(0, job); else waiting.Add(job);
	}

	public void Update() {
		// at most one clip is unpacked per frame
		for (int i = 0; i < running.Count; i++) {
			var j = running[i];
			if (!j.Web.isDone) continue;
			running.RemoveAt(i);
			Finish(j);
			break;
		}
		while (running.Count < Parallel && waiting.Count > 0) {
			var j = waiting[0];
			waiting.RemoveAt(0);
			j.Web = UnityWebRequestMultimedia.GetAudioClip(AssetSource.Uri(j.Path), j.Path.EndsWith(".ogg") ? AudioType.OGGVORBIS : AudioType.MPEG);
			// Music stays as the file it is (up to 1 MB, but 30 MB unpacked) and is decoded while it plays. Not "compressed": that
			// decodes the whole track in GetContent, on the main thread, 0.05 to 0.3 s on a Mac, four tracks when a region begins.
			if (j.Music) ((DownloadHandlerAudioClip)j.Web.downloadHandler).streamAudio = true;
			j.Web.SendWebRequest();
			running.Add(j);
		}
	}

	void Finish(Job j) {
		AudioClip c = null;
		string why = j.Web.error;
		if (j.Web.result == UnityWebRequest.Result.Success) {
			try { c = DownloadHandlerAudioClip.GetContent(j.Web); } catch (Exception e) { why = e.Message; }
		}
		if (c != null && c.length > 0) { c.name = j.Path; clips[j.Path] = c; }
		else { failed.Add(j.Path); Debug.LogWarning("Audio not loaded: " + j.Path + ": " + why); }
		j.Web.Dispose();
	}

	/// Frees a track that will not be needed soon.
	public void Drop(string path) {
		if (!clips.TryGetValue(path, out var c)) return;
		clips.Remove(path);
		Destroy(c);
	}

	static void Destroy(UnityEngine.Object o) { if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }

	public void Dispose() {
		foreach (var j in running) j.Web.Dispose();
		foreach (var c in clips.Values) Destroy(c);
		running.Clear(); waiting.Clear(); clips.Clear();
	}
}
}
