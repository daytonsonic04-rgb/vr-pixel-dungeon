// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SPDVR.Net {

[Flags] public enum CellFlags : byte {
	None = 0, Visited = 1, Mapped = 2, InFov = 4, Discoverable = 8, Water = 16, Pit = 32, Passable = 64, LosBlocking = 128
}
public enum Region : byte { Sewers, Prison, Caves, City, Halls, Other }
public enum CharKind : byte { Hero, Enemy, Neutral, Ally }
public enum CharAnim : byte { Idle, Run, Attack, Operate, Zap, Die, Other }
[Flags] public enum CharFlags : byte {
	None = 0, FlipH = 1, Flying = 2, Sleeping = 4, Paralysed = 8, Invisible = 16, Boss = 32, Dying = 64, Moving = 128
}
public enum VisualClass : byte { Image, Particle, Text, Polygon }
[Flags] public enum VisualFlags : byte { None = 0, Additive = 1, FlipH = 2, FlipV = 4, FollowsChar = 8 }
public enum VisualLayer : byte {
	Ripple, LevelVisual, FloorEmitter, Heap, Mob, Emitter, Effect, Gas, Spell, OverFog, CheckedCell, TargetedCell, Status,
	HealthIndicator, Emoicon, LevelWallVisual
}
public enum CustomTileLayer : byte { Floor, Terrain, Wall }
public enum RegionKind : byte {
	Full, Status, Toolbar, Log, Menu, BossBar, Tag, Window, InventoryPane, Toast, Banner, Other
}
public enum MusicOp : byte { Play, Stop, Pause, Resume, Volume }

public struct SceneInfo {
	/// Simple class name of the game's scene, for example "TitleScene" or "GameScene". Empty before the first one.
	public string Name;
	public bool InGame;
	public bool WorldVisible;
}

/// The dungeon level now shown. A new instance is made for every Level message.
public sealed class LevelState {
	public int Serial, Depth, Branch, Width, Height, Feeling, ViewDistance, Entrance, Exit;
	public Region Region;
	public string ClassName, TilesTexture, WaterTexture;

	// one entry per cell
	public byte[] Terrain;
	public CellFlags[] Flags;
	public byte[] Variance;
	public short[] BaseTile, RaisedTile, FeatureTile;
	public uint[] Fog; // ARGB of the fog of war

	public int Length => Terrain.Length;
	public bool Inside(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height;
	public int Cell(int x, int y) => x + y * Width;
	public bool Valid(int cell) => (uint)cell < (uint)Terrain.Length;
	public bool Known(int cell) => (Flags[cell] & (CellFlags.Visited | CellFlags.Mapped)) != 0 || Visible(cell);
	public bool Visible(int cell) => (Flags[cell] & CellFlags.InFov) != 0;
}

/// A patch of special tiles drawn over the level (boss arenas, quest areas).
public sealed class CustomTilemap {
	public int Id, TexId, X, Y, W, H;
	public CustomTileLayer Layer;
	public string ClassName;
	public short[] Data; // W*H tile indices, -1 none
}

/// A rectangle of a texture in texture pixels, y down.
public struct TexFrame : IEquatable<TexFrame> {
	public int TexId;
	public short X, Y, W, H;
	public bool Equals(TexFrame o) => TexId == o.TexId && X == o.X && Y == o.Y && W == o.W && H == o.H;
	public override bool Equals(object o) => o is TexFrame f && Equals(f);
	public override int GetHashCode() => (((TexId * 397 ^ X) * 397 ^ Y) * 397 ^ W) * 397 ^ H;
	public override string ToString() => TexId + ":" + X + "," + Y + " " + W + "x" + H;
}

/// A character on the level. The same instance is updated in place for as long as the character exists.
public sealed class CharState {
	public int Id;
	public string ClassName;
	public CharKind Kind;
	public int Cell;
	public TexFrame Frame;
	public float X, Y;           // sprite centre in world px, as of the last tick
	public float SmoothX, SmoothY; // the same, interpolated for this rendered frame
	public float W, H;           // px, after scale
	public CharFlags Flags;
	public CharAnim Anim;
	public uint Mul, Add;        // RGBA, see TintUtil
	public int Hp, Ht, Shield;
	public uint States;          // bit per CharSprite.State ordinal
	public float Lift;           // px the sprite is raised above the ground by a jump; the ground is at Y + Lift
	public bool Additive;        // drawn with additive blending
	/// Free for the area that draws characters; cleared when the instance is recycled.
	public object View;

