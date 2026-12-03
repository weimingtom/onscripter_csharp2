using System;
using System.IO;

namespace ONScripter
{
    /// <summary>Port of NsaReader — arc.nsa / arc?.nsa / ##.ns2 archives.</summary>
    public class NsaReader : SarReader
    {
        const string NSA_ARCHIVE_NAME = "arc";
        public const int MAX_EXTRA_ARCHIVE = 9;
        public const int MAX_NS2_ARCHIVE_NUM = 99;
        public const int MAX_NS2_ARCHIVE = 100;

        bool sar_flag = true;
        int nsa_offset;
        int num_of_nsa_archives;
        int num_of_ns2_archives;
        string nsa_archive_ext;
        string ns2_archive_ext;

        readonly ArchiveInfo archive_info_nsa = new ArchiveInfo();
        readonly ArchiveInfo[] archive_info2 = new ArchiveInfo[MAX_EXTRA_ARCHIVE];
        readonly ArchiveInfo[] archive_info_ns2 = new ArchiveInfo[MAX_NS2_ARCHIVE];

        public NsaReader(DirPaths path, int nsaoffset = 0, byte[] key_table = null)
            : base(path, key_table)
        {
            nsa_offset = nsaoffset;
            num_of_nsa_archives = 0;
            num_of_ns2_archives = 0;
            nsa_archive_ext = key_table != null ? "___" : "nsa";
            ns2_archive_ext = "ns2";
            for (int i = 0; i < MAX_EXTRA_ARCHIVE; i++) archive_info2[i] = new ArchiveInfo();
            for (int i = 0; i < MAX_NS2_ARCHIVE; i++) archive_info_ns2[i] = new ArchiveInfo();
        }

        FileStream findArchive(string name)
        {
            for (int n = 0; n < archive_path.get_num_paths(); n++)
            {
                string full = archive_path.get_path(n) + name;
                try
                {
                    if (File.Exists(full)) return new FileStream(full, FileMode.Open, FileAccess.Read);
                }
                catch { }
            }
            return null;
        }

        public override int open(string nsa_path = null)
        {
            var paths = new DirPaths(nsa_path);
            return processArchives(paths);
        }

        public int processArchives(DirPaths path)
        {
            sar_flag = base.open("arc.sar") == 0;

            bool has_main = false;
            var fs = findArchive(NSA_ARCHIVE_NAME + "." + nsa_archive_ext);
            if (fs != null)
            {
                archive_info_nsa.file_handle = fs;
                archive_info_nsa.file_name = NSA_ARCHIVE_NAME + "." + nsa_archive_ext;
                readArchive(archive_info_nsa, ARCHIVE_TYPE_NSA, nsa_offset);
                has_main = true;
            }

            int extras = 0;
            for (int j = 1; j < MAX_EXTRA_ARCHIVE; j++)
            {
                fs = findArchive(NSA_ARCHIVE_NAME + j + "." + nsa_archive_ext);
                if (fs == null) continue;
                archive_info2[extras].file_handle = fs;
                archive_info2[extras].file_name = NSA_ARCHIVE_NAME + j + "." + nsa_archive_ext;
                readArchive(archive_info2[extras], ARCHIVE_TYPE_NSA, nsa_offset);
                extras++;
            }
            num_of_nsa_archives = extras + (has_main ? 1 : 0);

            int k = 0;
            using (var probe = findArchive("00." + ns2_archive_ext))
            {
                if (probe != null)
                {
                    for (int j = MAX_NS2_ARCHIVE_NUM; j >= 0 && k < MAX_NS2_ARCHIVE; j--)
                    {
                    	fs = findArchive(j.ToString().PadLeft(2, '0') + "." + ns2_archive_ext);
                        if (fs == null)
                        {
                            if (j == 0) break;
                            continue;
                        }
                        archive_info_ns2[k].file_handle = fs;
                        archive_info_ns2[k].file_name = j.ToString().PadLeft(2, '0') + "." + ns2_archive_ext;
                        try { readArchive(archive_info_ns2[k], ARCHIVE_TYPE_NS2); }
                        catch { }
                        k++;
                    }
                }
            }
            num_of_ns2_archives = k;

            if (!has_main && num_of_ns2_archives == 0)
            {
                Console.Error.WriteLine("can't open nsa archive or ns2 archive");
                return -1;
            }
            return 0;
        }

