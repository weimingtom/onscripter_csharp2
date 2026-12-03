using System;
using System.Collections.Generic;

namespace ONScripter
{
    /// <summary>Port of ScriptParser — command dispatch and script flow.</summary>
    public class ScriptParser
    {
        public const int DEFAULT_FONT_SIZE = 26;
        public const string DEFAULT_START_KINSOKU = "」』）］｝、。，．・？！ヽヾゝゞ々ー";
        public const string DEFAULT_END_KINSOKU = "「『（［｛";

        public const int CLICK_NONE = 0;
        public const int CLICK_WAIT = 1;
        public const int CLICK_NEWPAGE = 2;
        public const int CLICK_WAITEOL = 4;

        public const int RET_NOMATCH = 0;
        public const int RET_SKIP_LINE = 1;
        public const int RET_CONTINUE = 2;
        public const int RET_NO_READ = 4;
        public const int RET_EOL = 8;
        public const int RET_EOT = 16;

        public const int SYSTEM_NULL = 0;
        public const int SYSTEM_SKIP = 1;
        public const int SYSTEM_RESET = 2;
        public const int SYSTEM_SAVE = 3;
        public const int SYSTEM_LOAD = 4;
        public const int SYSTEM_LOOKBACK = 5;
        public const int SYSTEM_WINDOWERASE = 6;
        public const int SYSTEM_MENU = 7;
        public const int SYSTEM_YESNO = 8;
        public const int SYSTEM_AUTOMODE = 9;
        public const int SYSTEM_END = 10;

        public const int NORMAL_MODE = 0;
        public const int DEFINE_MODE = 1;
        public const int MAX_PAGE_LIST = 16;

        public class Page
        {
            public Page next, previous;
            public System.Text.StringBuilder text = new System.Text.StringBuilder();
            public string tag;
        }

        public class NestInfo
        {
            public NestInfo previous, next;
            public int nest_mode;
            public int next_script;
            public int var_no, to, step;
            public bool textgosub_flag;
            public int rgosub_click_state;
            public bool rgosub_1byte_mode;
        }

        public class EffectLink
        {
            public EffectLink next;
            public int no;
            public int effect = 10;
            public int duration;
            public AnimationInfo anim = new AnimationInfo();
        }

        public class RMenuLink
        {
            public RMenuLink next;
            public string label;
            public int system_call_no;
        }

        public class RubyStruct
        {
            public const int NONE = 0, BODY = 1, RUBY = 2;
            public int stage;
            public int body_count;
            public int ruby_start, ruby_end;
            public int ruby_count;
            public int margin;
            public int[] font_size_xy = new int[2];
            public string font_name;
        }

        public class MusicStruct
        {
            public int volume;
            public bool is_mute;
        }

        // ---- script state --------------------------------------------------
        public ScriptHandler script_h = new ScriptHandler();

        public DirPaths archive_path = new DirPaths();
        public DirPaths nsa_path = new DirPaths();
        public int nsa_offset;
        public string cmdline_game_id;

        public bool globalon_flag;
        public bool labellog_flag;
        public bool filelog_flag;
        public bool kidokuskip_flag;
        public bool kidokumode_flag;
        public bool clickskippage_flag;

        public int z_order = 499;
        public bool rmode_flag = true;
        public bool windowback_flag;
        public bool btnnowindowerase_flag;
        public bool usewheel_flag;
        public bool useescspc_flag;
        public bool mode_wave_demo_flag;
        public bool mode_saya_flag;
        public bool mode_ext_flag;
        public bool force_button_shortcut_flag;
        public bool rubyon_flag, rubyon2_flag;
        public bool zenkakko_flag;
        public bool pagetag_flag;
        public int windowchip_sprite_no = -1;
        public int string_buffer_offset;

        public NestInfo root_nest_info = new NestInfo();
        public NestInfo last_nest_info;
        public ScriptHandler.LabelInfo current_label_info = new ScriptHandler.LabelInfo();
        public int current_line;

        public int debug_level;
        public int preferred_width;
        public int script_width, script_height;
        public int screen_ratio1 = 1, screen_ratio2 = 1;
        public int screen_width, screen_height;
        public int screen_texture_width, screen_texture_height;
        public int screen_bpp = 32;
        public string version_str;
        public int underline_value;
        public int[] humanpos = new int[3];
        public string savedir;

        public EffectLink root_effect_link = new EffectLink();
        public EffectLink last_effect_link;
        public EffectLink window_effect = new EffectLink();
        public EffectLink tmp_effect = new EffectLink();
        public int effect_blank = 10;
        public bool effect_cut_flag;

        public int[] lookback_sp = { -1, -1 };
        public uchar3 lookback_color = new uchar3(0xff, 0xff, 0x00);

        public bool break_flag;
        public int trans_mode = AnimationInfo.TRANS_TOPLEFT;

        public uint num_save_file = 9;
        public string save_menu_name, load_menu_name, save_item_name;
        public byte[] save_data_buf;
        public byte[] file_io_buf;
        public long file_io_buf_ptr, file_io_buf_len;
        public long save_data_len;
        public bool errorsave;
        public string default_env_font;
        public int[] default_text_speed = { 40, 20, 10 };
        public Page page_list, start_page, current_page;
        public int max_page_list = MAX_PAGE_LIST + 1;
        public int clickstr_line;
        public int clickstr_state;
        public int linepage_mode;
        public int num_chars_in_sentence;
        public bool english_mode;

        public string[] start_kinsoku = new string[0];
        public string[] end_kinsoku = new string[0];
        public int num_start_kinsoku, num_end_kinsoku;

