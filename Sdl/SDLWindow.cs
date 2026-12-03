using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Diagnostics;

namespace ONScripter
{
    /// <summary>
    /// WinForms replacement for the SDL video surface.  The engine runs on a
    /// worker thread and calls Present(); the window repaints on the UI thread.
    /// Keyboard/mouse input is translated into SDL events and queued for the
    /// engine's event loop.
    /// </summary>
    public sealed class SDLWindow : Form
    {
        public static SDLWindow Current;

        readonly object front_lock = new object();
        Bitmap front_bitmap;
        int mouse_x, mouse_y;
        int pending_unicode;
        bool quitting;

        public int MouseX { get { return mouse_x; } }
        public int MouseY { get { return mouse_y; } }
        public bool Quitting { get { return quitting; } }

        public SDLWindow(string title, int w, int h)
        {
            Current = this;
            Text = title;
            ClientSize = new Size(w, h);
            MinimumSize = new Size(160, 120);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.Black;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            try
            {
                if (File.Exists("ons-en.ico")) Icon = new Icon("ons-en.ico");
            }
            catch { }
        }

        public void SetTitle(string title)
        {
            if (InvokeRequired) BeginInvoke((Action)(() => { if (!IsDisposed) Text = title; }));
            else Text = title;
        }

        /// <summary>Called by the engine thread whenever a frame is ready.</summary>
        public void Present(Surface surface)
        {
            if (surface == null || surface.bpp != 32) return;
            Bitmap bmp;
            lock (front_lock) { bmp = front_bitmap; }
            if (bmp == null || bmp.Width != surface.w || bmp.Height != surface.h)
            {
                bmp = new Bitmap(surface.w, surface.h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                lock (front_lock) { front_bitmap = bmp; }
            }

            var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try
            {
                byte[] row = new byte[surface.w * 4];
                for (int y = 0; y < surface.h; y++)
                {
                    int off = y * surface.w;
                    for (int x = 0; x < surface.w; x++)
                    {
                        uint p = surface.pixels32[off + x];
                        row[x * 4 + 0] = (byte)(p & 0xff);
                        row[x * 4 + 1] = (byte)((p >> 8) & 0xff);
                        row[x * 4 + 2] = (byte)((p >> 16) & 0xff);
                        row[x * 4 + 3] = 0xff;
                    }
                    System.Runtime.InteropServices.Marshal.Copy(row, 0, data.Scan0 + y * data.Stride, row.Length);
                }
            }
            finally { bmp.UnlockBits(data); }

            if (IsDisposed) return;
            if (InvokeRequired) BeginInvoke((Action)Invalidate);
            else Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            lock (front_lock)
            {
                if (front_bitmap != null)
                {
                    int cw = ClientSize.Width, ch = ClientSize.Height;
                    float scale = Math.Min((float)cw / front_bitmap.Width, (float)ch / front_bitmap.Height);
                    int dw = (int)(front_bitmap.Width * scale);
                    int dh = (int)(front_bitmap.Height * scale);
                    int dx = (cw - dw) / 2;
                    int dy = (ch - dh) / 2;
                    e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                    e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
                    e.Graphics.Clear(Color.Black);
                    e.Graphics.DrawImage(front_bitmap, new Rectangle(dx, dy, dw, dh));
                    return;
                }
            }
            base.OnPaint(e);
        }

        // ---- input translation -------------------------------------------
        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Up: case Keys.Down: case Keys.Left: case Keys.Right:
                case Keys.Tab: case Keys.Return: case Keys.Escape:
                    return true;
            }
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            PushKey(e, true);
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            PushKey(e, false);
            base.OnKeyUp(e);
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            pending_unicode = e.KeyChar;
            base.OnKeyPress(e);
        }

