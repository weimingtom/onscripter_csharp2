using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Collections.Generic;
using System.ComponentModel;

namespace ONScripter
{
    public struct GlyphInfo
    {
        public Surface surface;
        public int minx, maxx, miny, maxy, advance;
    }

    /// <summary>
    /// Replacement for SDL_ttf's TTF_Font.  Glyphs are rasterised with GDI+ into
    /// 8-bit coverage surfaces, matching the semantics of TTF_RenderGlyph_Shaded
    /// (the pixel value is coverage 0..255, colour is supplied later).
    /// </summary>
    public sealed class TTF_Font : IDisposable
    {
        public string file;
        public int size;
        public FontFamily family;
        public FontStyle style = FontStyle.Regular;
        public Font font;
        public int ascent;
        public readonly Dictionary<int, GlyphInfo> cache = new Dictionary<int, GlyphInfo>();

        public void Dispose()
        {
        	if (font != null) {
        		font.Dispose();
        	}
            cache.Clear();
        }
    }

    public static class TTF
    {
        static readonly Dictionary<string, PrivateFontCollection> collections = new Dictionary<string, PrivateFontCollection>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, FontFamily> families = new Dictionary<string, FontFamily>(StringComparer.OrdinalIgnoreCase);

        public static int Init() { return 0; }
        public static int WasInit() { return 1; }
        public static void Quit() { }

        static FontFamily LoadFamily(string file)
        {
            string key = file ?? "<default>";
            FontFamily cached;
            if (families.TryGetValue(key, out cached)) {
            	return cached;
            }

            FontFamily fam = null;
            try
            {
                if (!string.IsNullOrEmpty(file) && File.Exists(file))
                {
                    var pfc = new PrivateFontCollection();
                    pfc.AddFontFile(file);
                    if (pfc.Families.Length > 0) fam = pfc.Families[0];
                    collections[key] = pfc;
                }
            }
            catch { }

            if (fam == null)
            {
                // sensible fallbacks: a Japanese-capable font first, then generic
                string[] candidates = { "MS Gothic", "Meiryo", "Yu Gothic", "Microsoft YaHei", "SimSun", "Arial" };
                foreach (var c in candidates)
                {
                    try
                    {
                        fam = new FontFamily(c);
                        break;
                    }
                    catch { }
                }
            }
            if (fam == null) fam = FontFamily.GenericSansSerif;
            families[key] = fam;
            return fam;
        }

        public static TTF_Font OpenFont(string file, int ptsize)
        {
            var f = new TTF_Font();
            f.file = file;
            f.size = ptsize;
            f.family = LoadFamily(file);
            try
            {
                f.font = new Font(f.family, ptsize, FontStyle.Regular, GraphicsUnit.Pixel);
            }
            catch
            {
                f.font = new Font(FontFamily.GenericSansSerif, ptsize, FontStyle.Regular, GraphicsUnit.Pixel);
            }
            int em = f.family.GetEmHeight(f.style);
            if (em <= 0) em = ptsize;
            f.ascent = (int)Math.Round((double)f.family.GetCellAscent(f.style) * ptsize / em);
            return f;
        }

        public static void CloseFont(TTF_Font f) { if (f != null) f.Dispose(); }

        public static int FontAscent(TTF_Font f) { 
        	if (f != null) {
        		return f.ascent;
        	} else {
        		return 0; 
        	}
        }
        public static int FontDescent(TTF_Font f) { 
        	if (f == null) {
        		return 0;
        	} else {
        		return Math.Max(0, f.font.Height - f.ascent);
        	}
        }
        public static int FontHeight(TTF_Font f) {
        	if (f != null && f.font != null) {
        		return f.font.Height;
        	} else {
        		return 0;
        	}
        }

