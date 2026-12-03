using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;

namespace ONScripter
{
    /// <summary>
    /// Replacement for SDL_image / IMG_Load_RW.  Delegates decoding to GDI+,
    /// which handles BMP, PNG, JPEG, GIF and TIFF.
    /// </summary>
    public static class IMG
    {
        static string last_error = "";

        public static string GetError() { return last_error; }

        public static Surface Load_RW(byte[] data)
        {
            if (data == null || data.Length == 0) return null;
            try
            {
                using (var ms = new MemoryStream(data))
                using (var img = Image.FromStream(ms, true, true))
                {
                    // Normalise to 32bpp ARGB.  A plain BMP has no alpha; keep it opaque.
                    bool has_alpha = img.PixelFormat == System.Drawing.Imaging.PixelFormat.Format32bppArgb ||
                                     img.PixelFormat == System.Drawing.Imaging.PixelFormat.Format32bppPArgb ||
                                     img.PixelFormat == System.Drawing.Imaging.PixelFormat.Format64bppArgb;
                    using (var bmp = new Bitmap(img.Width, img.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                    {
                        using (var g = Graphics.FromImage(bmp))
                        {
                            g.Clear(Color.Transparent);
                            g.DrawImage(img, new Rectangle(0, 0, img.Width, img.Height));
                        }
                        var surf = SDL.FromBitmap(bmp);
                        if (!has_alpha)
                        {
                            for (int i = 0; i < surf.pixels32.Length; i++)
                                surf.pixels32[i] |= 0xff000000;
                        }
                        surf.has_source_alpha = has_alpha;
                        return surf;
                    }
                }
            }
            catch (Exception ex)
            {
                last_error = ex.Message;
                return null;
            }
        }

        public static Surface Load(string filename)
        {
            try { return Load_RW(File.ReadAllBytes(filename)); }
            catch (Exception ex) { last_error = ex.Message; return null; }
        }
    }
}
