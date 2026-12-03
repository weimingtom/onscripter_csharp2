using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;

namespace ONScripter
{
    /// <summary>Port of ONScripterLabel — the main engine.</summary>
    public partial class ONScripterLabel : ScriptParser
    {
        public const int MAX_SPRITE_NUM = 1000;
        public const int MAX_SPRITE2_NUM = 256;
        public const int MAX_PARAM_NUM = 100;
        public const int DEFAULT_VOLUME = 100;
        public const int ONS_MIX_CHANNELS = 50;

        public const int PNG_MASK_AUTODETECT = 0;
        public const int PNG_MASK_USE_ALPHA = 1;
        public const int PNG_MASK_USE_NSCRIPTER = 2;

        public const int REFRESH_NONE_MODE = 0;
        public const int REFRESH_NORMAL_MODE = 1;
        public const int REFRESH_SAYA_MODE = 2;
        public const int REFRESH_WINDOW_MODE = 4;
        public const int REFRESH_TEXT_MODE = 8;
        public const int REFRESH_CURSOR_MODE = 16;

        public const int EFFECT_DST_GIVEN = 0;
        public const int EFFECT_DST_GENERATE = 1;

        public const int ALPHA_BLEND_CONST = 1;
        public const int ALPHA_BLEND_MULTIPLE = 2;
        public const int ALPHA_BLEND_FADE_MASK = 3;
        public const int ALPHA_BLEND_CROSSFADE_MASK = 4;

        const int DISPLAY_MODE_NORMAL = 0;
        const int DISPLAY_MODE_TEXT = 1;
        const int DISPLAY_MODE_UPDATED = 2;

        const int IDLE_EVENT_MODE = 0;
        const int WAIT_RCLICK_MODE = 1;
        const int WAIT_BUTTON_MODE = 2;
        const int WAIT_INPUT_MODE = 4;
        const int WAIT_TEXTOUT_MODE = 8;
        const int WAIT_SLEEP_MODE = 16;
        const int WAIT_TIMER_MODE = 32;
        const int WAIT_TEXTBTN_MODE = 64;
        const int WAIT_VOICE_MODE = 128;
        const int WAIT_TEXT_MODE = 256;
        const int WAIT_NO_ANIM_MODE = 512;

        const int SKIP_NONE = 0;
        const int SKIP_NORMAL = 1;
        const int SKIP_TO_EOP = 2;
        const int SKIP_TO_WAIT = 4;
        const int SKIP_TO_EOL = 8;

        const int TRAP_NONE = 0;
        const int TRAP_LEFT_CLICK = 1;
        const int TRAP_RIGHT_CLICK = 2;
        const int TRAP_NEXT_SELECT = 4;
        const int TRAP_STOP = 8;

        const int CURSOR_WAIT_NO = 0;
        const int CURSOR_NEWPAGE_NO = 1;

        // ---- window / screens ---------------------------------------------
        public Surface accumulation_surface;
        public Surface backup_surface;
        public Surface screen_surface;
        public Surface effect_dst_surface;
        public Surface effect_src_surface;
        public Surface effect_tmp_surface;
        public Surface screenshot_surface;
        public Surface image_surface;

        public int png_mask_type = PNG_MASK_AUTODETECT;

        // ---- images --------------------------------------------------------
        public AnimationInfo bg_info = new AnimationInfo();
        public AnimationInfo[] tachi_info = new AnimationInfo[3];
        public AnimationInfo[] sprite_info = new AnimationInfo[MAX_SPRITE_NUM];
        public AnimationInfo[] sprite2_info = new AnimationInfo[MAX_SPRITE2_NUM];
        public bool all_sprite_hide_flag;
        public bool all_sprite2_hide_flag;
        public int[] human_order = { 1, 2, 0 };
        public AnimationInfo btndef_info = new AnimationInfo();
        public AnimationInfo text_info = new AnimationInfo();
        public AnimationInfo sentence_font_info = new AnimationInfo();
        public AnimationInfo cursor_info_0 = new AnimationInfo();
        public AnimationInfo cursor_info_1 = new AnimationInfo();
        public AnimationInfo[] bar_info = new AnimationInfo[MAX_PARAM_NUM];
        public AnimationInfo[] prnum_info = new AnimationInfo[MAX_PARAM_NUM];

        public DirtyRect dirty_rect = new DirtyRect();
        public DirtyRect dirty_rect_tmp = new DirtyRect();

