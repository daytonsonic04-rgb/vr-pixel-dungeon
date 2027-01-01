// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.IO;
using SPDVR.Net;
using SPDVR.Rig.Interaction;
using UnityEngine;
using ViewMode = SPDVR.App.ViewMode;

namespace SPDVR.UI {

/// The options of the VR client, kept on the device in vr-settings.json. The game's own options stay in the game.
[Serializable]
public sealed class VrSettings {
	/// Handedness, turning, moving, vignette and gestures belong to the controls; this is their object.
	public InteractionSettings Controls = new InteractionSettings();
	public ViewMode View = ViewMode.FirstPerson;
	/// Added to the player's height in first person, metres.
	public float Height;
	/// Distance of windows, metres.
	public float PanelDistance = 1.3f;
	public float PanelSize = 1f;
	public float Volume = 1f;
	/// Arrows for struck cells out of view, and the needle on the floor that shows the way.
	public bool Warnings = true, Compass = true;
	/// The ring of icons for enemies, items and stairs, and the circles at the sides of the view. Without it the warnings also have arrows for enemies out of view.
	public bool Directions = true;
	/// The map in the corner of the view.
	public bool MiniMap = true;
	/// The player has closed the card with the controls: it no longer opens by itself in the lobby.
	public bool ControlsRead;

	/// Fired after a change, once per change.
	[NonSerialized] public readonly Signal Changed = new Signal();

	public void Sanitize() {
		if (Controls == null) Controls = new InteractionSettings();
		Controls.Sanitize();
		if (View != ViewMode.FirstPerson && View != ViewMode.Diorama) View = ViewMode.FirstPerson;
		Height = Gate(Height, -0.6f, 0.8f, 0);
		PanelDistance = Gate(PanelDistance, 0.7f, 2.2f, 1.3f);
		PanelSize = Gate(PanelSize, 0.7f, 1.5f, 1);
		Volume = Gate(Volume, 0, 1, 1);
	}
	static float Gate(float v, float lo, float hi, float fallback) =>
		float.IsNaN(v) || float.IsInfinity(v) ? fallback : v < lo ? lo : v > hi ? hi : v;

	// ---------------------------------------------------------------- storage

	public static string DefaultFile => Path.Combine(Application.persistentDataPath, "vr-settings.json");

	/// Null when there is no usable file.
	public static VrSettings Load(string file) {
		try {
			if (!File.Exists(file)) return null;
			var s = JsonUtility.FromJson<VrSettings>(File.ReadAllText(file));
			s?.Sanitize();
			return s;
		} catch (Exception e) {
			Debug.LogWarning("VR settings unreadable, using defaults: " + e.Message);
			return null;
		}
	}

	/// Changes with every value; unlike ToJson it costs no memory.
	public int Stamp() {
		var c = Controls;
		int h = Add(Add(Add(Add(Add((ControlsRead ? 18 : 17) + (Warnings ? 0 : 2) + (Compass ? 0 : 4) + (Directions ? 0 : 8) + (MiniMap ? 0 : 16), (int)View), Height), PanelDistance), PanelSize), Volume);
		h = Add(Add(Add(h, c.LeftHanded ? 1 : 0), c.Seated ? 1 : 0), c.SwingToAttack ? 1 : 0);
		h = Add(Add(Add(Add(h, (int)c.Turn), (int)c.Move), c.SnapDegrees), c.SmoothTurnSpeed);
		return Add(Add(Add(Add(h, c.Vignette), c.SwingSpeed), c.Haptics), c.StepRepeat);
	}
	static int Add(int h, float v) => unchecked(h * 31 + BitConverter.SingleToInt32Bits(v));

	public string ToJson() => JsonUtility.ToJson(this, true);

