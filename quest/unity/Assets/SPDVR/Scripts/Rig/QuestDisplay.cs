// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.XR.OpenXR.Features.Meta;
#endif

namespace SPDVR.Rig {

/// Run-time display settings of the headset: 72 Hz, foveation and a floor-level origin.
public static class QuestDisplay {
	public const float RefreshRate = 72f;

	/// Goes up when the system has moved the tracking origin, as when the player holds the Meta button.
	public static int OriginMoves { get; private set; }
	internal static void OriginMoved(XRInputSubsystem _) => OriginMoves++;

	public static void Configure() {
#if UNITY_ANDROID && !UNITY_EDITOR
		// before the floor is asked for: without it that means the STAGE space, which the Meta button does not move
		UnityEngine.XR.OpenXR.OpenXRSettings.SetAllowRecentering(true);
#endif
		var inputs = new List<XRInputSubsystem>();
		SubsystemManager.GetSubsystems(inputs);
		foreach (var i in inputs) {
			i.trackingOriginUpdated -= OriginMoved;
			i.trackingOriginUpdated += OriginMoved;
			if (!i.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor))
				Debug.LogWarning("The headset offers no floor-level origin; it reports " + i.GetTrackingOriginMode());
		}

		var displays = new List<XRDisplaySubsystem>();
		SubsystemManager.GetSubsystems(displays);
		foreach (var d in displays) {
			d.foveatedRenderingFlags = XRDisplaySubsystem.FoveatedRenderingFlags.None; // fixed: no gaze
			d.foveatedRenderingLevel = 1f;
#if UNITY_ANDROID && !UNITY_EDITOR
			if (!d.TryRequestDisplayRefreshRate(RefreshRate)) Debug.LogWarning("72 Hz was refused");
#endif
		}
		Time.fixedDeltaTime = 1f / RefreshRate;
	}
}
}