        // ---- text state ----------------------------------------------------
        public string font_file = "default.ttf";
        public int refresh_window_text_mode = 0;
        public bool text_on_flag = true;
        public bool draw_cursor_flag = true;
        public int erase_text_window_mode = 0;
        public int indent_offset = 0;
        public int textgosub_clickstr_state;
        public int line_enter_status;
        public int page_enter_status;
        public bool new_line_skip_flag;
        public bool last_was_text;

        protected override void onNewlineToken()
        {
            if (last_was_text)
            {
                sentence_font.newLine();
                last_was_text = false;
                flush(REFRESH_NORMAL_MODE | REFRESH_WINDOW_MODE | REFRESH_TEXT_MODE, null);
            }
        }

        public int text_speed_no = 1;
        public long internal_timer;
        public bool automode_flag;
        public long automode_time;
        public bool saveon_flag;
        public bool internal_saveon_flag;

        // ---- event state ---------------------------------------------------
        public bool key_pressed_flag;
        public int shift_pressed_status, ctrl_pressed_status;
        public bool bgmdownmode_flag;
        public bool skip_past_newline;
        public int variable_edit_mode;
        public int variable_edit_index, variable_edit_num, variable_edit_sign;
        public int event_mode;
        public int display_mode;
        public bool did_leavetext;
        public int trap_mode;
        public string trap_dest;
        public int last_keypress = -1;
        public int current_over_button;
        public bool current_button_valid;
        public bool system_menu_enter_flag;
        public int system_menu_mode;
        public bool quit_flag;
        public string screenshot_path;

        // ---- options -------------------------------------------------------
        public bool cdaudio_flag;
        public string default_font, registry_file, dll_file;
        public string getret_str;
        public int getret_int;
        public bool enable_wheeldown_advance_flag;
        public bool disable_rescale_flag;
        public bool edit_flag;
        public string key_exe_file;
        public bool scaled_flag;
        public bool fullscreen_mode;
        public bool window_mode;
        public int fileversion;
        public bool current_user_appdata;
        public bool use_app_icons;
        public string wm_title_string = "ONScripter-EN";
        public string wm_icon_string = "On-en.ico";

        public bool btntime2_flag;
        public long btntime_value, btnwait_time;
        public bool btndown_flag, transbtn_flag;

        // ---- control flags -------------------------------------------------
        public bool getzxc_flag, gettab_flag, getpageup_flag, getpagedown_flag;
        public bool getinsert_flag, getfunction_flag, getenter_flag, getcursor_flag;
        public bool spclclk_flag, getmclick_flag, getskipoff_flag, getmouseover_flag;
        public int getmouseover_min, getmouseover_max;
        public bool btnarea_flag;
        public int btnarea_pos;
        public bool is_exbtn_enabled;

        public uchar3[] monocro_color_lut = new uchar3[256];
        public uchar3 monocro_color;
        public bool monocro_flag;
        public int nega_mode;

        public int png_mask = 0;
        public int sprite_no;
        public int textwindow_visible = 1;

        public ONScripterLabel()
        {
            for (int i = 0; i < 3; i++) tachi_info[i] = new AnimationInfo();
            for (int i = 0; i < MAX_SPRITE_NUM; i++) sprite_info[i] = new AnimationInfo();
            for (int i = 0; i < MAX_SPRITE2_NUM; i++) sprite2_info[i] = new AnimationInfo();
            for (int i = 0; i < MAX_PARAM_NUM; i++) { bar_info[i] = null; prnum_info[i] = null; }

            script_h.setOns(this);
            script_h.cBR = null;
            registerOnsCommands();
        }

