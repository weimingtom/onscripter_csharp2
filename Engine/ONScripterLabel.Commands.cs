using System;
using System.Collections.Generic;

namespace ONScripter
{
    public partial class ONScripterLabel
    {
        void registerOnsCommands()
        {
            reg("bg", bgCommand);
            reg("ld", ldCommand);
            reg("br", brCommand);
            reg("blt", bltCommand);
            reg("sp", spCommand);
            reg("lsp", lspCommand);
            reg("lsp2", lspCommand);
            reg("csp", cspCommand);
            reg("vsp", vspCommand);
            reg("amsp", amspCommand);
            reg("msp", mspCommand);
            reg("allsphide", allsphideCommand);
            reg("allspresume", allspresumeCommand);
            reg("allsp2hide", allsp2hideCommand);
            reg("allsp2resume", allsp2resumeCommand);
            reg("textwindow", textwindowCommand);
            reg("setwindow", setwindowCommand);
            reg("setwindow2", setwindowCommand);
            reg("setwindow3", setwindowCommand);
            reg("fontsize", fontsizeCommand);
            reg("fontcolor", fontcolorCommand);
            reg("locate", locateCommand);
            reg("indent", indentCommand);
            reg("texton", textonCommand);
            reg("textoff", textoffCommand);
            reg("texthide", texthideCommand);
            reg("textshow", textshowCommand);
            reg("textclear", textclearCommand);
            reg("erasetextwindow", erasetextwindowCommand);
            reg("drawtext", drawtextCommand);
            reg("drawsp", drawspCommand);
            reg("drawsp2", drawspCommand);
            reg("drawsp3", drawspCommand);
            reg("wait", waitCommand);
            reg("delay", delayCommand);
            reg("click", clickCommand);
            reg("cl", clCommand);
            reg("end", endCommand);
            reg("caption", captionCommand);
            reg("quake", quakeCommand);
            reg("nega", negaCommand);
            reg("monocro", monocroCommand);
            reg("bgcopy", bgcopyCommand);
            reg("save", saveCommand);
            reg("load", loadCommand);
            reg("savegame", savegameCommand);
            reg("loadgame", loadgameCommand);
            reg("systemcall", systemcallCommand);
            reg("btn", btnCommand);
            reg("btnwait", btnwaitCommand);
            reg("btnwait2", btnwaitCommand);
            reg("btndef", btndefCommand);
            reg("spbtn", spbtnCommand);
            reg("btnarea", btnareaCommand);
            reg("select", selectCommand);
            reg("cselgoto", cselgotoCommand);
            reg("wave", waveCommand);
            reg("bgm", bgmCommand);
            reg("mp3", mp3Command);
            reg("stop", stopCommand);
            reg("wavestop", wavestopCommand);
            reg("sevol", sevolCommand);
            reg("mp3vol", mp3volCommand);
            reg("voicevol", voicevolCommand);
            reg("chvol", chvolCommand);
            reg("play", playCommand);
            reg("playstop", playstopCommand);
            reg("movie", movieCommand);
            reg("avi", movieCommand);
            reg("flushout", flushoutCommand);
            reg("getversion", getversionCommand);
            reg("gettimer", gettimerCommand);
            reg("resettimer", resettimerCommand);
            reg("savetime", savetimeCommand);
            reg("savescreenshot", savescreenshotCommand);
            reg("getscreenshot", getscreenshotCommand);
            reg("getmclick", getmclickCommand);
            reg("gettext", gettextCommand);
            reg("getret", getretCommand);
            reg("getmousepos", getmouseposCommand);
            reg("mousemode", mousemodeCommand);
            reg("movemousecursor", movemousecursorCommand);
            reg("showcursor", showcursorCommand);
            reg("erasetextbtn", erasetextbtnCommand);
            reg("getcselnum", getcselnumCommand);
            reg("getcselstr", getcselstrCommand);
        }

