// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SPDVR.Net {

/// Applies server messages to a GameState and, when a tick is complete, tells the subscribers. Main thread only.
public sealed unsafe class StateDecoder {
	enum OneShotKind : byte { Sound, Music, Event, Log }
	struct OneShot { public OneShotKind Kind; public SoundCue Sound; public MusicCue Music; public GameEvent Event; public LogLine Log; }

	const float TeleportPx = 24f; // a longer jump in one tick is not interpolated

	readonly GameState s;
	readonly GameTextures textures;
	readonly UiSurface ui;
	readonly StringCache strings = new StringCache();
	readonly Dictionary<int, string> classNames = new Dictionary<int, string>();

	readonly Stack<CharState> charPool = new Stack<CharState>();
	readonly Stack<VisualState> visualPool = new Stack<VisualState>();
	readonly List<CharState> charsAdded = new List<CharState>(), charsRemoved = new List<CharState>();
	readonly List<VisualState> visualsAdded = new List<VisualState>(512), visualsRemoved = new List<VisualState>(512);
	readonly List<GameTexture> texturesChanged = new List<GameTexture>();
	readonly List<int> cellsChanged = new List<int>(4096);
	readonly List<OneShot> oneShots = new List<OneShot>(32);
	bool sceneDirty, levelDirty, customDirty, heapsDirty, trapsDirty, plantsDirty, playerDirty, regionsDirty,
		targetingDirty, textDirty, tickEnded;
	int stamp;

	/// Set by the client when a later queued tick will replace the visuals anyway.
	public bool SkipVisuals;
	public int BadMessages { get; private set; }

	public StateDecoder(GameState state, GameTextures textures, UiSurface ui) { s = state; this.textures = textures; this.ui = ui; }

	/// Forgets everything that belonged to a connection.
	public void ResetState() {
		s.Scene = new SceneInfo { Name = "" };
		s.Level = null;
		s.CustomTiles.Clear();
		for (int i = 0; i < s.Chars.Count; i++) s.CharRemoved.Fire(s.Chars[i]);
		for (int i = 0; i < s.Visuals.Count; i++) s.VisualRemoved.Fire(s.Visuals[i]);
		s.Chars.Clear(); s.CharById.Clear();
		s.Visuals.Clear(); s.VisualById.Clear();
		s.Heaps.Clear(); s.Traps.Clear(); s.Plants.Clear(); s.Sights.Clear(); s.Ways.Clear();
		s.Hero = null;
		s.Player.Valid = false;
		s.Player.QuickSlots.Clear(); s.Player.Buffs.Clear();
		s.Regions.Clear();
		s.Targeting = new TargetingState { Prompt = "" };
		s.Hints.Clear();
		s.TextInput = new TextInputState { Current = "" };
		s.Log.Clear();
		classNames.Clear();
		textures.Forget();
		charsAdded.Clear(); charsRemoved.Clear(); visualsAdded.Clear(); visualsRemoved.Clear();
		texturesChanged.Clear(); cellsChanged.Clear(); oneShots.Clear();
		sceneDirty = levelDirty = customDirty = heapsDirty = trapsDirty = plantsDirty = playerDirty = regionsDirty =
			targetingDirty = textDirty = tickEnded = false;
		s.WandAsks = -1;
		s.Reset.Fire();
	}