        public MusicStruct music_struct = new MusicStruct();
        public int music_volume = 100;
        public int voice_volume = 100;
        public int se_volume = 100;
        public bool use_default_volume = true;
        public string[] clickvoice_file_name = new string[2];
        public string[] selectvoice_file_name = new string[3];
        public string[] menuselectvoice_file_name = new string[7];

        public Fontinfo sentence_font = new Fontinfo();
        public Fontinfo menu_font = new Fontinfo();
        public Fontinfo ruby_font = new Fontinfo();
        public Fontinfo current_font;
        public RubyStruct ruby_struct = new RubyStruct();
        public int[] shade_distance = { 1, 1 };

        public RMenuLink root_rmenu_link = new RMenuLink();
        public uint rmenu_link_num, rmenu_link_width;

        public string textgosub_label, pretextgosub_label, loadgosub_label, rgosub_label;

        public bool allow_color_type_only;
        public bool set_tag_page_origin_to_1;
        public bool answer_dialog_with_yes_ok;

        // ---- command table -------------------------------------------------
        protected readonly Dictionary<string, Func<int>> cmd_table = new Dictionary<string, Func<int>>(StringComparer.Ordinal);
        int current_mode;

        public ScriptParser()
        {
            resetDefineFlags();
            last_nest_info = root_nest_info;
            last_effect_link = root_effect_link;
            version_str = "ONScripter-EN\nC# port\n";
            current_font = sentence_font;
            setKinsoku(DEFAULT_START_KINSOKU, DEFAULT_END_KINSOKU, false);
            registerBaseCommands();
        }

        protected void reg(string name, Func<int> fn) { cmd_table[name] = fn; }

        void registerBaseCommands()
        {
            reg("goto", gotoCommand);
            reg("gosub", gosubCommand);
            reg("jump", jumpCommand);
            reg("jumpf", jumpfCommand);
            reg("jumpb", jumpbCommand);
            reg("if", ifCommand);
            reg("notif", notifCommand);
            reg("for", forCommand);
            reg("next", nextCommand);
            reg("break", breakCommand);
            reg("return", returnCommand);
            reg("mov", movCommand);
            reg("add", addCommand);
            reg("sub", subCommand);
            reg("mul", mulCommand);
            reg("div", divCommand);
            reg("mod", modCommand);
            reg("inc", incCommand);
            reg("dec", decCommand);
            reg("cmp", cmpCommand);
            reg("itoa", itoaCommand);
            reg("itoa2", itoaCommand);
            reg("atoi", atoiCommand);
            reg("len", lenCommand);
            reg("dim", dimCommand);
            reg("numalias", numaliasCommand);
            reg("stralias", straliasCommand);
            reg("defsub", defsubCommand);
            reg("getparam", getparamCommand);
            reg("intlimit", intlimitCommand);
            reg("clickstr", clickstrCommand);
            reg("clickvoice", clickvoiceCommand);
            reg("selectvoice", selectvoiceCommand);
            reg("menuselectvoice", menuselectvoiceCommand);
            reg("menuselectcolor", menuselectcolorCommand);
            reg("selectcolor", selectcolorCommand);
            reg("effect", effectCommand);
            reg("windoweffect", effectCommand);
            reg("effectblank", effectblankCommand);
            reg("effectcut", effectcutCommand);
            reg("transmode", transmodeCommand);
            reg("shadedistance", shadedistanceCommand);
            reg("underline", underlineCommand);
            reg("rubyon", rubyonCommand);
            reg("rubyon2", rubyonCommand);
            reg("rubyoff", rubyoffCommand);
            reg("roff", roffCommand);
            reg("zenkakko", zenkakkoCommand);
            reg("english", englishCommand);
            reg("linepage", linepageCommand);
            reg("linepage2", linepageCommand);
            reg("pagetag", pagetagCommand);
            reg("maxkaisoupage", maxkaisoupageCommand);
            reg("skip", skipCommand);
            reg("kidokuskip", kidokuskipCommand);
            reg("kidokumode", kidokumodeCommand);
            reg("labellog", labellogCommand);
            reg("filelog", filelogCommand);
            reg("errorsave", errorsaveCommand);
            reg("savenumber", savenumberCommand);
            reg("savename", savenameCommand);
            reg("savedir", savedirCommand);
            reg("nsa", nsaCommand);
            reg("ns2", nsaCommand);
            reg("ns3", nsaCommand);
            reg("sar", nsaCommand);
            reg("arc", arcCommand);
            reg("nsadir", nsadirCommand);
            reg("addnsadir", addnsadirCommand);
            reg("date", dateCommand);
            reg("time", timeCommand);
            reg("versionstr", versionstrCommand);
            reg("rmenu", rmenuCommand);
            reg("textgosub", textgosubCommand);
            reg("pretextgosub", pretextgosubCommand);
            reg("loadgosub", loadgosubCommand);
            reg("rgosub", rgosubCommand);
            reg("usewheel", usewheelCommand);
            reg("useescspc", useescspcCommand);
            reg("windowback", windowbackCommand);
            reg("windowchip", windowchipCommand);
            reg("btnnowindowerase", btnnowindoweraseCommand);
            reg("clickskippage", clickskippageCommand);
            reg("automode", mode_extCommand);
            reg("mode_wave_demo", mode_wave_demoCommand);
            reg("mode_saya", mode_sayaCommand);
            reg("mode_ext", mode_extCommand);
            reg("globalon", globalonCommand);
            reg("humanz", humanzCommand);
            reg("humanpos", humanposCommand);
            reg("setlayer", setlayerCommand);
            reg("spi", soundpressplginCommand);
            reg("soundpressplgin", soundpressplginCommand);
            reg("setkinsoku", setkinsokuCommand);
            reg("addkinsoku", addkinsokuCommand);
            reg("luasub", luasubCommand);
            reg("luacall", luacallCommand);
            reg("clickskippage", clickskippageCommand);
            reg("defaultspeed", defaultspeedCommand);
            reg("defaultfont", defaultfontCommand);
            reg("defvoicevol", defvoicevolCommand);
            reg("defsevol", defsevolCommand);
            reg("defmp3vol", defmp3volCommand);
            reg("defbgmvol", defmp3volCommand);
            reg("menusetwindow", menusetwindowCommand);
            reg("lookbacksp", lookbackspCommand);
            reg("lookbackcolor", lookbackcolorCommand);
            reg("tan", tanCommand);
            reg("sin", sinCommand);
            reg("cos", cosCommand);
            reg("rnd", rndCommand);
            reg("mid", midCommand);
            reg("textspeed", textspeedCommand);
            reg("textspeeddefault", textspeeddefaultCommand);
        }

