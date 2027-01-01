// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.App;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using Hand = SPDVR.App.Hand;

namespace SPDVR.Rig {

/// Head and hands. With a headset they follow the OpenXR devices; without one the mouse and keyboard stand in:
/// right mouse button + move: look, cursor: right-hand ray, left button: trigger, WASD: left stick, Q/E: snap turn,
/// wheel: right stick Y, Space: A, Esc: B, I: X, Z: Y, Tab: menu, V: left stick click, X: right stick click (item
/// wheel), F: left grip, G: right grip (examine).
public sealed class PlayerRig : GameSystem, IRig {
	public override int Order => 0;

	public bool IsXR => headset || Script != null;
	bool headset;
	/// Hands moved by a script instead of controllers (ShotDriver): everything else behaves as with a headset.
	public ScriptedHands Script { get; private set; }
	public ScriptedHands UseScript() {
		if (headset) throw new System.Exception("there is a headset");
		if (Script != null) return Script;
		for (int i = 0; i < 2; i++) anchors[i].SetParent(Root, false);
		return Script = new ScriptedHands();
	}
	public Transform Root { get; private set; }
	public Camera Camera { get; private set; }
	public float EyeHeight => Camera.transform.localPosition.y;
	public HandState Left { get; } = new HandState();
	public HandState Right { get; } = new HandState();
	public bool CameraOverride { get; set; }

	const float DesktopEyeHeight = 1.65f;

	readonly Transform[] anchors = new Transform[2];
	readonly XrHand[] xrHands = new XrHand[2];
	TrackedPoseDriver headDriver;
	float yaw, pitch;

	public Transform Anchor(Hand hand) => anchors[(int)hand];

	public override void Init() {
		headset = XRGeneralSettings.Instance != null && XRGeneralSettings.Instance.Manager != null
			&& XRGeneralSettings.Instance.Manager.activeLoader != null;

		Root = new GameObject("Rig").transform;
		Root.SetParent(Ctx.Scene, false);

		var head = new GameObject("Head") { tag = "MainCamera" };
		head.transform.SetParent(Root, false);
		head.transform.localPosition = new Vector3(0, DesktopEyeHeight, 0);
		Camera = head.AddComponent<Camera>();
		Camera.nearClipPlane = 0.05f;
		Camera.farClipPlane = 200f;
		Camera.clearFlags = CameraClearFlags.SolidColor;
		Camera.backgroundColor = Color.black;
		Camera.allowHDR = false;
		Camera.fieldOfView = 75;
		var data = Camera.GetUniversalAdditionalCameraData();
		data.renderPostProcessing = false;
		data.renderShadows = false;
		data.requiresDepthTexture = false;
		data.requiresColorTexture = false;
		head.AddComponent<AudioListener>();

		for (int i = 0; i < 2; i++) {
			anchors[i] = new GameObject((Hand)i + " hand").transform;
			anchors[i].SetParent(Root, false);
		}

		if (headset) {
			headDriver = Drive(head, "<XRHMD>/centerEyePosition", "<XRHMD>/centerEyeRotation");
			for (int i = 0; i < 2; i++) {
				string device = i == 0 ? "<XRController>{LeftHand}" : "<XRController>{RightHand}";
				Drive(anchors[i].gameObject, device + "/devicePosition", device + "/deviceRotation");
				xrHands[i] = new XrHand(device, i == 0 ? XRNode.LeftHand : XRNode.RightHand);
			}
			QuestDisplay.Configure();
		} else {
			anchors[0].SetParent(head.transform, false);
			anchors[1].SetParent(head.transform, false);
			anchors[0].localPosition = new Vector3(-0.25f, -0.3f, 0.45f);
			anchors[1].localPosition = new Vector3(0.25f, -0.3f, 0.45f);
		}
		Ctx.Provide<IRig>(this);
	}

	static TrackedPoseDriver Drive(GameObject o, string position, string rotation) {
		var d = o.AddComponent<TrackedPoseDriver>();
		var p = new InputAction(o.name + " position", InputActionType.Value, position, expectedControlType: "Vector3");
		var r = new InputAction(o.name + " rotation", InputActionType.Value, rotation, expectedControlType: "Quaternion");
		d.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
		d.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
		d.ignoreTrackingState = true;
		d.positionInput = new InputActionProperty(p);
		d.rotationInput = new InputActionProperty(r);
		p.Enable();
		r.Enable();
		return d;
	}

