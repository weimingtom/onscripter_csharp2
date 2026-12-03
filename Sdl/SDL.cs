using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Collections.Generic;

namespace ONScripter
{
    /// <summary>
    /// Minimal replacement for SDL_Rect.
    /// </summary>
    public struct Rect
    {
        public int x, y, w, h;

        public Rect(int x, int y, int w, int h)
        {
            this.x = x; this.y = y; this.w = w; this.h = h;
        }

        public static Rect From(int x, int y, int w, int h) { return new Rect(x, y, w, h); }

        public bool IsEmpty { get { return w <= 0 || h <= 0;} }

        public override string ToString() { return "(" + x + "," + y + "," + w + "," + h + ")"; }
    }

    public struct SDL_Color
    {
        public byte r, g, b, unused;

        public SDL_Color(byte r, byte g, byte b, byte a = 0xff)
        {
            this.r = r; this.g = g; this.b = b; unused = a;
        }
    }

    /// <summary>
    /// Replacement for SDL_PixelFormat.  Only the fields used by ONScripter are modelled.
    /// The pixel layout is always 32bpp ARGB (Rmask 0x00ff0000, Gmask 0x0000ff00,
    /// Bmask 0x000000ff, Amask 0xff000000) unless the surface is an 8bpp glyph surface.
    /// </summary>
    public sealed class PixelFormat
    {
        public int BitsPerPixel;
        public int BytesPerPixel;
        public uint Rmask, Gmask, Bmask, Amask;
        public byte Rshift, Gshift, Bshift, Ashift;
        public byte Rloss, Gloss, Bloss, Aloss;

        public PixelFormat(int bpp)
        {
            BitsPerPixel = bpp;
            BytesPerPixel = bpp / 8;
            if (bpp == 32)
            {
                Rmask = 0x00ff0000; Gmask = 0x0000ff00; Bmask = 0x000000ff; Amask = 0xff000000;
                Rshift = 16; Gshift = 8; Bshift = 0; Ashift = 24;
                Rloss = Gloss = Bloss = Aloss = 0;
            }
            else
            {
                Rmask = Gmask = Bmask = Amask = 0;
                Rshift = Gshift = Bshift = Ashift = 0;
                Rloss = Gloss = Bloss = Aloss = 8;
            }
        }
    }

    /// <summary>
    /// Replacement for SDL_Surface.  Supports 32bpp ARGB and 8bpp (glyph coverage)
    /// surfaces.  All blitting/filling helpers operate on raw pixel arrays so that the
    /// graphics macros in graphics_common.h can be translated directly.
    /// </summary>
    public sealed class Surface : IDisposable
    {
        public int w, h;
        public int pitch;               // bytes per row
        public int bpp;                 // 32 or 8
        public PixelFormat format;

        public uint[] pixels32;         // bpp == 32, row-major, length w*h
        public byte[] pixels8;          // bpp == 8, row-major, length w*h

        public Rect clip_rect;
        public uint colorkey;
        public bool colorkey_flag;
        public int alpha = 255;
        public bool alpha_flag;
        public int flags;

        public IntPtr userdata;
        public bool has_source_alpha;

        public Surface(int w, int h, int bpp)
        {
            this.w = w < 0 ? 0 : w;
            this.h = h < 0 ? 0 : h;
            this.bpp = bpp;
            format = new PixelFormat(bpp);
            if (bpp == 32)
            {
                pitch = this.w * 4;
                pixels32 = new uint[Math.Max(1, this.w * this.h)];
            }
            else
            {
                pitch = this.w;
                pixels8 = new byte[Math.Max(1, this.w * this.h)];
            }
            clip_rect = new Rect(0, 0, this.w, this.h);
        }

        public int Width { get { return w; } }
        public int Height { get { return h; } }

        public bool Is32 { get { return bpp == 32; } }

        public uint this[int x, int y]
        {
        	get { return pixels32[y * w + x]; }
        	set { pixels32[y * w + x] = value; }
        }

        public void Clear(uint value = 0)
        {
            if (bpp == 32)
            {
                for (int i = 0; i < pixels32.Length; i++) pixels32[i] = value;
            }
            else
            {
                byte v = (byte)(value & 0xff);
                for (int i = 0; i < pixels8.Length; i++) pixels8[i] = v;
            }
        }