        // ---- setup ---------------------------------------------------------
        public virtual void reset()
        {
            resetDefineFlags();
            sentence_font.reset();
            menu_font.reset();
            ruby_font.reset();
            current_font = sentence_font;
            page_list = null;
            current_page = start_page = null;
            textgosub_label = pretextgosub_label = loadgosub_label = rgosub_label = null;
            setDefaultMenuLabels();
            deleteRMenuLink();
            var link = root_effect_link.next;
            while (link != null) { var t = link; link = link.next; }
            last_effect_link = root_effect_link;
            last_effect_link.next = null;
        }

        public void resetDefineFlags()
        {
            globalon_flag = false;
            labellog_flag = false;
            filelog_flag = false;
            kidokuskip_flag = false;
            clickskippage_flag = false;
            rmode_flag = true;
            windowback_flag = false;
            btnnowindowerase_flag = false;
            usewheel_flag = false;
            useescspc_flag = false;
            mode_wave_demo_flag = false;
            mode_saya_flag = false;
            mode_ext_flag = false;
            rubyon_flag = rubyon2_flag = false;
            zenkakko_flag = false;
            pagetag_flag = false;
            windowchip_sprite_no = -1;
            string_buffer_offset = 0;
            break_flag = false;
            trans_mode = AnimationInfo.TRANS_TOPLEFT;
            z_order = 499;
            lookback_sp[0] = lookback_sp[1] = -1;
            lookback_color = new uchar3(0xff, 0xff, 0x00);
            num_save_file = 9;
            shade_distance[0] = shade_distance[1] = 1;
            default_text_speed[0] = 40; default_text_speed[1] = 20; default_text_speed[2] = 10;
            max_page_list = MAX_PAGE_LIST + 1;
            num_chars_in_sentence = 0;
            clickstr_line = 0;
            clickstr_state = CLICK_NONE;
            linepage_mode = 0;
            english_mode = false;
            menu_font.font_size_xy[0] = menu_font.font_size_xy[1] = DEFAULT_FONT_SIZE;
            menu_font.top_xy[0] = 0; menu_font.top_xy[1] = 16;
            menu_font.num_xy[0] = 32; menu_font.num_xy[1] = 23;
            menu_font.pitch_xy[0] = menu_font.font_size_xy[0];
            menu_font.pitch_xy[1] = 2 + menu_font.font_size_xy[1];
            menu_font.window_color = new uchar3(0xcc, 0xcc, 0xcc);
            effect_blank = 10;
            effect_cut_flag = false;
            window_effect.effect = 1;
            window_effect.duration = 0;
            root_effect_link.no = 0;
            root_effect_link.effect = 0;
            root_effect_link.duration = 0;
            current_mode = DEFINE_MODE;
        }

        public virtual int open()
        {
            script_h.cBR = new DirectReader(archive_path, null);
            script_h.cBR.open();

            script_h.game_identifier = cmdline_game_id;
            cmdline_game_id = null;

            if (script_h.readScript(archive_path) != 0) return -1;

            switch (script_h.screen_size)
            {
                case ScriptHandler.SCREEN_SIZE_800x600: script_width = 800; script_height = 600; break;
                case ScriptHandler.SCREEN_SIZE_400x300: script_width = 400; script_height = 300; break;
                case ScriptHandler.SCREEN_SIZE_320x240: script_width = 320; script_height = 240; break;
                default: script_width = 640; script_height = 480; break;
            }
            if (preferred_width > 0)
            {
                screen_ratio1 = preferred_width;
                screen_ratio2 = script_width;
            }
            screen_width = script_width * screen_ratio1 / screen_ratio2;
            screen_height = script_height * screen_ratio1 / screen_ratio2;
            underline_value = script_height - 1;
            for (int i = 0; i < 3; i++) humanpos[i] = (script_width / 4) * (i + 1);
            return 0;
        }

        public virtual int parseLine()
        {
            string cmd = script_h.getStringBuffer();
            if (string_buffer_offset > 0 && string_buffer_offset < cmd.Length) cmd = cmd.Substring(string_buffer_offset);

            script_h.current_cmd = cmd;
            script_h.current_cmd_type = ScriptHandler.CMD_NONE;

            if (cmd.Length == 0) return RET_CONTINUE;
            char c0 = cmd[0];
            if (c0 == ';' || c0 == '*' || c0 == ':' || c0 == '\r') return RET_CONTINUE;
            if (c0 == '\n') { onNewlineToken(); return RET_CONTINUE; }
            if (script_h.isText()) return RET_NOMATCH;
            if (c0 == '_') cmd = cmd.Substring(1);
            else if (c0 >= 'a' && c0 <= 'z')
            {
                // user-defined command
                Func<int> _p;
                if (cmd_table.TryGetValue(cmd, out _p)) { }
                else if (userFuncs.Contains(cmd))
                {
                    gosubReal(cmd, script_h.getNext());
                    return RET_CONTINUE;
                }
            }

            Func<int> fn;
            if (cmd.Length > 0 && cmd_table.TryGetValue(cmd, out fn))
            {
                script_h.current_cmd_type = ScriptHandler.CMD_BUILTIN;
                return fn();
            }
            return RET_NOMATCH;
        }