        public override int close()
        {
            archive_info_nsa.Dispose();
            for (int i = 0; i < MAX_EXTRA_ARCHIVE; i++) archive_info2[i].Dispose();
            for (int i = 0; i < MAX_NS2_ARCHIVE; i++) archive_info_ns2[i].Dispose();
            num_of_nsa_archives = num_of_ns2_archives = 0;
            return base.close();
        }

        public override string getArchiveName() { return "nsa"; }

        public override int getNumFiles()
        {
            int total = (int)archive_info.num_of_files;
            total += (int)archive_info_nsa.num_of_files;
            for (int i = 0; i < num_of_nsa_archives - 1; i++) total += (int)archive_info2[i].num_of_files;
            for (int i = 0; i < num_of_ns2_archives; i++) total += (int)archive_info_ns2[i].num_of_files;
            return total;
        }

        long getFileLengthSub(ArchiveInfo ai, string file_name)
        {
            if (ai.num_of_files == 0) return 0;
            int i = getIndexFromFile(ai, file_name);
            if (i == ai.num_of_files) return 0;

            var fi = ai.fi_list[i];
            if (fi.original_length != 0) return fi.original_length;

            int type = fi.compression_type;
            if (type == NO_COMPRESSION) type = getRegisteredCompressionType(file_name);
            if (type == SPB_COMPRESSION)
                fi.original_length = getDecompressedFileLength(type, ai.file_handle, fi.offset);
            return fi.original_length;
        }

        public override long getFileLength(string file_name)
        {
            long ret = getDirectFileLength(file_name);
            if (ret != 0) return ret;

            for (int i = 0; i < num_of_ns2_archives; i++)
            {
                ret = getFileLengthSub(archive_info_ns2[i], file_name);
                if (ret != 0) return ret;
            }

            ret = getFileLengthSub(archive_info_nsa, file_name);
            if (ret != 0) return ret;

            for (int i = 0; i < num_of_nsa_archives - 1; i++)
            {
                ret = getFileLengthSub(archive_info2[i], file_name);
                if (ret != 0) return ret;
            }

            if (sar_flag) return base.getFileLength(file_name);
            return 0;
        }

        public override byte[] getFile(string file_name, out int location)
        {
            var ret = getDirectFile(file_name, out location);
            if (ret != null) return ret;

            for (int i = 0; i < num_of_ns2_archives; i++)
            {
                ret = getFileSub(archive_info_ns2[i], file_name);
                if (ret != null)
                {
                    location = ARCHIVE_TYPE_NS2;
                    return ret;
                }
            }

            ret = getFileSub(archive_info_nsa, file_name);
            if (ret != null)
            {
                location = ARCHIVE_TYPE_NSA;
                return ret;
            }

            for (int i = 0; i < num_of_nsa_archives - 1; i++)
            {
                ret = getFileSub(archive_info2[i], file_name);
                if (ret != null)
                {
                    location = ARCHIVE_TYPE_NSA;
                    return ret;
                }
            }

            if (sar_flag) return base.getFile(file_name, out location);
            location = ARCHIVE_TYPE_NONE;
            return null;
        }

        public override FileInfo getFileByIndex(uint index)
        {
            for (int i = 0; i < num_of_ns2_archives; i++)
            {
                if (index < archive_info_ns2[i].num_of_files) return archive_info_ns2[i].fi_list[index].Clone();
                index -= archive_info_ns2[i].num_of_files;
            }
            if (index < archive_info_nsa.num_of_files) return archive_info_nsa.fi_list[index].Clone();
            index -= archive_info_nsa.num_of_files;

            for (int i = 0; i < num_of_nsa_archives - 1; i++)
            {
                if (index < archive_info2[i].num_of_files) return archive_info2[i].fi_list[index].Clone();
                index -= archive_info2[i].num_of_files;
            }
            return new FileInfo();
        }
    }
}
