// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using UnityEditor.Android;

namespace SPDVR.Editor {

/// Unity runs Gradle at the end of an Android build. This takes the same lock as "quest/tools/lock.sh gradle", but
/// only for that last part, so that other Gradle builds can go on during the long IL2CPP phase.
sealed class GradleLock : IPostGenerateGradleAndroidProject {
	public int callbackOrder => int.MaxValue;
	static string held;

	static string Folder => Path.Combine(Environment.GetEnvironmentVariable("TMPDIR") ?? "/tmp", "spdvr-lock-gradle");

	public void OnPostGenerateGradleAndroidProject(string path) {
		if (held != null) return;
		while (!TryTake()) Thread.Sleep(1000);
	}

	static bool TryTake() {
		if (Sh("mkdir", Folder) != 0) {
			// left behind by a process that is gone? look twice, like lock.sh
			string pid = Pid();
			if (Alive(pid)) return false;
			Thread.Sleep(2000);
			if (Pid() != pid || Alive(pid)) return false;
			try { File.Delete(Path.Combine(Folder, "pid")); Directory.Delete(Folder); } catch (IOException) { }
			return false;
		}
		held = Folder;
		File.WriteAllText(Path.Combine(Folder, "pid"), Process.GetCurrentProcess().Id + "\n");
		return true;
	}

	static string Pid() { try { return File.ReadAllText(Path.Combine(Folder, "pid")).Trim(); } catch (IOException) { return ""; } }
	static bool Alive(string pid) => pid != "" && Sh("kill", "-0 " + pid) == 0;

	/// mkdir(1) reports an existing folder, which Directory.CreateDirectory does not.
	static int Sh(string command, string argument) {
		var i = new ProcessStartInfo("/bin/" + command) { UseShellExecute = false, RedirectStandardError = true };
		foreach (string a in command == "kill" ? argument.Split(' ') : new[] { argument }) i.ArgumentList.Add(a);
		using (var p = Process.Start(i)) { p.StandardError.ReadToEnd(); p.WaitForExit(); return p.ExitCode; }
	}

	public static void Release() {
		if (held == null) return;
		try { File.Delete(Path.Combine(held, "pid")); Directory.Delete(held); } catch (IOException) { }
		held = null;
	}
}
}
