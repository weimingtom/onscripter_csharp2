namespace ONScripter
{
    /// <summary>Replacement for the C++ <c>typedef unsigned char uchar3[3]</c>.</summary>
    public struct uchar3
    {
        public byte r, g, b;

        public uchar3(byte r, byte g, byte b)
        {
            this.r = r; this.g = g; this.b = b;
        }

        public byte this[int i]
        {
            get
            {
                switch (i)
                {
                    case 0: return r;
                    case 1: return g;
                    default: return b;
                }
            }
            set
            {
                switch (i)
                {
                    case 0: r = value; break;
                    case 1: g = value; break;
                    default: b = value; break;
                }
            }
        }

        public static uchar3 From(SDL_Color c) { return new uchar3(c.r, c.g, c.b); }

        public SDL_Color ToColor() { return new SDL_Color(r, g, b); }

        public static bool Equal(uchar3 a, uchar3 b) { return a.r == b.r && a.g == b.g && a.b == b.b; }
    }

    public static class StringUtil
    {
        public static bool equalStrings(string a, string b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;
            return a == b;
        }

        public static bool equalColors(uchar3 a, uchar3 b) { return uchar3.Equal(a, b); }
    }
}
