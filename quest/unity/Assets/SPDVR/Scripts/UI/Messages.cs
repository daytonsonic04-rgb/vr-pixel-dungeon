// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using UnityEngine;

namespace SPDVR.UI {

public enum LinkState { Ok, Starting, Lost, Crashed, Stopped }

/// Says that the game is starting, that the connection is gone, or why the game stopped, and offers what helps.
public sealed class ConnectionPanel : WidgetPanel {
	const float W = 760, H = 420;
	const int Lines = 9;
	readonly int title, again, quit;
	readonly int[] lines = new int[Lines];
	LinkState state = LinkState.Ok;
	string detail;
	float since, nextDots;

	public ConnectionPanel(Transform parent, Action restart, Action leave, int queue) : base("Connection", parent, W, H, 1.0f / W, queue) {
		title = Label(0, 24, W, 48, "", 36, UiColors.Title, UiMesh.Align.Center);
		for (int i = 0; i < Lines; i++) lines[i] = Label(28, 84 + i * 28, W - 56, 28, "", 21, UiColors.Text, UiMesh.Align.Center);
		again = Button(110, H - 72, 250, 48, "Start again", 26, restart);
		quit = Button(400, H - 72, 250, 48, "Quit", 26, leave);
	}

	/// detail: the host's or the network's words. patience: seconds a hiccup may last before anything is shown.
	public void Set(LinkState s, string why, float dt, float patience) {
		if (s != state || why != detail) {
			if (s != state) since = 0;
			state = s; detail = why;
			nextDots = 0;
		}
		since += dt;
		bool show = s != LinkState.Ok && (since > patience || s == LinkState.Crashed || s == LinkState.Stopped);
		Show(show);
		if (!show) return;
		since = Mathf.Min(since, 1e6f);
		if (since >= nextDots) {
			nextDots = since + 0.5f;
			Write();
		}
		Refresh();
	}

	void Write() {
		string dots = new string('.', (int)(since * 2) % 4);
		string head = "", body = "";
		switch (state) {
			case LinkState.Starting: head = "Entering the dungeon" + dots; body = since > 15 ? "This takes longer than usual.\n" + detail : ""; break;
			case LinkState.Lost: head = "Reconnecting" + dots; body = "The connection to the game was interrupted.\n" + (since > 8 ? detail : ""); break;
			case LinkState.Crashed: head = "The dungeon has collapsed"; body = "Your last save is kept.\n\n" + detail; break;
			case LinkState.Stopped: head = "The game has ended"; break;
		}
		SetText(title, head);
		bool offer = state == LinkState.Crashed || state == LinkState.Stopped || since > 15;
		SetEnabled(again, offer);
		SetEnabled(quit, offer);
		int n = 0;
		foreach (string raw in (body ?? "").Split('\n')) {
			string l = raw.TrimEnd().Replace("\t", "  ");
			do {
				int cut = Mathf.Min(l.Length, 72);
				if (cut < l.Length) { int space = l.LastIndexOf(' ', cut); if (space > 40) cut = space; }
				if (n < Lines) SetText(lines[n++], l.Substring(0, cut));
				l = l.Substring(cut).TrimStart();
			} while (l.Length > 0 && n < Lines);
		}
		while (n < Lines) SetText(lines[n++], "");
	}
}

/// "Choose a direction to throw": what the game asks for while it waits for a cell, and a button to give up.
public sealed class TargetPrompt : WidgetPanel {
	const float W = 620, H = 84;
	readonly int text, range;
	int shown = int.MinValue;
	string told, line; // the game's text, and what of it is shown

	public TargetPrompt(Transform parent, Action cancel, int queue) : base("Targeting", parent, W, H, 0.5f / W, queue) {
		text = Label(18, 10, 462, 40, "", 26, UiColors.Title);
		// as large as its longest text allows: a small B reads as 8 or 9. With a range before it, it shrinks to the width (21)
		range = Label(18, 46, 462, 28, "", 25, UiColors.Text);
		Button(496, 16, 106, 52, "Cancel", 24, cancel);
	}

	public void Set(bool active, string prompt, int maxRange, bool leftHanded) {
		Show(active);
		if (!active) return;
		if (line == null || told != prompt) { // one line; the first of two speaks of a button of the 2D game ("Press again to search")
			told = prompt;
			line = string.IsNullOrEmpty(prompt) ? "Choose a place" : prompt.Substring(prompt.LastIndexOf('\n') + 1);
		}
		SetText(text, line);
		int now = maxRange * 2 + (leftHanded ? 1 : 0);
		if (now != shown) {
			shown = now;
			SetText(range, (maxRange > 0 && maxRange < 100 ? "Range " + maxRange + ". " : "") + "Point and pull the trigger. " + "Button " + (leftHanded ? "Y" : "B") + " cancels.");
		}
		Refresh();
	}
}

/// Small buttons of the VR client: on the wrist in the dungeon, under the panel in menus.
public sealed class SystemBar : WidgetPanel {
	readonly Action self, controls, settings, recentre;
	int built = -1, selfButton = -1;

	public SystemBar(Transform parent, Action self, Action controls, Action settings, Action recentre, int queue) : base("System bar", parent, 300, 94, 0.0005f, queue) {
		Bare = true;
		this.self = self; this.controls = controls; this.settings = settings; this.recentre = recentre;
	}

	/// aiming: the game asks for a cell, so the hero himself is one of the answers.
	public void Set(bool dungeon, bool aiming) {
		if (built != (dungeon ? 1 : 0)) {
			built = dungeon ? 1 : 0;
			ClearWidgets();
			selfButton = dungeon ? Button(0, 0, 146, 44, "On myself", 22, self) : -1;
			if (dungeon) Button(154, 0, 146, 44, "Controls", 22, controls); else Button(0, 0, 300, 44, "Controls", 22, controls);
			Button(0, 50, 146, 44, "VR settings", 22, settings);
			Button(154, 50, 146, 44, "Recentre", 22, recentre);
		}
		if (selfButton >= 0) SetOn(selfButton, aiming);
		Refresh();
	}
}
}