        public Surface Clone()
        {
            var s = new Surface(w, h, bpp);
            s.clip_rect = clip_rect;
            s.colorkey = colorkey;
            s.colorkey_flag = colorkey_flag;
            s.alpha = alpha;
            s.alpha_flag = alpha_flag;
            s.flags = flags;
            if (bpp == 32) Array.Copy(pixels32, s.pixels32, pixels32.Length);
            else Array.Copy(pixels8, s.pixels8, pixels8.Length);
            return s;
        }

        public void Dispose()
        {
            pixels32 = null;
            pixels8 = null;
        }
    }

    public static class SDL
    {
        // ---- surface flags -------------------------------------------------
        public const int SDL_SWSURFACE = 0x00000000;
        public const int SDL_HWSURFACE = 0x00000001;
        public const int SDL_RESIZABLE = 0x00000010;
        public const int SDL_SRCALPHA = 0x00010000;
        public const int SDL_SRCCOLORKEY = 0x00001000;
        public const int SDL_RLEACCEL = 0x00004000;
        public const int SDL_FULLSCREEN = unchecked((int)0x80000000);

        public const int SDL_ALPHA_OPAQUE = 255;
        public const int SDL_ALPHA_TRANSPARENT = 0;

        // ---- init flags ----------------------------------------------------
        public const int SDL_INIT_TIMER = 0x00000001;
        public const int SDL_INIT_AUDIO = 0x00000010;
        public const int SDL_INIT_VIDEO = 0x00000020;
        public const int SDL_INIT_CDROM = 0x00000100;
        public const int SDL_INIT_JOYSTICK = 0x00000200;

        // ---- event types ---------------------------------------------------
        public const int SDL_NOEVENT = 0;
        public const int SDL_ACTIVEEVENT = 1;
        public const int SDL_KEYDOWN = 2;
        public const int SDL_KEYUP = 3;
        public const int SDL_MOUSEMOTION = 4;
        public const int SDL_MOUSEBUTTONDOWN = 5;
        public const int SDL_MOUSEBUTTONUP = 6;
        public const int SDL_JOYAXISMOTION = 7;
        public const int SDL_JOYBALLMOTION = 8;
        public const int SDL_JOYHATMOTION = 9;
        public const int SDL_JOYBUTTONDOWN = 10;
        public const int SDL_JOYBUTTONUP = 11;
        public const int SDL_QUIT = 12;
        public const int SDL_SYSWMEVENT = 13;
        public const int SDL_VIDEORESIZE = 16;
        public const int SDL_VIDEOEXPOSE = 17;
        public const int SDL_USEREVENT = 24;

        public const int SDL_GETEVENT = 2;
        public const int SDL_PEEKEVENT = 1;

        public const int SDL_BUTTON_LEFT = 1;
        public const int SDL_BUTTON_MIDDLE = 2;
        public const int SDL_BUTTON_RIGHT = 3;
        public const int SDL_BUTTON_WHEELUP = 4;
        public const int SDL_BUTTON_WHEELDOWN = 5;

        public const int SDL_ENABLE = 1;
        public const int SDL_DISABLE = 0;

        public static string GetError() { return last_error; }
        static string last_error = "";

        // ---- time ----------------------------------------------------------
        static readonly System.Diagnostics.Stopwatch ticks = System.Diagnostics.Stopwatch.StartNew();

        public static uint GetTicks() { return (uint)ticks.ElapsedMilliseconds; }

        public static void Delay(uint ms)
        {
            if (ms > 0) Thread.Sleep((int)ms);
        }

        // ---- surface -------------------------------------------------------
        public static Surface CreateRGBSurface(int flags, int width, int height, int depth,
                                               uint rmask = 0, uint gmask = 0,
                                               uint bmask = 0, uint amask = 0)
        {
            var s = new Surface(width, height, depth == 8 ? 8 : 32);
            s.flags = flags;
            if (depth != 8)
            {
                s.format.Rmask = rmask != 0 ? rmask : 0x00ff0000;
                s.format.Gmask = gmask != 0 ? gmask : 0x0000ff00;
                s.format.Bmask = bmask != 0 ? bmask : 0x000000ff;
                s.format.Amask = amask != 0 ? amask : 0xff000000;
            }
            return s;
        }