	/// Applies one message. A malformed one is logged and skipped; the frame length keeps the stream in step.
	public void Apply(byte type, byte* data, int length) {
		var r = new ByteReader(data, length, strings);
		try {
			switch (type) {
				case Msg.HelloAck: HelloAck(ref r); break;
				case Msg.Scene: Scene(ref r); break;
				case Msg.Texture: Texture(ref r); break;
				case Msg.TextureGone: textures.Remove(r.I32()); break;
				case Msg.Level: Level(ref r); break;
				case Msg.Cells: Cells(ref r); break;
				case Msg.CustomTiles: CustomTiles(ref r); break;
				case Msg.Visuals: if (!SkipVisuals) Visuals(ref r); break;
				case Msg.Chars: Chars(ref r); break;
				case Msg.CharExtra: CharExtra(ref r); break;
				case Msg.Hints: Hints(ref r); break;
				case Msg.Heaps: Heaps(ref r); break;
				case Msg.Sight: Sight(ref r); break;
				case Msg.Ways: Ways(ref r); break;
				case Msg.Traps: Traps(ref r); break;
				case Msg.Plants: Plants(ref r); break;
				case Msg.Player: Player(ref r); break;
				case Msg.Regions: Regions(ref r); break;
				case Msg.UiFrame: UiFrame(ref r); break;
				case Msg.Sound:
					oneShots.Add(new OneShot { Kind = OneShotKind.Sound, Sound = new SoundCue {
						Asset = r.Str(), Volume = r.F32(), Pitch = r.F32(), Pan = r.F32(), Cell = r.I32() } });
					break;
				case Msg.Music:
					oneShots.Add(new OneShot { Kind = OneShotKind.Music, Music = new MusicCue {
						Op = (MusicOp)r.U8(), Asset = r.Str(), Loop = r.Bool(), Volume = r.F32() } });
					break;
				case Msg.Event:
					oneShots.Add(new OneShot { Kind = OneShotKind.Event, Event = new GameEvent {
						Name = r.Str(), A = r.I32(), B = r.I32(), S = r.Str() } });
					break;
				case Msg.TextInput:
					s.TextInput = new TextInputState { Active = r.Bool(), Multiline = r.Bool(), Current = r.Str(), MaxLength = r.U16() };
					textDirty = true;
					break;
				case Msg.Targeting:
					s.Targeting = new TargetingState { Active = r.Bool(), Prompt = r.Str(), MaxRange = r.I32() };
					targetingDirty = true;
					break;
				case Msg.Log: {
					var line = new LogLine { Text = r.Str(), Argb = r.U32() };
					if (s.Log.Count >= GameState.LogLimit) s.Log.RemoveAt(0);
					s.Log.Add(line);
					oneShots.Add(new OneShot { Kind = OneShotKind.Log, Log = line });
					break;
				}
				case Msg.TickEnd: s.Tick = r.U32(); s.TickDelta = r.F32(); s.MarkTick(); tickEnded = true; break;
			}
		} catch (ProtocolException e) {
			if (BadMessages++ < 20) Debug.LogError("Bridge message " + type + " (" + length + " bytes): " + e.Message);
		}
	}

	/// Tells the subscribers about everything applied since the last call. Call once the tick is complete.
	public void Dispatch() {
		for (int i = 0; i < texturesChanged.Count; i++) s.TextureChanged.Fire(texturesChanged[i]);
		texturesChanged.Clear();
		if (sceneDirty) { sceneDirty = false; s.SceneChanged.Fire(); }
		if (levelDirty) { levelDirty = false; s.LevelChanged.Fire(s.Level); }
		if (cellsChanged.Count > 0) { s.CellsChanged.Fire(cellsChanged); cellsChanged.Clear(); }
		if (customDirty) { customDirty = false; s.CustomTilesChanged.Fire(); }

		for (int i = 0; i < charsRemoved.Count; i++) {
			var c = charsRemoved[i];
			s.CharRemoved.Fire(c);
			c.View = null;
			charPool.Push(c);
		}
		charsRemoved.Clear();
		for (int i = 0; i < charsAdded.Count; i++) s.CharAdded.Fire(charsAdded[i]);
		charsAdded.Clear();
		for (int i = 0; i < visualsRemoved.Count; i++) {
			var v = visualsRemoved[i];
			s.VisualRemoved.Fire(v);
			v.View = null;
			v.Text = null;
			visualPool.Push(v);
		}
		visualsRemoved.Clear();
		for (int i = 0; i < visualsAdded.Count; i++) s.VisualAdded.Fire(visualsAdded[i]);
		visualsAdded.Clear();

		if (heapsDirty) { heapsDirty = false; s.HeapsChanged.Fire(); }
		if (trapsDirty) { trapsDirty = false; s.TrapsChanged.Fire(); }
		if (plantsDirty) { plantsDirty = false; s.PlantsChanged.Fire(); }
		if (playerDirty) { playerDirty = false; s.PlayerChanged.Fire(); }
		if (regionsDirty) { regionsDirty = false; s.RegionsChanged.Fire(); }
		if (targetingDirty) { targetingDirty = false; s.TargetingChanged.Fire(); }
		if (textDirty) { textDirty = false; s.TextInputChanged.Fire(); }
		for (int i = 0; i < oneShots.Count; i++) {
			var o = oneShots[i];
			switch (o.Kind) {
				case OneShotKind.Sound: s.SoundPlayed.Fire(o.Sound); break;
				case OneShotKind.Music: s.MusicCommand.Fire(o.Music); break;
				case OneShotKind.Event: if (o.Event.Name == "wandAsks") s.WandAsks = o.Event.A; s.EventRaised.Fire(o.Event); break;
				default: s.LogAdded.Fire(o.Log); break;
			}
		}
		oneShots.Clear();
		if (tickEnded) { tickEnded = false; s.Ticked.Fire(); }
	}