        public void setEnglishPreferred() { script_h.preferred_script = ScriptHandler.LATIN_SCRIPT; }
        public void setJapanesePreferred() { script_h.preferred_script = ScriptHandler.JAPANESE_SCRIPT; }
        public void setEnglishMenu() { script_h.system_menu_script = ScriptHandler.LATIN_SCRIPT; }
        public void setJapaneseMenu() { script_h.system_menu_script = ScriptHandler.JAPANESE_SCRIPT; }
        public void enableCDAudio() { cdaudio_flag = true; }
        public void setCDNumber(int n) { }
        public void setFontFile(string f) { default_font = f; }
        public void setRegistryFile(string f) { registry_file = f; }
        public void setDLLFile(string f) { dll_file = f; }
        public void setFileVersion(string v) {
			int x = 0;        	
			if (int.TryParse(v, out x)) {
				fileversion = x;
			}
        }
        public void setFullscreenMode() { fullscreen_mode = true; window_mode = false; }
        public void setWindowMode() { fullscreen_mode = false; window_mode = true; }
        public void setUserAppData() { current_user_appdata = true; }
        public void setUseAppIcons() { use_app_icons = true; }
        public void setIgnoreTextgosubNewline() { script_h.ignore_textgosub_newline = true; }
        public void setSkipPastNewline() { skip_past_newline = true; }
        public void setPreferredWidth(string widthstr) {
			int w;        	
        	if (int.TryParse(widthstr, out w)) { 
        		preferred_width = w;
        	}
        }
        public void enableButtonShortCut() { force_button_shortcut_flag = true; }
        public void enableWheelDownAdvance() { enable_wheeldown_advance_flag = true; }
        public void disableCpuGfx() { }
        public void disableRescale() { disable_rescale_flag = true; }
        public void enableEdit() { edit_flag = true; }
        public void setKeyEXE(string path) { key_exe_file = path; }
        public void setScaled() { scaled_flag = true; }
        public void setGameIdentifier(string id) { cmdline_game_id = id; }
        public void setMaskType(int t) { png_mask_type = t; }

        // ---- init ----------------------------------------------------------
        public int init()
        {
            if (open() != 0) return -1;
            return initSurfaces();
        }

        public void createWindow()
        {
            if (SDLWindow.Current != null && !SDLWindow.Current.IsDisposed) return;
            try
            {
                SDLWindow.Current = new SDLWindow(wm_title_string, screen_width, screen_height);
                SDLWindow.Current.Show();
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("Failed to create window: " + e.Message);
            }
        }

        public int initSurfaces()
        {
            createWindow();

            accumulation_surface = AnimationInfo.allocSurface(screen_width, screen_height);
            backup_surface = AnimationInfo.allocSurface(screen_width, screen_height);
            screen_surface = AnimationInfo.allocSurface(screen_width, screen_height);
            effect_dst_surface = AnimationInfo.allocSurface(screen_width, screen_height);
            effect_src_surface = AnimationInfo.allocSurface(screen_width, screen_height);
            effect_tmp_surface = AnimationInfo.allocSurface(screen_width, screen_height);
            image_surface = AnimationInfo.allocSurface(screen_width, screen_height);

            dirty_rect.setDimension(screen_width, screen_height);
            dirty_rect_tmp.setDimension(screen_width, screen_height);

            text_info.allocImage(screen_width, screen_height);
            text_info.fill(0, 0, 0, 0);
            text_info.num_of_cells = 1;

            // default text layout
            sentence_font.font_size_xy[0] = 26;
            sentence_font.font_size_xy[1] = 26;
            sentence_font.top_xy[0] = 0;
            sentence_font.top_xy[1] = 0;
            sentence_font.num_xy[0] = Math.Max(1, screen_width / 26);
            sentence_font.num_xy[1] = Math.Max(1, screen_height / 28);
            sentence_font.pitch_xy[0] = 26;
            sentence_font.pitch_xy[1] = 28;
            sentence_font.window_color = new uchar3(0, 0, 0);
            sentence_font.color = new uchar3(0xff, 0xff, 0xff);
            sentence_font.is_shadow = true;
            sentence_font.clear();

            if (!string.IsNullOrEmpty(default_env_font)) font_file = default_env_font;
            if (!string.IsNullOrEmpty(default_font)) font_file = default_font;
            // resolve relative to the archive paths (as the C++ original does)
            if (!File.Exists(font_file))
            {
                for (int i = 0; i < archive_path.get_num_paths(); i++)
                {
                    string candidate = archive_path.get_path(i) + font_file;
                    if (File.Exists(candidate)) { font_file = candidate; break; }
                }
            }

            bg_info.num_of_cells = 1;
            bg_info.trans_mode = AnimationInfo.TRANS_COPY;
            bg_info.file_name = "black";
            createBackground();

            // start label
            try
            {
                var start = script_h.lookupLabel("start");
                script_h.setCurrent(start.start_address);
            }
            catch
            {
                script_h.setCurrent(0);
            }

            refreshSurface(accumulation_surface, null, REFRESH_NORMAL_MODE | REFRESH_WINDOW_MODE | REFRESH_TEXT_MODE);
            flush(REFRESH_NORMAL_MODE, null);
            return 0;
        }

