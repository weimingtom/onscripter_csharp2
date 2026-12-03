using System;
using System.IO;
using System.Collections.Generic;

namespace ONScripter
{
    /// <summary>Port of SarReader — SAR/NSA/NS2 archive reader.</summary>
    public class SarReader : DirectReader
    {
        protected ArchiveInfo archive_info = new ArchiveInfo();
        protected ArchiveInfo root_archive_info, last_archive_info;
        protected int num_of_sar_archives;

        public SarReader(DirPaths path, byte[] key_table = null) : base(path, key_table)
        {
            root_archive_info = last_archive_info = archive_info;
            num_of_sar_archives = 0;
        }

        public override int open(string name = null)
        {
            if (name == null) return -1;
            var info = new ArchiveInfo();
            info.file_handle = fopen(name, "rb");
            if (info.file_handle == null) return -1;
            info.file_name = name;

            try
            {
                readArchive(info);
            }
            catch
            {
                info.Dispose();
                return -1;
            }

            last_archive_info.next = info;
            last_archive_info = info;
            num_of_sar_archives++;
            return 0;
        }

        public override int close()
        {
            var info = archive_info.next;
            for (int i = 0; i < num_of_sar_archives && info != null; i++)
            {
                var next = info.next;
                info.Dispose();
                info = next;
            }
            archive_info.next = null;
            last_archive_info = archive_info;
            num_of_sar_archives = 0;
            return 0;
        }

        public override string getArchiveName() { return "sar"; }

        public override int getNumFiles()
        {
            int num = 0;
            var info = archive_info.next;
            while (info != null) { num += (int)info.num_of_files; info = info.next; }
            return num;
        }

        protected int readArchive(ArchiveInfo ai, int archive_type = ARCHIVE_TYPE_SAR, int offset = 0)
        {
            var fs = ai.file_handle;

            for (int j = 0; j < offset; j++) readChar(fs);

            if (archive_type == ARCHIVE_TYPE_NS2)
            {
                ai.base_offset = swapLong(readLong(fs)) + offset;

                // first pass: count entries
                var entries = new List<FileInfo>();
                long data_offset = ai.base_offset;
                fs.Seek(4 + offset, SeekOrigin.Begin);
                long cur_pos = 4 + offset;
                while (cur_pos < ai.base_offset && entries.Count < 1000000)
                {
                    int ch = readChar(fs);
                    cur_pos++;
                    if (ch != '"') break;
                    var sb = new System.Text.StringBuilder();
                    while ((ch = readChar(fs)) != '"' && ch != 0)
                    {
                        cur_pos++;
                        char c = (char)ch;
                        if (c >= 'a' && c <= 'z') c = (char)(c - 'a' + 'A');
                        sb.Append(c);
                    }
                    if (ch == 0) break;
                    cur_pos++;
                    long len = swapLong(readLong(fs));
                    cur_pos += 4;

                    entries.Add(new FileInfo
                    {
                        name = sb.ToString(),
                        compression_type = getRegisteredCompressionType(sb.ToString()),
                        offset = data_offset,
                        length = len,
                        original_length = len
                    });
                    data_offset += len;
                }

                ai.fi_list = entries.ToArray();
                ai.num_of_files = (uint)entries.Count;
            }
            else
            {
                int num = readShort(fs);
                ai.num_of_files = (uint)num;
                ai.fi_list = new FileInfo[num];
                ai.base_offset = readLong(fs) + offset;

                for (int i = 0; i < num; i++)
                {
                    var sb = new System.Text.StringBuilder();
                    int ch;
                    while ((ch = readChar(fs)) != 0)
                    {
                        char c = (char)ch;
                        if (c >= 'a' && c <= 'z') c = (char)(c - 'a' + 'A');
                        sb.Append(c);
                    }

                    var fi = new FileInfo { name = sb.ToString() };
                    if (archive_type == ARCHIVE_TYPE_NSA)
                        fi.compression_type = readChar(fs);
                    else
                        fi.compression_type = NO_COMPRESSION;

                    fi.offset = readLong(fs) + ai.base_offset;
                    fi.length = readLong(fs);

                    if (archive_type == ARCHIVE_TYPE_NSA)
                        fi.original_length = readLong(fs);
                    else
                        fi.original_length = fi.length;

                    if (fi.compression_type == NO_COMPRESSION)
                        fi.compression_type = getRegisteredCompressionType(fi.name);

                    if (fi.compression_type == SPB_COMPRESSION)
                        fi.original_length = 0;

                    ai.fi_list[i] = fi;
                }
            }
            return 0;
        }

