// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.UI {

/// Finds what changed for the hero between two states, in words for the wrist. Pure logic.
public sealed class PlayerDiff {
	bool has;
	int hp, shield, gold, energy, level, str;

	/// A new run or a reconnect: the next state is a starting point, not a change.
	public void Reset() { has = false; }

	/// Calls say(text, colour, hurt) for each change worth telling.
	public void Update(PlayerState p, Action<string, Color32> say) {
		if (!p.Valid) { has = false; return; }
		if (has) {
			if (p.Hp < hp) say("-" + (hp - p.Hp), UiColors.Bad);
			else if (p.Hp > hp && p.Level == level) say("+" + (p.Hp - hp), UiColors.Good);
			if (p.Shield < shield && p.Hp >= hp) say("-" + (shield - p.Shield) + " shield", UiColors.Shield);
			else if (p.Shield > shield) say("+" + (p.Shield - shield) + " shield", UiColors.Shield);
			if (p.Gold > gold) say("+" + (p.Gold - gold) + " gold", UiColors.Title);
			if (p.Energy > energy) say("+" + (p.Energy - energy) + " energy", UiColors.Shield);
			if (p.Level > level) say("Level " + p.Level + "!", UiColors.Title);
			if (p.Str > str) say("+" + (p.Str - str) + " strength", UiColors.Good);
		}
		has = true;
		hp = p.Hp; shield = p.Shield; gold = p.Gold; energy = p.Energy; level = p.Level; str = p.Str;
	}
}

/// Short lines that rise over the wrist: damage, healing, things picked up.
public sealed class WristFeedback {
	const int Lines = 5;
	const float Life = 2.2f, LineHeight = 34, W = 420;
	struct Line { public string Text; public Color32 Color; public float Age; }

	readonly List<Line> lines = new List<Line>(Lines);
	readonly UiDrawable draw;
	readonly UiMesh mesh = new UiMesh();
	readonly PixelSheet sheet = new PixelSheet { Ref = new Vector2(W / 2, 0), Mpp = 0.00052f };

	public WristFeedback(Transform parent, int queue) {
		draw = new UiDrawable("Wrist feedback", parent, UiAssets.WidgetMaterial(1), queue) { Visible = false, Over = true };
	}

	public int Count => lines.Count;

	public void Say(string text, Color32 color) {
		if (string.IsNullOrEmpty(text)) return;
		if (lines.Count == Lines) lines.RemoveAt(0);
		lines.Add(new Line { Text = text, Color = color });
	}
	public void Clear() { lines.Clear(); draw.Visible = false; }

	/// bottom: where the newest line stands, in rig space.
	public void Tick(in UiPose bottom, bool shown, float dt) {
		for (int i = lines.Count - 1; i >= 0; i--) {
			var l = lines[i];
			l.Age += dt;
			if (l.Age > Life) lines.RemoveAt(i); else lines[i] = l;
		}
		draw.Visible = shown && lines.Count > 0;
		if (!draw.Visible) return;
		draw.T.localPosition = bottom.Pos;
		draw.T.localRotation = bottom.Rot;
		for (int attempt = 0; attempt < 3; attempt++) {
			int version = UiAssets.FontVersion;
			mesh.Clear();
			for (int i = 0; i < lines.Count; i++) {
				var l = lines[i];
				float appear = Mathf.Clamp01(l.Age / 0.12f), gone = Mathf.Clamp01((Life - l.Age) / 0.5f);
				float y = -LineHeight * (lines.Count - 1 - i) - 18 - 10 * appear;
				mesh.Text(sheet, l.Text, W / 2, y, 30 * (1.35f - 0.35f * appear), UiColors.WithAlpha(l.Color, gone), UiMesh.Align.Center, W);
			}
			if (version == UiAssets.FontVersion) break;
		}
		draw.Mat.mainTexture = UiAssets.Font.material.mainTexture;
		mesh.Apply(draw.Mesh);
	}

	public void Dispose() { draw.Dispose(); }
}
}