        // ---- image loading -------------------------------------------------
        public Surface loadImage(string filename, out bool has_alpha)
        {
            has_alpha = false;
            if (string.IsNullOrEmpty(filename)) return null;

            if (filename[0] == '>')
                return createRectangleSurface(filename);
            if (filename[0] == '*') return null;

            return createSurfaceFromFile(filename, out has_alpha);
        }

        public Surface createRectangleSurface(string spec)
        {
            // >width,height,#RRGGBB[ #RRGGBB...]
            int c = 1, w = 0, h = 0;
            while (c < spec.Length && spec[c] != ',' && spec[c] != '\n')
            {
                if (spec[c] >= '0' && spec[c] <= '9') w = w * 10 + spec[c] - '0';
                c++;
            }
            if (c < spec.Length && spec[c] == ',') c++;
            while (c < spec.Length && spec[c] != ',' && spec[c] != '\n')
            {
                if (spec[c] >= '0' && spec[c] <= '9') h = h * 10 + spec[c] - '0';
                c++;
            }
            while (c < spec.Length && (spec[c] == ' ' || spec[c] == '\t')) c++;

            var colors = new List<uchar3>();
            while (c < spec.Length && spec[c] == '#')
            {
                var col = new uchar3();
                readColor(out col, spec.Substring(c));
                colors.Add(col);
                c += 7;
                while (c < spec.Length && (spec[c] == ' ' || spec[c] == '\t')) c++;
            }
            if (w <= 0) w = 1;
            if (h <= 0) h = 1;

            var tmp = AnimationInfo.allocSurface(w, h);
            int n = colors.Count;
            if (n == 0) { tmp.Clear(0xff000000); return tmp; }
            for (int i = 0; i < n; i++)
            {
                var col = colors[i];
                int x = w * i / n;
                int rw = (i == n - 1) ? w - x : w * (i + 1) / n - x;
                SDL.FillRect(tmp, new Rect(x, 0, rw, h), (uint)(0xff000000u | (uint)col.r << 16 | (uint)col.g << 8 | col.b));
            }
            return tmp;
        }

        public Surface createSurfaceFromFile(string filename, out bool has_alpha)
        {
            has_alpha = false;
            int _location;
            var data = script_h.cBR.getFile(filename, out _location);
            if (data == null || data.Length == 0)
            {
                Console.Error.WriteLine("can't find file [" + filename + "]");
                return null;
            }
            var surf = IMG.Load_RW(data);
            if (surf == null)
                Console.Error.WriteLine("can't load file [" + filename + "]");
            else
                has_alpha = surf.has_source_alpha;
            return surf;
        }

        public void parseTaggedString(AnimationInfo anim, bool is_mask = false)
        {
            string spec = anim.image_name;
            if (string.IsNullOrEmpty(spec)) return;

            int idx = 0;
            anim.trans_mode = trans_mode;
            if (spec[0] == ':')
            {
                idx = 1;
                while (idx < spec.Length && spec[idx] != ';')
                {
                    char t = spec[idx];
                    switch (t)
                    {
                        case 'a': anim.trans_mode = AnimationInfo.TRANS_ALPHA; break;
                        case 'c': anim.trans_mode = AnimationInfo.TRANS_COPY; break;
                        case 'l': anim.trans_mode = AnimationInfo.TRANS_TOPLEFT; break;
                        case 'r': anim.trans_mode = AnimationInfo.TRANS_TOPRIGHT; break;
                        case 'd': anim.trans_mode = AnimationInfo.TRANS_DIRECT; break;
                        case 'm': anim.trans_mode = AnimationInfo.TRANS_MASK; break;
                        case 's': anim.trans_mode = AnimationInfo.TRANS_STRING; break;
                        case 'p': anim.trans_mode = AnimationInfo.TRANS_PALLETTE; break;
                    }
                    idx++;
                }
                if (idx < spec.Length && spec[idx] == ';') idx++;
            }

            string rest = spec.Substring(idx);
            var parts = rest.Split(',');
            anim.file_name = parts[0];
        }