	void HelloAck(ref ByteReader r) {
		int version = r.U16();
		if (version != Msg.Version) Debug.LogError("The host speaks bridge protocol " + version + ", this client " + Msg.Version);
		s.GameVersion = r.Str();
		s.DebugAllowed = r.Bool();
	}

	void Scene(ref ByteReader r) {
		s.Scene = new SceneInfo { Name = r.Str(), InGame = r.Bool(), WorldVisible = r.Bool() };
		sceneDirty = true;
	}

	void Texture(ref ByteReader r) {
		int id = r.I32();
		int kind = r.U8();
		GameTexture t;
		if (kind == 0) {
			string path = r.Str();
			t = textures.SetAsset(id, path, r.U16(), r.U16());
		} else if (kind == 1) {
			int w = r.U16(), h = r.U16();
			t = textures.SetRaw(id, w, h, r.Bytes(checked(w * h * 4)));
		} else throw new ProtocolException("texture kind " + kind);
		if (!texturesChanged.Contains(t)) texturesChanged.Add(t);
	}

	void Level(ref ByteReader r) {
		var l = new LevelState {
			Serial = r.I32(), Depth = r.I32(), Branch = r.I32(), Region = (Region)Math.Min(r.U8(), (byte)Region.Other),
			ClassName = r.Str(), Width = r.U16(), Height = r.U16(), TilesTexture = r.Str(), WaterTexture = r.Str(),
			Feeling = r.U8(), ViewDistance = r.I32(), Entrance = r.I32(), Exit = r.I32()
		};
		int n = l.Width * l.Height;
		l.Terrain = new byte[n]; l.Flags = new CellFlags[n]; l.Variance = new byte[n];
		l.BaseTile = new short[n]; l.RaisedTile = new short[n]; l.FeatureTile = new short[n]; l.Fog = new uint[n];
		for (int i = 0; i < n; i++) {
			l.Terrain[i] = Terrain.WALL;
			l.BaseTile[i] = l.RaisedTile[i] = l.FeatureTile[i] = -1;
			l.Fog[i] = 0xFF000000;
		}
		s.Level = l;
		s.CustomTiles.Clear();
		s.Heaps.Clear(); s.Traps.Clear(); s.Plants.Clear(); s.Sights.Clear(); s.Ways.Clear();
		cellsChanged.Clear();
		levelDirty = customDirty = heapsDirty = trapsDirty = plantsDirty = true;
	}