	public override void Update(float dt) {
		if (headDriver != null && headDriver.enabled == CameraOverride) headDriver.enabled = !CameraOverride;
		if (Script != null) {
			Script.Read(0, Left, Root, anchors[0], dt);
			Script.Read(1, Right, Root, anchors[1], dt);
		} else if (headset) {
			xrHands[0].Read(Left, Root, dt);
			xrHands[1].Read(Right, Root, dt);
		} else Desktop(dt);
		RestPressed(Hand.Left, Left); RestPressed(Hand.Right, Right);
	}

	/// Where each stick really is. HandState.Stick is for scrolling and the like: it rests while the stick is pressed in, and
	/// then until it was back in the middle, as tilting it means something else then.
	readonly Vector2[] tilts = new Vector2[2];
	readonly bool[] pressedIn = new bool[2];
	public Vector2 Tilt(Hand hand) => tilts[(int)hand];
	void RestPressed(Hand hand, HandState h) {
		int i = (int)hand;
		tilts[i] = h.Stick;
		if (h.StickClick.Held) pressedIn[i] = true; else if (h.Stick.magnitude < 0.25f) pressedIn[i] = false;
		if (pressedIn[i]) h.Stick = Vector2.zero;
	}

	public void Haptic(Hand hand, float strength, float seconds) {
		if (headset) xrHands[(int)hand].Haptic(strength, seconds);
	}

	public override void Dispose() { if (headset) { xrHands[0].Dispose(); xrHands[1].Dispose(); } }

	// ---------------------------------------------------------------- desktop

	void Desktop(float dt) {
		var mouse = Mouse.current;
		var keys = Keyboard.current;
		var head = Camera.transform;
		if (mouse != null && mouse.rightButton.isPressed && !CameraOverride) {
			Vector2 d = mouse.delta.ReadValue();
			yaw += d.x * 0.2f;
			pitch = Mathf.Clamp(pitch - d.y * 0.2f, -89, 89);
		}
		if (!CameraOverride) {
			head.localPosition = new Vector3(0, DesktopEyeHeight, 0);
			head.localRotation = Quaternion.Euler(pitch, yaw, 0);
		}

		for (int i = 0; i < 2; i++) {
			var h = i == 0 ? Left : Right;
			h.Tracked = true;
			h.Position = anchors[i].position;
			h.Rotation = anchors[i].rotation;
			h.AimPosition = h.Position;
			h.AimRotation = head.rotation;
		}
		if (mouse != null) {
			Ray r = Camera.ScreenPointToRay(mouse.position.ReadValue());
			Right.AimPosition = r.origin;
			Right.AimRotation = Quaternion.LookRotation(r.direction, head.up);
			float wheel = Mathf.Clamp(mouse.scroll.ReadValue().y, -1, 1);
			Right.Stick = new Vector2(keys != null ? Axis(keys.qKey.isPressed, keys.eKey.isPressed) : 0, wheel);
			Right.TriggerValue = mouse.leftButton.isPressed ? 1 : 0;
			Right.Trigger.Set(mouse.leftButton.isPressed, dt);
		}
		if (keys == null) return;
		Left.Stick = new Vector2(Axis(keys.aKey.isPressed, keys.dKey.isPressed), Axis(keys.sKey.isPressed, keys.wKey.isPressed));
		Left.GripValue = keys.fKey.isPressed ? 1 : 0;
		Right.GripValue = keys.gKey.isPressed ? 1 : 0;
		Left.Grip.Set(keys.fKey.isPressed, dt);
		Right.Grip.Set(keys.gKey.isPressed, dt);
		Right.Primary.Set(keys.spaceKey.isPressed, dt);
		Right.Secondary.Set(keys.escapeKey.isPressed, dt);
		Left.Primary.Set(keys.iKey.isPressed, dt);
		Left.Secondary.Set(keys.zKey.isPressed, dt);
		Left.Menu.Set(keys.tabKey.isPressed, dt);
		Left.StickClick.Set(keys.vKey.isPressed, dt);
		Right.StickClick.Set(keys.xKey.isPressed, dt);
	}

	static float Axis(bool minus, bool plus) => (plus ? 1 : 0) - (minus ? 1 : 0);

	// ---------------------------------------------------------------- OpenXR

