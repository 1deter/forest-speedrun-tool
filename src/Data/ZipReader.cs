using System;
using System.Collections.Generic;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Reads back a zip that ZipWriter wrote (stored entries, sizes in the
    // local headers): the held problem reports go into one bundle (T-0619).
    // Not a general zip reader - anything compressed or with a data
    // descriptor throws NotSupportedException.
    // ------------------------------------------------------------------
    public static class ZipReader
    {
        public static List<ZipItem> Read(byte[] zip)
        {
            List<ZipItem> items = new List<ZipItem>();
            int p = 0;
            while (p + 30 <= zip.Length && U32(zip, p) == 0x04034b50)
            {
                int flags = U16(zip, p + 6), method = U16(zip, p + 8);
                uint size = U32(zip, p + 18);
                int nameLen = U16(zip, p + 26), extraLen = U16(zip, p + 28);
                if (method != 0 || (flags & 8) != 0) throw new NotSupportedException("not a stored zip");
                int start = p + 30 + nameLen + extraLen;
                if (start + (long)size > zip.Length) throw new NotSupportedException("zip cut short");
                string name = Encoding.UTF8.GetString(zip, p + 30, nameLen);
                byte[] data = new byte[size];
                Buffer.BlockCopy(zip, start, data, 0, (int)size);
                items.Add(new ZipItem(name, data, false));
                p = start + (int)size;
            }
            return items;
        }

        private static int U16(byte[] b, int i) { return b[i] | (b[i + 1] << 8); }
        private static uint U32(byte[] b, int i) { return (uint)(b[i] | (b[i + 1] << 8) | (b[i + 2] << 16) | (b[i + 3] << 24)); }
    }
}