        public static void SetFontStyle(TTF_Font f, int style)
        {
            if (f == null) return;
            var fs = (style & 0x01) != 0 ? FontStyle.Bold : FontStyle.Regular;
            if (fs != f.style)
            {
                f.style = fs;
                if (f.font != null) {
                	f.font.Dispose();
                }
                f.font = new Font(f.family, f.size, fs, GraphicsUnit.Pixel);
                foreach (var g in f.cache.Values) {
                	if (g.surface != null) {
                		g.surface.Dispose();
                	}
                }
                f.cache.Clear();
            }
        }

        public static int GetFontStyle(TTF_Font f) { return f != null && f.style == FontStyle.Bold ? 0x01 : 0x00; }

        static GlyphInfo BuildGlyph(TTF_Font f, int codepoint)
        {
            var info = new GlyphInfo();
            if (f == null) return info;

            string s;
            try { s = char.ConvertFromUtf32(codepoint); }
            catch { s = "?"; }

            int wpx, hpx;
            using (var probe = new Bitmap(1, 1))
            using (var pg = Graphics.FromImage(probe))
            {
                pg.TextRenderingHint = TextRenderingHint.AntiAlias;
                var size = pg.MeasureString(s, f.font, PointF.Empty, StringFormat.GenericTypographic);
                wpx = (int)Math.Ceiling(size.Width) + 2;
                hpx = Math.Max(1, f.font.Height);
            }
            if (wpx < 2) wpx = 2;

            var surf = new Surface(wpx, hpx, 8);
            using (var bmp = new Bitmap(wpx, hpx, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawString(s, f.font, Brushes.White, 0, 0, StringFormat.GenericTypographic);
                }

                var data = bmp.LockBits(new Rectangle(0, 0, wpx, hpx),
                                        System.Drawing.Imaging.ImageLockMode.ReadOnly,
                                        System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                try
                {
                    byte[] row = new byte[wpx * 4];
                    for (int y = 0; y < hpx; y++)
                    {
                        System.Runtime.InteropServices.Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, row.Length);
                        for (int x = 0; x < wpx; x++)
                            surf.pixels8[y * wpx + x] = row[x * 4 + 3];
                    }
                }
                finally { bmp.UnlockBits(data); }
            }

            info.surface = surf;
            info.minx = 0;
            info.maxx = wpx;
            info.maxy = f.ascent;
            info.miny = f.ascent - hpx;
            info.advance = wpx;
            return info;
        }

        public static GlyphInfo GetGlyph(TTF_Font f, int codepoint)
        {
        	GlyphInfo gi;
        	if (f.cache.TryGetValue(codepoint, out gi)) {
        		return gi;
        	}
            gi = BuildGlyph(f, codepoint);
            f.cache[codepoint] = gi;
            return gi;
        }

        public static Surface RenderGlyph_Shaded(TTF_Font f, int codepoint, SDL_Color fg, SDL_Color bg)
        { return GetGlyph(f, codepoint).surface; }

        public static Surface RenderGlyph_Blended(TTF_Font f, int codepoint, SDL_Color fg)
        { return GetGlyph(f, codepoint).surface; }

        public static int GlyphMetrics(TTF_Font f, int codepoint,
                                       out int minx, out int maxx, out int miny, out int maxy, out int advance)
        {
            var gi = GetGlyph(f, codepoint);
            minx = gi.minx; maxx = gi.maxx; miny = gi.miny; maxy = gi.maxy; advance = gi.advance;
            return 0;
        }

        public static int SizeUTF8(TTF_Font f, string text, out int w, out int h)
        {
            w = 0; h = 0;
            if (f == null || string.IsNullOrEmpty(text)) return 0;
            using (var bmp = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(bmp))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                var size = g.MeasureString(text, f.font, PointF.Empty, StringFormat.GenericTypographic);
                w = (int)Math.Ceiling(size.Width);
                h = (int)Math.Ceiling(size.Height);
            }
            return 0;
        }

        public static int SizeText(TTF_Font f, string text, out int w, out int h) { return SizeUTF8(f, text, out w, out h); }
    }
}