        public static Surface CreateRGBSurface(int flags, int width, int height, int depth,
                                               PixelFormat fmt)
        {
            var s = new Surface(width, height, depth == 8 ? 8 : 32);
            s.flags = flags;
            if (fmt != null) s.format = fmt;
            return s;
        }

        public static void FreeSurface(Surface s) { if (s != null) s.Dispose(); }

        public static PixelFormat SurfaceGetFormat(Surface s) { return s.format; }
        public static int SurfaceGetW(Surface s) { return s.w; }
        public static int SurfaceGetH(Surface s) { return s.h; }
        public static int SurfaceGetPitch(Surface s) { return s.pitch; }

        public static void LockSurface(Surface s) { }
        public static void UnlockSurface(Surface s) { }

        public static Surface ConvertSurface(Surface src, PixelFormat fmt, int flags)
        {
            if (src == null) return null;
            var dst = new Surface(src.w, src.h, fmt.BitsPerPixel == 8 ? 8 : 32);
            dst.format = fmt;
            if (dst.bpp == 32 && src.bpp == 32)
                Array.Copy(src.pixels32, dst.pixels32, Math.Min(src.pixels32.Length, dst.pixels32.Length));
            else if (dst.bpp == 8 && src.bpp == 8)
                Array.Copy(src.pixels8, dst.pixels8, Math.Min(src.pixels8.Length, dst.pixels8.Length));
            else if (dst.bpp == 8 && src.bpp == 32)
            {
                for (int i = 0; i < dst.pixels8.Length && i < src.pixels32.Length; i++)
                    dst.pixels8[i] = (byte)(src.pixels32[i] & 0xff);
            }
            dst.clip_rect = new Rect(0, 0, dst.w, dst.h);
            dst.colorkey = src.colorkey;
            dst.colorkey_flag = src.colorkey_flag;
            dst.alpha = src.alpha;
            dst.alpha_flag = src.alpha_flag;
            return dst;
        }

        public static Surface DisplayFormat(Surface src) { return ConvertSurface(src, new PixelFormat(32), SDL_SWSURFACE); }
        public static Surface DisplayFormatAlpha(Surface src) { return ConvertSurface(src, new PixelFormat(32), SDL_SWSURFACE); }

        public static int SetColorKey(Surface s, int flag, uint key)
        {
            if (s == null) return -1;
            if ((flag & SDL_SRCCOLORKEY) != 0)
            {
                s.colorkey = key;
                s.colorkey_flag = true;
                s.flags |= SDL_SRCCOLORKEY;
            }
            else
            {
                s.colorkey_flag = false;
                s.flags &= ~SDL_SRCCOLORKEY;
            }
            return 0;
        }

        public static int SetAlpha(Surface s, int flag, int alpha)
        {
            if (s == null) return -1;
            if ((flag & SDL_SRCALPHA) != 0)
            {
                s.alpha = alpha;
                s.alpha_flag = true;
                s.flags |= SDL_SRCALPHA;
            }
            else
            {
                s.alpha_flag = false;
                s.flags &= ~SDL_SRCALPHA;
            }
            return 0;
        }

        // ---- colour mapping ------------------------------------------------
        public static uint MapRGB(PixelFormat fmt, byte r, byte g, byte b) { return MapRGBA(fmt, r, g, b, 0xff); }

        public static uint MapRGBA(PixelFormat fmt, byte r, byte g, byte b, byte a)
        {
            if (fmt == null || fmt.BitsPerPixel == 32)
                return (uint)(a << 24 | r << 16 | g << 8 | b);
            return (uint)((r + g + b) / 3);
        }

        public static void GetRGBA(uint pixel, PixelFormat fmt, out byte r, out byte g, out byte b, out byte a)
        {
            r = (byte)((pixel >> 16) & 0xff);
            g = (byte)((pixel >> 8) & 0xff);
            b = (byte)(pixel & 0xff);
            a = (byte)((pixel >> 24) & 0xff);
        }

        public static void GetRGB(uint pixel, PixelFormat fmt, out byte r, out byte g, out byte b)
        {
        	byte _p;
            GetRGBA(pixel, fmt, out r, out g, out b, out _p);
        }