        public void setupAnimationInfo(AnimationInfo anim, Fontinfo info = null)
        {
            if (string.IsNullOrEmpty(anim.image_name))
            {
                if (anim.image_surface == null)
                {
                    anim.allocImage(screen_width, screen_height);
                    anim.fill(0, 0, 0, 0);
                }
                return;
            }

            parseTaggedString(anim);

            if (anim.file_name == null && anim.image_surface == null) return;

            bool has_alpha = false;
            var surface = loadImage(anim.file_name, out has_alpha);
            if (surface == null) return;

            anim.num_of_cells = Math.Max(1, anim.num_of_cells);
            surface = anim.setupImageAlpha(surface, null, has_alpha);

            anim.image_surface = surface;
            anim.stale_image = false;
            anim.num_of_cells = Math.Max(1, anim.num_of_cells);
            anim.pos.w = surface.w / anim.num_of_cells;
            anim.pos.h = surface.h;
            anim.orig_pos = new Rect(0, 0, surface.w, surface.h);
            anim.current_cell = 0;
            if (anim.visible == false) anim.visible = true;
        }

        // ---- commands ------------------------------------------------------
        int bgCommand()
        {
            string spec = script_h.readStr();
            bg_info.file_name = spec;
            bg_info.image_name = spec;
            bg_info.num_of_cells = 1;
            bg_info.trans_mode = AnimationInfo.TRANS_COPY;

            var old = bg_info.image_surface;
            bool has_alpha = false;
            parseTaggedString(bg_info);

            if (bg_info.file_name != null && bg_info.file_name.StartsWith("#"))
            {
                var col = new uchar3();
                readColor(out col, bg_info.file_name);
                var filled = AnimationInfo.allocSurface(screen_width, screen_height);
                filled.Clear((uint)(0xff000000u | (uint)col.r << 16 | (uint)col.g << 8 | col.b));
                if (old != null) old.Dispose();
                bg_info.image_surface = filled;
                bg_info.pos = new Rect(0, 0, screen_width, screen_height);
            }
            else
            {
                var surf = loadImage(bg_info.file_name, out has_alpha);
                if (surf != null)
                {
                    var sized = AnimationInfo.allocSurface(screen_width, screen_height);
                    sized.Clear(0xff000000);
                    int dx = Math.Max(0, (screen_width - surf.w) / 2);
                    int dy = Math.Max(0, (screen_height - surf.h) / 2);
                    var dr = new Rect(dx, dy, Math.Min(surf.w, screen_width), Math.Min(surf.h, screen_height));
                    Rect sr = new Rect(0, 0, dr.w, dr.h);
                    SDL.BlitSurface(surf, sr, sized, ref dr);
                    surf.Dispose();
                    if (old != null) old.Dispose();
                    bg_info.image_surface = sized;
                    bg_info.pos = new Rect(0, 0, screen_width, screen_height);
                }
            }
            if (script_h.getEndStatus() != 0) readEffect(tmp_effect);
            flush(REFRESH_NORMAL_MODE | REFRESH_WINDOW_MODE | REFRESH_TEXT_MODE, null);
            return RET_CONTINUE;
        }

        int ldCommand() { return bgCommand(); }

        int brCommand()
        {
            int x = script_h.readInt();
            int y = script_h.readInt();
            int w = script_h.readInt();
            int h = script_h.readInt();
            if (text_info.image_surface != null)
                SDL.FillRect(text_info.image_surface, new Rect(x, y, w, h), 0);
            flush(REFRESH_NORMAL_MODE | REFRESH_TEXT_MODE, null);
            return RET_CONTINUE;
        }

        int bltCommand()
        {
            int sprite = script_h.readInt();
            string spec = script_h.readStr();
            int x = script_h.readInt();
            int y = script_h.readInt();
            var anim = new AnimationInfo();
            anim.image_name = spec;
            anim.num_of_cells = 1;
            setupAnimationInfo(anim);
            if (anim.image_surface != null && sprite >= 0 && sprite < MAX_SPRITE_NUM)
            {
                sprite_info[sprite].deepcopyTag(anim);
                sprite_info[sprite].image_surface = anim.image_surface;
                sprite_info[sprite].pos = new Rect(x, y, anim.image_surface.w, anim.image_surface.h);
                sprite_info[sprite].visible = true;
            }
            anim.image_surface = null;
            flush(REFRESH_NORMAL_MODE, null);
            return RET_CONTINUE;
        }

