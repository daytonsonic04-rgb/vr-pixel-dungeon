// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Fx {

/// Decides what a full-screen flash becomes in a headset: softer, slower, and never more than three in a second.
public sealed class FlashModel {
	public const float MaxAlpha = 0.35f;
	const float Attack = 0.05f, Decay = 0.55f, Gap = 1f / 3f;

	float age = 100, peak, sinceLast = 100;
	public Color Color { get; private set; }
	public float Alpha { get; private set; }
	/// Adds light to the view; otherwise the colour covers it, as the dark flashes of the game do.
	public bool AddsLight { get; private set; }

	/// argb as in GameScene.flash: with no alpha byte the colour is opaque. False when it came too soon after another, or
	/// cannot be seen in the original: 0 stays fully transparent there (YogFist calls flash(0, false)).
	public bool Flash(uint argb, bool addsLight = true) {
		if (sinceLast < Gap) return false;
		if (addsLight && (argb & 0xFFFFFF) == 0) return false; // no light
		float a = (argb >> 24) / 255f;
		if (a == 0) { if ((argb & 0xFFFFFF) == 0) return false; a = 1; }
		Color = new Color((argb >> 16 & 255) / 255f, (argb >> 8 & 255) / 255f, (argb & 255) / 255f);
		// the wound flash carries its strength in the red channel over black (Hero.damage)
		float bright = Mathf.Max(Color.r, Mathf.Max(Color.g, Color.b));
		if (bright > 0.02f && a >= 0.99f) { a *= bright; Color = new Color(Color.r / bright, Color.g / bright, Color.b / bright); }
		AddsLight = addsLight;
		peak = Mathf.Min(MaxAlpha, a * 0.7f);
		age = 0;
		sinceLast = 0;
		return true;
	}

	public void Update(float dt) {
		age += dt; sinceLast += dt;
		if (age < Attack) Alpha = peak * age / Attack;
		else {
			float k = Mathf.Clamp01(1 - (age - Attack) / Decay);
			Alpha = peak * k * k;
		}
	}
}

/// The game's screen shake. The head must never be moved against the player's will, so the shake is offered as a tiny,
/// damped offset for the world (at most 4 mm in the diorama's scale of things) and as falling dust.
public sealed class ShakeModel {
	public const float MaxOffset = 0.004f; // metres
	float power, left, length = 1;
	public float Level { get; private set; }   // 0..1, for dust, haptics and sound
	public Vector3 Offset { get; private set; } // metres

	/// Magnitude in the game's pixels (0.5 .. 5, already scaled by the player's setting).
	public void Shake(float magnitude, float seconds) {
		if (magnitude <= 0 || seconds <= 0) return;
		power = Mathf.Clamp01(magnitude / 5);
		left = length = Mathf.Min(seconds, 3);
	}

	public void Update(float dt, float time) {
		left = Mathf.Max(0, left - dt);
		Level = left > 0 ? power * (left / length) : 0;
		float a = MaxOffset * Level / 1.7321f; // three axes together stay below the limit
		Offset = new Vector3(Mathf.Sin(time * 47) * a, Mathf.Sin(time * 61 + 1) * a, Mathf.Sin(time * 53 + 2) * a);
	}
}

/// Draws flashes and warnings on a shell round the head.
public sealed class FxScreen {
	public readonly FlashModel Flash = new FlashModel();
	public readonly HeroFeel Feel = new HeroFeel();
	readonly Material material;
	static readonly int IdFill = Shader.PropertyToID("_Fill"), IdEdge = Shader.PropertyToID("_Edge"), IdSide = Shader.PropertyToID("_Side"), IdShape = Shader.PropertyToID("_Shape");
	float hurt, danger, threat;
	Vector3 threatPos;

	/// The hero stands in a cell that is about to be struck.
	public bool DangerOnHero;
	/// Whether shown at all; diorama players see the hero, so states and danger stay on the figure there.
	public bool FirstPerson;
	public float FlashStrength = 1;

	public FxScreen() {
		var shader = Resources.Load<Shader>("Shaders/Fx/FxScreen");
		if (shader == null) Debug.LogError("Effect shader missing: Resources/Shaders/Fx/FxScreen");
		else material = new Material(shader) { name = "fx screen", hideFlags = HideFlags.HideAndDontSave, renderQueue = 4000 };
	}

	public void Hurt(float share) { hurt = Mathf.Max(hurt, Mathf.Clamp(0.35f + share * 1.5f, 0.35f, 0.8f)); }

	/// Something appeared outside the field of view: the edge of view on that side glows for a moment.
	public void Threat(Vector3 local) { threatPos = local; threat = 1; }

	/// effects: see HeroFeel.Effects.
	public void Update(float dt, uint effects) {
		Flash.Update(dt);
		hurt = Mathf.Max(0, hurt - dt / 0.45f);
		threat = Mathf.Max(0, threat - dt / 1.4f);
		danger = Mathf.MoveTowards(danger, DangerOnHero && FirstPerson ? 1 : 0, dt / 0.15f);
		Feel.Update(dt, FirstPerson ? effects : 0);
	}

	public void Draw(Vector3 headPos, Quaternion headRot, in FxView view, int layer) {
		if (material == null) return;
		Color fill = Flash.Color; fill.a = Flash.Alpha * FlashStrength;
		Color edge = Feel.Edge;
		var style = Feel.Style;
		Vector4 side = Vector4.zero;
		if (style == EdgeStyle.Below) side = new Vector4(0, -1, 1, 0);
		var own = side;
		side = Vector4.zero; // warnings go all round
		bool warn = hurt > 0 && hurt >= edge.a;
		if (warn) edge = new Color(0.8f, 0, 0, hurt);
		if (danger > 0.01f) {
			float pulse = 0.45f + 0.15f * Mathf.Sin(view.Time * 7);
			if (danger * pulse >= edge.a) { edge = new Color(1, 0.12f, 0.08f, danger * pulse); warn = true; }
		} else if (threat > 0 && threat * 0.7f > edge.a && FirstPerson) {
			// direction of the threat as seen on the screen
			Vector3 to = threatPos - view.Head;
			Vector3 f = view.Forward;
			float right = to.x * f.z - to.z * f.x;
			side = new Vector4(right >= 0 ? 1 : -1, 0, 1, 0);
			edge = new Color(1, 0.55f, 0.1f, threat * 0.7f);
			warn = true;
		}
		if (!warn) side = own;
		if (fill.a < 0.004f && edge.a < 0.004f) return;
		material.SetVector(IdFill, fill); // vectors, because SetColor would convert the colour space
		material.SetVector(IdEdge, edge);
		material.SetVector(IdSide, side);
		// cosines of where the edge begins and is full: 32 and 50 degrees from the middle of the view, for Wide 14 and 46
		bool wide = !warn && style == EdgeStyle.Wide;
		material.SetVector(IdShape, new Vector4(wide ? 0.97f : 0.85f, wide ? 0.7f : 0.64f, !warn && style == EdgeStyle.Bands ? 1 : 0, Flash.AddsLight ? 1 : 0));
		var rp = new RenderParams(material) { worldBounds = new Bounds(headPos, Vector3.one * 4), layer = layer };
		Graphics.RenderMesh(rp, FxMeshes.Ball, 0, Matrix4x4.TRS(headPos, headRot, Vector3.one * 1.2f));
	}

	public void Dispose() => FxUtil.Destroy(material);
}
}