        // ---- clipping ------------------------------------------------------
        public static bool ClipRect(Rect a, Rect b, out Rect result)
        {
            result = new Rect(0, 0, 0, 0);
            int x1 = Math.Max(a.x, b.x);
            int y1 = Math.Max(a.y, b.y);
            int x2 = Math.Min(a.x + a.w, b.x + b.w);
            int y2 = Math.Min(a.y + a.h, b.y + b.h);
            if (x2 <= x1 || y2 <= y1) return false;
            result = new Rect(x1, y1, x2 - x1, y2 - y1);
            return true;
        }

        // ---- fill ----------------------------------------------------------
        public static int FillRect(Surface dst, Rect? rect, uint color)
        {
            if (dst == null) return -1;
            Rect r = rect ?? new Rect(0, 0, dst.w, dst.h);
            Rect c;
            if (!ClipRect(r, dst.clip_rect, out c)) return 0;

            if (dst.bpp != 32) return 0;
            uint[] buf = dst.pixels32;
            int w = dst.w;
            int sr = (int)((color >> 16) & 0xff);
            int sg = (int)((color >> 8) & 0xff);
            int sb = (int)(color & 0xff);
            int sa = (int)((color >> 24) & 0xff);
            bool blend = dst.alpha_flag && dst.alpha < 255;
            int surf_a = dst.alpha;
            for (int y = c.y; y < c.y + c.h; y++)
            {
                int off = y * w + c.x;
                for (int x = 0; x < c.w; x++, off++)
                {
                    if (blend)
                        buf[off] = BlendPixel(buf[off], color, surf_a * sa / 255);
                    else
                        buf[off] = color;
                }
            }
            return 0;
        }

        static uint BlendPixel(uint d, uint s, int a)
        {
            if (a <= 0) return d;
            if (a >= 255) return s;
            int ia = 255 - a;
            int dr = (int)((d >> 16) & 0xff), dg = (int)((d >> 8) & 0xff), db = (int)(d & 0xff), da = (int)((d >> 24) & 0xff);
            int sr = (int)((s >> 16) & 0xff), sg = (int)((s >> 8) & 0xff), sb = (int)(s & 0xff), sa = (int)((s >> 24) & 0xff);
            int r = (sr * a + dr * ia) / 255;
            int g = (sg * a + dg * ia) / 255;
            int b = (sb * a + db * ia) / 255;
            int al = (sa * a + da * ia) / 255;
            return (uint)(al << 24 | r << 16 | g << 8 | b);
        }

        // ---- blit ----------------------------------------------------------
        public static bool BlitSurface(Surface src, Surface dst)
        {
            Rect dr = new Rect(0, 0, src.w, src.h);
            return BlitSurface(src, null, dst, ref dr);
        }

        public static bool BlitSurface(Surface src, Rect? src_rect, Surface dst, ref Rect dst_rect)
        {
            if (src == null || dst == null) return false;
            Rect sr = src_rect ?? new Rect(0, 0, src.w, src.h);
            // clip source to source bounds
            Rect clipped_src;
            if (!ClipRect(sr, new Rect(0, 0, src.w, src.h), out clipped_src)) return false;

            int dx = dst_rect.x + (clipped_src.x - sr.x);
            int dy = dst_rect.y + (clipped_src.y - sr.y);
            Rect want = new Rect(dx, dy, clipped_src.w, clipped_src.h);
            Rect c;
            if (!ClipRect(want, dst.clip_rect, out c)) return false;

            int sx = clipped_src.x + (c.x - dx);
            int sy = clipped_src.y + (c.y - dy);

            if (src.bpp == 32 && dst.bpp == 32)
                Blit32(src, sx, sy, dst, c.x, c.y, c.w, c.h);
            else if (src.bpp == 8 && dst.bpp == 8)
            {
                for (int y = 0; y < c.h; y++)
                    Array.Copy(src.pixels8, (sy + y) * src.w + sx, dst.pixels8, (c.y + y) * dst.w + c.x, c.w);
            }

            dst_rect = c;
            return true;
        }