        int spCommand()
        {
            int no = script_h.readInt();
            string spec = script_h.readStr();
            int cell = 0;
            if (script_h.getEndStatus() != 0) cell = script_h.readInt();
            return setSprite(no, spec, cell);
        }

        int lspCommand()
        {
            int no = script_h.readInt();
            string spec = script_h.readStr();
            int cell = 0;
            int x = 0, y = 0;
            if (script_h.getEndStatus() != 0)
            {
                cell = script_h.readInt();
                if (script_h.getEndStatus() != 0)
                {
                    x = script_h.readInt();
                    y = script_h.readInt();
                }
            }
            setSprite(no, spec, cell);
            if (no >= 0 && no < MAX_SPRITE_NUM && sprite_info[no].image_surface != null)
            {
                sprite_info[no].pos.x = x;
                sprite_info[no].pos.y = y;
            }
            flush(REFRESH_NORMAL_MODE, null);
            return RET_CONTINUE;
        }

        int setSprite(int no, string spec, int cell)
        {
            if (no < 0 || no >= MAX_SPRITE_NUM) return RET_CONTINUE;
            var anim = sprite_info[no];
            anim.remove();
            anim.image_name = spec;
            anim.num_of_cells = 1;
            anim.visible = true;
            setupAnimationInfo(anim);
            anim.setCell(cell);
            if (anim.image_surface != null)
            {
                anim.pos.w = anim.image_surface.w / Math.Max(1, anim.num_of_cells);
                anim.pos.h = anim.image_surface.h;
            }
            flush(REFRESH_NORMAL_MODE, null);
            return RET_CONTINUE;
        }

        int cspCommand()
        {
            int no = script_h.readInt();
            if (no >= 0 && no < MAX_SPRITE_NUM)
            {
                sprite_info[no].remove();
                sprite_info[no].visible = false;
            }
            flush(REFRESH_NORMAL_MODE, null);
            return RET_CONTINUE;
        }

        int vspCommand()
        {
            int no = script_h.readInt();
            if (no >= 0 && no < MAX_SPRITE_NUM) sprite_info[no].visible = true;
            flush(REFRESH_NORMAL_MODE, null);
            return RET_CONTINUE;
        }

        int allsphideCommand()
        {
            for (int i = 0; i < MAX_SPRITE_NUM; i++) sprite_info[i].visible = false;
            all_sprite_hide_flag = true;
            flush(REFRESH_NORMAL_MODE, null);
            return RET_CONTINUE;
        }

        int allspresumeCommand()
        {
            all_sprite_hide_flag = false;
            flush(REFRESH_NORMAL_MODE, null);
            return RET_CONTINUE;
        }

        int allsp2hideCommand()
        {
            for (int i = 0; i < MAX_SPRITE2_NUM; i++) sprite2_info[i].visible = false;
            all_sprite2_hide_flag = true;
            flush(REFRESH_NORMAL_MODE, null);
            return RET_CONTINUE;
        }

        int allsp2resumeCommand()
        {
            all_sprite2_hide_flag = false;
            flush(REFRESH_NORMAL_MODE, null);
            return RET_CONTINUE;
        }

        int amspCommand()
        {
            int no = script_h.readInt();
            int alpha = script_h.readInt();
            if (no >= 0 && no < MAX_SPRITE_NUM) {
            	if (alpha < 0) { sprite_info[no].trans = 0; }
            	else if (alpha > 256) { sprite_info[no].trans = 256; }
            	else { sprite_info[no].trans = alpha; }
            }
            flush(REFRESH_NORMAL_MODE, null);
            return RET_CONTINUE;
        }