        protected virtual void onNewlineToken() { }

        string readLabelName()        {
            script_h.readLabel();
            string s = script_h.getStringBuffer();
            return s.Length > 0 && s[0] == '*' ? s.Substring(1) : s;
        }

        readonly HashSet<string> userFuncs = new HashSet<string>(StringComparer.Ordinal);

        public void setCurrentLabel(string label)
        {
            current_label_info = script_h.lookupLabel(label);
            script_h.setCurrent(current_label_info.start_address);
            current_line = current_label_info.start_line;
        }

        public virtual void gosubReal(string label, int next_script, bool textgosub_flag = false, int rgosub_state = CLICK_NONE, bool rgosub_1byte = false)
        {
            var n = new NestInfo
            {
                previous = last_nest_info,
                next = null,
                nest_mode = 0,
                next_script = next_script,
                textgosub_flag = textgosub_flag,
                rgosub_click_state = rgosub_state,
                rgosub_1byte_mode = rgosub_1byte
            };
            last_nest_info.next = n;
            last_nest_info = n;
            setCurrentLabel(label);
        }

        protected int returnNest()
        {
            if (last_nest_info == root_nest_info) return RET_CONTINUE;
            int next = last_nest_info.next_script;
            last_nest_info = last_nest_info.previous;
            last_nest_info.next = null;
            script_h.setCurrent(next);
            return RET_CONTINUE;
        }

        // ---- helpers -------------------------------------------------------
        public void setStr(ref string dst, string src) { dst = src; }

        public void setColor(uchar3 dst, uchar3 src) { dst.r = src.r; dst.g = src.g; dst.b = src.b; }

        public void readColor(out uchar3 color, string buf)
        {
            color = new uchar3();
            if (buf.Length == 0 || buf[0] != '#') { color = new uchar3(0, 0, 0); return; }
            color.r = (byte)(convHexToDec(safe(buf, 1)) << 4 | convHexToDec(safe(buf, 2)));
            color.g = (byte)(convHexToDec(safe(buf, 3)) << 4 | convHexToDec(safe(buf, 4)));
            color.b = (byte)(convHexToDec(safe(buf, 5)) << 4 | convHexToDec(safe(buf, 6)));
        }

        static char safe(string s, int i) { return i < s.Length ? s[i] : '0'; }

        public byte convHexToDec(char ch)
        {
            if (ch >= '0' && ch <= '9') return (byte)(ch - '0');
            if (ch >= 'a' && ch <= 'f') return (byte)(ch - 'a' + 10);
            if (ch >= 'A' && ch <= 'F') return (byte)(ch - 'A' + 10);
            return 0;
        }

        public void add_debug_level() { debug_level++; }

        public void errorAndCont(string str, string reason = null, string title = null, bool is_simple = false)
        {
            script_h.processError(str, title ?? "Parse Issue", reason, true, is_simple);
        }

        public void errorAndExit(string str, string reason = null, string title = null, bool is_simple = false)
        {
            script_h.processError(str, title ?? "Parse Error", reason, false, is_simple);
        }

        public void setArchivePath(string path) { archive_path = new DirPaths(path); }

        public void setSavePath(string path)
        {
            if (string.IsNullOrEmpty(path)) script_h.save_path = path;
            else if (path.EndsWith("\\") || path.EndsWith("/")) script_h.save_path = path;
            else script_h.save_path = path + "\\";
        }

        public void setNsaOffset(string off)
        {
        	int v;
        	if (int.TryParse(off, out v) && v > 0) {
        		nsa_offset = v;
        	}
        }

        public int getSystemCallNo(string buffer)
        {
            switch (buffer)
            {
                case "skip": return SYSTEM_SKIP;
                case "reset": return SYSTEM_RESET;
                case "save": return SYSTEM_SAVE;
                case "load": return SYSTEM_LOAD;
                case "lookback": return SYSTEM_LOOKBACK;
                case "windowerase": return SYSTEM_WINDOWERASE;
                case "rmenu": return SYSTEM_MENU;
                case "automode": return SYSTEM_AUTOMODE;
                case "end": return SYSTEM_END;
            }
            return -1;
        }

        // ---- flow commands -------------------------------------------------
        int gotoCommand() { setCurrentLabel(readLabelName()); return RET_CONTINUE; }

        int gosubCommand()
        {
            string label = readLabelName();
            gosubReal(label, script_h.getNext());
            return RET_CONTINUE;
        }

        int jumpCommand()
        {
            string label = readLabelName();
            var info = script_h.lookupLabel(label);
            script_h.setCurrent(info.start_address);
            last_nest_info = root_nest_info;
            root_nest_info.next = null;
            return RET_CONTINUE;
        }

        int jumpfCommand()
        {
            string label = readLabelName();
            var info = script_h.lookupLabelNext(label);
            script_h.setCurrent(info.start_address);
            return RET_CONTINUE;
        }

        int jumpbCommand()
        {
            string label = readLabelName();
            var info = script_h.lookupLabel(label);
            script_h.setCurrent(info.start_address);
            return RET_CONTINUE;
        }