        static void Blit32(Surface src, int sx, int sy, Surface dst, int dx, int dy, int cw, int ch)
        {
            bool surf_blend = src.alpha_flag && src.alpha < 255;
            bool use_colorkey = src.colorkey_flag;
            bool per_pixel_alpha = !src.alpha_flag && (src.flags & SDL_SRCALPHA) != 0;
            uint key = src.colorkey & 0x00ffffff;
            for (int y = 0; y < ch; y++)
            {
                int so = (sy + y) * src.w + sx;
                int dobj = (dy + y) * dst.w + dx;
                for (int x = 0; x < cw; x++, so++, dobj++)
                {
                    uint p = src.pixels32[so];
                    if (use_colorkey && (p & 0x00ffffff) == key) continue;
                    if (surf_blend)
                        dst.pixels32[dobj] = BlendPixel(dst.pixels32[dobj], p, src.alpha);
                    else if (per_pixel_alpha)
                    {
                        int a = (int)((p >> 24) & 0xff);
                        if (a == 0) continue;
                        dst.pixels32[dobj] = BlendPixel(dst.pixels32[dobj], p, a);
                    }
                    else
                        dst.pixels32[dobj] = p;
                }
            }
        }

        public static int SaveBMP(Surface surface, string filename)
        {
            try
            {
                int rowBytes = surface.w * 3;
                int pad = (4 - rowBytes % 4) % 4;
                int dataSize = (rowBytes + pad) * surface.h;
                using (var fs = new FileStream(filename, FileMode.Create, FileAccess.Write))
                using (var bw = new BinaryWriter(fs))
                {
                    bw.Write((byte)'B'); bw.Write((byte)'M');
                    bw.Write(54 + dataSize);
                    bw.Write(0); bw.Write(54);
                    bw.Write(40);
                    bw.Write(surface.w);
                    bw.Write(surface.h);
                    bw.Write((short)1);
                    bw.Write((short)24);
                    bw.Write(0);
                    bw.Write(dataSize);
                    bw.Write(2835); bw.Write(2835);
                    bw.Write(0); bw.Write(0);
                    byte[] padBytes = new byte[pad];
                    for (int y = surface.h - 1; y >= 0; y--)
                    {
                        for (int x = 0; x < surface.w; x++)
                        {
                            uint p = surface.bpp == 32 ? surface.pixels32[y * surface.w + x] : surface.pixels8[y * surface.w + x];
                            bw.Write((byte)(p & 0xff));
                            bw.Write((byte)((p >> 8) & 0xff));
                            bw.Write((byte)((p >> 16) & 0xff));
                        }
                        if (pad > 0) bw.Write(padBytes);
                    }
                }
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("SaveBMP failed: " + e.Message);
                return -1;
            }
        }