	public bool Has(CharFlags f) => (Flags & f) != 0;
	internal float fromX, fromY;
	internal int seen;
}

/// A sprite, particle, text or polygon the game shows in the world. Updated in place while it exists.
public sealed class VisualState {
	public int Id;
	public VisualClass Class;
	public VisualLayer Layer;
	public VisualFlags Flags;
	public int OwnerChar;        // Actor id or -1
	public TexFrame Frame;
	public float X, Y, SmoothX, SmoothY; // centre, world px
	public float W, H;           // px, after scale
	public float Angle;          // degrees, clockwise on the 2D screen
	public uint Mul, Add;
	public float Z;              // px above the floor, or NaN
	public string Text;          // Class == Text
	public uint TextRgb;
	public int VertexCount;      // Class == Polygon: triangle fan
	public Vector2[] Vertices = Array.Empty<Vector2>(); // world px; may be longer than VertexCount
	public uint[] VertexColors = Array.Empty<uint>();   // RGBA
	/// Free for the area that draws visuals; cleared when the instance is recycled.
	public object View;

	public bool Has(VisualFlags f) => (Flags & f) != 0;
	internal float fromX, fromY;
	internal int seen;
}

public struct HeapState { public int Cell; public byte Type; public int VisualId; public int Count; public string Title; }
/// A creature the player sees now, or a disguised mimic that he has seen, told as the chest it imitates. Frame: its picture at rest.
public struct SightState {
	public int Id, Cell;
	/// The hero stands in its view now; it has noticed him; it passes for a chest (the others are false then).
	public bool Sees, Noticed, Chest;
	/// The hero only knows of it, by mind vision or through others' eyes; its cell counts as in view all the same.
	public bool Sensed;
	/// No enemy: an ally, or someone to talk to.
	public bool Friend;
	public TexFrame Frame;
	public string Name;
}
/// A stair or ladder that the player has found.
public struct WayState {
	public int Cell;
	/// 0 the way in, 1 the way down, 2 to a side floor.
	public byte Kind;
	public TexFrame Frame;
	public string Name;
}
public struct TrapState { public int Cell; public byte Color, Shape; public bool Active; public string Name; }
public struct PlantState { public int Cell; public int Image; public string ClassName; }

public struct ItemIcon { public bool Has; public TexFrame Frame; public string Name; }
public struct QuickSlotState { public bool Has; public TexFrame Frame; public int Quantity; public bool Usable; public string Status, Level, Name; public uint StatusColor, LevelColor; public TexFrame Icon; }
public struct BuffState { public int Icon; public uint Tint; public float Fade; public string Name; }

public sealed class PlayerState {
	/// False until the first StatePlayer message of a run.
	public bool Valid;
	public int Hp, Ht, Shield, Level, Exp, MaxExp, Str, Gold, Energy, Depth, Cell;
	public bool Ready, Resting;
	public byte HeroClass;
	public float Hunger;
	public int LightRadius;
	public ItemIcon Weapon, OffHand, Armor, Misc;
	public readonly List<QuickSlotState> QuickSlots = new List<QuickSlotState>(8);
	public readonly List<BuffState> Buffs = new List<BuffState>(16);
	public int AttackTargetCell = -1;
}

/// A part of the UI surface, in surface pixels with y down.
public struct UiRegion {
	public RegionKind Kind;
	public int Id;
	public int X, Y, W, H;
	public string ClassName;
	public bool Contains(float px, float py) => px >= X && py >= Y && px < X + W && py < Y + H;
}

public struct TargetingState { public bool Active; public string Prompt; public int MaxRange; }
/// What the game knows and a player of the 2D version sees at a glance, but nothing else in the protocol tells.
public sealed class HintsState {
	/// False until the first Hints message of a connection: then guess, as the clients of older hosts do.
	public bool Known;
	/// What a cell is asked for: 0 unknown, 1 throw, 2 zap or beam, 3 melee, 4 place.
	public byte Aim;
	/// The inventory pane waits for an item.
	public bool ChoosingItem;
	public bool AmuletHeld;
	/// Ids of the characters the hero can attack now.
	public readonly List<int> Attackable = new List<int>(16);

