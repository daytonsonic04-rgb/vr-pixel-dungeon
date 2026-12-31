// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.Net;

namespace SPDVR.Tests.Net {

/// Writes server messages exactly as PROTOCOL.md describes them.
static class Frames {
	public static ByteWriter Hello(this ByteWriter w, bool debug = true) { w.Begin(Msg.HelloAck).U16(1).Str("4.0.4").Bool(debug).End(); return w; }
	public static ByteWriter TickEnd(this ByteWriter w, uint tick, float dt = 1 / 60f) { w.Begin(Msg.TickEnd).U32(tick).F32(dt).End(); return w; }
	public static ByteWriter Scene(this ByteWriter w, string name, bool inGame) { w.Begin(Msg.Scene).Str(name).Bool(inGame).Bool(inGame).End(); return w; }

	public static ByteWriter Level(this ByteWriter w, int serial, int width, int height) {
		w.Begin(Msg.Level).I32(serial).I32(3).I32(0).U8(0).Str("SewerLevel").U16(width).U16(height)
			.Str("environment/tiles_sewers.png").Str("environment/water0.png").U8(2).I32(8).I32(5).I32(17).End();
		return w;
	}

	public static ByteWriter Cell(this ByteWriter w, int cell, int terrain, int flags) =>
		w.I32(cell).U8(terrain).U8(flags).U8(77).U16(12).U16(-1).U16(-1).U32(0x80112233);

	public static ByteWriter Char(this ByteWriter w, int id, int classId, string name, int kind, int cell, float x, float y) {
		w.I32(id).I32(classId).Bool(name != null);
		if (name != null) w.Str(name);
		return w.U8(kind).I32(cell).I32(4).U16(0).U16(15).U16(12).U16(15).F32(x).F32(y).F32(12).F32(15).U8(1).U8(1)
			.U32(0xFFFFFFFF).U32(0x80808080).I32(20).I32(25).I32(3).U32(5);
	}

	/// The fields every visual has.
	public static ByteWriter Visual(this ByteWriter w, int id, int cls, float x, float y) =>
		w.I32(id).U8(cls).U8(6).U8(1).I32(-1).I32(9).U16(1).U16(2).U16(3).U16(4).F32(x).F32(y).F32(8).F32(9).F32(45)
			.U32(0xFF8000FF).U32(0x80808080).F32(float.NaN);
}
}
