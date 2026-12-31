// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Net {

/// Decoder for one LZ4 block (https://github.com/lz4/lz4/blob/dev/doc/lz4_Block_format.md). Safe on corrupt input.
public static unsafe class Lz4 {

	/// Returns the number of bytes written, or -1 when the input is malformed or does not fit.
	public static int Decode(byte* src, int srcLen, byte* dst, int dstCap) {
		byte* ip = src, iend = src + srcLen;
		byte* op = dst, oend = dst + dstCap;
		while (ip < iend) {
			int token = *ip++;

			long lit = token >> 4;
			if (lit == 15) {
				int b;
				do { if (ip >= iend) return -1; b = *ip++; lit += b; } while (b == 255);
			}
			if (lit > iend - ip || lit > oend - op) return -1;
			System.Buffer.MemoryCopy(ip, op, oend - op, lit);
			ip += lit; op += lit;
			if (ip >= iend) return (int)(op - dst); // the last sequence holds only literals

			if (iend - ip < 2) return -1;
			int offset = ip[0] | ip[1] << 8;
			ip += 2;
			if (offset == 0 || offset > op - dst) return -1;

			long match = token & 15;
			if (match == 15) {
				int b;
				do { if (ip >= iend) return -1; b = *ip++; match += b; } while (b == 255);
			}
			match += 4;
			if (match > oend - op) return -1;
			byte* m = op - offset;
			byte* stop = op + match;
			if (offset >= 8) {
				while (stop - op >= 8) { *(ulong*)op = *(ulong*)m; op += 8; m += 8; }
			} else if (offset == 4) {
				uint v = *(uint*)m; // one repeated pixel, by far the commonest match in UI images
				while (stop - op >= 4) { *(uint*)op = v; op += 4; m += 4; }
			}
			while (op < stop) *op++ = *m++;
		}
		return srcLen == 0 && dstCap == 0 ? 0 : -1; // a block always ends with literals
	}
}
}