	internal void Clear() { Known = ChoosingItem = AmuletHeld = false; Aim = 0; Attackable.Clear(); }
}

public struct TextInputState { public bool Active, Multiline; public string Current; public int MaxLength; }

public struct LogLine { public string Text; public uint Argb; }
public struct GameEvent { public string Name; public int A, B; public string S; }
public struct SoundCue { public string Asset; public float Volume, Pitch, Pan; public int Cell; }
public struct MusicCue { public MusicOp Op; public string Asset; public bool Loop; public float Volume; }

/// Everything the game told us, updated once per rendered frame in whole ticks, on the main thread.
/// Subscribers run after a tick is fully applied, in the order the signals are listed here.
public sealed class GameState {
	/// The enemy the wand in the hand waits to shoot at, with the next pull of the trigger, or -1.
	public int WandAsks { get; internal set; } = -1;

	// ---- connection
	public bool Connected { get; internal set; }
	public string GameVersion { get; internal set; } = "";
	public bool DebugAllowed { get; internal set; }
	public uint Tick { get; internal set; }
	public float TickDelta { get; internal set; } = 1f / 60f;
	/// 0 at the moment a tick was applied, 1 when the next one is due. SmoothX/Y already use it.
	public float Alpha { get; private set; } = 1f;

	// ---- the world
	public SceneInfo Scene = new SceneInfo { Name = "" };
	/// Null when no level was received yet or the connection was lost.
	public LevelState Level { get; internal set; }
	public readonly Dictionary<int, CustomTilemap> CustomTiles = new Dictionary<int, CustomTilemap>();
	public readonly List<CharState> Chars = new List<CharState>(64);
	public readonly Dictionary<int, CharState> CharById = new Dictionary<int, CharState>(64);
	public readonly List<VisualState> Visuals = new List<VisualState>(512);
	public readonly Dictionary<int, VisualState> VisualById = new Dictionary<int, VisualState>(512);
	public readonly List<HeapState> Heaps = new List<HeapState>();
	public readonly List<SightState> Sights = new List<SightState>();
	public readonly List<WayState> Ways = new List<WayState>();
	public readonly List<TrapState> Traps = new List<TrapState>();
	public readonly List<PlantState> Plants = new List<PlantState>();

	// ---- player and UI
	public readonly PlayerState Player = new PlayerState();
	public CharState Hero { get; internal set; }

	/// Whether somebody translucent, mostly one who just died, is at most that many cells from the hero.
	public bool FadingNear(int cells = 2) {
		if (Hero == null || Level == null) return false;
		int w = Level.Width;
		for (int i = 0; i < Chars.Count; i++) {
			var c = Chars[i];
			if (c == Hero || (c.Mul & 255) > 250) continue;
			if (Mathf.Abs(c.Cell % w - Hero.Cell % w) <= cells && Mathf.Abs(c.Cell / w - Hero.Cell / w) <= cells) return true;
		}
		return false;
	}
	/// Windows are ordered back to front; the last one is topmost.
	public readonly List<UiRegion> Regions = new List<UiRegion>(32);
	public TargetingState Targeting = new TargetingState { Prompt = "" };
	public readonly HintsState Hints = new HintsState();
	public TextInputState TextInput = new TextInputState { Current = "" };
	/// Newest last, at most LogLimit lines.
	public readonly List<LogLine> Log = new List<LogLine>(LogLimit);
	public const int LogLimit = 100;

