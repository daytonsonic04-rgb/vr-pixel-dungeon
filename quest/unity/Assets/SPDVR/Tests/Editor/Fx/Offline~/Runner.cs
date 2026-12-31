// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Linq;
using System.Reflection;
static class Runner {
	static int Main() {
		int bad = 0, n = 0;
		foreach (var type in new[] { typeof(SPDVR.Tests.Fx.FxLogicTests), typeof(SPDVR.Tests.Audio.AudioLogicTests) })
			foreach (var m in type.GetMethods().Where(m => m.GetCustomAttributes().Any(a => a.GetType().Name == "TestAttribute"))) {
				n++;
				try { m.Invoke(Activator.CreateInstance(type), null); Console.WriteLine("pass " + m.Name); }
				catch (TargetInvocationException e) {
					bad++;
					Console.WriteLine("FAIL " + m.Name + ": " + e.InnerException.GetType().Name + " " + e.InnerException.Message.Trim() + "\n" + e.InnerException.StackTrace.Split('\n').FirstOrDefault(l => l.Contains("LogicTests")));
				}
			}
		Console.WriteLine((n - bad) + " of " + n + " passed");
		return bad == 0 && n > 0 ? 0 : 1;
	}
}