        int returnCommand()
        {
            if (last_nest_info == root_nest_info)
            {
                errorAndExit("return: no gosub.", null, "Script Error");
                return RET_CONTINUE;
            }
            return returnNest();
        }

        int breakCommand()
        {
            break_flag = true;
            return RET_CONTINUE;
        }

        int notifCommand() { return ifCommandImpl(true); }
        int ifCommand() { return ifCommandImpl(false); }

        int ifCommandImpl(bool notif)
        {
            int num1 = script_h.readInt();
            string op = script_h.readOperator();
            int num2 = script_h.readInt();

            bool result;
            switch (op)
            {
                case "==": result = num1 == num2; break;
                case "!=": result = num1 != num2; break;
                case ">": result = num1 > num2; break;
                case ">=": result = num1 >= num2; break;
                case "<": result = num1 < num2; break;
                case "<=": result = num1 <= num2; break;
                default: result = false; break;
            }
            if (notif) result = !result;

            if (result)
            {
                script_h.skipToEndOfLine();
                return RET_CONTINUE;
            }

            string label = readLabelName();
            if (label.Length > 0)
            {
                var info = script_h.lookupLabel(label);
                script_h.setCurrent(info.start_address);
            }
            return RET_CONTINUE;
        }

        int forCommand()
        {
            var vi = new ScriptHandler.VariableInfo();
            script_h.readVariable();
            vi = script_h.current_variable;
            int to = script_h.readInt();
            int step = 1;
            if (script_h.getEndStatus() != 0) step = script_h.readInt();

            var n = new NestInfo
            {
                previous = last_nest_info,
                nest_mode = 1,
                next_script = script_h.getNext(),
                var_no = vi.var_no,
                to = to,
                step = step
            };
            last_nest_info.next = n;
            last_nest_info = n;
            script_h.setNumVariable(vi.var_no, 0);
            return RET_CONTINUE;
        }

        int nextCommand()
        {
            if (last_nest_info == root_nest_info || last_nest_info.nest_mode != 1)
            {
                errorAndExit("next: no for loop.", null, "Script Error");
                return RET_CONTINUE;
            }
            var n = last_nest_info;
            int cur = script_h.getVariableData(n.var_no).num + n.step;
            script_h.setNumVariable(n.var_no, cur);
            bool done = n.step > 0 ? cur > n.to : cur < n.to;
            if (break_flag || done)
            {
                break_flag = false;
                last_nest_info = n.previous;
                last_nest_info.next = null;
            }
            else
            {
                script_h.setCurrent(n.next_script);
            }
            return RET_CONTINUE;
        }

        // ---- arithmetic ----------------------------------------------------
        int movCommand()
        {
            script_h.readVariable();
            var vi = script_h.current_variable;
            int val = script_h.readInt();
            script_h.setInt(vi, val);
            return RET_CONTINUE;
        }

        int addCommand() { return arithmetic(2); }
        int subCommand() { return arithmetic(3); }
        int mulCommand() { return arithmetic(4); }
        int divCommand() { return arithmetic(5); }
        int modCommand() { return arithmetic(6); }

        int arithmetic(int op)
        {
            script_h.readVariable();
            var vi = script_h.current_variable;
            int val = script_h.readInt();
            int cur = script_h.getIntVariable(vi);
            switch (op)
            {
                case 2: cur += val; break;
                case 3: cur -= val; break;
                case 4: cur *= val; break;
                case 5: cur = val != 0 ? cur / val : 0; break;
                case 6: cur = val != 0 ? cur % val : 0; break;
            }
            script_h.setInt(vi, cur);
            return RET_CONTINUE;
        }

        int incCommand()
        {
            script_h.readVariable();
            var vi = script_h.current_variable;
            script_h.setInt(vi, script_h.getIntVariable(vi) + 1);
            return RET_CONTINUE;
        }

        int decCommand()
        {
            script_h.readVariable();
            var vi = script_h.current_variable;
            script_h.setInt(vi, script_h.getIntVariable(vi) - 1);
            return RET_CONTINUE;
        }

        int cmpCommand()
        {
            script_h.readVariable();
            var vi = script_h.current_variable;
            int val = script_h.readInt();
            int cur = script_h.getIntVariable(vi);
            script_h.setInt(vi, cur == val ? 0 : (cur < val ? -1 : 1));
            return RET_CONTINUE;
        }

        int itoaCommand()
        {
            script_h.readVariable();
            var vi = script_h.current_variable;
            int val = script_h.readInt();
            string s = script_h.getStringFromInteger(val, 0);
            script_h.getVariableData(vi.var_no).str = s;
            if (vi.var_no >= 0 && vi.var_no < ScriptHandler.VARIABLE_RANGE)
                script_h.getVariableData(vi.var_no).num = val;
            return RET_CONTINUE;
        }

        int atoiCommand()
        {
            script_h.readVariable();
            var vi = script_h.current_variable;
            string s = script_h.readStr();
            int val = 0;
            int.TryParse(s.Trim(), out val);
            script_h.setInt(vi, val);
            return RET_CONTINUE;
        }

        int lenCommand()
        {
            script_h.readVariable();
            var vi = script_h.current_variable;
            string s = script_h.readStr();
            script_h.setInt(vi, s.Length);
            return RET_CONTINUE;
        }

        int dimCommand()
        {
            script_h.declareDim();
            return RET_CONTINUE;
        }

        int numaliasCommand()
        {
            string name = script_h.readName();
            int val = script_h.readInt();
            script_h.addNumAlias(name, val);
            return RET_CONTINUE;
        }

        int straliasCommand()
        {
            string name = script_h.readName();
            string val = script_h.readStr();
            script_h.addStrAlias(name, val);
            return RET_CONTINUE;
        }