        public void createBackground()
        {
            bg_info.num_of_cells = 1;
            bg_info.trans_mode = AnimationInfo.TRANS_COPY;
            bg_info.pos = new Rect(0, 0, 0, 0);
            bg_info.allocImage(screen_width, screen_height);

            if (bg_info.file_name == "white") bg_info.fill(0xff, 0xff, 0xff, 0xff);
            else if (bg_info.file_name == "black") bg_info.fill(0, 0, 0, 0xff);
            else if (bg_info.file_name != null && bg_info.file_name.StartsWith("#"))
            {
                var c = new uchar3();
                readColor(out c, bg_info.file_name);
                bg_info.fill(c.r, c.g, c.b, 0xff);
            }
            else bg_info.fill(0, 0, 0, 0xff);
        }

        // ---- main loop -----------------------------------------------------
        public void executeLabel()
        {
            script_h.readToken();
            while (!quit_flag)
            {
                int ret;
                try
                {
                    ret = parseLine();
                }
                catch (OnsError)
                {
                    break;
                }

                if (ret == RET_NOMATCH)
                {
                    if (script_h.isText())
                    {
                        try { textCommand(); }
                        catch (OnsError) { break; }
                    }
                    else
                    {
                        // Unknown command: report and skip the line so the game can continue.
                        string cmd = script_h.getStringBuffer();
                        Console.Error.WriteLine("Unsupported command: " + cmd);
                        int next = script_h.getNext();
                        script_h.setCurrent(next);
                        script_h.skipLine();
                    }
                }
                else if (ret == RET_SKIP_LINE)
                {
                    script_h.skipLine();
                }

                int next_pos = script_h.getNext();
                if (next_pos >= script_h.script_buffer_length)
                {
                    // end of script
                    break;
                }
                if (script_h.current_script == next_pos && ret == RET_CONTINUE)
                {
                    // avoid infinite loops on empty lines
                }
                script_h.readToken();
            }
        }

        public void runEventLoop() { executeLabel(); }

        public void resetSub() { reset(); }
        public void resetFlags() { resetDefineFlags(); }
        public void resetFlagsSub() { resetDefineFlags(); }

        public bool doErrorBox(string title, string errstr, bool is_simple = false, bool is_warning = false)
        {
            Console.Error.WriteLine("[" + title + "] " + errstr + "");
            try
            {
                if (SDLWindow.Current != null && SDLWindow.Current.IsHandleCreated)
                {
                    var result = MessageBox.Show(SDLWindow.Current, errstr, title, MessageBoxButtons.OK);
                }
            }
            catch { }
            return false;
        }

        // ---- composition ---------------------------------------------------
        public void refreshSurface(Surface surface, Rect? clip_src, int refresh_mode)
        {
            if (refresh_mode == REFRESH_NONE_MODE) return;
            Rect clip = new Rect(0, 0, surface.w, surface.h);
            if (clip_src.HasValue)
            {
                var c = clip_src.Value;
                if (AnimationInfo.doClipping(ref clip, c) != 0) return;
            }

            bg_info.blendOnSurface(surface, 0, 0, clip);

            for (int i = 0; i < 3; i++)
            {
                if (human_order[2 - i] >= 0 && tachi_info[human_order[2 - i]].image_surface != null)
                    drawTaggedSurface(surface, tachi_info[human_order[2 - i]], clip);
            }

            for (int i = MAX_SPRITE2_NUM - 1; i >= 0; i--)
                if (sprite2_info[i].image_surface != null && sprite2_info[i].visible)
                    drawTaggedSurface(surface, sprite2_info[i], clip);

            for (int i = MAX_SPRITE_NUM - 1; i > z_order; i--)
                if (sprite_info[i].image_surface != null && sprite_info[i].visible)
                    drawTaggedSurface(surface, sprite_info[i], clip);
            for (int i = z_order; i >= 0; i--)
                if (sprite_info[i].image_surface != null && sprite_info[i].visible)
                    drawTaggedSurface(surface, sprite_info[i], clip);

            if ((refresh_mode & REFRESH_WINDOW_MODE) != 0) displayTextWindow(surface, clip);
            if ((refresh_mode & REFRESH_TEXT_MODE) != 0 && text_info.image_surface != null)
                text_info.blendOnSurface(surface, 0, 0, clip, 256);
        }