	/// Writes a new file and swaps it in, so that a power cut leaves the old or the new one.
	public static bool Save(string file, string json) {
		try {
			string next = file + ".new";
			File.WriteAllText(next, json);
			if (File.Exists(file)) File.Replace(next, file, null); else File.Move(next, file);
			return true;
		} catch (Exception e) {
			Debug.LogWarning("VR settings not saved: " + e.Message);
			return false;
		}
	}

	/// Puts the values into the object somebody else already uses, and adopts that object.
	public void Adopt(InteractionSettings shared) {
		if (shared == null || shared == Controls) return;
		JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(Controls), shared);
		Controls = shared;
	}
}

/// The settings board. Each row has a value and two arrows.
public sealed class SettingsPanel : WidgetPanel {
	struct Row { public string Label; public Func<VrSettings, string> Value; public Action<VrSettings, int> Step; }

	static readonly Row[] rows = {
		R("View", s => s.View == ViewMode.FirstPerson ? "In the dungeon" : "Tabletop", (s, d) => s.View = s.View == ViewMode.FirstPerson ? ViewMode.Diorama : ViewMode.FirstPerson),
		R("Moving", s => s.Controls.Move == MoveMode.Glide ? "Glide" : s.Controls.Move == MoveMode.Blink ? "Blink" : "Follow the hero", (s, d) => s.Controls.Move = (MoveMode)Wrap((int)s.Controls.Move + d, 3)),
		R("Turning", s => s.Controls.Turn == TurnMode.Smooth ? "Smooth" : "Steps of " + s.Controls.SnapDegrees.ToString("0"), Turn),
		R("Edge darkening", s => Percent(s.Controls.Vignette), (s, d) => s.Controls.Vignette = Pick(s.Controls.Vignette, d, 0, 0.25f, 0.5f, 0.75f, 1)),
		R("Weapon hand", s => s.Controls.LeftHanded ? "Left" : "Right", (s, d) => s.Controls.LeftHanded = !s.Controls.LeftHanded),
		R("Swing to attack", s => !s.Controls.SwingToAttack ? "Off" : s.Controls.SwingSpeed < 1.5f ? "Light" : s.Controls.SwingSpeed < 2 ? "Normal" : "Hard", Swing),
		R("Danger arrows", s => s.Warnings ? "On" : "Off", (s, d) => s.Warnings = !s.Warnings),
		R("Direction icons", s => s.Directions ? "On" : "Off", (s, d) => s.Directions = !s.Directions),
		R("Mini map", s => s.MiniMap ? "On" : "Off", (s, d) => s.MiniMap = !s.MiniMap),
		R("Compass", s => s.Compass ? "On" : "Off", (s, d) => s.Compass = !s.Compass),
		R("Posture", s => s.Controls.Seated ? "Seated" : "Standing", (s, d) => s.Controls.Seated = !s.Controls.Seated),
		R("Height", s => (s.Height >= 0 ? "+" : "-") + Mathf.RoundToInt(Mathf.Abs(s.Height) * 100) + " cm", (s, d) => s.Height = Round(s.Height + d * 0.05f)),
		R("Panel distance", s => s.PanelDistance.ToString("0.0") + " m", (s, d) => s.PanelDistance = Round(s.PanelDistance + d * 0.1f)),
		R("Panel size", s => Percent(s.PanelSize), (s, d) => s.PanelSize = Round(s.PanelSize + d * 0.1f)),
		R("Volume", s => Percent(s.Volume), (s, d) => s.Volume = Round(s.Volume + d * 0.1f)),
		R("Vibration", s => Percent(s.Controls.Haptics), (s, d) => s.Controls.Haptics = Pick(s.Controls.Haptics, d, 0, 0.25f, 0.5f, 0.75f, 1)),
	};
	static Row R(string label, Func<VrSettings, string> value, Action<VrSettings, int> step) => new Row { Label = label, Value = value, Step = step };
	static int Wrap(int v, int n) => (v % n + n) % n;
	static float Round(float v) => Mathf.Round(v * 100) / 100;
	static string Percent(float v) => v <= 0 ? "Off" : Mathf.RoundToInt(v * 100) + "%";
	static float Pick(float v, int d, params float[] steps) {
		int at = 0;
		for (int i = 1; i < steps.Length; i++) if (Mathf.Abs(steps[i] - v) < Mathf.Abs(steps[at] - v)) at = i;
		return steps[Mathf.Clamp(at + d, 0, steps.Length - 1)];
	}
	static void Turn(VrSettings s, int d) {
		var c = s.Controls;
		int at = c.Turn == TurnMode.Smooth ? 3 : c.SnapDegrees < 40 ? 0 : c.SnapDegrees < 70 ? 1 : 2;
		at = Wrap(at + d, 4);
		c.Turn = at == 3 ? TurnMode.Smooth : TurnMode.Snap;
		if (at < 3) c.SnapDegrees = at == 0 ? 30 : at == 1 ? 45 : 90;
	}
	static void Swing(VrSettings s, int d) {
		var c = s.Controls;
		int at = !c.SwingToAttack ? 0 : c.SwingSpeed < 1.5f ? 1 : c.SwingSpeed < 2 ? 2 : 3;
		at = Mathf.Clamp(at + d, 0, 3);
		c.SwingToAttack = at > 0;
		if (at > 0) c.SwingSpeed = at == 1 ? 1.3f : at == 2 ? 1.6f : 2.3f;
	}