        int defsubCommand()
        {
            string name = script_h.readName();
            string body = script_h.readStr();
            if (cmd_table.ContainsKey(name)) return RET_CONTINUE;
            userFuncs.Add(name);
            //_ = body;
            return RET_CONTINUE;
        }

        int getparamCommand()
        {
            script_h.readVariable();
            var vi = script_h.current_variable;
            script_h.setInt(vi, 0);
            return RET_CONTINUE;
        }

        int intlimitCommand()
        {
            script_h.readVariable();
            var vi = script_h.current_variable;
            int upper = script_h.readInt();
            int lower = script_h.readInt();
            var vd = script_h.getVariableData(vi.var_no);
            vd.num_limit_flag = true;
            vd.num_limit_upper = upper;
            vd.num_limit_lower = lower;
            return RET_CONTINUE;
        }

        static Random global_Random = new Random();
        int rndCommand()
        {
            script_h.readVariable();
            var vi = script_h.current_variable;
            int val = script_h.readInt();
            //Random.Shared.Next(val)
            script_h.setInt(vi, val > 0 ? global_Random.Next(val) : 0);
            return RET_CONTINUE;
        }

        int sinCommand() { return mathCommand(Math.Sin); }
        int cosCommand() { return mathCommand(Math.Cos); }
        int tanCommand() { return mathCommand(Math.Tan); }

        int mathCommand(Func<double, double> fn)
        {
            script_h.readVariable();
            var vi = script_h.current_variable;
            int deg = script_h.readInt();
            script_h.setInt(vi, (int)(fn(deg * Math.PI / 180) * 1000));
            return RET_CONTINUE;
        }

        int midCommand()
        {
            script_h.readVariable();
            var vi = script_h.current_variable;
            string s = script_h.readStr();
            int start = script_h.readInt();
            int len = script_h.readInt();
            string r = "";
            if (start >= 0 && start < s.Length) r = s.Substring(start, Math.Min(len, s.Length - start));
            script_h.getVariableData(vi.var_no).str = r;
            return RET_CONTINUE;
        }

        // ---- config commands ----------------------------------------------
        int clickstrCommand()
        {
            string list = script_h.readStr();
            script_h.setClickstr(list);
            return RET_CONTINUE;
        }

        int clickvoiceCommand()
        {
            int no = script_h.readInt();
            string file = script_h.readStr();
            if (no >= 0 && no < clickvoice_file_name.Length) clickvoice_file_name[no] = file;
            return RET_CONTINUE;
        }

        int selectvoiceCommand()
        {
            int no = script_h.readInt();
            string file = script_h.readStr();
            if (no >= 0 && no < selectvoice_file_name.Length) selectvoice_file_name[no] = file;
            return RET_CONTINUE;
        }

        int menuselectvoiceCommand()
        {
            int no = script_h.readInt();
            string file = script_h.readStr();
            if (no >= 0 && no < menuselectvoice_file_name.Length) menuselectvoice_file_name[no] = file;
            return RET_CONTINUE;
        }

        int selectcolorCommand()
        {
            var c = new uchar3();
            string s = script_h.readStr();
            readColor(out c, s);
            return RET_CONTINUE;
        }

        int menuselectcolorCommand()
        {
            var c = new uchar3();
            string s = script_h.readStr();
            readColor(out c, s);
            return RET_CONTINUE;
        }

        int effectCommand()
        {
            readEffect(tmp_effect);
            return RET_CONTINUE;
        }

        public int readEffect(EffectLink effect)
        {
            int no = script_h.readInt();
            effect.no = no;
            effect.duration = script_h.readInt();
            var effect_names = new[] { "none", "left", "right", "up", "down", "crossfade", "hblend", "vblend", "hflip", "vflip", "blur", "whirl", "mosaic", "cascade", "trvswave", "breakup" };
            string name = script_h.readName();
            int e = Array.IndexOf(effect_names, name);
            effect.effect = e >= 0 ? e : 10;
            return RET_CONTINUE;
        }

        int effectblankCommand() { effect_blank = script_h.readInt(); return RET_CONTINUE; }
        int effectcutCommand() { effect_cut_flag = true; return RET_CONTINUE; }
        int transmodeCommand()
        {
            int val = script_h.readInt();
            if (val == 1) trans_mode = AnimationInfo.TRANS_ALPHA;
            else if (val == 2) trans_mode = AnimationInfo.TRANS_TOPLEFT;
            else if (val == 3) trans_mode = AnimationInfo.TRANS_COPY;
            else if (val == 4) trans_mode = AnimationInfo.TRANS_STRING;
            else if (val == 5) trans_mode = AnimationInfo.TRANS_DIRECT;
            else if (val == 7) trans_mode = AnimationInfo.TRANS_TOPRIGHT;
            return RET_CONTINUE;
        }

        int shadedistanceCommand()
        {
            shade_distance[0] = script_h.readInt();
            shade_distance[1] = script_h.readInt();
            return RET_CONTINUE;
        }

        int underlineCommand() { underline_value = script_h.readInt(); return RET_CONTINUE; }

        int rubyonCommand()
        {
            rubyon_flag = true;
            script_h.readStr();
            return RET_CONTINUE;
        }

        int rubyoffCommand() { rubyon_flag = false; return RET_CONTINUE; }
        int roffCommand() { rubyon_flag = false; rubyon2_flag = false; return RET_CONTINUE; }
        int zenkakkoCommand() { zenkakko_flag = true; return RET_CONTINUE; }