	// ---- signals
	/// The store was reset; a full state follows. Drop everything derived from the old one.
	public readonly Signal Reset = new Signal();
	public readonly Signal ConnectionChanged = new Signal();
	public readonly Signal<GameTexture> TextureChanged = new Signal<GameTexture>();
	public readonly Signal SceneChanged = new Signal();
	/// A new level. Its cells usually came in the same tick and are already in place.
	public readonly Signal<LevelState> LevelChanged = new Signal<LevelState>();
	/// The indices of cells that changed. The list is reused: do not keep it.
	public readonly Signal<List<int>> CellsChanged = new Signal<List<int>>();
	public readonly Signal CustomTilesChanged = new Signal();
	public readonly Signal<CharState> CharRemoved = new Signal<CharState>();
	public readonly Signal<CharState> CharAdded = new Signal<CharState>();
	public readonly Signal<VisualState> VisualRemoved = new Signal<VisualState>();
	public readonly Signal<VisualState> VisualAdded = new Signal<VisualState>();
	public readonly Signal HeapsChanged = new Signal();
	public readonly Signal TrapsChanged = new Signal();
	public readonly Signal PlantsChanged = new Signal();
	public readonly Signal PlayerChanged = new Signal();
	public readonly Signal RegionsChanged = new Signal();
	public readonly Signal TargetingChanged = new Signal();
	public readonly Signal TextInputChanged = new Signal();
	// one-shots, in the order the game sent them
	public readonly Signal<SoundCue> SoundPlayed = new Signal<SoundCue>();
	public readonly Signal<MusicCue> MusicCommand = new Signal<MusicCue>();
	public readonly Signal<GameEvent> EventRaised = new Signal<GameEvent>();
	public readonly Signal<LogLine> LogAdded = new Signal<LogLine>();
	/// Last, once per applied tick.
	public readonly Signal Ticked = new Signal();

	float sinceTick;

	/// Whatever this tick did not mention goes on from where it is drawn. Otherwise it would fall back towards its last start
	/// with every tick, and somebody who has just stopped would tremble.
	internal void MarkTick() {
		sinceTick = 0;
		for (int i = 0; i < Chars.Count; i++) { var c = Chars[i]; c.fromX = c.SmoothX; c.fromY = c.SmoothY; }
		for (int i = 0; i < Visuals.Count; i++) { var v = Visuals[i]; v.fromX = v.SmoothX; v.fromY = v.SmoothY; }
	}

	/// Advances the interpolation. Called once per rendered frame after new ticks were applied.
	internal void Smooth(float frameDelta) {
		float span = Mathf.Clamp(TickDelta, 1f / 120f, 1f / 15f);
		Alpha = Mathf.Clamp01((sinceTick + frameDelta) / span);
		sinceTick += frameDelta;
		for (int i = 0; i < Chars.Count; i++) {
			var c = Chars[i];
			c.SmoothX = c.fromX + (c.X - c.fromX) * Alpha;
			c.SmoothY = c.fromY + (c.Y - c.fromY) * Alpha;
		}
		for (int i = 0; i < Visuals.Count; i++) {
			var v = Visuals[i];
			v.SmoothX = v.fromX + (v.X - v.fromX) * Alpha;
			v.SmoothY = v.fromY + (v.Y - v.fromY) * Alpha;
		}
	}

	/// Topmost region at a surface position, or -1.
	public int RegionAt(float x, float y) {
		for (int i = Regions.Count - 1; i >= 0; i--) if (Regions[i].Contains(x, y)) return i;
		return -1;
	}
}

/// Conversions between the game's 2D pixels, cells and the local space of the world root (1 unit = 1 cell).
public static class Coords {
	public const float PxPerCell = 16f;
	public const float WallHeight = 1.5f;

	public static Vector3 PxToLocal(float x, float y, float height = 0) => new Vector3(x / PxPerCell, height, -y / PxPerCell);
	public static Vector3 CellCentre(int cell, int width, float height = 0) =>
		new Vector3(cell % width + 0.5f, height, -(cell / width + 0.5f));
	/// Cell under a point in world-root local space, or -1 outside the level.
	public static int LocalToCell(Vector3 p, LevelState level) {
		int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(-p.z);
		return level != null && level.Inside(x, y) ? level.Cell(x, y) : -1;
	}
}

/// Unpacks the protocol's colours. All of them are gamma-space (sRGB), as in the 2D game.
public static class TintUtil {
	/// RGBA packed as 0xRRGGBBAA.
	public static Color Rgba(uint c) => new Color((c >> 24) / 255f, (c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);
	/// ARGB packed as 0xAARRGGBB.
	public static Color Argb(uint c) => new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, (c >> 24) / 255f);
	/// addRGBA is biased: 128 means 0, so each channel covers about -1..1.
	public static Vector4 Add(uint c) => new Vector4(
		((int)(c >> 24) - 128) / 127f, ((int)(c >> 16 & 255) - 128) / 127f,
		((int)(c >> 8 & 255) - 128) / 127f, ((int)(c & 255) - 128) / 127f);
}
}
