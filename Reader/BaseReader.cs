using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ONScripter
{
    /// <summary>Port of BaseReader.h — common archive reader interface.</summary>
    public abstract class BaseReader : IDisposable
    {
        public const int NO_COMPRESSION = 0;
        public const int SPB_COMPRESSION = 1;
        public const int LZSS_COMPRESSION = 2;

        public const int ARCHIVE_TYPE_NONE = 0;
        public const int ARCHIVE_TYPE_SAR = 1;
        public const int ARCHIVE_TYPE_NSA = 2;
        public const int ARCHIVE_TYPE_NS2 = 3;

        public sealed class FileInfo
        {
            public string name = "";
            public int compression_type = NO_COMPRESSION;
            public long offset;
            public long length;
            public long original_length;

            public FileInfo Clone() { return (FileInfo)MemberwiseClone(); }
        }

        public sealed class ArchiveInfo : IDisposable
        {
            public ArchiveInfo next;
            public FileStream file_handle;
            public string file_name;
            public FileInfo[] fi_list = new FileInfo[0];
            public uint num_of_files;
            public long base_offset;

            public void Dispose()
            {
            	if (file_handle != null) file_handle.Dispose();
                file_handle = null;
            }
        }

        public abstract int open(string name = null);
        public abstract int close();
        public abstract string getArchiveName();
        public abstract int getNumFiles();
        public abstract void registerCompressionType(string ext, int type);
        public abstract FileInfo getFileByIndex(uint index);
        public abstract long getFileLength(string file_name);
        public abstract byte[] getFile(string file_name, out int location);

        public byte[] getFile(string file_name) {
			int _p = 0;        	
        	return getFile(file_name, out _p); 
        }

        public virtual void Dispose() { close(); }
    }

    /// <summary>Port of DirectReader — access to loose files on disk.</summary>
    public class DirectReader : BaseReader
    {
        public const int MAX_FILE_NAME_LENGTH = 256;
        const int READ_LENGTH = 4096;

        protected DirPaths archive_path;
        protected byte[] key_table = new byte[256];
        protected bool key_table_flag;
        protected int getbit_mask;
        protected long getbit_len, getbit_count;
        protected byte[] read_buf = new byte[READ_LENGTH];
        protected byte[] decomp_buffer = new byte[1024];
        protected long decomp_buffer_len;

        sealed class RegisteredCompressionType
        {
            public string ext;
            public int type;
        }

        readonly List<RegisteredCompressionType> registered = new List<RegisteredCompressionType>();
        int getbit_buf;

        public DirectReader(DirPaths path, byte[] key_table = null)
        {
            archive_path = path;
            if (key_table != null)
            {
                key_table_flag = true;
                Array.Copy(key_table, this.key_table, 256);
            }
            else
            {
                key_table_flag = false;
                for (int i = 0; i < 256; i++) this.key_table[i] = (byte)i;
            }

            registerCompressionType("SPB", SPB_COMPRESSION);
            registerCompressionType("JPG", NO_COMPRESSION);
            registerCompressionType("GIF", NO_COMPRESSION);
        }

        public override int open(string name = null) { return 0; }
        public override int close() { return 0; }
        public override string getArchiveName() { return "direct"; }
        public override int getNumFiles() { return 0; }

        public override void registerCompressionType(string ext, int type)
        {
            registered.Add(new RegisteredCompressionType { ext = ext.ToUpperInvariant(), type = type });
        }

        public int getRegisteredCompressionType(string file_name)
        {
            int dot = file_name.LastIndexOf('.');
            string ext = dot >= 0 ? file_name.Substring(dot + 1) : file_name;
            ext = ext.ToUpperInvariant();
            foreach (var r in registered)
                if (r.ext == ext) return r.type;
            return NO_COMPRESSION;
        }

        // ---- low level reads ---------------------------------------------
        protected byte readChar(FileStream fp)
        {
            int b = fp.ReadByte();
            if (b < 0) return 0;
            return key_table[b];
        }

        protected int readShort(FileStream fp)
        {
            int b0 = fp.ReadByte();
            int b1 = fp.ReadByte();
            if (b0 < 0 || b1 < 0) return 0;
            return (key_table[b0] << 8) | key_table[b1];
        }

        protected long readLong(FileStream fp)
        {
            long ret = 0;
            for (int i = 0; i < 4; i++)
            {
                int b = fp.ReadByte();
                if (b < 0) break;
                ret = ret << 8 | key_table[b];
            }
            return ret;
        }

        protected static int swapShort(int ch) { return ((ch & 0xff00) >> 8) | ((ch & 0x00ff) << 8); } 

        protected static long swapLong(long ch)
        {
            return ((ch & 0xff000000L) >> 24) | ((ch & 0x00ff0000L) >> 8) |
                   ((ch & 0x0000ff00L) << 8) | ((ch & 0x000000ffL) << 24);
        }

        protected FileStream fopen(string path, string mode)
        {
            if (archive_path == null) return null;
            for (int n = 0; n < archive_path.get_num_paths(); n++)
            {
                string full = archive_path.get_path(n) + path;
                try
                {
                    if (File.Exists(full) || mode.StartsWith("w"))
                        return new FileStream(full, mode.StartsWith("w") ? FileMode.Create : FileMode.Open,
                                              mode.StartsWith("w") ? FileAccess.Write : FileAccess.Read);
                }
                catch { }
                // case-insensitive fallback
                try
                {
                    string dir = Path.GetDirectoryName(full);
                    string name = Path.GetFileName(full);
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    {
                        foreach (var f in Directory.EnumerateFiles(dir))
                        {
                            if (string.Equals(Path.GetFileName(f), name, StringComparison.OrdinalIgnoreCase))
                                return new FileStream(f, FileMode.Open, FileAccess.Read);
                        }
                    }
                }
                catch { }
            }
            return null;
        }

        protected FileStream getFileHandle(string file_name, out int compression_type, out long length)
        {
            compression_type = NO_COMPRESSION;
            length = 0;

            string name = file_name.Replace('/', '\\');
            var fp = fopen(name, "rb");
            if (fp != null)
            {
                compression_type = getRegisteredCompressionType(name);
                if (compression_type == SPB_COMPRESSION)
                    length = getDecompressedFileLength(compression_type, fp, 0);
                else
                    length = fp.Length;
            }
            return fp;
        }

        protected long getDirectFileLength(string file_name)
        {
        	int _p;
        	long len;
            var fp = getFileHandle(file_name, out _p, out len);
            if (fp != null) fp.Dispose();
            return len;
        }

        protected byte[] getDirectFile(string file_name, out int location)
        {
            location = ARCHIVE_TYPE_NONE;
            int compression_type = 0;
            long len = 0;
            var fp = getFileHandle(file_name, out compression_type, out len);
            if (fp == null) return null;

            using (fp)
            {
                if (compression_type == SPB_COMPRESSION)
                    return decodeSPB(fp, 0);

                fp.Seek(0, SeekOrigin.Begin);
                var buf = new byte[len];
                int total = 0;
                while (total < len)
                {
                    int c = fp.Read(buf, total, (int)Math.Min(READ_LENGTH, len - total));
                    if (c <= 0) break;
                    total += c;
                }
                if (total < len) Array.Resize(ref buf, total);
                return buf;
            }
        }

        public override long getFileLength(string file_name) { return getDirectFileLength(file_name); }

        public override byte[] getFile(string file_name, out int location) { return getDirectFile(file_name, out location); }

        public override FileInfo getFileByIndex(uint index) { return new FileInfo(); }

        // ---- bit stream ----------------------------------------------------
        protected int getbit(FileStream fp, int n)
        {
            int x = 0;
            for (int i = 0; i < n; i++)
            {
                if (getbit_mask == 0)
                {
                    if (getbit_len == getbit_count)
                    {
                        getbit_len = fp.Read(read_buf, 0, READ_LENGTH);
                        if (getbit_len == 0) return -1;
                        getbit_count = 0;
                    }
                    getbit_buf = key_table[read_buf[getbit_count++]];
                    getbit_mask = 128;
                }
                x <<= 1;
                if ((getbit_buf & getbit_mask) != 0) x |= 1;
                getbit_mask >>= 1;
            }
            return x;
        }

        public long getDecompressedFileLength(int type, FileStream fp, long offset)
        {
            long length = 0;
            fp.Seek(offset, SeekOrigin.Begin);
            if (type == SPB_COMPRESSION)
            {
                int width = (int)readShort(fp);
                int height = (int)readShort(fp);
                int width_pad = (4 - width * 3 % 4) % 4;
                length = (long)(width * 3 + width_pad) * height + 54;
            }
            return length;
        }

        public byte[] decodeSPB(FileStream fp, long offset)
        {
            getbit_mask = 0;
            getbit_len = getbit_count = 0;

            fp.Seek(offset, SeekOrigin.Begin);
            int width = (int)readShort(fp);
            int height = (int)readShort(fp);

            int width_pad = (4 - width * 3 % 4) % 4;
            int total_size = (width * 3 + width_pad) * height + 54;

            var buf = new byte[total_size];
            // BMP header
            buf[0] = (byte)'B'; buf[1] = (byte)'M';
            buf[2] = (byte)(total_size & 0xff);
            buf[3] = (byte)((total_size >> 8) & 0xff);
            buf[4] = (byte)((total_size >> 16) & 0xff);
            buf[5] = (byte)((total_size >> 24) & 0xff);
            buf[10] = 54;
            buf[14] = 40;
            buf[18] = (byte)(width & 0xff);
            buf[19] = (byte)((width >> 8) & 0xff);
            buf[22] = (byte)(height & 0xff);
            buf[23] = (byte)((height >> 8) & 0xff);
            buf[26] = 1;
            buf[28] = 24;
            buf[34] = (byte)((total_size - 54) & 0xff);
            buf[35] = (byte)(((total_size - 54) >> 8) & 0xff);

            int body = 54;
            if (decomp_buffer_len < width * height + 4)
            {
                decomp_buffer_len = width * height + 4;
                decomp_buffer = new byte[decomp_buffer_len];
            }
            var db = decomp_buffer;

            for (int i = 0; i < 3; i++)
            {
                int count = 0;
                int c = getbit(fp, 8);
                db[count++] = (byte)c;
                while (count < width * height)
                {
                    int n = getbit(fp, 3);
                    if (n == 0)
                    {
                        db[count++] = (byte)c;
                        db[count++] = (byte)c;
                        db[count++] = (byte)c;
                        db[count++] = (byte)c;
                        continue;
                    }

                    int m;
                    if (n == 7)
                        m = getbit(fp, 1) + 1;
                    else
                        m = n + 2;

                    for (int j = 0; j < 4; j++)
                    {
                        if (m == 8)
                        {
                            c = getbit(fp, 8);
                        }
                        else
                        {
                            int k = getbit(fp, m);
                            if ((k & 1) != 0) c += (k >> 1) + 1;
                            else c -= (k >> 1);
                        }
                        db[count++] = (byte)c;
                    }
                }

                int pbuf = body + (width * 3 + width_pad) * (height - 1) + i;
                int psbuf = 0;
                for (int j = 0; j < height; j++)
                {
                    if ((j & 1) != 0)
                    {
                        for (int k = 0; k < width; k++, pbuf -= 3) buf[pbuf] = db[psbuf++];
                        pbuf -= width * 3 + width_pad - 3;
                    }
                    else
                    {
                        for (int k = 0; k < width; k++, pbuf += 3) buf[pbuf] = db[psbuf++];
                        pbuf -= width * 3 + width_pad + 3;
                    }
                }
            }

            return buf;
        }

        public byte[] decodeLZSS(ArchiveInfo ai, int no)
        {
            getbit_mask = 0;
            getbit_len = getbit_count = 0;
            ai.file_handle.Seek(ai.fi_list[no].offset, SeekOrigin.Begin);

            const int EI = 8, EJ = 4, P = 1;
            const int N = 1 << EI;
            const int F = (1 << EJ) + P;

            var buf = new byte[ai.fi_list[no].original_length];
            Array.Clear(decomp_buffer, 0, Math.Min(decomp_buffer.Length, N - F));
            int r = N - F;
            int count = 0;

            while (count < ai.fi_list[no].original_length)
            {
                if (getbit(ai.file_handle, 1) != 0)
                {
                    int c1 = getbit(ai.file_handle, 8);
                    if (c1 < 0) break;
                    buf[count++] = (byte)c1;
                    decomp_buffer[r++] = (byte)c1;
                    r &= (N - 1);
                }
                else
                {
                    int i = getbit(ai.file_handle, EI);
                    if (i < 0) break;
                    int j = getbit(ai.file_handle, EJ);
                    if (j < 0) break;
                    for (int k = 0; k <= j + 1 && count < buf.Length; k++)
                    {
                        byte c2 = decomp_buffer[(i + k) & (N - 1)];
                        buf[count++] = c2;
                        decomp_buffer[r++] = c2;
                        r &= (N - 1);
                    }
                }
            }
            return buf;
        }
    }
}
