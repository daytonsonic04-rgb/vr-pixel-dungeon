// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.IO;
using UnityEngine;

namespace SPDVR.Net {

/// Reads the original game's assets by the paths the game uses, such as "sprites/rat.png". On Android they are inside
/// the APK (the host library puts them there); elsewhere they come from core/src/main/assets of the checkout.
public static class AssetSource {
	static string root;

	/// The checkout: $SPDVR_REPO, or the first parent folder of the project or player that holds the assets.
	public static string RepoRoot {
		get {
			if (root != null) return root;
			string env = Environment.GetEnvironmentVariable("SPDVR_REPO");
			if (!string.IsNullOrEmpty(env)) return root = env;
			var d = new DirectoryInfo(Application.dataPath);
			while (d != null) {
				if (Directory.Exists(Path.Combine(d.FullName, "core/src/main/assets"))) return root = d.FullName;
				d = d.Parent;
			}
			return root = "";
		}
	}

	/// URI for UnityWebRequest, for example to stream music.
	public static string Uri(string path) {
#if UNITY_ANDROID && !UNITY_EDITOR
		return Application.streamingAssetsPath + "/" + path;
#else
		return new System.Uri(Path.Combine(RepoRoot, "core/src/main/assets", path)).AbsoluteUri;
#endif
	}

	/// The whole file, or null when it does not exist. Blocks; main thread only on Android.
	public static byte[] Read(string path) {
#if UNITY_ANDROID && !UNITY_EDITOR
		return ReadApk(path);
#else
		string file = Path.Combine(RepoRoot, "core/src/main/assets", path);
		return File.Exists(file) ? File.ReadAllBytes(file) : null;
#endif
	}

#if UNITY_ANDROID && !UNITY_EDITOR
	static AndroidJavaObject assetManager;

	static byte[] ReadApk(string path) {
		if (assetManager == null)
			using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
			using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
				assetManager = activity.Call<AndroidJavaObject>("getAssets");
		AndroidJavaObject stream;
		try { stream = assetManager.Call<AndroidJavaObject>("open", path); }
		catch (AndroidJavaException) { return null; }
		using (stream) {
			// AndroidJavaObject does not copy array arguments back, so the read loop uses JNI directly
			IntPtr cls = AndroidJNI.GetObjectClass(stream.GetRawObject());
			IntPtr read = AndroidJNI.GetMethodID(cls, "read", "([B)I");
			IntPtr chunk = AndroidJNI.NewSByteArray(65536);
			var args = new jvalue[1];
			args[0].l = chunk;
			var all = new MemoryStream(65536);
			try {
				while (true) {
					int n = AndroidJNI.CallIntMethod(stream.GetRawObject(), read, args);
					if (AndroidJNI.ExceptionOccurred() != IntPtr.Zero) { AndroidJNI.ExceptionClear(); return null; }
					if (n < 0) break;
					if (n == 0) continue;
					sbyte[] part = AndroidJNI.FromSByteArray(chunk);
					all.Write((byte[])(Array)part, 0, n);
				}
			} finally {
				AndroidJNI.DeleteLocalRef(chunk);
				AndroidJNI.DeleteLocalRef(cls);
			}
			stream.Call("close");
			return all.ToArray();
		}
	}
#endif
}
}
