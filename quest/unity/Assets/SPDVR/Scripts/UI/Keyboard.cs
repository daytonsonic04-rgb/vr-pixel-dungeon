// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using System.Text;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.UI {

public enum KeyAction : byte { Char, Shift, Backspace, Enter, Space, Letters, Symbols, Accents, Paste, Copy, Clear, Cancel }

public struct KeyDef {
	public string Label;   // for Char also what is typed, before Shift
	public KeyAction Action;
	public float Width;    // in key widths
}

/// What the in-world keyboard does: pages, shift, and the text as far as we know it. Pure logic.
public sealed class KeyboardModel {
	public enum PageKind { Letters, Symbols, Accents }

	/// Sends to the game.
	public Action<TextKind, string> Send;
	public Func<string> ReadClipboard;
	public Action<string> WriteClipboard;

	public PageKind Page { get; private set; }
	public bool Shift { get; private set; }
	public bool Caps { get; private set; }
	public string Text { get; private set; } = "";
	public bool Multiline { get; private set; }
	public int MaxLength { get; private set; }
	/// Grows when the keys must be redrawn.
	public int Layout { get; private set; }

	static readonly string[] letterRows = { "1234567890", "qwertyuiop", "asdfghjkl'", "zxcvbnm,.-" };
	static readonly string[] symbolRows = { "1234567890", "!?\"#$%&/()", "=+*_:;@~^`", "[]{}<>\\|€£" };
	static readonly string[] accentRows = { "àáâãäåæçèé", "êëìíîïñòóô", "õöøœßùúûüý", "ąćęłńśźżčš", "žřěůőűğşıđ" };

	public void Begin(string text, bool multiline, int maxLength) {
		Text = text ?? "";
		Multiline = multiline;
		MaxLength = maxLength <= 0 ? int.MaxValue : maxLength;
		Page = PageKind.Letters;
		Shift = Text.Length == 0;
		Caps = false;
		typed = -10;
		Layout++;
	}

	/// The game reports the field's content, now in seconds. What it says shortly after a key is older than the key.
	public void Echo(string text, float now) {
		clock = now;
		if (now - typed > EchoDelay) Text = text ?? "";
	}
	const float EchoDelay = 0.3f;
	float clock, typed = -10;

	/// The rows of keys now, top to bottom.
	public void Rows(List<List<KeyDef>> rows) {
		rows.Clear();
		var src = Page == PageKind.Letters ? letterRows : Page == PageKind.Symbols ? symbolRows : accentRows;
		bool up = Shift || Caps;
		foreach (var line in src) {
			var row = new List<KeyDef>();
			foreach (char c in line) row.Add(new KeyDef { Label = (up ? Upper(c) : c).ToString(), Action = KeyAction.Char, Width = 1 });
			rows.Add(row);
		}
		rows[1].Add(Special("Delete", KeyAction.Backspace, 1.6f));
		rows[2].Add(Special(Multiline ? "New line" : "Enter", KeyAction.Enter, 1.6f));
		rows[3].Add(Special(Caps ? "CAPS" : "Shift", KeyAction.Shift, 1.6f));
		rows[0].Add(Special("Clear", KeyAction.Clear, 1.6f));
		if (rows.Count > 4) rows[4].Add(Special("¿", KeyAction.Char, 1.6f));
		rows.Add(new List<KeyDef> {
			Page == PageKind.Symbols ? Special("abc", KeyAction.Letters, 1.4f) : Special("#+=", KeyAction.Symbols, 1.4f),
			Page == PageKind.Accents ? Special("abc", KeyAction.Letters, 1.4f) : Special("éñü", KeyAction.Accents, 1.4f),
			Special("Space", KeyAction.Space, 4.2f),
			Special("Copy", KeyAction.Copy, 1.4f), Special("Paste", KeyAction.Paste, 1.6f), Special("Cancel", KeyAction.Cancel, 1.6f)
		});
	}
	static KeyDef Special(string label, KeyAction a, float width) => new KeyDef { Label = label, Action = a, Width = width };

	public static char Upper(char c) => c == 'ı' ? 'I' : char.ToUpperInvariant(c);

