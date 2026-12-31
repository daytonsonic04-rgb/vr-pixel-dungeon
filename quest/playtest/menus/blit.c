/* VR Pixel Dungeon. Copyright (C) 2026 the VR contributors.
   Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty. */
#include <string.h>
#include <stdlib.h>
/* unpacks one LZ4 block into a rectangle of a picture; returns the unpacked size, or -1 for bad data */
int blit( const unsigned char *s, int n, int size, int lz, unsigned char *pic, int pw, int x, int y, int w, int h ) {
	unsigned char *out = malloc( size ); int i = 0, o = 0;
	if (!lz) { if (n != size) { free( out ); return -1; } memcpy( out, s, n ); o = n; }
	else while (i < n) {
		int t = s[i++], l = t >> 4, b;
		if (l == 15) do { if (i >= n) goto bad; l += b = s[i++]; } while (b == 255);
		if (i + l > n || o + l > size) goto bad;
		memcpy( out + o, s + i, l ); i += l; o += l;
		if (i >= n) break;
		if (i + 2 > n) goto bad;
		int off = s[i] | s[i + 1] << 8, m = t & 15; i += 2;
		if (m == 15) do { if (i >= n) goto bad; m += b = s[i++]; } while (b == 255);
		m += 4;
		if (!off || off > o || o + m > size) goto bad;
		for (; m > 0; m--, o++) out[o] = out[o - off];
	}
	if (o != size || size != w * h * 4) goto bad;
	for (int r = 0; r < h; r++) memcpy( pic + ((y + r) * pw + x) * 4, out + r * w * 4, w * 4 );
	free( out ); return o;
bad:
	free( out ); return -1;
}