        public static Bitmap ToBitmap(Surface s)
        {
            var bmp = new Bitmap(s.w, s.h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            var rect = new Rectangle(0, 0, s.w, s.h);
            var data = bmp.LockBits(rect, ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try
            {
                int bytes = Math.Abs(data.Stride) * s.h;
                byte[] buf = new byte[bytes];
                if (s.bpp == 32)
                {
                    int stride = data.Stride;
                    for (int y = 0; y < s.h; y++)
                    {
                        int row = y * stride;
                        int src = y * s.w;
                        for (int x = 0; x < s.w; x++)
                        {
                            uint p = s.pixels32[src + x];
                            int o = row + x * 4;
                            buf[o + 0] = (byte)(p & 0xff);
                            buf[o + 1] = (byte)((p >> 8) & 0xff);
                            buf[o + 2] = (byte)((p >> 16) & 0xff);
                            buf[o + 3] = 0xff;
                        }
                    }
                }
                else
                {
                    int stride = data.Stride;
                    for (int y = 0; y < s.h; y++)
                    {
                        int row = y * stride;
                        for (int x = 0; x < s.w; x++)
                        {
                            byte v = s.pixels8[y * s.w + x];
                            int o = row + x * 4;
                            buf[o + 0] = v; buf[o + 1] = v; buf[o + 2] = v; buf[o + 3] = 0xff;
                        }
                    }
                }
                Marshal.Copy(buf, 0, data.Scan0, bytes);
            }
            finally { bmp.UnlockBits(data); }
            return bmp;
        }

        public static Surface FromBitmap(Bitmap bmp)
        {
            var dst = new Surface(bmp.Width, bmp.Height, 32);
            var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try
            {
                byte[] row = new byte[bmp.Width * 4];
                for (int y = 0; y < bmp.Height; y++)
                {
                    Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, row.Length);
                    for (int x = 0; x < bmp.Width; x++)
                    {
                        uint b = row[x * 4 + 0], g = row[x * 4 + 1], r = row[x * 4 + 2], a = row[x * 4 + 3];
                        dst.pixels32[y * bmp.Width + x] = a << 24 | r << 16 | g << 8 | b;
                    }
                }
            }
            finally { bmp.UnlockBits(data); }
            return dst;
        }

        // ---- window / video ------------------------------------------------
        public static int Init(int flags) { return 0; }
        public static int InitSubSystem(int flags) { return 0; }
        public static void Quit() { }
        public static Surface SetVideoMode(int width, int height, int bpp, int flags) { return null; }
        public static void UpdateRect(Surface screen, int x, int y, int w, int h) { 
        	if (SDLWindow.Current != null)
        		SDLWindow.Current.Present(screen);
        }
        public static void UpdateRects(Surface screen, int numrects, Rect[] rects) { 
        	if (SDLWindow.Current != null)
        		SDLWindow.Current.Present(screen);
        }
        public static void WM_SetCaption(string title, string icon) { 
        	if (SDLWindow.Current != null)
        		SDLWindow.Current.SetTitle(title);
        }
        public static void ShowCursor(bool show) { }
        public static void WarpMouse(int x, int y) { }
        public static int GetMouseState(out int x, out int y)
        {
            var window = SDLWindow.Current;
            x = window != null ? window.MouseX : 0;
            y = window != null ? window.MouseY : 0;
            return 0;
        }
        public static int EnableUNICODE(int enable) { return 0; }
        public static int EnableKeyRepeat(int delay, int interval) { return 0; }
        public static int PumpEvents() { return 0; }

        // ---- timer stubs ---------------------------------------------------
        public static int AddTimer(int interval, Action<object> callback, object param) { return 0; }
        public static bool RemoveTimer(int id) { return false; }

        // ---- event queue ---------------------------------------------------
        static readonly Queue<Event> events = new Queue<Event>();
        static readonly object event_lock = new object();
        static readonly AutoResetEvent event_ready = new AutoResetEvent(false);

        public static void PushEvent(Event e)
        {
            lock (event_lock) { events.Enqueue(e); }
            event_ready.Set();
        }

        public static bool PollEvent(out Event e)
        {
            lock (event_lock)
            {
                if (events.Count > 0) { e = events.Dequeue(); return true; }
            }
            e = default(Event);
            return false;
        }

        public static bool WaitEvent(out Event e)
        {
            while (true)
            {
                lock (event_lock)
                {
                    if (events.Count > 0) { e = events.Dequeue(); return true; }
                }
                event_ready.WaitOne(50);
            }
        }

        public static int PeepEvents(Event[] evs, int numevents, int action, int minType, int maxType)
        {
            lock (event_lock)
            {
                int n = 0;
                while (n < numevents && events.Count > 0)
                {
                    Event peek = events.Peek();
                    if (peek.type < minType || peek.type > maxType) break;
                    evs[n++] = events.Dequeue();
                    if (action == SDL_PEEKEVENT) { events.Enqueue(peek); break; }
                }
                if (action == SDL_PEEKEVENT)
                {
                    // restore queue contents for peeking
                }
                return n;
            }
        }
    }

    public struct Keysym
    {
        public int scancode;
        public int sym;
        public int mod;
        public int unicode;
    }

    public struct KeyboardEvent
    {
        public int type;
        public int which;
        public int state;
        public Keysym keysym;
    }

    public struct MouseButtonEvent
    {
        public int type;
        public int which;
        public int button;
        public int state;
        public int x, y;
    }

    public struct MouseMotionEvent
    {
        public int type;
        public int which;
        public int state;
        public int x, y;
        public int xrel, yrel;
    }

    public struct QuitEvent
    {
        public int type;
    }

    public struct Event
    {
        public int type;
        public KeyboardEvent key;
        public MouseButtonEvent button;
        public MouseMotionEvent motion;
        public QuitEvent quit;
        public int user_code;
    }

