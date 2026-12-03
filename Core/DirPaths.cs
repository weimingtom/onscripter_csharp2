using System;
using System.Collections.Generic;

namespace ONScripter
{
    /// <summary>
    /// Port of DirPaths: a list of directory paths, each terminated by a
    /// backslash, plus a delimited aggregate string.
    /// </summary>
    public sealed class DirPaths
    {
        readonly List<string> paths = new List<string>();

        public DirPaths(string new_paths = null)
        {
            if (new_paths != null) add(new_paths);
        }

        public DirPaths(DirPaths dp)
        {
            paths.AddRange(dp.paths);
        }

        public void add(DirPaths dp) { add(dp.get_all_paths()); }

        public void add(string new_paths)
        {
            if (new_paths == null) return;
            if (new_paths.Length == 0)
            {
                if (paths.Count == 0) paths.Add("");
                return;
            }

            foreach (var raw in new_paths.Split(';'))
            {
                string p = raw.Trim();
                if (p.Length == 0) continue;
                p = p.Replace('/', '\\');
                if (!p.EndsWith("\\")) p += "\\";
                paths.Add(p);
            }
        }

        public string get_path(int n)
        {
            if (n >= 0 && n < paths.Count) return paths[n];
            return "";
        }

        public string get_all_paths()
        {
            if (paths.Count == 0) return "";
            return string.Join(";", paths);
        }

        public int get_num_paths() { return paths.Count; }

        public int max_path_len()
        {
            int len = 0;
            foreach (var p in paths) len = Math.Max(len, p.Length);
            return len;
        }

        public void Clear() { paths.Clear(); }
    }
}