        int mspCommand()
        {
            int no = script_h.readInt();
            int x = script_h.readInt();
            int y = script_h.readInt();
            if (no >= 0 && no < MAX_SPRITE_NUM)
            {
                sprite_info[no].pos.x = x;
                sprite_info[no].pos.y = y;
            }
            flush(REFRESH_NORMAL_MODE, null);
            return RET_CONTINUE;
        }

        int drawspCommand()
        {
            // drawsp sprite,file,cell,x,y
            int no = script_h.readInt();
            string spec = script_h.readStr();
            int cell = 0, x = 0, y = 0;
            if (script_h.getEndStatus() != 0) cell = script_h.readInt();
            if (script_h.getEndStatus() != 0) { x = script_h.readInt(); y = script_h.readInt(); }
            setSprite(no, spec, cell);
            if (no >= 0 && no < MAX_SPRITE_NUM)
            {
                sprite_info[no].pos.x = x;
                sprite_info[no].pos.y = y;
            }
            return RET_CONTINUE;
        }

        int textwindowCommand()
        {
            int x = script_h.readInt();
            int y = script_h.readInt();
            int w = script_h.readInt();
            int h = script_h.readInt();
            int fontsize = script_h.readInt();
            var c = new uchar3();
            readColor(out c, script_h.readStr());
            if (fontsize > 0)
            {
                sentence_font.font_size_xy[0] = sentence_font.font_size_xy[1] = fontsize;
                sentence_font.pitch_xy[0] = fontsize;
                sentence_font.pitch_xy[1] = fontsize + 2;
            }
            sentence_font.top_xy[0] = x;
            sentence_font.top_xy[1] = y;
            sentence_font.num_xy[0] = Math.Max(1, w / Math.Max(1, sentence_font.pitch_xy[0]));
            sentence_font.num_xy[1] = Math.Max(1, h / Math.Max(1, sentence_font.pitch_xy[1]));
            sentence_font.window_color = c;
            erase_text_window_mode = 1;
            sentence_font.clear();
            flush(REFRESH_NORMAL_MODE | REFRESH_WINDOW_MODE | REFRESH_TEXT_MODE, null);
            return RET_CONTINUE;
        }

        int setwindowCommand()
        {
            // setwindow x,y,w,h[,fontsize]
            int x = script_h.readInt();
            int y = script_h.readInt();
            int w = script_h.readInt();
            int h = script_h.readInt();
            int fontsize = sentence_font.font_size_xy[0];
            if (script_h.getEndStatus() != 0) fontsize = script_h.readInt();
            if (fontsize > 0)
            {
                sentence_font.font_size_xy[0] = sentence_font.font_size_xy[1] = fontsize;
                sentence_font.pitch_xy[0] = fontsize;
                sentence_font.pitch_xy[1] = fontsize + 2;
            }
            sentence_font.top_xy[0] = x;
            sentence_font.top_xy[1] = y;
            sentence_font.num_xy[0] = Math.Max(1, w / Math.Max(1, sentence_font.pitch_xy[0]));
            sentence_font.num_xy[1] = Math.Max(1, h / Math.Max(1, sentence_font.pitch_xy[1]));
            sentence_font.clear();
            return RET_CONTINUE;
        }

        int fontsizeCommand()
        {
            int size = script_h.readInt();
            if (size > 0)
            {
                sentence_font.font_size_xy[0] = sentence_font.font_size_xy[1] = size;
                sentence_font.pitch_xy[0] = size;
                sentence_font.pitch_xy[1] = size + 2;
            }
            return RET_CONTINUE;
        }

        int fontcolorCommand()
        {
            string s = script_h.readStr();
            readColor(out sentence_font.color, s);
            return RET_CONTINUE;
        }

        int locateCommand()
        {
            int x = script_h.readInt();
            int y = script_h.readInt();
            sentence_font.setXY(x, y);
            return RET_CONTINUE;
        }

        int indentCommand()
        {
            indent_offset = script_h.readInt();
            return RET_CONTINUE;
        }