        int englishCommand()
        {
            string mode = script_h.readName();
            english_mode = mode != "off" && mode != "japanese";
            script_h.setEnglishMode(english_mode);
            return RET_CONTINUE;
        }

        int linepageCommand()
        {
            string val = script_h.readName();
            linepage_mode = val == "on" ? 1 : 0;
            script_h.setLinepage(linepage_mode != 0);
            return RET_CONTINUE;
        }

        int pagetagCommand() { pagetag_flag = true; return RET_CONTINUE; }
        int maxkaisoupageCommand() { max_page_list = script_h.readInt(); return RET_CONTINUE; }
        int skipCommand() { return RET_CONTINUE; }

        int kidokuskipCommand()
        {
            kidokuskip_flag = true;
            script_h.setKidokuskip(true);
            return RET_CONTINUE;
        }

        int kidokumodeCommand()
        {
            kidokumode_flag = script_h.readInt() != 0;
            return RET_CONTINUE;
        }

        int labellogCommand() { labellog_flag = true; return RET_CONTINUE; }
        int filelogCommand() { filelog_flag = true; return RET_CONTINUE; }
        int errorsaveCommand() { errorsave = true; return RET_CONTINUE; }
        int savenumberCommand() { num_save_file = (uint)script_h.readInt(); return RET_CONTINUE; }
        int savenameCommand() { save_menu_name = script_h.readStr(); return RET_CONTINUE; }
        int savedirCommand()
        {
            string dir = script_h.readStr();
            script_h.setSavedir(dir);
            return RET_CONTINUE;
        }

        int nsaCommand() { return RET_CONTINUE; }
        int arcCommand() { return RET_CONTINUE; }
        int nsadirCommand() { return RET_CONTINUE; }
        int addnsadirCommand() { return RET_CONTINUE; }

        int dateCommand()
        {
            var now = DateTime.Now;
            string[] names = { "year", "month", "day", "weekday" };
            string which = script_h.readName();
            int idx = Array.IndexOf(names, which);
            int val = 0;
            switch (val) { 
    		case 0: { val = now.Year; break;}
    		case 1: { val = now.Month; break;}
			case 2: { val = now.Day; break;}
			case 3: { val = (int)now.DayOfWeek; break;} 
    		default: { val = 0; break;}
            }
            script_h.readVariable();
            script_h.setInt(script_h.current_variable, val);
            return RET_CONTINUE;
        }

        int timeCommand()
        {
            var now = DateTime.Now;
            string which = script_h.readName();
            int val = 0;
            switch (which) {
            case "hour": { val = now.Hour; break; }
            case "minute": { val = now.Minute; break; } 
            case "second": { val = now.Second; break; }
    		case "millisecond": { val = now.Millisecond; break; }
    		default: { val = 0; break; }
            }
            script_h.readVariable();
            script_h.setInt(script_h.current_variable, val);
            return RET_CONTINUE;
        }

        int versionstrCommand()
        {
            string name = script_h.readName();
            script_h.readVariable();
            if (name.StartsWith("ver", StringComparison.Ordinal))
                script_h.getVariableData(script_h.current_variable.var_no).str = version_str;
            return RET_CONTINUE;
        }

        int rmenuCommand() { return RET_CONTINUE; }
        int textgosubCommand() { textgosub_label = readLabelName(); script_h.enableTextgosub(true); return RET_CONTINUE; }
        int pretextgosubCommand() { pretextgosub_label = readLabelName(); return RET_CONTINUE; }
        int loadgosubCommand() { loadgosub_label = readLabelName(); return RET_CONTINUE; }
        int rgosubCommand() { rgosub_label = readLabelName(); script_h.enableRgosub(true); return RET_CONTINUE; }
        int usewheelCommand() { usewheel_flag = true; return RET_CONTINUE; }
        int useescspcCommand() { useescspc_flag = true; return RET_CONTINUE; }
        int windowbackCommand() { windowback_flag = true; return RET_CONTINUE; }
        int windowchipCommand() { windowchip_sprite_no = script_h.readInt(); return RET_CONTINUE; }
        int btnnowindoweraseCommand() { btnnowindowerase_flag = true; return RET_CONTINUE; }
        int clickskippageCommand() { clickskippage_flag = true; return RET_CONTINUE; }
        int mode_wave_demoCommand() { mode_wave_demo_flag = true; return RET_CONTINUE; }
        int mode_sayaCommand() { mode_saya_flag = true; return RET_CONTINUE; }

        int mode_extCommand()
        {
            string name = script_h.readName();
            if (name == "automode") mode_ext_flag = true;
            return RET_CONTINUE;
        }

        int globalonCommand() { globalon_flag = true; return RET_CONTINUE; }
        int humanzCommand() { z_order = script_h.readInt(); return RET_CONTINUE; }

        int humanposCommand()
        {
            int[] pos = new int[3];
            for (int i = 0; i < 3; i++) pos[i] = script_h.readInt();
            humanpos[0] = pos[0]; humanpos[1] = pos[1]; humanpos[2] = pos[2];
            return RET_CONTINUE;
        }

        int setlayerCommand() { return RET_CONTINUE; }
        int soundpressplginCommand()
        {
            int no = script_h.readInt();
            int type = script_h.readInt();
            string file = script_h.readStr();
            return RET_CONTINUE;
        }

        int setkinsokuCommand()
        {
            string start = script_h.readStr();
            string end = script_h.readStr();
            setKinsoku(start, end, false);
            return RET_CONTINUE;
        }

        int addkinsokuCommand()
        {
            string start = script_h.readStr();
            string end = script_h.readStr();
            setKinsoku(start, end, true);
            return RET_CONTINUE;
        }

        int luasubCommand() { return RET_CONTINUE; }
        int luacallCommand() { return RET_CONTINUE; }