	public void Press(in KeyDef k) {
		typed = clock;
		switch (k.Action) {
			case KeyAction.Char: Insert(k.Label); break;
			case KeyAction.Space: Insert(" "); break;
			case KeyAction.Backspace:
				if (Text.Length > 0) {
					int n = Text.Length > 1 && char.IsLowSurrogate(Text[Text.Length - 1]) ? 2 : 1;
					Text = Text.Substring(0, Text.Length - n);
				}
				Send?.Invoke(TextKind.Backspace, "");
				break;
			case KeyAction.Enter:
				if (Multiline) Insert("\n"); else Send?.Invoke(TextKind.Enter, "");
				break;
			case KeyAction.Cancel: Send?.Invoke(TextKind.Cancel, ""); break;
			case KeyAction.Clear: Text = ""; Send?.Invoke(TextKind.ReplaceAll, ""); break;
			case KeyAction.Shift:
				if (Caps) { Caps = Shift = false; } else if (Shift) { Caps = true; Shift = false; } else Shift = true;
				Layout++;
				break;
			case KeyAction.Letters: SetPage(PageKind.Letters); break;
			case KeyAction.Symbols: SetPage(PageKind.Symbols); break;
			case KeyAction.Accents: SetPage(PageKind.Accents); break;
			case KeyAction.Copy: WriteClipboard?.Invoke(Text); break;
			case KeyAction.Paste: Insert(Clean(ReadClipboard?.Invoke())); break;
		}
	}

	void SetPage(PageKind p) { Page = p; Layout++; }

	void Insert(string s) {
		if (string.IsNullOrEmpty(s)) return;
		int room = MaxLength - Text.Length;
		if (room <= 0) return;
		if (s.Length > room) s = s.Substring(0, char.IsHighSurrogate(s[room - 1]) ? room - 1 : room);
		if (s.Length == 0) return;
		Text += s;
		Send?.Invoke(TextKind.Insert, s);
		if (Shift) { Shift = false; Layout++; }
	}

	/// Clipboard text as the field can take it: no control characters, and one line where only one fits.
	string Clean(string s) {
		if (string.IsNullOrEmpty(s)) return "";
		var b = new StringBuilder(s.Length);
		s = s.Replace("\r\n", "\n").Replace('\r', '\n').Trim('\n', ' ', '\t');
		foreach (char c in s)
			if (c == '\n') b.Append(Multiline ? '\n' : ' ');
			else if (c == '\t') b.Append(' ');
			else if (!char.IsControl(c)) b.Append(c);
		return b.ToString();
	}
}

/// The keyboard in the world, below the window with the text field.
public sealed class KeyboardPanel : WidgetPanel {
	public readonly KeyboardModel Model = new KeyboardModel();

	const float Key = 44, Gap = 4, Margin = 12, Top = 50;
	const float W = Margin * 2 + 11.6f * (Key + Gap) - Gap;
	readonly List<List<KeyDef>> rows = new List<List<KeyDef>>();
	int drawn = -1, preview = -1;
	string previewed;

	public KeyboardPanel(Transform parent, int queue) : base("Keyboard", parent, W, Top + 6 * (Key + Gap) + Margin - Gap, 0.62f / W, queue) {
		Model.ReadClipboard = () => GUIUtility.systemCopyBuffer;
		Model.WriteClipboard = s => GUIUtility.systemCopyBuffer = s;
	}

	public void Open(in TextInputState t) {
		if (!Shown) Model.Begin(t.Current, t.Multiline, t.MaxLength); else Model.Echo(t.Current, Time.unscaledTime);
		Show(true);
	}

	public void Tick() {
		if (!Shown) return;
		if (drawn != Model.Layout) {
			drawn = Model.Layout;
			Build();
		}
		if (previewed != Model.Text) {
			previewed = Model.Text;
			// the end is what one is typing
			string s = previewed.Replace('\n', ' ');
			SetText(preview, (s.Length > 42 ? "..." + s.Substring(s.Length - 40) : s) + "_");
		}
		Refresh();
	}

	void Build() {
		ClearWidgets();
		Model.Rows(rows);
		preview = Label(Margin + 6, 10, Width - 2 * Margin - 12, 32, "", 24, UiColors.Title);
		previewed = null;
		float y = Top;
		// the accents need one more row: slightly lower keys keep the panel's size
		float h = rows.Count > 5 ? Key : Key * 1.2f + 0.6f;
		foreach (var row in rows) {
			float x = Margin;
			foreach (var k in row) {
				float w = k.Width * (Key + Gap) - Gap;
				var key = k;
				int i = Button(x, y, w, h, k.Label, k.Action == KeyAction.Char ? 28 : 18, () => Model.Press(key), true, k.Action == KeyAction.Backspace);
				if (k.Action == KeyAction.Shift) SetOn(i, Model.Shift || Model.Caps);
				x += w + Gap;
			}
			y += h + Gap;
		}
	}
}
}