	void Cells(ref ByteReader r) {
		var l = s.Level;
		uint n = r.U32();
		if (l == null) { if (n > 0) throw new ProtocolException("cells without a level"); return; }
		if (n > int.MaxValue / 17) throw new ProtocolException("cell count " + n);
		for (uint i = 0; i < n; i++) {
			int c = r.I32();
			byte terrain = r.U8(), flags = r.U8(), variance = r.U8();
			short baseTile = r.I16(), raised = r.I16(), feature = r.I16();
			uint fog = r.U32();
			if (!l.Valid(c)) throw new ProtocolException("cell " + c + " outside the level");
			l.Terrain[c] = terrain; l.Flags[c] = (CellFlags)flags; l.Variance[c] = variance;
			l.BaseTile[c] = baseTile; l.RaisedTile[c] = raised; l.FeatureTile[c] = feature; l.Fog[c] = fog;
			cellsChanged.Add(c);
		}
	}

	void CustomTiles(ref ByteReader r) {
		int op = r.U8();
		int id = r.I32();
		customDirty = true;
		if (op == 1) { s.CustomTiles.Remove(id); return; }
		if (op == 2) { s.CustomTiles.Clear(); return; }
		var t = new CustomTilemap {
			Id = id, Layer = (CustomTileLayer)r.U8(), ClassName = r.Str(), TexId = r.I32(),
			X = r.I16(), Y = r.I16(), W = r.U16(), H = r.U16()
		};
		if (r.Left < t.W * t.H * 2) throw new ProtocolException("custom tiles cut short");
		t.Data = new short[t.W * t.H];
		for (int i = 0; i < t.Data.Length; i++) t.Data[i] = r.I16();
		s.CustomTiles[id] = t;
	}

	static TexFrame Frame(ref ByteReader r) =>
		new TexFrame { TexId = r.I32(), X = r.I16(), Y = r.I16(), W = r.I16(), H = r.I16() };

	static bool Far(float ax, float ay, float bx, float by) =>
		Math.Abs(ax - bx) > TeleportPx || Math.Abs(ay - by) > TeleportPx;

	void Visuals(ref ByteReader r) {
		int now = ++stamp;
		int n = r.U16();
		for (int i = 0; i < n; i++) {
			int id = r.I32();
			var cls = (VisualClass)r.U8();
			bool fresh = !s.VisualById.TryGetValue(id, out var v);
			if (fresh) {
				v = visualPool.Count > 0 ? visualPool.Pop() : new VisualState();
				v.Id = id;
				s.VisualById.Add(id, v);
				s.Visuals.Add(v);
				visualsAdded.Add(v);
			}
			v.seen = now;
			v.Class = cls;
			v.Layer = (VisualLayer)r.U8();
			v.Flags = (VisualFlags)r.U8();
			v.OwnerChar = r.I32();
			v.Frame = Frame(ref r);
			float x = r.F32(), y = r.F32();
			if (fresh || Far(x, y, v.SmoothX, v.SmoothY)) { v.fromX = v.SmoothX = x; v.fromY = v.SmoothY = y; }
			else { v.fromX = v.SmoothX; v.fromY = v.SmoothY; }
			v.X = x; v.Y = y;
			v.W = r.F32(); v.H = r.F32(); v.Angle = r.F32();
			v.Mul = r.U32(); v.Add = r.U32(); v.Z = r.F32();
			v.VertexCount = 0;
			if (cls == VisualClass.Text) {
				v.Text = r.Str();
				v.TextRgb = r.U32();
			} else if (cls == VisualClass.Polygon) {
				int vc = r.U8();
				if (v.Vertices.Length < vc) { v.Vertices = new Vector2[Math.Max(vc, 32)]; v.VertexColors = new uint[Math.Max(vc, 32)]; }
				for (int k = 0; k < vc; k++) {
					v.Vertices[k] = new Vector2(r.F32(), r.F32());
					v.VertexColors[k] = r.U32();
				}
				v.VertexCount = vc;
			}
		}
		// keep the list dense and in arrival order
		int kept = 0;
		for (int i = 0; i < s.Visuals.Count; i++) {
			var v = s.Visuals[i];
			if (v.seen == now) s.Visuals[kept++] = v;
			else { s.VisualById.Remove(v.Id); visualsRemoved.Add(v); }
		}
		s.Visuals.RemoveRange(kept, s.Visuals.Count - kept);
	}

