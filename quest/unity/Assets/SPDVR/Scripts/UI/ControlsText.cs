// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;

namespace SPDVR.UI {

/// What each button does, for the card in the lobby and on the wrist. ControlTests.TheCardTellsTheTruth performs every
/// row on the real controls, so a changed gesture has to be changed here too.
public static class ControlsText {
	public struct Row {
		/// For the test.
		public string Id;
		/// The physical button, as printed on the controllers of the Quest.
		public string Button;
		public string Does;
	}

	public static List<Row> Rows(bool leftHanded) {
		string weapon = leftHanded ? "Left" : "Right", off = leftHanded ? "Right" : "Left";
		string low = leftHanded ? "X" : "A", high = leftHanded ? "Y" : "B", offLow = leftHanded ? "A" : "X", offHigh = leftHanded ? "B" : "Y";
		var rows = new List<Row>(20);
		void Add(string id, string button, string does) => rows.Add(new Row { Id = id, Button = button, Does = does });
		Add("click", weapon + " trigger", "Walk there, attack, open, take");
		Add("swing", "Swing the weapon", "Attack who stands before you");
		Add("aim", weapon + " trigger held", "Aim a throw or a wand; let go to use it");
		Add("cancel", high, "Cancel aiming, close, stop");
		Add("wait", low, "Wait a turn");
		Add("search", low + " held", "Search around you");
		Add("examine", weapon + " stick pressed", "Examine: then point at something");
		Add("turn", weapon + " stick", "Turn");
		Add("zoom", weapon + " stick", "On the tabletop: up and down zoom");
		Add("step", off + " stick", "Take steps");
		Add("view", off + " stick pressed", "Dungeon or tabletop view");
		Add("inventory", offLow, "Inventory");
		Add("bag", offLow + " held", "Quick bag");
		Add("rest", offHigh, "Rest until something happens");
		Add("game", "Menu button", "Game menu: settings, save and leave"); // on the left controller for either hand
		Add("wheel", off + " grip held", "Wheel: quickslots and all other actions");
		Add("assign", off + " trigger on the wheel", "Put something else into that slot");
		Add("menu", off + " trigger", "Choices for where the other hand points");
		Add("pickup", "Grip near the floor", "Pick up what lies at your feet");
		Add("self", "\"On myself\" at the wrist", "Your own place: stairs, or aim at yourself");
		return rows;
	}
}
}
