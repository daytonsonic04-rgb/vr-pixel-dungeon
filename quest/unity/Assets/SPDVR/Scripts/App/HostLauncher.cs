// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace SPDVR.App {

public enum HostStatus { Stopped, Starting, Running, Paused, Crashed }

/// Runs the original game: on Android inside this process, on a Mac as a JVM started with quest/tools/run-host.sh.
/// With LaunchOptions.Port set it only attaches to a host that somebody else runs, and never stops that one.
public sealed class HostLauncher {
	readonly LaunchOptions options;

	public int Port { get; private set; }
	public string Token { get; private set; }
	/// True when this process started the host.
	public bool Owned { get; private set; }
	public HostStatus Status { get; private set; }
	/// Why the host failed, for the player to read. Empty while all is well.
	public string Error { get; private set; } = "";

	float nextPoll;

	public HostLauncher(LaunchOptions options) { this.options = options; }

	public void Start() {
		if (options.Port != 0) {
			Port = options.Port;
			Token = options.Token;
			Status = HostStatus.Running;
			return;
		}
		Port = FreePort();
		Token = RandomToken();
		Owned = true;
		Status = HostStatus.Starting;
		try { Launch(); } catch (Exception e) { Fail(e.Message); Debug.LogException(e); }
	}

	/// Starts the game again after a crash or an exit, with the same address.
	public void Restart() {
		if (!Owned) return;
		Error = "";
		Status = HostStatus.Starting;
		try { Launch(); } catch (Exception e) { Fail(e.Message); Debug.LogException(e); }
	}

	void Fail(string message) { Status = HostStatus.Crashed; Error = message; }

	static int FreePort() {
		var l = new TcpListener(IPAddress.Loopback, 0);
		l.Start();
		int p = ((IPEndPoint)l.LocalEndpoint).Port;
		l.Stop();
		return p;
	}

	static string RandomToken() {
		var b = new byte[16];
		using (var r = RandomNumberGenerator.Create()) r.GetBytes(b);
		var s = new StringBuilder(32);
		foreach (byte x in b) s.Append(x.ToString("x2"));
		return s.ToString();
	}

#if UNITY_ANDROID && !UNITY_EDITOR
	const string HostClass = "com.shatteredpixel.shatteredpixeldungeon.quest.android.SpdHost";
	AndroidJavaClass host;

	void Launch() {
		if (host == null) host = new AndroidJavaClass(HostClass);
		using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
		using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
			host.CallStatic("start", activity, Port, Token, options.UiWidth, options.UiHeight, options.UiDensity, options.Debug);
	}

	public void Update() {
		if (!Owned || host == null || Time.unscaledTime < nextPoll) return;
		nextPoll = Time.unscaledTime + 0.5f;
		switch (host.CallStatic<string>("status")) {
			case "running": Status = HostStatus.Running; break;
			case "starting": Status = HostStatus.Starting; break;
			case "paused": Status = HostStatus.Paused; break;
			case "stopped": Status = HostStatus.Stopped; break;
			default:
				if (Status != HostStatus.Crashed) {
					Fail(host.CallStatic<string>("lastError"));
					Debug.LogError("Game host: " + Error);
				}
				break;
		}
		// the player chose to exit in the game's own menu
		if (Status == HostStatus.Stopped) Application.Quit();
	}

	public void Pause() { if (Owned) host?.CallStatic("pause"); }
	public void Resume() { if (Owned) host?.CallStatic("resume"); }
	public void Stop() { if (Owned) { Owned = false; host?.CallStatic("stop"); } }
#elif UNITY_EDITOR || UNITY_STANDALONE
	System.Diagnostics.Process process;
	readonly StringBuilder tail = new StringBuilder();

	void Launch() {
		string repo = Net.AssetSource.RepoRoot;
		string script = Environment.GetEnvironmentVariable("SPDVR_RUN_HOST"); // unity-shot.sh: a private copy that no build replaces
		if (string.IsNullOrEmpty(script)) script = Path.Combine(repo, "quest/tools/run-host.sh");
		if (!File.Exists(script)) throw new FileNotFoundException("The game host cannot be started: " + script + " is missing");
		string data = options.Data != "" ? options.Data : Path.Combine(repo, "quest/unity/UserSettings/HostData");
		Directory.CreateDirectory(data);
		var info = new System.Diagnostics.ProcessStartInfo("/bin/bash") {
			UseShellExecute = false, RedirectStandardError = true, RedirectStandardOutput = true, RedirectStandardInput = true,
			CreateNoWindow = true, WorkingDirectory = repo
		};
		info.ArgumentList.Add(script);
		info.ArgumentList.Add("-Dspdvr.port=" + Port);
		info.ArgumentList.Add("-Dspdvr.token=" + Token);
		info.ArgumentList.Add("-Dspdvr.data=" + data);
		info.ArgumentList.Add("-Dspdvr.width=" + options.UiWidth);
		info.ArgumentList.Add("-Dspdvr.height=" + options.UiHeight);
		info.ArgumentList.Add("-Dspdvr.density=" + options.UiDensity.ToString(CultureInfo.InvariantCulture));
		if (options.Debug) info.ArgumentList.Add("-Dspdvr.debug=true");
		process = new System.Diagnostics.Process { StartInfo = info };
		process.OutputDataReceived += (_, e) => Keep(e.Data);
		process.ErrorDataReceived += (_, e) => Keep(e.Data);
		process.Start();
		process.BeginOutputReadLine();
		process.BeginErrorReadLine();
	}

	void Keep(string line) {
		if (line == null) return;
		lock (tail) {
			tail.Append(line).Append('\n');
			if (tail.Length > 6000) tail.Remove(0, tail.Length - 4000);
		}
	}

	public void Update() {
		if (process == null || Time.unscaledTime < nextPoll) return;
		nextPoll = Time.unscaledTime + 0.25f;
		if (!process.HasExited) { Status = HostStatus.Running; return; }
		int code = process.ExitCode;
		process.Dispose();
		process = null;
		if (code == 0) { Status = HostStatus.Stopped; return; }
		string last;
		lock (tail) last = tail.ToString();
		if (last.Length > 1200) last = last.Substring(last.Length - 1200);
		Fail("The game host ended with code " + code + "\n" + last);
		Debug.LogError(Error);
	}

	public void Pause() { }
	public void Resume() { }

	/// Ends the host we started, and nothing else. It was asked to quit and to save over the bridge already.
	public void Stop() {
		if (!Owned || process == null) return;
		Owned = false;
		try {
			if (!process.WaitForExit(4000)) {
				using (var kill = System.Diagnostics.Process.Start("/bin/kill", "-TERM " + process.Id)) kill.WaitForExit(1000);
				if (!process.WaitForExit(3000)) process.Kill();
			}
		} catch (Exception e) { Debug.LogException(e); }
		process.Dispose();
		process = null;
	}
#else
	void Launch() { throw new PlatformNotSupportedException("No game host for this platform"); }
	public void Update() { }
	public void Pause() { }
	public void Resume() { }
	public void Stop() { }
#endif
}
}