	void Chars(ref ByteReader r) {
		int now = ++stamp;
		int n = r.U16();
		CharState hero = null;
		for (int i = 0; i < n; i++) {
			int id = r.I32();
			int classId = r.I32();
			if (r.Bool()) classNames[classId] = r.Str();
			bool fresh = !s.CharById.TryGetValue(id, out var c);
			if (fresh) {
				c = charPool.Count > 0 ? charPool.Pop() : new CharState();
				c.Id = id;
				s.CharById.Add(id, c);
				s.Chars.Add(c);
				charsAdded.Add(c);
			}
			c.seen = now;
			c.ClassName = classNames.TryGetValue(classId, out string name) ? name : "";
			c.Kind = (CharKind)r.U8();
			c.Cell = r.I32();
			c.Frame = Frame(ref r);
			float x = r.F32(), y = r.F32();
			if (fresh || Far(x, y, c.SmoothX, c.SmoothY)) { c.fromX = c.SmoothX = x; c.fromY = c.SmoothY = y; }
			else { c.fromX = c.SmoothX; c.fromY = c.SmoothY; }
			c.X = x; c.Y = y;
			c.W = r.F32(); c.H = r.F32();
			c.Flags = (CharFlags)r.U8();
			c.Anim = (CharAnim)r.U8();
			c.Mul = r.U32(); c.Add = r.U32();
			c.Hp = r.I32(); c.Ht = r.I32(); c.Shield = r.I32();
			c.States = r.U32();
			c.Lift = 0;
			c.Additive = false;
			if (c.Kind == CharKind.Hero) hero = c;
		}
		int kept = 0;
		for (int i = 0; i < s.Chars.Count; i++) {
			var c = s.Chars[i];
			if (c.seen == now) s.Chars[kept++] = c;
			else { s.CharById.Remove(c.Id); charsRemoved.Add(c); }
		}
		s.Chars.RemoveRange(kept, s.Chars.Count - kept);
		s.Hero = hero;
	}

	/// Follows Chars; only those with something unusual are listed.
	void CharExtra(ref ByteReader r) {
		int n = r.U16();
		for (int i = 0; i < n; i++) {
			int id = r.I32();
			float lift = r.F32();
			bool additive = r.Bool();
			if (!s.CharById.TryGetValue(id, out var c)) continue;
			c.Lift = lift;
			c.Additive = additive;
		}
	}

	/// Read completely before anything is kept, so that a broken message changes nothing.
	void Hints(ref ByteReader r) {
		byte aim = r.U8();
		bool choosing = r.Bool(), amulet = r.Bool();
		int n = r.U16();
		if (r.Left < n * 4) throw new ProtocolException("hints cut short");
		var h = s.Hints;
		h.Known = true; h.Aim = aim; h.ChoosingItem = choosing; h.AmuletHeld = amulet;
		h.Attackable.Clear();
		for (int i = 0; i < n; i++) h.Attackable.Add(r.I32());
	}

	void Heaps(ref ByteReader r) {
		s.Heaps.Clear();
		int n = r.U16();
		for (int i = 0; i < n; i++)
			s.Heaps.Add(new HeapState { Cell = r.I32(), Type = r.U8(), VisualId = r.I32(), Count = r.U8(), Title = r.Str() });
		heapsDirty = true;
	}

	readonly List<SightState> sights = new List<SightState>();
	readonly List<WayState> ways = new List<WayState>();

	/// Like Hints, this and Ways are read completely before anything is kept.
	void Sight(ref ByteReader r) {
		sights.Clear();
		int n = r.U16();
		for (int i = 0; i < n; i++) {
			var x = new SightState { Id = r.I32(), Cell = r.I32() };
			int bits = r.U8();
			x.Sees = (bits & 1) != 0; x.Noticed = (bits & 2) != 0; x.Chest = (bits & 4) != 0; x.Sensed = (bits & 8) != 0; x.Friend = (bits & 16) != 0;
			x.Frame = Frame(ref r); x.Name = r.Str();
			sights.Add(x);
		}
		s.Sights.Clear(); s.Sights.AddRange(sights);
	}

