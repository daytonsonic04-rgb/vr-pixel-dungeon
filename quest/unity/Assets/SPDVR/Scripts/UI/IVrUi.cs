// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.App;

namespace SPDVR.UI {

/// What the controls need from the UI. Get it with Ctx.Get<IVrUi>() in Start.
///
/// The UI works the panels by itself: both rays, triggers, fingers and the scrolling stick, for the game's surface as
/// well as for the keyboard, the settings and the other panels of the VR client. Controls only have to keep their
/// hands off: when Blocks(hand) is true, that hand's trigger must do nothing in the world.
///
/// Controls that send the ray's pointer events for the surface themselves (they call IUiPicker.Pick every frame)
/// may go on doing so: from the first call on, the UI leaves the ray of that surface to them and
/// keeps the fingers and its own panels. Over those Pick answers with a hit at (-1000, -1000), which the game ignores.
public interface IVrUi {
	/// The hand points at or touches a panel, or a window is open: its trigger is not for the world.
	bool Blocks(Hand hand);
	/// The hand's thumbstick scrolls a panel: no stepping, turning or zooming with it.
	bool UsesStick(Hand hand);
	/// Outside the dungeon, where nothing but menus is: turns the player by so many degrees to the right.
	void TurnInMenu(float degrees);
	/// A game window, the settings, the keyboard or a menu scene is open: no action in the dungeon makes sense.
	bool Modal { get; }
	/// What is open is only the game's menu or the settings: the hero may walk all the same.
	bool MayWalk { get; }
	/// The floor has just been entered and is still being built behind black.
	bool Dark { get; }
	/// Length of the pointing ray up to a panel in metres, or a negative number when it meets none.
	float BeamLength(Hand hand);

	/// The back button: closes the VR client's own panels, the keyboard, or the game's menu at a cell (on which "back"
	/// would open the game menu). False when there was none; then the game gets "back".
	bool Back();
	/// The trigger was pulled beside all panels. True when that closed a panel of the VR client or the game's menu at a
	/// cell, or when one is open that must not go away by accident (the keyboard): the world does not get the click.
	bool ClickOutside();
	void OpenSettings();
	/// The card that tells what each button does.
	void OpenControls();
	/// Called when the button for the hero's own cell is pressed. While nobody sets it the UI clicks the cell itself.
	System.Action SelfPressed { set; }
	/// Called with its cell when a direction icon is pressed: the same as a click on that cell of the map. While nobody sets
	/// it the UI clicks the cell itself.
	System.Action<int> CellPressed { set; }
	/// Called when a Recentre button is pressed, for the viewpoint. The UI places its own panels itself.
	System.Action RecentrePressed { set; }
	/// Puts the panels in front of where the player looks now.
	void Recentre();

	bool WheelOpen { get; }

	VrSettings Settings { get; }
}
}