        int textonCommand() { text_on_flag = true; return RET_CONTINUE; }
        int textoffCommand() { text_on_flag = false; return RET_CONTINUE; }
        int texthideCommand() { textwindow_visible = 0; flush(REFRESH_NORMAL_MODE, null); return RET_CONTINUE; }
        int textshowCommand() { textwindow_visible = 1; flush(REFRESH_NORMAL_MODE | REFRESH_WINDOW_MODE | REFRESH_TEXT_MODE, null); return RET_CONTINUE; }

        int textclearCommand()
        {
            if (text_info.image_surface != null) text_info.fill(0, 0, 0, 0);
            sentence_font.clear();
            flush(REFRESH_NORMAL_MODE | REFRESH_WINDOW_MODE | REFRESH_TEXT_MODE, null);
            return RET_CONTINUE;
        }

        int erasetextwindowCommand()
        {
            erase_text_window_mode = script_h.readInt() != 0 ? 1 : 0;
            return RET_CONTINUE;
        }

        int drawtextCommand()
        {
            int x = script_h.readInt();
            int y = script_h.readInt();
            string s = script_h.readStr();
            var old = sentence_font.xy[0];
            var oldy = sentence_font.xy[1];
            sentence_font.setXY(x, y);
            foreach (char ch in s) drawChar(ch, sentence_font, false);
            sentence_font.setXY(old, oldy);
            flush(REFRESH_NORMAL_MODE | REFRESH_TEXT_MODE, null);
            return RET_CONTINUE;
        }

        int waitCommand()
        {
            int time = script_h.readInt();
            SDL.Delay((uint)Math.Max(0, time));
            flush(REFRESH_NORMAL_MODE, null);
            return RET_CONTINUE;
        }

        int delayCommand()
        {
            int time = script_h.readInt();
            SDL.Delay((uint)Math.Max(0, time));
            return RET_CONTINUE;
        }

        int clickCommand() { waitEvent(0); return RET_CONTINUE; }
        int clCommand() { textclearCommand(); waitEvent(0); return RET_CONTINUE; }

        int endCommand()
        {
            quit_flag = true;
            return RET_CONTINUE;
        }

        int captionCommand()
        {
            string s = script_h.readStr();
            wm_title_string = s;
            try {
            	if (SDLWindow.Current != null) {
            		SDLWindow.Current.SetTitle(s); 
            	}
            } catch { 
            
            }
            return RET_CONTINUE;
        }

        int quakeCommand()
        {
            int x = script_h.readInt();
            int y = script_h.readInt();
            int w = script_h.readInt();
            int h = script_h.readInt();
            if (script_h.getEndStatus() != 0) script_h.readInt();
            flush(REFRESH_NORMAL_MODE, null);
            return RET_CONTINUE;
        }

        int negaCommand()
        {
            string mode = script_h.readName();
            if (mode == "on") nega_mode = 1;
            else if (mode == "off") nega_mode = 0;
            else if (mode == "normal") nega_mode = 2;
            flush(REFRESH_NORMAL_MODE, null);
            return RET_CONTINUE;
        }

        int monocroCommand()
        {
            string mode = script_h.readName();
            monocro_flag = mode == "on";
            flush(REFRESH_NORMAL_MODE, null);
            return RET_CONTINUE;
        }

        int bgcopyCommand()
        {
            if (bg_info.image_surface != null)
            {
                int x = script_h.readInt();
                int y = script_h.readInt();
                flush(REFRESH_NORMAL_MODE, null);
            }
            return RET_CONTINUE;
        }

        int saveCommand() { return RET_CONTINUE; }
        int loadCommand() { return RET_CONTINUE; }
        int savegameCommand() { script_h.readInt(); return RET_CONTINUE; }
        int loadgameCommand() { script_h.readInt(); return RET_CONTINUE; }

        int systemcallCommand()
        {
            string what = script_h.readStr();
            int no = getSystemCallNo(what);
            if (no == SYSTEM_END) { quit_flag = true; }
            else if (no == SYSTEM_RESET) { reset(); }
            return RET_CONTINUE;
        }