	void Ways(ref ByteReader r) {
		ways.Clear();
		int n = r.U8();
		for (int i = 0; i < n; i++) ways.Add(new WayState { Cell = r.I32(), Kind = r.U8(), Frame = Frame(ref r), Name = r.Str() });
		s.Ways.Clear(); s.Ways.AddRange(ways);
	}

	void Traps(ref ByteReader r) {
		s.Traps.Clear();
		int n = r.U16();
		for (int i = 0; i < n; i++)
			s.Traps.Add(new TrapState { Cell = r.I32(), Color = r.U8(), Shape = r.U8(), Active = r.Bool(), Name = r.Str() });
		trapsDirty = true;
	}

	void Plants(ref ByteReader r) {
		s.Plants.Clear();
		int n = r.U16();
		for (int i = 0; i < n; i++) s.Plants.Add(new PlantState { Cell = r.I32(), Image = r.I32(), ClassName = r.Str() });
		plantsDirty = true;
	}

	static ItemIcon Item(ref ByteReader r) => new ItemIcon { Has = r.Bool(), Frame = Frame(ref r), Name = r.Str() };

	void Player(ref ByteReader r) {
		var p = s.Player;
		p.Hp = r.I32(); p.Ht = r.I32(); p.Shield = r.I32(); p.Level = r.I32(); p.Exp = r.I32(); p.MaxExp = r.I32();
		p.Str = r.I32(); p.Gold = r.I32(); p.Energy = r.I32(); p.Depth = r.I32(); p.Cell = r.I32();
		p.Ready = r.Bool(); p.Resting = r.Bool();
		p.HeroClass = r.U8();
		p.Hunger = r.F32();
		p.LightRadius = r.I32();
		p.Weapon = Item(ref r); p.OffHand = Item(ref r); p.Armor = Item(ref r); p.Misc = Item(ref r);
		p.QuickSlots.Clear();
		int n = r.U8();
		for (int i = 0; i < n; i++)
			p.QuickSlots.Add(new QuickSlotState { Has = r.Bool(), Frame = Frame(ref r), Quantity = r.I32(), Usable = r.Bool(), Status = r.Str(), StatusColor = r.U32(), Level = r.Str(), LevelColor = r.U32(), Icon = Frame(ref r), Name = r.Str() });
		p.Buffs.Clear();
		n = r.U8();
		for (int i = 0; i < n; i++) p.Buffs.Add(new BuffState { Icon = r.I16(), Tint = r.U32(), Fade = r.F32(), Name = r.Str() });
		p.AttackTargetCell = r.I32();
		p.Valid = true;
		playerDirty = true;
	}

	void Regions(ref ByteReader r) {
		s.Regions.Clear();
		int n = r.U8();
		for (int i = 0; i < n; i++)
			s.Regions.Add(new UiRegion { Kind = (RegionKind)r.U8(), Id = r.I32(), X = r.I16(), Y = r.I16(), W = r.I16(), H = r.I16(), ClassName = r.Str() });
		regionsDirty = true;
	}

	void UiFrame(ref ByteReader r) {
		int sw = r.U16(), sh = r.U16(), x = r.U16(), y = r.U16(), w = r.U16(), h = r.U16();
		int encoding = r.U8();
		int raw = checked((int)r.U32());
		if (raw != w * h * 4) throw new ProtocolException("UI frame of " + w + "x" + h + " with " + raw + " bytes");
		if (x + w > sw || y + h > sh) throw new ProtocolException("UI frame outside the surface");
		if (encoding == 0) ui.Write(sw, sh, x, y, w, h, r.Bytes(raw));
		else if (encoding == 1) {
			int n = r.Left;
			byte* packed = r.Bytes(n);
			byte* dst = ui.Scratch(raw);
			if (Lz4.Decode(packed, n, dst, raw) != raw) throw new ProtocolException("corrupt LZ4 UI frame");
			ui.Write(sw, sh, x, y, w, h, dst);
		} else throw new ProtocolException("UI encoding " + encoding);
	}
}
}