        protected int getIndexFromFile(ArchiveInfo ai, string file_name)
        {
            int len = Math.Min(file_name.Length, MAX_FILE_NAME_LENGTH);
            var sb = new System.Text.StringBuilder(len);
            for (int i = 0; i < len; i++)
            {
                char c = file_name[i];
                if (c >= 'a' && c <= 'z') c = (char)(c - 'a' + 'A');
                else if (c == '/') c = '\\';
                sb.Append(c);
            }
            string capital = sb.ToString();
            for (int i = 0; i < ai.num_of_files; i++)
                if (ai.fi_list[i].name == capital) return i;
            return (int)ai.num_of_files;
        }

        public override long getFileLength(string file_name)
        {
            long ret = getDirectFileLength(file_name);
            if (ret != 0) return ret;

            var info = archive_info.next;
            while (info != null)
            {
                int j = getIndexFromFile(info, file_name);
                if (j != info.num_of_files)
                {
                    var fi = info.fi_list[j];
                    if (fi.original_length != 0) return fi.original_length;
                    int type = fi.compression_type;
                    if (type == NO_COMPRESSION) type = getRegisteredCompressionType(file_name);
                    if (type == SPB_COMPRESSION)
                        fi.original_length = getDecompressedFileLength(type, info.file_handle, fi.offset);
                    return fi.original_length;
                }
                info = info.next;
            }
            return 0;
        }

        protected byte[] getFileSub(ArchiveInfo ai, string file_name)
        {
            int i = getIndexFromFile(ai, file_name);
            if (i == ai.num_of_files) return null;

            var fi = ai.fi_list[i];
            int type = fi.compression_type;
            if (type == NO_COMPRESSION) type = getRegisteredCompressionType(file_name);

            if (type == LZSS_COMPRESSION) return decodeLZSS(ai, i);
            if (type == SPB_COMPRESSION) return decodeSPB(ai.file_handle, fi.offset);

            ai.file_handle.Seek(fi.offset, SeekOrigin.Begin);
            var buf = new byte[fi.length];
            int total = 0;
            while (total < buf.Length)
            {
                int c = ai.file_handle.Read(buf, total, buf.Length - total);
                if (c <= 0) break;
                total += c;
            }
            if (total < buf.Length) Array.Resize(ref buf, total);
            for (int j = 0; j < buf.Length; j++) buf[j] = key_table[buf[j]];
            return buf;
        }

        public override byte[] getFile(string file_name, out int location)
        {
            var ret = getDirectFile(file_name, out location);
            if (ret != null) return ret;

            var info = archive_info.next;
            while (info != null)
            {
                var buf = getFileSub(info, file_name);
                if (buf != null && buf.Length > 0)
                {
                    location = ARCHIVE_TYPE_SAR;
                    return buf;
                }
                info = info.next;
            }
            location = ARCHIVE_TYPE_SAR;
            return null;
        }

        public override FileInfo getFileByIndex(uint index)
        {
            var info = archive_info.next;
            while (info != null)
            {
                if (index < info.num_of_files) return info.fi_list[index].Clone();
                index -= info.num_of_files;
                info = info.next;
            }
            return new FileInfo();
        }
    }
}