        int btnCommand() { return RET_CONTINUE; }
        int btnwaitCommand() { waitEvent(0); return RET_CONTINUE; }
        int btndefCommand() { string s = script_h.readStr(); return RET_CONTINUE; }
        int spbtnCommand() { script_h.readInt(); script_h.readInt(); return RET_CONTINUE; }
        int btnareaCommand() { btnarea_pos = script_h.readInt(); btnarea_flag = true; return RET_CONTINUE; }
        int selectCommand() { waitEvent(0); return RET_CONTINUE; }
        int cselgotoCommand() { script_h.readInt(); return RET_CONTINUE; }
        int getcselnumCommand() { script_h.readVariable(); script_h.setInt(script_h.current_variable, 0); return RET_CONTINUE; }
        int getcselstrCommand() { script_h.readVariable(); script_h.readInt(); script_h.getVariableData(script_h.current_variable.var_no).str = ""; return RET_CONTINUE; }

        int waveCommand() { string f = script_h.readStr(); Audio.PlayChannel(script_h.save_path + f, 0, false); return RET_CONTINUE; }
        int bgmCommand() { string f = script_h.readStr(); Audio.PlayMusic(script_h.save_path + f, true); return RET_CONTINUE; }
        int mp3Command() { string f = script_h.readStr(); Audio.PlayMusic(script_h.save_path + f, true); return RET_CONTINUE; }
        int stopCommand() { Audio.StopMusic(); Audio.StopAllChannels(); return RET_CONTINUE; }
        int wavestopCommand() { Audio.StopAllChannels(); return RET_CONTINUE; }
        int sevolCommand() { se_volume = script_h.readInt(); return RET_CONTINUE; }
        int mp3volCommand() { music_volume = script_h.readInt(); Audio.SetMusicVolume(music_volume); return RET_CONTINUE; }
        int voicevolCommand() { voice_volume = script_h.readInt(); return RET_CONTINUE; }
        int chvolCommand() { script_h.readInt(); script_h.readInt(); return RET_CONTINUE; }
        int playCommand() { string f = script_h.readStr(); Audio.PlayChannel(script_h.save_path + f, 0, false); return RET_CONTINUE; }
        int playstopCommand() { Audio.StopAllChannels(); return RET_CONTINUE; }
        int movieCommand() { string f = script_h.readStr(); script_h.readInt(); return RET_CONTINUE; }
        int flushoutCommand() { flush(REFRESH_NORMAL_MODE, null); return RET_CONTINUE; }

        int getversionCommand() { script_h.readVariable(); script_h.getVariableData(script_h.current_variable.var_no).str = version_str; return RET_CONTINUE; }
        int gettimerCommand() { script_h.readVariable(); script_h.setInt(script_h.current_variable, (int)SDL.GetTicks()); return RET_CONTINUE; }
        int resettimerCommand() { return RET_CONTINUE; }
        int savetimeCommand() { return RET_CONTINUE; }
        int savescreenshotCommand() { return RET_CONTINUE; }
        int getscreenshotCommand() { return RET_CONTINUE; }
        int getmclickCommand() { script_h.readVariable(); script_h.setInt(script_h.current_variable, 0); return RET_CONTINUE; }
        int gettextCommand() { script_h.readVariable(); script_h.getVariableData(script_h.current_variable.var_no).str = text_info.image_surface != null ? "" : ""; return RET_CONTINUE; }
        int getretCommand() { script_h.readVariable(); script_h.setInt(script_h.current_variable, 0); return RET_CONTINUE; }
        int getmouseposCommand() { script_h.readVariable(); script_h.setInt(script_h.current_variable, 0); return RET_CONTINUE; }
        int mousemodeCommand() { script_h.readInt(); return RET_CONTINUE; }
        int movemousecursorCommand() { script_h.readInt(); script_h.readInt(); return RET_CONTINUE; }
        int showcursorCommand() { return RET_CONTINUE; }
        int erasetextbtnCommand() { return RET_CONTINUE; }
    }
}
