// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
//
// Every frame of every character and item sprite, read from the original Java sources and assets so that nothing is missed.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace SPDVR.Tests.Actors {

public struct ManifestFrame { public string Texture, Name; public int X, Y, W, H; public bool Item; }

public static class SpriteManifest {
	/// repo: the root of the Shattered Pixel Dungeon checkout.
	public static string FindRepo(string from) {
		for (var d = new DirectoryInfo(from); d != null; d = d.Parent)
			if (Directory.Exists(Path.Combine(d.FullName, "core/src/main/assets/sprites"))) return d.FullName;
		throw new DirectoryNotFoundException("no Shattered Pixel Dungeon checkout above " + from);
	}

	const string Java = "core/src/main/java/com/shatteredpixel/shatteredpixeldungeon/";

	/// All cells of the frame grids the sprite classes cut their textures into, empty cells included.
	public static List<ManifestFrame> Chars(string repo, Func<string, (int w, int h)> size) {
		var list = new List<ManifestFrame>();
		var seen = new HashSet<string>();
		var assets = new Dictionary<string, string>();
		foreach (Match m in Regex.Matches(File.ReadAllText(repo + "/" + Java + "Assets.java"), @"String\s+(\w+)\s*=\s*""(sprites/[^""]+)"""))
			assets[m.Groups[1].Value] = m.Groups[2].Value;
		foreach (var f in Directory.GetFiles(repo + "/" + Java + "sprites", "*.java")) {
			string src = File.ReadAllText(f), cls = Path.GetFileNameWithoutExtension(f);
			var tex = Regex.Match(src, @"texture\(\s*Assets\.Sprites\.(\w+)");
			if (!tex.Success || cls == "ItemSprite" || cls == "HeroSprite") continue;
			string path = assets[tex.Groups[1].Value];
			foreach (Match m in Regex.Matches(src, @"new TextureFilm\(\s*texture,\s*(\d+),\s*(\w+)")) {
				int w = int.Parse(m.Groups[1].Value);
				foreach (int h in Heights(m.Groups[2].Value, cls)) Grid(list, seen, path, cls, w, h, size(path));
			}
			foreach (Match m in Regex.Matches(src, @"uvRect\(\s*(\d+),\s*(\d+),\s*(\d+),\s*(\d+)\s*\)")) {
				int G(int i) => int.Parse(m.Groups[i].Value);
				Add(list, seen, path, cls, G(1), G(2), G(3) - G(1), G(4) - G(2));
			}
			if (cls == "SentrySprite") for (int i = 0; i < 3; i++) Add(list, seen, path, cls, i * 8, 0, 8, 15);
		}
		foreach (var hero in new[] { "WARRIOR", "MAGE", "ROGUE", "HUNTRESS", "DUELIST", "CLERIC" })
			Grid(list, seen, assets[hero], "HeroSprite", 12, 15, size(assets[hero]));
		// sprites that live inside the class of an ability
		Grid(list, seen, assets["SPIRIT_HAWK"], "HawkSprite", 15, 15, size(assets["SPIRIT_HAWK"]));
		Grid(list, seen, assets["NINJA_LOG"], "NinjaLogSprite", 11, 12, size(assets["NINJA_LOG"]));
		return list;
	}

	static IEnumerable<int> Heights(string arg, string cls) {
		if (int.TryParse(arg, out int h)) yield return h;
		else if (cls == "SkeletonSprite") { yield return 15; yield return 16; }
		else if (cls == "RatKingSprite") { yield return 16; yield return 17; }
		else throw new InvalidDataException(cls + ": unknown frame height " + arg);
	}

	static void Grid(List<ManifestFrame> l, HashSet<string> seen, string path, string cls, int w, int h, (int w, int h) size) {
		for (int y = 0; y + h <= size.h; y += h) for (int x = 0; x + w <= size.w; x += w) Add(l, seen, path, cls, x, y, w, h);
	}

	static void Add(List<ManifestFrame> l, HashSet<string> seen, string path, string name, int x, int y, int w, int h, bool item = false) {
		if (seen.Add(path + x + "," + y + "," + w + "," + h)) l.Add(new ManifestFrame { Texture = path, Name = name, X = x, Y = y, W = w, H = h, Item = item });
	}

	/// All item images with the sizes ItemSpriteSheet gives them.
	public static List<ManifestFrame> Items(string repo) {
		string src = File.ReadAllText(repo + "/" + Java + "sprites/ItemSpriteSheet.java");
		src = src.Substring(0, src.IndexOf("class Icons", StringComparison.Ordinal));
		src = Regex.Replace(src, @"/\*[\s\S]*?\*/|//[^\n]*", "");
		var c = new Dictionary<string, int>();
		var rect = new SortedDictionary<int, (string, int, int)>();
		var names = new Dictionary<int, string>();
		int Eval(string e) {
			int sum = 0;
			foreach (var p in e.Split('+')) sum += int.TryParse(p.Trim(), out int n) ? n : c[p.Trim()];
			return sum;
		}
		foreach (Match m in Regex.Matches(src,
			@"static final int\s+(?<n>\w+)\s*=\s*(?:xy\(\s*(?<x>\d+),\s*(?<y>\d+)\s*\)|(?<e>[\w+ ]+));" +
			@"|for \(int i = (?<a>\w+); i < (?<b>[\w+]+); i\+\+\)\s*assignItemRect\(i,\s*(?<w>\d+),\s*(?<h>\d+)\)" +
			@"|assignItemRect\((?<i>\w+)\s*,\s*(?<w>\d+),\s*(?<h>\d+)\s*\)")) {
			string V(string g) => m.Groups[g].Value;
			if (m.Groups["x"].Success) c[V("n")] = int.Parse(V("x")) - 1 + 16 * (int.Parse(V("y")) - 1);
			else if (m.Groups["n"].Success) { c[V("n")] = Eval(V("e")); names[c[V("n")]] = V("n"); }
			else if (m.Groups["a"].Success) for (int i = Eval(V("a")); i < Eval(V("b")); i++) rect[i] = (null, int.Parse(V("w")), int.Parse(V("h")));
			else if (V("i") != "item") rect[Eval(V("i"))] = (V("i"), int.Parse(V("w")), int.Parse(V("h")));
		}
		var list = new List<ManifestFrame>();
		foreach (var r in rect)
			list.Add(new ManifestFrame { Texture = "sprites/items.png", Name = names.TryGetValue(r.Key, out var n) ? n : "#" + r.Key,
				X = r.Key % 16 * 16, Y = r.Key / 16 * 16, W = r.Value.Item2, H = r.Value.Item3, Item = true });
		return list;
	}

	public static List<ManifestFrame> Plants() {
		var list = new List<ManifestFrame>();
		for (int i = 0; i < 15; i++) list.Add(new ManifestFrame { Texture = "environment/terrain_features.png", Name = "Plant" + i, X = i * 16, Y = 7 * 16, W = 16, H = 16 });
		return list;
	}
}
}