	const float W = 560, RowH = 38, Head = 56;
	readonly int[] values = new int[rows.Length];
	readonly Func<VrSettings> settings;
	public static int RowCount => rows.Length;

	public SettingsPanel(Transform parent, Func<VrSettings> settings, Action recentre, int queue)
		: base("VR settings", parent, W, Head + rows.Length * RowH + 60, 0.62f / W, queue) {
		this.settings = settings;
		Label(0, 8, W, 40, "VR settings", 28, UiColors.Title, UiMesh.Align.Center);
		for (int i = 0; i < rows.Length; i++) {
			int n = i;
			float y = Head + i * RowH;
			Label(20, y, 210, RowH, rows[i].Label, 22, UiColors.Text);
			Button(236, y + 2, 44, RowH - 4, "<", 24, () => Step(n, -1));
			values[i] = Label(284, y, 208, RowH, "", 22, UiColors.Title, UiMesh.Align.Center);
			Button(496, y + 2, 44, RowH - 4, ">", 24, () => Step(n, 1));
		}
		float b = Head + rows.Length * RowH + 10;
		Button(20, b, 165, 40, "Recentre", 22, recentre);
		Button(197, b, 165, 40, "Defaults", 22, Defaults);
		Button(375, b, 165, 40, "Close", 22, () => Show(false));
	}

	/// Steps a row, as its arrows do.
	public void Step(int row, int direction) {
		var s = settings();
		rows[row].Step(s, direction);
		s.Sanitize();
		stale = true;
		s.Changed.Fire();
	}

	void Defaults() {
		var s = settings();
		var fresh = new VrSettings();
		JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(fresh.Controls), s.Controls);
		s.View = fresh.View; s.Height = fresh.Height; s.PanelDistance = fresh.PanelDistance; s.PanelSize = fresh.PanelSize; s.Volume = fresh.Volume;
		s.Warnings = fresh.Warnings; s.Compass = fresh.Compass; s.Directions = fresh.Directions; s.MiniMap = fresh.MiniMap;
		stale = true;
		s.Changed.Fire();
	}

	public void Tick() {
		if (!Shown) return;
		// others may change values too, such as the view with the thumbstick; looking a few times a second is enough
		if (stale || Time.unscaledTime >= nextLook) {
			stale = false;
			nextLook = Time.unscaledTime + 0.25f;
			ShowValues();
		}
		Refresh();
	}
	bool stale = true;
	float nextLook;

	void ShowValues() {
		var s = settings();
		for (int i = 0; i < rows.Length; i++) SetText(values[i], rows[i].Value(s));
	}
}
}