        public void drawTaggedSurface(Surface dst_surface, AnimationInfo anim, Rect clip)
        {
            if (anim.image_surface == null) return;
            if (anim.affine_flag) anim.blendOnSurface2(dst_surface, anim.pos.x, anim.pos.y, clip, anim.trans);
            else anim.blendOnSurface(dst_surface, anim.pos.x, anim.pos.y, clip, anim.trans);
        }

        public void displayTextWindow(Surface surface, Rect clip)
        {
            if (!text_on_flag || textwindow_visible == 0) return;
            if (erase_text_window_mode == 0) return;
            // simple window background
            Rect r = new Rect(sentence_font.top_xy[0], sentence_font.top_xy[1],
                              sentence_font.pitch_xy[0] * sentence_font.num_xy[0],
                              sentence_font.pitch_xy[1] * sentence_font.num_xy[1]);
            if (AnimationInfo.doClipping(ref r, clip) != 0) return;
            uint color = 0x80000000u | (uint)(sentence_font.window_color.b << 16 | sentence_font.window_color.g << 8 | sentence_font.window_color.r);
            SDL.FillRect(surface, r, color);
        }

        public void flush(int refresh_mode, Rect? rect = null, bool clear_dirty_flag = true, bool direct_flag = false)
        {
            if (accumulation_surface == null) return;
            refreshSurface(accumulation_surface, rect, refresh_mode);
            SDL.UpdateRect(accumulation_surface, 0, 0, screen_width, screen_height);
            if (screenshot_path != null)
            {
                SDL.SaveBMP(accumulation_surface, screenshot_path);
            }
            if (clear_dirty_flag) dirty_rect.clear();
        }

        public void flushDirect(Rect rect, int refresh_mode, bool updaterect = true)
        {
            flush(refresh_mode, rect);
        }

        public int refreshMode() { return REFRESH_NORMAL_MODE; }

        // ---- text rendering -----------------------------------------------
        public void textCommand()
        {
            string token = script_h.getStringBuffer();
            processText(token);
            last_was_text = true;
        }

        void processText(string token)
        {
            if (debug_level > 0)
            {
                Console.Error.WriteLine("TEXT CODEPOINTS: " + string.Join(" ", System.Linq.Enumerable.Select(token, ch => ((int)ch).ToString("x4"))));
            }
            if (text_info.image_surface == null)
            {
                text_info.allocImage(screen_width, screen_height);
                text_info.fill(0, 0, 0, 0);
                text_info.num_of_cells = 1;
            }

            for (int i = 0; i < token.Length; i++)
            {
                char c = token[i];
                if (c == '\\' || c == '@')
                {
                    bool newpage = c == '@';
                    // consume optional following '\' or '@'
                    if (i + 1 < token.Length && (token[i + 1] == '\\' || token[i + 1] == '@')) i++;
                    clickEnd(newpage);
                    continue;
                }
                if (c == '\n')
                {
                    sentence_font.newLine();
                    continue;
                }
                if (c == '\r') continue;

                drawChar(c, sentence_font, false);
            }
            flush(REFRESH_NORMAL_MODE | REFRESH_WINDOW_MODE | REFRESH_TEXT_MODE, null);
        }

        public void clickEnd(bool newpage)
        {
            clickstr_state = newpage ? CLICK_NEWPAGE : CLICK_WAIT;
            refreshSurface(accumulation_surface, null, REFRESH_NORMAL_MODE | REFRESH_WINDOW_MODE | REFRESH_TEXT_MODE);
            SDL.UpdateRect(accumulation_surface, 0, 0, screen_width, screen_height);

            if (newpage) newPage(true);

            waitEvent(0);
            clickstr_state = CLICK_NONE;
        }

        public void newPage(bool next_flag)
        {
            if (text_info.image_surface == null) return;
            text_info.fill(0, 0, 0, 0);
            sentence_font.clear();
            indent_offset = 0;
        }