        void PushKey(KeyEventArgs e, bool down)
        {
            int sym = KeyMap.ToSDLKey(e.KeyCode);
            int mod = KeyMap.Modifiers();
            int uni = 0;
            if (down)
            {
                if (pending_unicode != 0)
                {
                    uni = pending_unicode;
                    pending_unicode = 0;
                }
                else
                {
                    uni = KeyMap.ToUnicode(e.KeyCode, e.Shift);
                }
            }
            var ev = new Event
            {
                type = down ? SDL.SDL_KEYDOWN : SDL.SDL_KEYUP,
                key = new KeyboardEvent
                {
                    type = down ? SDL.SDL_KEYDOWN : SDL.SDL_KEYUP,
                    which = 0,
                    state = down ? 1 : 0,
                    keysym = new Keysym { scancode = sym, sym = sym, mod = mod, unicode = uni }
                }
            };
            SDL.PushEvent(ev);
            e.Handled = true;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            mouse_x = e.X; mouse_y = e.Y;
            PushMouseButton(ToSDLButton(e.Button), true, e.X, e.Y);
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            mouse_x = e.X; mouse_y = e.Y;
            PushMouseButton(ToSDLButton(e.Button), false, e.X, e.Y);
            base.OnMouseUp(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int x = Math.Max(0, Math.Min(e.X, ClientSize.Width));
            int y = Math.Max(0, Math.Min(e.Y, ClientSize.Height));
            SDL.PushEvent(new Event
            {
                type = SDL.SDL_MOUSEMOTION,
                motion = new MouseMotionEvent
                {
                    type = SDL.SDL_MOUSEMOTION,
                    which = 0,
                    state = 0,
                    x = x, y = y,
                    xrel = x - mouse_x,
                    yrel = y - mouse_y
                }
            });
            mouse_x = x; mouse_y = y;
            base.OnMouseMove(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int btn = e.Delta > 0 ? SDL.SDL_BUTTON_WHEELUP : SDL.SDL_BUTTON_WHEELDOWN;
            PushMouseButton(btn, true, e.X, e.Y);
            PushMouseButton(btn, false, e.X, e.Y);
            base.OnMouseWheel(e);
        }

        void PushMouseButton(int button, bool down, int x, int y)
        {
            SDL.PushEvent(new Event
            {
                type = down ? SDL.SDL_MOUSEBUTTONDOWN : SDL.SDL_MOUSEBUTTONUP,
                button = new MouseButtonEvent
                {
                    type = down ? SDL.SDL_MOUSEBUTTONDOWN : SDL.SDL_MOUSEBUTTONUP,
                    which = 0,
                    button = button,
                    state = down ? 1 : 0,
                    x = x, y = y
                }
            });
        }

        static int ToSDLButton(MouseButtons b)
        {
            switch (b)
            {
                case MouseButtons.Left: return SDL.SDL_BUTTON_LEFT;
                case MouseButtons.Right: return SDL.SDL_BUTTON_RIGHT;
                case MouseButtons.Middle: return SDL.SDL_BUTTON_MIDDLE;
            }
            return 0;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
        	Debug.WriteLine("OnFormClosing");
            quitting = true;
            SDL.PushEvent(new Event { type = SDL.SDL_QUIT, quit = new QuitEvent { type = SDL.SDL_QUIT } });
            base.OnFormClosing(e);
        }
    }

    public static class KeyMap
    {
        public static int Modifiers()
        {
            int mod = 0;
            var m = Control.ModifierKeys;
            if ((m & Keys.Shift) != 0) mod |= KMOD.SHIFT;
            if ((m & Keys.Control) != 0) mod |= KMOD.CTRL;
            if ((m & Keys.Alt) != 0) mod |= KMOD.ALT;
            return mod;
        }

        public static int ToSDLKey(Keys k)
        {
            switch (k)
            {
                case Keys.Back: return SDLK.BACKSPACE;
                case Keys.Tab: return SDLK.TAB;
                case Keys.Enter: return SDLK.RETURN;
                case Keys.Escape: return SDLK.ESCAPE;
                case Keys.Space: return SDLK.SPACE;
                case Keys.Delete: return SDLK.DELETE;
                case Keys.Insert: return SDLK.INSERT;
                case Keys.Home: return SDLK.HOME;
                case Keys.End: return SDLK.END;
                case Keys.PageUp: return SDLK.PAGEUP;
                case Keys.PageDown: return SDLK.PAGEDOWN;
                case Keys.Left: return SDLK.LEFT;
                case Keys.Right: return SDLK.RIGHT;
                case Keys.Up: return SDLK.UP;
                case Keys.Down: return SDLK.DOWN;
                case Keys.Pause: return SDLK.PAUSE;
                case Keys.PrintScreen: return SDLK.PRINT;
                case Keys.LShiftKey: return SDLK.LSHIFT;
                case Keys.RShiftKey: return SDLK.RSHIFT;
                case Keys.LControlKey: return SDLK.LCTRL;
                case Keys.RControlKey: return SDLK.RCTRL;
                case Keys.LMenu: return SDLK.LALT;
                case Keys.RMenu: return SDLK.RALT;
                case Keys.CapsLock: return SDLK.CAPSLOCK;
                case Keys.NumLock: return SDLK.NUMLOCK;
                case Keys.Scroll: return SDLK.SCROLLOCK;
            }
            if (k >= Keys.A && k <= Keys.Z) return SDLK.a + (k - Keys.A);
            if (k >= Keys.D0 && k <= Keys.D9) return SDLK._0 + (k - Keys.D0);
            if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return SDLK.KP0 + (k - Keys.NumPad0);
            if (k >= Keys.F1 && k <= Keys.F12) return SDLK.F1 + (k - Keys.F1);
            switch (k)
            {
                case Keys.OemMinus: return SDLK.MINUS;
                case Keys.Oemplus: return SDLK.EQUALS;
                case Keys.OemOpenBrackets: return SDLK.LEFTBRACKET;
                case Keys.OemCloseBrackets: return SDLK.RIGHTBRACKET;
                case Keys.OemBackslash: return SDLK.BACKSLASH;
                case Keys.OemSemicolon: return SDLK.SEMICOLON;
                case Keys.OemQuotes: return SDLK.QUOTE;
                case Keys.Oemcomma: return SDLK.COMMA;
                case Keys.OemPeriod: return SDLK.PERIOD;
                case Keys.OemQuestion: return SDLK.SLASH;
                case Keys.Oemtilde: return SDLK.BACKQUOTE;
            }
            return SDLK.UNKNOWN;
        }

        public static int ToUnicode(Keys k, bool shift)
        {
            if (k >= Keys.A && k <= Keys.Z) return shift ? 'A' + (k - Keys.A) : 'a' + (k - Keys.A);
            if (k >= Keys.D0 && k <= Keys.D9)
            {
                if (shift)
                {
                    string s = ")!@#$%^&*(";
                    return s[k - Keys.D0];
                }
                return '0' + (k - Keys.D0);
            }
            switch (k)
            {
                case Keys.Space: return ' ';
                case Keys.Enter: return '\r';
                case Keys.Tab: return '\t';
                case Keys.OemMinus: return shift ? '_' : '-';
                case Keys.Oemplus: return shift ? '+' : '=';
                case Keys.Oemcomma: return shift ? '<' : ',';
                case Keys.OemPeriod: return shift ? '>' : '.';
                case Keys.OemQuestion: return shift ? '?' : '/';
                case Keys.OemSemicolon: return shift ? ':' : ';';
                case Keys.OemQuotes: return shift ? '"' : '\'';
                case Keys.OemOpenBrackets: return shift ? '{' : '[';
                case Keys.OemCloseBrackets: return shift ? '}' : ']';
                case Keys.OemBackslash: return shift ? '|' : '\\';
                case Keys.Oemtilde: return shift ? '~' : '`';
            }
            return 0;
        }
    }
}