    public static class KMOD
    {
        public const int NONE = 0x0000;
        public const int LSHIFT = 0x0001;
        public const int RSHIFT = 0x0002;
        public const int LCTRL = 0x0040;
        public const int RCTRL = 0x0080;
        public const int LALT = 0x0100;
        public const int RALT = 0x0200;
        public const int LMETA = 0x0400;
        public const int RMETA = 0x0800;
        public const int NUM = 0x1000;
        public const int CAPS = 0x2000;
        public const int MODE = 0x4000;
        public const int RESERVED = 0x8000;
        public const int CTRL = LCTRL | RCTRL;
        public const int SHIFT = LSHIFT | RSHIFT;
        public const int ALT = LALT | RALT;
        public const int META = LMETA | RMETA;
    }

    public static class SDLK
    {
        public const int UNKNOWN = 0;
        public const int FIRST = 0;
        public const int BACKSPACE = 8;
        public const int TAB = 9;
        public const int CLEAR = 12;
        public const int RETURN = 13;
        public const int PAUSE = 19;
        public const int ESCAPE = 27;
        public const int SPACE = 32;
        public const int EXCLAIM = 33;
        public const int QUOTEDBL = 34;
        public const int HASH = 35;
        public const int DOLLAR = 36;
        public const int AMPERSAND = 38;
        public const int QUOTE = 39;
        public const int LEFTPAREN = 40;
        public const int RIGHTPAREN = 41;
        public const int ASTERISK = 42;
        public const int PLUS = 43;
        public const int COMMA = 44;
        public const int MINUS = 45;
        public const int PERIOD = 46;
        public const int SLASH = 47;
        public const int _0 = 48, _1 = 49, _2 = 50, _3 = 51, _4 = 52, _5 = 53, _6 = 54, _7 = 55, _8 = 56, _9 = 57;
        public const int COLON = 58;
        public const int SEMICOLON = 59;
        public const int LESS = 60;
        public const int EQUALS = 61;
        public const int GREATER = 62;
        public const int QUESTION = 63;
        public const int AT = 64;
        public const int LEFTBRACKET = 91;
        public const int BACKSLASH = 92;
        public const int RIGHTBRACKET = 93;
        public const int CARET = 94;
        public const int UNDERSCORE = 95;
        public const int BACKQUOTE = 96;
        public const int a = 97, b = 98, c = 99, d = 100, e = 101, f = 102, g = 103,
                         h = 104, i = 105, j = 106, k = 107, l = 108, m = 109, n = 110,
                         o = 111, p = 112, q = 113, r = 114, s = 115, t = 116, u = 117,
                         v = 118, w = 119, x = 120, y = 121, z = 122;
        public const int DELETE = 127;
        public const int KP0 = 256, KP1 = 257, KP2 = 258, KP3 = 259, KP4 = 260,
                         KP5 = 261, KP6 = 262, KP7 = 263, KP8 = 264, KP9 = 265;
        public const int KP_PERIOD = 266;
        public const int KP_DIVIDE = 267;
        public const int KP_MULTIPLY = 268;
        public const int KP_MINUS = 269;
        public const int KP_PLUS = 270;
        public const int KP_ENTER = 271;
        public const int KP_EQUALS = 272;
        public const int UP = 273;
        public const int DOWN = 274;
        public const int RIGHT = 275;
        public const int LEFT = 276;
        public const int INSERT = 277;
        public const int HOME = 278;
        public const int END = 279;
        public const int PAGEUP = 280;
        public const int PAGEDOWN = 281;
        public const int F1 = 282, F2 = 283, F3 = 284, F4 = 285, F5 = 286, F6 = 287,
                         F7 = 288, F8 = 289, F9 = 290, F10 = 291, F11 = 292, F12 = 293,
                         F13 = 294, F14 = 295, F15 = 296;
        public const int NUMLOCK = 300;
        public const int CAPSLOCK = 301;
        public const int SCROLLOCK = 302;
        public const int RSHIFT = 303;
        public const int LSHIFT = 304;
        public const int RCTRL = 305;
        public const int LCTRL = 306;
        public const int RALT = 307;
        public const int LALT = 308;
        public const int RMETA = 309;
        public const int LMETA = 310;
        public const int LSUPER = 311;
        public const int RSUPER = 312;
        public const int MODE = 313;
        public const int COMPOSE = 314;
        public const int HELP = 315;
        public const int PRINT = 316;
        public const int SYSREQ = 317;
        public const int BREAK = 318;
        public const int MENU = 319;
        public const int POWER = 320;
        public const int EURO = 321;
        public const int UNDO = 322;
        public const int LAST = 323;
    }
}