        public void drawChar(char c, Fontinfo info, bool lookback)
        {
            if (info.isEndOfLine())
            {
                info.newLine();
                for (int i = 0; i < indent_offset; i++) info.advanceCharInHankaku(2);
            }

            if (info.ttf_font == null)
            {
                info.openFont(font_file, screen_ratio1, screen_ratio2);
                if (info.ttf_font == null) return;
            }

            int x = info.x();
            int y = info.y();

            if (c > 0x20 && c != 0x7f)
            {
                drawGlyph(text_info.image_surface, info, c, x, y + shade_distance[1], new SDL_Color(0, 0, 0), true);
                drawGlyph(text_info.image_surface, info, c, x, y, new SDL_Color(info.color.r, info.color.g, info.color.b), false);
            }

            info.advanceCharInHankaku(ScriptHandler.IS_TWO_BYTE(c) ? 2 : 1);
        }

        public void drawGlyph(Surface dst, Fontinfo info, char c, int x, int y, SDL_Color color, bool shadow)
        {
            if (info.ttf_font == null || dst == null) return;
            var font = info.ttf_font as TTF_Font;
            if (font == null) return;
            char outChar = c;
            if (c == ScriptHandler.LEFT_PAREN) outChar = '(';
            else if (c == ScriptHandler.RIGHT_PAREN) outChar = ')';
            else if (c == '\t') outChar = ' ';

            var gi = TTF.GetGlyph(font, outChar);
            if (gi.surface == null) return;
            Rect dst_rect = new Rect(x + gi.minx, y + font.ascent - gi.maxy, gi.surface.w, gi.surface.h);
            alphaBlendText(dst, dst_rect, gi.surface, color, null, false);
        }

        public void alphaBlendText(Surface dst, Rect dst_rect, Surface txt, SDL_Color color, Rect? clip, bool rotate)
        {
            if (dst == null || txt == null) return;
            Rect src_rect = new Rect(0, 0, txt.w, txt.h);
            if (clip.HasValue && AnimationInfo.doClipping(ref dst_rect, clip.Value) != 0) return;
            if (dst_rect.w <= 0 || dst_rect.h <= 0) return;

            uint src_color = (uint)(0xff000000u | (uint)color.r << 16 | (uint)color.g << 8 | color.b);
            int sw = txt.w, sh = txt.h;
            for (int j = 0; j < dst_rect.h && j < sh; j++)
            {
                int dobj = (dst_rect.y + j) * dst.w + dst_rect.x;
                int sobj = j * txt.pitch;
                if (dst_rect.y + j < 0 || dst_rect.y + j >= dst.h) continue;
                for (int i = 0; i < dst_rect.w && i < sw; i++)
                {
                    int di = dobj + i;
                    if (di < 0 || di >= dst.pixels32.Length) continue;
                    byte cov = txt.pixels8[sobj + i];
                    dst.pixels32[di] = BlendTextPixel(dst.pixels32[di], cov, src_color);
                }
            }
        }

        static uint BlendTextPixel(uint d, byte coverage, uint src_color)
        {
            if (coverage == 255) return src_color;
            if (coverage == 0) return d;
            int a = 255 - coverage;
            int da = (int)((d >> 24) & 0xff);
            int dr = (int)((d >> 16) & 0xff), dg = (int)((d >> 8) & 0xff), db = (int)(d & 0xff);
            int sr = (int)((src_color >> 16) & 0xff), sg = (int)((src_color >> 8) & 0xff), sb = (int)(src_color & 0xff);
            int r = (sr * coverage + dr * a) / 255;
            int g = (sg * coverage + dg * a) / 255;
            int b = (sb * coverage + db * a) / 255;
            int al = coverage + da * a / 255;
            if (al > 255) al = 255;
            return (uint)(al << 24 | r << 16 | g << 8 | b);
        }

        // ---- events --------------------------------------------------------
        public bool waitEvent(int count)
        {
            while (!quit_flag)
            {
            	Event e;
                if (!SDL.PollEvent(out e))
                {
                    System.Threading.Thread.Sleep(5);
                    continue;
                }
                if (e.type == SDL.SDL_QUIT) { quit_flag = true; return false; }
                if (e.type == SDL.SDL_KEYDOWN)
                {
                    int sym = e.key.keysym.sym;
                    if (sym == SDLK.RETURN || sym == SDLK.SPACE || sym == SDLK.ESCAPE ||
                        sym == SDLK.a || sym == SDLK.z || sym == SDLK.s || sym == SDLK.o)
                        return true;
                }
                if (e.type == SDL.SDL_MOUSEBUTTONDOWN && e.button.button == SDL.SDL_BUTTON_LEFT)
                    return true;
            }
            return false;
        }
    }
}