	/// Reads one controller through the Input System, by usage, so that Touch and Touch Plus both work.
	sealed class XrHand {
		readonly List<InputAction> all = new List<InputAction>();
		readonly InputAction tracked, position, rotation, aimPosition, aimRotation, stick, trigger, grip, triggerButton,
			gripButton, primary, secondary, stickClick, menu;
		readonly XRNode node;
		readonly List<UnityEngine.XR.InputDevice> haptics = new List<UnityEngine.XR.InputDevice>();
		Vector3 lastPosition;
		Quaternion lastRotation = Quaternion.identity;
		bool hadPose;

		public XrHand(string device, XRNode node) {
			this.node = node;
			tracked = Button(device + "/{IsTracked}");
			position = Value(device + "/devicePosition", "Vector3");
			rotation = Value(device + "/deviceRotation", "Quaternion");
			aimPosition = Value(device + "/pointerPosition", "Vector3");
			aimRotation = Value(device + "/pointerRotation", "Quaternion");
			stick = Value(device + "/{Primary2DAxis}", "Vector2");
			trigger = Value(device + "/{Trigger}", "Axis");
			grip = Value(device + "/{Grip}", "Axis");
			triggerButton = Button(device + "/{TriggerButton}");
			gripButton = Button(device + "/{GripButton}");
			primary = Button(device + "/{PrimaryButton}");
			secondary = Button(device + "/{SecondaryButton}");
			stickClick = Button(device + "/{Primary2DAxisClick}");
			menu = Button(device + "/{MenuButton}");
			foreach (var a in all) a.Enable();
		}

		InputAction Value(string path, string type) {
			var a = new InputAction(path, InputActionType.PassThrough, path, expectedControlType: type);
			all.Add(a);
			return a;
		}
		InputAction Button(string path) => Value(path, "Button");
		static bool On(InputAction a) => a.ReadValue<float>() > 0.5f;

		public void Read(HandState h, Transform space, float dt) {
			h.Tracked = On(tracked);
			Vector3 p = position.ReadValue<Vector3>();
			Quaternion q = Valid(rotation.ReadValue<Quaternion>());
			if (hadPose && h.Tracked && dt > 0) {
				// one frame of a 72 Hz display is noisy: blend a little
				Vector3 v = (p - lastPosition) / dt;
				(q * Quaternion.Inverse(lastRotation)).ToAngleAxis(out float angle, out Vector3 axis);
				if (angle > 180) angle -= 360;
				Vector3 w = Mathf.Abs(angle) < 0.01f ? Vector3.zero : axis * (angle * Mathf.Deg2Rad / dt);
				float k = 1 - Mathf.Exp(-dt * 60);
				h.Velocity = Vector3.Lerp(h.Velocity, space.TransformVector(v), k);
				h.AngularVelocity = Vector3.Lerp(h.AngularVelocity, space.TransformDirection(w), k);
			} else h.Velocity = h.AngularVelocity = Vector3.zero;
			hadPose = h.Tracked;
			lastPosition = p;
			lastRotation = q;
			h.Position = space.TransformPoint(p);
			h.Rotation = space.rotation * q;
			h.AimPosition = space.TransformPoint(aimPosition.ReadValue<Vector3>());
			h.AimRotation = space.rotation * Valid(aimRotation.ReadValue<Quaternion>());
			h.Stick = stick.ReadValue<Vector2>();
			h.TriggerValue = trigger.ReadValue<float>();
			h.GripValue = grip.ReadValue<float>();
			// hysteresis on the analogue value; the runtime's own click point is too deep for a pointer
			h.Trigger.Set(h.TriggerValue > (h.Trigger.Held ? 0.35f : 0.55f) || On(triggerButton) && h.TriggerValue == 0, dt);
			h.Grip.Set(h.GripValue > (h.Grip.Held ? 0.35f : 0.55f) || On(gripButton) && h.GripValue == 0, dt);
			h.Primary.Set(On(primary), dt);
			h.Secondary.Set(On(secondary), dt);
			h.StickClick.Set(On(stickClick), dt);
			h.Menu.Set(On(menu), dt);
		}

		static Quaternion Valid(Quaternion q) => q.x == 0 && q.y == 0 && q.z == 0 && q.w == 0 ? Quaternion.identity : q;

		public void Haptic(float strength, float seconds) {
			InputDevices.GetDevicesAtXRNode(node, haptics);
			for (int i = 0; i < haptics.Count; i++) haptics[i].SendHapticImpulse(0, Mathf.Clamp01(strength), seconds);
		}

		public void Dispose() { foreach (var a in all) { a.Disable(); a.Dispose(); } }
	}
}
}