        int defaultspeedCommand()
        {
            default_text_speed[0] = script_h.readInt();
            default_text_speed[1] = script_h.readInt();
            default_text_speed[2] = script_h.readInt();
            return RET_CONTINUE;
        }

        int defaultfontCommand()
        {
            string file = script_h.readStr();
            default_env_font = file;
            return RET_CONTINUE;
        }

        int defvoicevolCommand() { voice_volume = script_h.readInt(); return RET_CONTINUE; }
        int defsevolCommand() { se_volume = script_h.readInt(); return RET_CONTINUE; }
        int defmp3volCommand() { music_volume = script_h.readInt(); return RET_CONTINUE; }

        int menusetwindowCommand()
        {
            int w = script_h.readInt();
            int h = script_h.readInt();
            int x = script_h.readInt();
            int y = script_h.readInt();
            return RET_CONTINUE;
        }

        int lookbackspCommand()
        {
            lookback_sp[0] = script_h.readInt();
            lookback_sp[1] = script_h.readInt();
            return RET_CONTINUE;
        }

        int lookbackcolorCommand()
        {
            string s = script_h.readStr();
            readColor(out lookback_color, s);
            return RET_CONTINUE;
        }

        int textspeedCommand()
        {
            int speed = script_h.readInt();
            sentence_font.wait_time = speed;
            return RET_CONTINUE;
        }

        int textspeeddefaultCommand() { return RET_CONTINUE; }

        // ---- menus / kinsoku ----------------------------------------------
        public void setDefaultMenuLabels()
        {
            save_menu_name = "Save";
            load_menu_name = "Load";
            save_item_name = "File ";
        }

        public void deleteRMenuLink()
        {
            root_rmenu_link.next = null;
            rmenu_link_num = 0;
            rmenu_link_width = 0;
        }

        public void setKinsoku(string start, string end, bool add)
        {
            if (!add) { start_kinsoku = new string[0]; end_kinsoku = new string[0]; }
            if (!string.IsNullOrEmpty(start))
            {
                var list = new List<string>(start_kinsoku);
                for (int i = 0; i < start.Length; i++) list.Add(start[i].ToString());
                start_kinsoku = list.ToArray();
                num_start_kinsoku = start_kinsoku.Length;
            }
            if (!string.IsNullOrEmpty(end))
            {
                var list = new List<string>(end_kinsoku);
                for (int i = 0; i < end.Length; i++) list.Add(end[i].ToString());
                end_kinsoku = list.ToArray();
                num_end_kinsoku = end_kinsoku.Length;
            }
        }

        public bool isStartKinsoku(string str) { return start_kinsoku != null && Array.IndexOf(start_kinsoku, str) >= 0; }
        public bool isEndKinsoku(string str) { return end_kinsoku != null && Array.IndexOf(end_kinsoku, str) >= 0; }

        // ---- save/load io helpers -----------------------------------------
        public void allocFileIOBuf()
        {
            if (file_io_buf == null || file_io_buf.Length < 1024) file_io_buf = new byte[1024 * 1024];
            file_io_buf_ptr = 0;
            file_io_buf_len = 0;
        }

        public void writeChar(char c, bool output_flag)
        {
            if (!output_flag) return;
            file_io_buf[file_io_buf_ptr++] = (byte)c;
        }

        public char readChar()
        {
            return (char)file_io_buf[file_io_buf_ptr++];
        }

        public void writeInt(int i, bool output_flag)
        {
            if (!output_flag) return;
            file_io_buf[file_io_buf_ptr++] = (byte)(i & 0xff);
            file_io_buf[file_io_buf_ptr++] = (byte)((i >> 8) & 0xff);
            file_io_buf[file_io_buf_ptr++] = (byte)((i >> 16) & 0xff);
            file_io_buf[file_io_buf_ptr++] = (byte)((i >> 24) & 0xff);
        }

        public int readInt()
        {
            int v = file_io_buf[file_io_buf_ptr] | file_io_buf[file_io_buf_ptr + 1] << 8 |
                    file_io_buf[file_io_buf_ptr + 2] << 16 | file_io_buf[file_io_buf_ptr + 3] << 24;
            file_io_buf_ptr += 4;
            return v;
        }

        public void writeStr(string s, bool output_flag)
        {
            if (!output_flag) return;
            if (s == null) { writeInt(0, true); return; }
            writeInt(s.Length, true);
            foreach (char c in s) file_io_buf[file_io_buf_ptr++] = (byte)c;
        }

        public string readStr()
        {
            int len = readInt();
            if (len < 0 || len > 100000) return "";
            var sb = new System.Text.StringBuilder(len);
            for (int i = 0; i < len; i++) sb.Append((char)file_io_buf[file_io_buf_ptr++]);
            return sb.ToString();
        }

        public void writeVariables(int from, int to, bool output_flag)
        {
            for (int i = from; i < to; i++) writeInt(script_h.getVariableData(i).num, output_flag);
        }

        public void readVariables(int from, int to)
        {
            for (int i = from; i < to; i++) script_h.setNumVariable(i, readInt());
        }

        public void writeArrayVariable(bool output_flag) { }
        public void readArrayVariable() { }
        public void writeLog(ScriptHandler.LogInfo info) { }
        public void readLog(ScriptHandler.LogInfo info) { }

        public int saveFileIOBuf(string filename, int offset = 0, string savestr = null) { return 0; }
        public int loadFileIOBuf(string filename) { return 0; }

        public void saveGlovalData() { }
    }

    internal static class StringExt
    {
    	public static bool Table_Contains(this string s) { return s.Length > 0; }
    }
}
