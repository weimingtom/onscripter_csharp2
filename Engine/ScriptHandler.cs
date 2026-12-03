using System;
using System.Text;
using System.IO;
using System.Collections.Generic;

namespace ONScripter
{
    public class OnsError : Exception
    {
        public OnsError(string message) : base(message) { }
    }

    /// <summary>Port of ScriptHandler — script storage, tokenizer, variables.</summary>
    public class ScriptHandler
    {
        public const int VARIABLE_RANGE = 4096;
        public const int MAX_ERRBUF_LEN = 512;

        public const int END_NONE = 0;
        public const int END_COMMA = 1;
        public const int END_1BYTE_CHAR = 2;
        public const int END_COMMA_READ = 4;

        public const int VAR_NONE = 0;
        public const int VAR_INT = 1;
        public const int VAR_ARRAY = 2;
        public const int VAR_STR = 4;
        public const int VAR_CONST = 8;
        public const int VAR_PTR = 16;

        public const int CMD_NONE = 0;
        public const int CMD_BUILTIN = 1;
        public const int CMD_TEXT = 2;
        public const int CMD_USERDEF = 3;
        public const int CMD_UNKNOWN = 4;

        public const int LATIN_SCRIPT = 1;
        public const int JAPANESE_SCRIPT = 2;
        public const int NO_SCRIPT_PREF = 0;

        public const int TEXT_TAB = 0x09;
        public const int TEXT_LF = 0x0A;
        public const int TEXT_VTAB = 0x0B;
        public const int TEXT_FF = 0x0C;
        public const int TEXT_CR = 0x0D;

        public const char TXTBTN_START = (char)0x01;
        public const char LEFT_PAREN = (char)0x02;
        public const char RIGHT_PAREN = (char)0x03;
        public const char TXTBTN_END = (char)0x04;
        public const char BACKSLASH = (char)0x1F;

        public const int LABEL_LOG = 0;
        public const int FILE_LOG = 1;

        public const int SCREEN_SIZE_640x480 = 0;
        public const int SCREEN_SIZE_800x600 = 1;
        public const int SCREEN_SIZE_400x300 = 2;
        public const int SCREEN_SIZE_320x240 = 3;

        public class LabelInfo
        {
            public string name = "";
            public int label_header;
            public int start_address;
            public int start_line;
            public int num_of_lines;
        }

        public class ArrayVariable
        {
            public ArrayVariable next;
            public int no;
            public int num_dim;
            public int[] dim = new int[20];
            public int[] data;

            public ArrayVariable Clone()
            {
                var a = new ArrayVariable { no = no, num_dim = num_dim };
                Array.Copy(dim, a.dim, 20);
                if (data != null)
                {
                    a.data = new int[data.Length];
                    Array.Copy(data, a.data, data.Length);
                }
                return a;
            }
        }

        public class VariableInfo
        {
            public int type;
            public int var_no;
            public ArrayVariable array = new ArrayVariable();
        }

        public class VariableData
        {
            public int num;
            public bool num_limit_flag;
            public int num_limit_upper;
            public int num_limit_lower;
            public string str;

            public VariableData() { reset(true); }

            public void reset(bool limit_reset_flag)
            {
                num = 0;
                if (limit_reset_flag) num_limit_flag = false;
                str = null;
            }
        }

        public class LogLink
        {
            public LogLink next;
            public string name;
        }

        public class LogInfo
        {
            public LogLink root_log = new LogLink();
            public LogLink current_log;
            public int num_logs;
            public string filename;

            public LogInfo() { current_log = root_log; }
        }

        public class TmpVariableData
        {
            public VariableInfo vi = new VariableInfo();
            public int num;
            public string str;
        }

        // ---- script buffer -------------------------------------------------
        public char[] script_buffer = new char[0];
        public int script_buffer_length;
        public int current_script;
        public int next_script;
        int pushed_current_script, pushed_next_script;
        int internal_current_script = -1, internal_next_script;
        int internal_end_status;
        VariableInfo internal_current_variable = new VariableInfo(), internal_pushed_variable = new VariableInfo();

        // ---- string buffers ------------------------------------------------
        char[] string_buffer = new char[2048];
        public int string_counter;
        char[] saved_string_buffer = new char[2048];
        int saved_string_counter;
        char[] gosub_string_buffer = new char[2048];
        int gosub_string_counter;
        int gosub_string_offset;

        // ---- labels --------------------------------------------------------
        LabelInfo[] label_info = new LabelInfo[0];
        public int num_of_labels;

        // ---- variables -----------------------------------------------------
        VariableData[] variable_data = new VariableData[VARIABLE_RANGE];
        class ExtendedVariableData
        {
            public int no;
            public VariableData vd = new VariableData();
        }
        ExtendedVariableData[] extended_variable_data = new ExtendedVariableData[1];
        int num_extended_variable_data;
        int max_extended_variable_data = 1;

        class Alias
        {
            public Alias next;
            public string alias;
            public int num;
            public string str;
        }
        readonly Alias root_num_alias = new Alias();
        Alias last_num_alias;
        readonly Alias root_str_alias = new Alias();
        Alias last_str_alias;

        ArrayVariable root_array_variable, current_array_variable;

        public VariableInfo current_variable = new VariableInfo();
        public VariableInfo pushed_variable = new VariableInfo();

        // ---- state ---------------------------------------------------------
        public int screen_size = SCREEN_SIZE_640x480;
        public int global_variable_border = 200;

        public string game_identifier;
        public string save_path;
        public string savedir;
        public int game_hash;

        public bool strict_warnings;
        public string current_cmd = "";
        public int current_cmd_type = CMD_NONE;
        public char[] errbuf = new char[MAX_ERRBUF_LEN];

        public BaseReader cBR;

        public int preferred_script, default_script, system_menu_script;

        public int[] rgosub_wait_pos = new int[0];
        public bool[] rgosub_wait_1byte = new bool[0];
        public int total_rgosub_wait_size;
        public int num_rgosub_waits;
        public int cur_rgosub_wait;

        public bool is_rgosub_click;
        public bool rgosub_click_newpage;
        public bool rgosub_1byte_mode;
        public bool ignore_textgosub_newline;

        // ---- private state -------------------------------------------------
        public DirPaths archive_path;
        string script_path;
        bool skip_enabled;
        bool kidokuskip_flag;
        byte[] kidoku_buffer;
        public bool text_flag = true;
        public int end_status;
        bool linepage_flag;
        bool textgosub_flag;
        public bool rgosub_flag;
        string clickstr_list;
        bool english_mode;

        byte[] key_table = new byte[256];
        bool key_table_flag;

        readonly LogInfo[] log_info = new LogInfo[2];
        TmpVariableData first_tmp_variable = new TmpVariableData();
        TmpVariableData last_tmp_variable;

        public ONScripterLabel ons;

        public static Encoding script_encoding = Encoding.GetEncoding(936);

        public ScriptHandler()
        {
            for (int i = 0; i < VARIABLE_RANGE; i++) variable_data[i] = new VariableData();
            last_num_alias = root_num_alias;
            last_str_alias = root_str_alias;
            log_info[LABEL_LOG] = new LogInfo { filename = "NScrllog.dat" };
            log_info[FILE_LOG] = new LogInfo { filename = "NScrflog.dat" };
            last_tmp_variable = first_tmp_variable;
            for (int i = 0; i < 256; i++) key_table[i] = (byte)i;
        }

        public void reset()
        {
            for (int i = 0; i < VARIABLE_RANGE; i++) variable_data[i].reset(true);

            extended_variable_data = new ExtendedVariableData[1];
            num_extended_variable_data = 0;
            max_extended_variable_data = 1;

            root_array_variable = current_array_variable = null;

            resetLog(log_info[LABEL_LOG]);
            resetLog(log_info[FILE_LOG]);

            root_num_alias.next = null;
            last_num_alias = root_num_alias;
            root_str_alias.next = null;
            last_str_alias = root_str_alias;

            end_status = END_NONE;
            kidokuskip_flag = false;
            text_flag = true;
            linepage_flag = false;
            english_mode = false;
            textgosub_flag = false;
            skip_enabled = false;
            clickstr_list = null;
            internal_current_script = -1;
            preferred_script = default_script;

            rgosub_wait_pos = new int[0];
            rgosub_wait_1byte = new bool[0];
            total_rgosub_wait_size = num_rgosub_waits = cur_rgosub_wait = 0;
            is_rgosub_click = rgosub_click_newpage = rgosub_1byte_mode = false;
        }

        // ---- helpers -------------------------------------------------------
        public static bool IS_TWO_BYTE(char c) { return c > 0x7f && !(c >= 0xFF61 && c <= 0xFF9F); }

        char at(int i) { return (i >= 0 && i < script_buffer.Length) ? script_buffer[i] : '\0'; }

        static void SKIP_SPACE(char[] s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t')) i++;
        }

        public void addStringBuffer(char ch)
        {
            if (string_counter + 1 >= string_buffer.Length)
            {
                var tmp = new char[string_buffer.Length * 2];
                Array.Copy(string_buffer, tmp, string_buffer.Length);
                string_buffer = tmp;
            }
            string_buffer[string_counter++] = ch;
            string_buffer[string_counter] = '\0';
        }

        public void trimStringBuffer(uint n)
        {
            string_counter -= (int)n;
            if (string_counter < 0) string_counter = 0;
            string_buffer[string_counter] = '\0';
        }

        public string getStringBuffer() { return new string(string_buffer, 0, Math.Min(string_counter, string_buffer.Length)); }
        public string getSavedStringBuffer() { return new string(saved_string_buffer, 0, Math.Min(saved_string_counter, saved_string_buffer.Length)); }

        public string saveStringBuffer()
        {
            string s = getStringBuffer();
            ensureSavedBuffer(s.Length + 1);
            s.CopyTo(0, saved_string_buffer, 0, s.Length);
            saved_string_counter = s.Length;
            saved_string_buffer[saved_string_counter] = '\0';
            return s;
        }

        void ensureSavedBuffer(int len)
        {
            if (saved_string_buffer.Length < len) saved_string_buffer = new char[len];
        }

        public void pushStringBuffer(int offset)
        {
            string s = getStringBuffer();
            if (gosub_string_buffer.Length < s.Length + 1) gosub_string_buffer = new char[s.Length + 1];
            s.CopyTo(0, gosub_string_buffer, 0, s.Length);
            gosub_string_counter = s.Length;
            gosub_string_offset = offset;
        }

        public int popStringBuffer()
        {
            ensureStringBufferSize(gosub_string_counter + 1);
            Array.Copy(gosub_string_buffer, string_buffer, gosub_string_counter);
            string_counter = gosub_string_counter;
            string_buffer[string_counter] = '\0';
            text_flag = true;
            return gosub_string_offset;
        }

        void ensureStringBufferSize(int len)
        {
            if (string_buffer.Length < len) string_buffer = new char[len];
        }

        int checkComma(ref int buf)
        {
            SKIP_SPACE(script_buffer, ref buf);
            if (at(buf) == ',')
            {
                end_status |= END_COMMA;
                buf++;
                SKIP_SPACE(script_buffer, ref buf);
            }
            return buf;
        }

        // ---- tokenizer -----------------------------------------------------
        public string readToken()
        {
            current_script = next_script;
            int buf = current_script;
            end_status = END_NONE;
            current_variable.type = VAR_NONE;
            num_rgosub_waits = cur_rgosub_wait = 0;
            text_flag = false;

            if (rgosub_flag && is_rgosub_click)
            {
                string_counter = 0;
                addStringBuffer(rgosub_click_newpage ? '\\' : '@');
                if (rgosub_1byte_mode) addStringBuffer('`');
                addRgosubWait(buf, rgosub_1byte_mode);
                text_flag = true;
                if (!rgosub_1byte_mode) SKIP_SPACE(script_buffer, ref buf);
            }
            else SKIP_SPACE(script_buffer, ref buf);

            markAsKidoku(buf);

            while (true)
            {
                if (!is_rgosub_click) string_counter = 0;
                char ch = at(buf);

                if (ch == ';' && !is_rgosub_click)
                {
                    while (ch != 0x0a && ch != '\0')
                    {
                        addStringBuffer(ch);
                        ch = at(++buf);
                    }
                }
                else if (is_rgosub_click || ch > 0x7f ||
                         (ch >= '0' && ch <= '9') ||
                         "\\/%?$[(`!#,{<>\"@".IndexOf(ch) >= 0)
                {
                    bool ignore_click_flag = false;
                    bool clickstr_flag = false;
                    bool in_pretext_tag = (ch == '[');
                    bool is_nscr_english = (english_mode && ch == '>');
                    if (is_nscr_english) ch = at(++buf);
                    bool in_1byte_mode = is_nscr_english;
                    if (is_rgosub_click) in_1byte_mode = rgosub_1byte_mode;

                    while (true)
                    {
                        if (rgosub_flag && num_rgosub_waits == total_rgosub_wait_size)
                        {
                            total_rgosub_wait_size *= 2;
                            if (total_rgosub_wait_size == 0) total_rgosub_wait_size = 4;
                            Array.Resize(ref rgosub_wait_pos, total_rgosub_wait_size);
                            Array.Resize(ref rgosub_wait_1byte, total_rgosub_wait_size);
                        }
                        int tmp = buf;
                        SKIP_SPACE(script_buffer, ref tmp);
                        if (!(is_nscr_english || in_1byte_mode) || at(tmp) == 0x0a || at(tmp) == '\0')
                        {
                            buf = tmp;
                            ch = at(buf);
                        }
                        if (ch == 0x0a || ch == '\0') break;

                        if (IS_TWO_BYTE(ch))
                        {
                            if (!in_pretext_tag && !ignore_click_flag && checkClickstr(buf) > 0)
                                clickstr_flag = true;
                            else
                                clickstr_flag = false;
                            addStringBuffer(ch);
                            ch = at(++buf);
                            if (clickstr_flag)
                            {
                                addStringBuffer('\\');
                                addStringBuffer('@');
                                if (textgosub_flag)
                                {
                                    int tmp2 = buf;
                                    SKIP_SPACE(script_buffer, ref tmp2);
                                    if (ignore_textgosub_newline && at(tmp2) == 0x0a) buf = tmp2 + 1;
                                    break;
                                }
                                if (rgosub_flag) addRgosubWait(buf, in_1byte_mode);
                            }
                            ignore_click_flag = clickstr_flag = false;
                        }
                        else
                        {
                            if (ch == '`')
                            {
                                addStringBuffer(ch);
                                ch = at(++buf);
                                if (!is_nscr_english) in_1byte_mode = !in_1byte_mode;
                            }
                            else if (in_pretext_tag && ch == ']')
                            {
                                addStringBuffer(ch);
                                ch = at(++buf);
                                in_pretext_tag = false;
                                in_1byte_mode = false;
                            }
                            else if (in_1byte_mode)
                            {
                                if (in_pretext_tag) { addStringBuffer(ch); ch = at(++buf); continue; }

                                if (ch == '$')
                                {
                                    if (at(buf + 1) == '$') ++buf;
                                    else
                                    {
                                        addStrVariable(ref buf);
                                        while (at(--buf) == ' ') { }
                                        ch = at(++buf);
                                        ignore_click_flag = false;
                                        continue;
                                    }
                                }
                                if (ch == '_' && checkClickstr(buf + 1) > 0)
                                {
                                    ignore_click_flag = true;
                                    ch = at(++buf);
                                    continue;
                                }
                                if (ch == '@' || ch == '\\')
                                {
                                    if (!ignore_click_flag)
                                    {
                                        addStringBuffer(ch);
                                        if (rgosub_flag) addRgosubWait(buf + 1, in_1byte_mode);
                                    }
                                    if (textgosub_flag)
                                    {
                                        ++buf;
                                        int tmp2 = buf;
                                        SKIP_SPACE(script_buffer, ref tmp2);
                                        if (ignore_textgosub_newline && at(tmp2) == 0x0a) buf = tmp2 + 1;
                                        break;
                                    }
                                    ch = at(++buf);
                                    continue;
                                }
                                if (!ignore_click_flag && checkClickstr(buf) > 0) clickstr_flag = true;
                                else clickstr_flag = false;

                                if (ch == '(') addStringBuffer(LEFT_PAREN);
                                else if (ch == ')') addStringBuffer(RIGHT_PAREN);
                                else if (ch == 0x0a || ch == '\0') break;
                                else addStringBuffer(ch);
                                ch = at(++buf);
                                if (clickstr_flag)
                                {
                                    addStringBuffer('\\');
                                    addStringBuffer('@');
                                    if (textgosub_flag) break;
                                    if (rgosub_flag) addRgosubWait(buf, in_1byte_mode);
                                }
                                ignore_click_flag = clickstr_flag = false;
                            }
                            else
                            {
                                if (in_pretext_tag) { addStringBuffer(ch); ch = at(++buf); continue; }
                                if (ch == '@' || ch == '\\')
                                {
                                    if (!ignore_click_flag)
                                    {
                                        addStringBuffer(ch);
                                        if (rgosub_flag) addRgosubWait(buf + 1, in_1byte_mode);
                                    }
                                    if (textgosub_flag)
                                    {
                                        ++buf;
                                        int tmp2 = buf;
                                        SKIP_SPACE(script_buffer, ref tmp2);
                                        if (ignore_textgosub_newline && at(tmp2) == 0x0a) buf = tmp2 + 1;
                                        break;
                                    }
                                    ch = at(++buf);
                                    continue;
                                }
                                if (ch == '%' || ch == '?') addIntVariable(ref buf);
                                else if (ch == '$') addStrVariable(ref buf);
                                else if (ch == '<') { addStringBuffer(TXTBTN_START); ch = at(++buf); }
                                else if (ch == '>') { addStringBuffer(TXTBTN_END); ch = at(++buf); }
                                else if (ch == '{')
                                {
                                    buf = parseVariableBlock(buf);
                                }
                                else
                                {
                                    if (ch == '_') ignore_click_flag = true;
                                    else ignore_click_flag = false;
                                    addStringBuffer(ch);
                                    buf++;
                                    if (at(buf) == ' ')
                                    {
                                        addStringBuffer(at(buf));
                                        buf++;
                                    }
                                }
                                ch = at(buf);
                                if (ch == 0x0a || ch == '\0') break;
                            }
                        }
                    }
                    text_flag = true;
                }
                else if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || ch == '_')
                {
                    do
                    {
                        if (ch >= 'A' && ch <= 'Z') ch = (char)(ch + 'a' - 'A');
                        addStringBuffer(ch);
                        ch = at(++buf);
                    }
                    while ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') ||
                           (ch >= '0' && ch <= '9') || ch == '_');
                }
                else if (ch == '*')
                {
                    return readLabel();
                }
                else if (ch == 0x0a && !is_rgosub_click)
                {
                    addStringBuffer(ch);
                    markAsKidoku(buf);
                    buf++;
                }
                else if (ch == '~' || ch == ':')
                {
                    addStringBuffer(ch);
                    markAsKidoku(buf);
                    buf++;
                }
                else if (ch != '\0')
                {
                    buf++;
                    continue;
                }

                is_rgosub_click = false;
                next_script = checkComma(ref buf);
                return getStringBuffer();
            }
        }

        void addRgosubWait(int pos, bool onebyte)
        {
            if (num_rgosub_waits >= total_rgosub_wait_size)
            {
                total_rgosub_wait_size = Math.Max(4, total_rgosub_wait_size * 2);
                Array.Resize(ref rgosub_wait_pos, total_rgosub_wait_size);
                Array.Resize(ref rgosub_wait_1byte, total_rgosub_wait_size);
            }
            rgosub_wait_1byte[num_rgosub_waits] = onebyte;
            rgosub_wait_pos[num_rgosub_waits++] = pos;
        }

        int parseVariableBlock(int buf)
        {
            buf++; // skip '{'
            int save_current = current_script, save_next = next_script;
            current_script = buf;
            next_script = buf;
            var list = new List<TmpVariableData>();

            while (at(buf) != '}' && at(buf) != '\0' && at(buf) != 0x0a)
            {
                readVariable();
                pushVariable();
                buf = next_script;
                var t = new TmpVariableData { vi = new VariableInfo { type = pushed_variable.type, var_no = pushed_variable.var_no, array = pushed_variable.array } };
                if ((t.vi.type & VAR_INT) != 0)
                {
                    t.num = parseIntExpression(ref buf);
                }
                else if ((t.vi.type & VAR_STR) != 0)
                {
                    var sb = new StringBuilder();
                    while (at(buf) != 0x0a && at(buf) != '\0' && at(buf) != ',' && at(buf) != '}')
                        sb.Append(at(buf++));
                    t.str = sb.ToString();
                }
                list.Add(t);
                next_script = checkComma(ref buf);
                buf = next_script;
                if ((end_status & END_COMMA) == 0) break;
            }
            end_status = END_NONE;
            current_variable.type = VAR_NONE;
            current_script = save_current;
            next_script = save_next;
            if (at(buf) == '}') buf++;

            foreach (var t in list)
            {
                if ((t.vi.type & VAR_INT) != 0) setInt(t.vi, t.num);
                else if ((t.vi.type & VAR_STR) != 0) getVariableData(t.vi.var_no).str = t.str;
            }
            return buf;
        }

        public string readName()
        {
            end_status = END_NONE;
            current_variable.type = VAR_NONE;
            current_script = next_script;
            SKIP_SPACE(script_buffer, ref current_script);
            int buf = current_script;
            string_counter = 0;

            char ch = at(buf);
            if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || ch == '_')
            {
                if (ch >= 'A' && ch <= 'Z') ch = (char)(ch + 'a' - 'A');
                addStringBuffer(ch);
                ch = at(++buf);
                while ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') ||
                       (ch >= '0' && ch <= '9') || ch == '_')
                {
                    if (ch >= 'A' && ch <= 'Z') ch = (char)(ch + 'a' - 'A');
                    addStringBuffer(ch);
                    ch = at(++buf);
                }
            }
            next_script = checkComma(ref buf);
            return getStringBuffer();
        }

        public string readColor(out bool is_color)
        {
            is_color = false;
            end_status = END_NONE;
            current_variable.type = VAR_NONE;
            current_script = next_script;
            SKIP_SPACE(script_buffer, ref current_script);
            int buf = current_script;
            string_counter = 0;
            addStringBuffer('#');
            char ch = at(++buf);
            int i;
            for (i = 0; i < 7; i++)
            {
                if ((ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F'))
                {
                    addStringBuffer(ch);
                    ch = at(++buf);
                }
                else break;
            }
            if (i != 6)
            {
                string_counter = 0;
                return "";
            }
            next_script = checkComma(ref buf);
            is_color = true;
            return getStringBuffer();
        }

        public string readColor() { 
        	bool _p;
        	return readColor(out _p);
        }

        public string readLabel()
        {
            end_status = END_NONE;
            current_variable.type = VAR_NONE;
            current_script = next_script;
            SKIP_SPACE(script_buffer, ref current_script);
            int buf = current_script;
            int tmp = -1;

            string_counter = 0;
            char ch = at(buf);
            if (ch == '$' || ch == '"' || ch == '`')
            {
                string parsed = parseStr(ref buf);
                tmp = buf;
                string_counter = 0;
                foreach (char c in parsed) addStringBuffer(c);
                ch = at(buf);
            }
            if (ch == '*')
            {
                while (ch == '*')
                {
                    addStringBuffer(ch);
                    ch = at(++buf);
                }
                SKIP_SPACE(script_buffer, ref buf);
                ch = at(buf);
                while ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') ||
                       (ch >= '0' && ch <= '9') || ch == '_')
                {
                    if (ch >= 'A' && ch <= 'Z') ch = (char)(ch + 'a' - 'A');
                    addStringBuffer(ch);
                    ch = at(++buf);
                }
            }
            string label = getStringBuffer();
            if (label.Length == 0)
            {
                int e = current_script;
                while (at(e) != '\0' && at(e) != 0x0a) e++;
                string bad = new string(script_buffer, current_script, e - current_script);
                errorAndExit("Invalid label specification '" + bad + "'");
            }
            if (tmp != -1) buf = tmp;
            next_script = checkComma(ref buf);
            return label;
        }

        public string readStr()
        {
            end_status = END_NONE;
            current_variable.type = VAR_NONE;
            current_script = next_script;
            SKIP_SPACE(script_buffer, ref current_script);
            int buf = current_script;

            var sb = new StringBuilder();
            while (true)
            {
                sb.Append(parseStr(ref buf));
                buf = checkComma(ref buf);
                if (at(buf) != '+') break;
                buf++;
            }
            next_script = buf;
            string_counter = 0;
            foreach (char c in sb.ToString()) addStringBuffer(c);
            return getStringBuffer();
        }

        public int readInt()
        {
            string_counter = 0;
            end_status = END_NONE;
            current_variable.type = VAR_NONE;
            current_script = next_script;
            SKIP_SPACE(script_buffer, ref current_script);
            int buf = current_script;
            int ret = parseIntExpression(ref buf);
            next_script = checkComma(ref buf);
            return ret;
        }

        public void skipToken()
        {
            SKIP_SPACE(script_buffer, ref current_script);
            int buf = current_script;
            bool quat_flag = false;
            bool text_flag2 = false;
            while (true)
            {
                char c = at(buf);
                if (c == 0x0a || (!quat_flag && !text_flag2 && (c == ':' || c == ';'))) break;
                if (c == '"') quat_flag = !quat_flag;
                if (IS_TWO_BYTE(c))
                {
                    buf += 2;
                    if (!quat_flag) text_flag2 = true;
                }
                else buf++;
            }
            if (text_flag2 && at(buf) == 0x0a) buf++;
            next_script = buf;
        }

        public void skipToEndOfLine()
        {
            int p = next_script;
            while (at(p) != '\0' && at(p) != 0x0a) p++;
            if (at(p) == 0x0a) p++;
            next_script = p;
        }

        public string readOperator()
        {
            int p = next_script;
            SKIP_SPACE(script_buffer, ref p);
            string[] ops = { "==", "!=", ">=", "<=", ">", "<" };
            foreach (var op in ops)
            {
                bool ok = true;
                for (int i = 0; i < op.Length; i++)
                    if (at(p + i) != op[i]) { ok = false; break; }
                if (ok)
                {
                    next_script = p + op.Length;
                    return op;
                }
            }
            return "";
        }

        public void setEnglishMode(bool val) { english_mode = val; }

        // ---- address helpers ----------------------------------------------
        public int getOffset(int pos) { return pos; }
        public int getAddress(int offset) { return offset; }
        public void setCurrent(int pos) { current_script = next_script = pos; }
        public void pushCurrent(int pos) { pushed_current_script = current_script; pushed_next_script = next_script; current_script = next_script = pos; }
        public void popCurrent() { current_script = pushed_current_script; next_script = pushed_next_script; }

        public void enterExternalScript(int pos)
        {
            internal_current_script = current_script; current_script = pos;
            internal_next_script = next_script; next_script = pos;
            internal_end_status = end_status;
            internal_current_variable = current_variable;
            internal_pushed_variable = pushed_variable;
        }

        public void leaveExternalScript()
        {
            current_script = internal_current_script;
            internal_current_script = -1;
            next_script = internal_next_script;
            end_status = internal_end_status;
            current_variable = internal_current_variable;
            pushed_variable = internal_pushed_variable;
        }

        public bool isExternalScript() { return internal_current_script != -1; }

        public int getLineByAddress(int address)
        {
            var label = getLabelByAddress(address);
            int addr = label.label_header, line = 0;
            while (address > addr)
            {
                if (at(addr) == 0x0a) line++;
                addr++;
            }
            return line;
        }

        public int getAddressByLine(int line)
        {
            var label = getLabelByLine(line);
            int l = line - label.start_line;
            int addr = label.label_header;
            while (l > 0)
            {
                while (at(addr) != 0x0a) addr++;
                addr++;
                l--;
            }
            return addr;
        }

        public LabelInfo getLabelByAddress(int address)
        {
            int i;
            for (i = 0; i < num_of_labels - 1; i++)
                if (label_info[i + 1].start_address > address) return label_info[i];
            return label_info[Math.Max(0, i)];
        }

        public LabelInfo getLabelByLine(int line)
        {
            int i;
            for (i = 0; i < num_of_labels - 1; i++)
                if (label_info[i + 1].start_line > line) return label_info[i];
            return label_info[Math.Max(0, i)];
        }

        public bool isName(string name)
        {
            string buf = getStringBuffer();
            return buf.StartsWith(name, StringComparison.Ordinal);
        }

        public bool isText() { return text_flag; }

        public bool compareString(string buf)
        {
            SKIP_SPACE(script_buffer, ref next_script);
            for (int i = 0; i < buf.Length; i++)
            {
                char ch = at(next_script + i);
                if (ch >= 'A' && ch <= 'Z') ch = (char)(ch + 'a' - 'A');
                if (ch != buf[i]) return false;
            }
            return true;
        }

        public void setEndStatus(int val) { end_status |= val; }
        public int getEndStatus() { return end_status; }
        public void toggle1ByteEndStatus()
        {
            if ((end_status & END_1BYTE_CHAR) != 0) end_status &= ~END_1BYTE_CHAR;
            else end_status |= END_1BYTE_CHAR;
        }

        public void skipLine(int no = 1)
        {
            for (int i = 0; i < no; i++)
            {
                while (at(current_script) != 0x0a) current_script++;
                current_script++;
            }
            next_script = current_script;
        }

        public void setLinepage(bool val) { linepage_flag = val; }

        // ---- kidoku --------------------------------------------------------
        public bool isKidoku() { return skip_enabled; }

        public void markAsKidoku(int address = -1)
        {
            if (!kidokuskip_flag || internal_current_script != -1) return;
            int offset = address >= 0 ? address : current_script;
            if (kidoku_buffer == null) return;
            int idx = offset / 8;
            if (idx >= kidoku_buffer.Length) return;
            bool was = (kidoku_buffer[idx] & (1 << (offset % 8))) != 0;
            skip_enabled = was;
            kidoku_buffer[idx] |= (byte)(1 << (offset % 8));
        }

        public void setKidokuskip(bool flag) { kidokuskip_flag = flag; }

        public void saveKidokuData()
        {
            try
            {
                if (kidoku_buffer == null) return;
                File.WriteAllBytes(combine(save_path, "kidoku.dat"), kidoku_buffer);
            }
            catch (Exception e) { Console.Error.WriteLine("can't write kidoku.dat: " + e.Message); }
        }

        public void loadKidokuData()
        {
            setKidokuskip(true);
            kidoku_buffer = new byte[script_buffer_length / 8 + 1];
            try
            {
                string path = combine(save_path, "kidoku.dat");
                if (File.Exists(path))
                {
                    var data = File.ReadAllBytes(path);
                    Array.Copy(data, kidoku_buffer, Math.Min(data.Length, kidoku_buffer.Length));
                }
            }
            catch (Exception e) { Console.Error.WriteLine("can't read kidoku.dat: " + e.Message); }
        }

        static string combine(string dir, string name)
        {
            if (string.IsNullOrEmpty(dir)) return name;
            return dir.EndsWith("\\") || dir.EndsWith("/") ? dir + name : dir + "\\" + name;
        }

        // ---- variables -----------------------------------------------------
        public void addIntVariable(ref int buf, bool no_zenkaku = false)
        {
            // buf points at '%' or '?'
            buf++;
            int no = parseInt(ref buf);
            VariableData vd = getVariableData(no);
            string s = getStringFromInteger(vd.num, -1, false, !no_zenkaku);
            foreach (char c in s) addStringBuffer(c);
        }

        public void addStrVariable(ref int buf)
        {
            buf++; // skip '$'
            int no = parseInt(ref buf);
            VariableData vd = getVariableData(no);
            if (vd.str != null)
                foreach (char c in vd.str) addStringBuffer(c);
        }

        public void enableTextgosub(bool val) { textgosub_flag = val; }
        public void enableRgosub(bool val)
        {
            rgosub_flag = val;
            if (rgosub_flag && rgosub_wait_pos.Length == 0)
            {
                total_rgosub_wait_size = 4;
                rgosub_wait_pos = new int[total_rgosub_wait_size];
                rgosub_wait_1byte = new bool[total_rgosub_wait_size];
            }
        }

        public void setClickstr(string list)
        {
            clickstr_list = list;
        }

        public int checkClickstr(int buf, bool recursive_flag = false)
        {
            char c0 = at(buf), c1 = at(buf + 1);
            if (c0 == '\\' && c1 == '@') return -2;
            if (c0 == '@' || c0 == '\\') return -1;

            if (clickstr_list == null) return 0;
            bool only_double_byte_check = true;
            int cb = 0;
            while (cb < clickstr_list.Length)
            {
                char c = clickstr_list[cb];
                if (c == '`')
                {
                    cb++;
                    only_double_byte_check = false;
                    continue;
                }
                if (!only_double_byte_check)
                {
                    if (!IS_TWO_BYTE(c) && !IS_TWO_BYTE(c0) && c == c0)
                    {
                        if (!recursive_flag && checkClickstr(buf + 1, true) != 0) return 0;
                        return 1;
                    }
                }
                if (IS_TWO_BYTE(c) && IS_TWO_BYTE(c0) && c == c0)
                {
                    if (!recursive_flag && checkClickstr(buf + 1, true) != 0) return 0;
                    return 2;
                }
                if (IS_TWO_BYTE(c) && cb + 1 < clickstr_list.Length) cb++;
                cb++;
            }
            return 0;
        }

        public int getIntVariable(VariableInfo var_info = null)
        {
            if (var_info == null) var_info = current_variable;
            if (var_info.type == VAR_INT) return getVariableData(var_info.var_no).num;
            if (var_info.type == VAR_ARRAY) return getArrayPtr(var_info.var_no, var_info.array, 0).Value;
            return 0;
        }

        public void readVariable(bool reread_flag = false)
        {
            end_status = END_NONE;
            current_variable.type = VAR_NONE;
            if (reread_flag) next_script = current_script;
            current_script = next_script;
            int buf = current_script;
            SKIP_SPACE(script_buffer, ref buf);

            bool ptr_flag = false;
            if (at(buf) == 'i' || at(buf) == 's') { ptr_flag = true; buf++; }

            if (at(buf) == '%')
            {
                buf++;
                current_variable.var_no = parseInt(ref buf);
                current_variable.type = VAR_INT;
            }
            else if (at(buf) == '?')
            {
                var av = new ArrayVariable();
                current_variable.var_no = parseArray(ref buf, av);
                current_variable.type = VAR_ARRAY;
                current_variable.array = av;
            }
            else if (at(buf) == '$')
            {
                buf++;
                current_variable.var_no = parseInt(ref buf);
                current_variable.type = VAR_STR;
            }
            if (ptr_flag) current_variable.type |= VAR_PTR;
            next_script = checkComma(ref buf);
        }

        public void setInt(VariableInfo var_info, int val, int offset = 0)
        {
            if ((var_info.type & VAR_INT) != 0) setNumVariable(var_info.var_no + offset, val);
            else if ((var_info.type & VAR_ARRAY) != 0) getArrayPtr(var_info.var_no, var_info.array, offset).Value = val;
            else errorAndExit("setInt: no integer variable.");
        }

        public void setStr(ref string dst, string src, int num = -1)
        {
            if (src == null) { dst = null; return; }
            dst = num >= 0 ? src.Substring(0, Math.Min(num, src.Length)) : src;
        }

        public void pushVariable() { pushed_variable = cloneVariable(current_variable); }

        static VariableInfo cloneVariable(VariableInfo v)
        {
            return new VariableInfo { 
        		type = v.type, 
        		var_no = v.var_no, 
        		array = v.array != null ? v.array.Clone() : new ArrayVariable() 
        	};
        }

        public void setNumVariable(int no, int val)
        {
            var vd = getVariableData(no);
            if (vd.num_limit_flag)
            {
                if (val < vd.num_limit_lower) val = vd.num_limit_lower;
                else if (val > vd.num_limit_upper) val = vd.num_limit_upper;
            }
            vd.num = val;
        }

        public string getStringFromInteger(int no, int num_column, bool is_zero_inserted = false, bool use_zenkaku = false)
        {
            int num_minus = 0;
            if (no < 0) { num_minus = 1; no = -no; }
            int num_digit = 1, no2 = no;
            while (no2 >= 10) { no2 /= 10; num_digit++; }

            if (num_column < 0) num_column = num_digit + num_minus;

            if (!use_zenkaku)
            {
                if (num_minus == 1) no = -no;
                if (is_zero_inserted) return no.ToString(new string('0', num_column));
                return no.ToString().PadLeft(num_column);
            }

            int num_space = 0;
            if (num_digit + num_minus <= num_column) num_space = num_column - (num_digit + num_minus);
            else
            {
                for (int i = 0; i < num_digit + num_minus - num_column; i++) no /= 10;
                num_digit -= num_digit + num_minus - num_column;
            }

            var sb = new StringBuilder();
            for (int i = 0; i < num_space; i++) sb.Append(is_zero_inserted ? '０' : '　');
            if (num_minus == 1) sb.Append('－');
            var digits = "０１２３４５６７８９";
            var rev = new char[num_digit];
            for (int i = 0; i < num_digit; i++) { rev[i] = digits[no % 10]; no /= 10; }
            for (int i = num_digit - 1; i >= 0; i--) sb.Append(rev[i]);
            return sb.ToString();
        }

        // ---- script loading ------------------------------------------------
        public int readScript(DirPaths path)
        {
            archive_path = path;
            string found = null;
            int encrypt_mode = 0;
            string script_path_dir = null;
            int n = 0;

            while (found == null && n < archive_path.get_num_paths())
            {
                string curpath = archive_path.get_path(n);
                if (File.Exists(curpath + "0.txt")) { found = "0.txt"; encrypt_mode = 0; }
                else if (File.Exists(curpath + "00.txt")) { found = "00.txt"; encrypt_mode = 0; }
                else if (File.Exists(curpath + "nscr_sec.dat")) { found = "nscr_sec.dat"; encrypt_mode = 2; }
                else if (File.Exists(curpath + "nscript.___")) { found = "nscript.___"; encrypt_mode = 3; }
                else if (File.Exists(curpath + "nscript.dat")) { found = "nscript.dat"; encrypt_mode = 1; }
                if (found != null)
                {
                    Console.Error.WriteLine("Script found: " + curpath + found);
                    script_path = curpath;
                    script_path_dir = curpath;
                }
                n++;
            }
            if (found == null)
            {
                simpleErrorAndExit("No game script found.", "Missing game data");
                return -1;
            }

            var bytes = new List<byte>();
            if (encrypt_mode > 0)
            {
                bytes.AddRange(readScriptBytes(script_path_dir + found, encrypt_mode));
            }
            else
            {
                for (int i = 0; i < 100; i++)
                {
                    string name = i + ".txt";
                    string full = script_path_dir + name;
                    if (!File.Exists(full))
                    {
                        name = i.ToString("00") + ".txt";
                        full = script_path_dir + name;
                    }
                    if (File.Exists(full)) bytes.AddRange(readScriptBytes(full, 0));
                }
            }

            // decode bytes to characters
            string decoded = DecodeScript(bytes.ToArray());
            script_buffer = decoded.ToCharArray();
            script_buffer_length = script_buffer.Length;
            if (script_buffer_length == 0 || script_buffer[script_buffer_length - 1] != '\n')
            {
                Array.Resize(ref script_buffer, script_buffer_length + 1);
                script_buffer[script_buffer_length] = '\n';
                script_buffer_length++;
            }

            // count labels
            num_of_labels = 0;
            bool newline_flag = true;
            for (int i = 0; i < script_buffer_length; i++)
            {
                char c = script_buffer[i];
                if (c == '*' && newline_flag) num_of_labels++;
                if (c == '\n') newline_flag = true;
                else if (c != ' ' && c != '\t') newline_flag = false;
            }

            if (game_identifier == null)
            {
                string gid = script_path_dir + "game.id";
                if (File.Exists(gid))
                {
                    try { game_identifier = File.ReadAllLines(gid)[0].Trim(); }
                    catch { }
                }
            }

            game_hash = script_buffer_length;

            // leading ;mode / ;value directives
            int buf = 1;
            while (script_buffer[0] == ';')
            {
                if (match(buf, "mode"))
                {
                    buf += 4;
                    if (match(buf, "800")) screen_size = SCREEN_SIZE_800x600;
                    else if (match(buf, "400")) screen_size = SCREEN_SIZE_400x300;
                    else if (match(buf, "320")) screen_size = SCREEN_SIZE_320x240;
                    else screen_size = SCREEN_SIZE_640x480;
                    buf += 3;
                }
                else if (match(buf, "value"))
                {
                    buf += 5;
                    SKIP_SPACE(script_buffer, ref buf);
                    global_variable_border = 0;
                    while (buf < script_buffer_length && script_buffer[buf] >= '0' && script_buffer[buf] <= '9')
                        global_variable_border = global_variable_border * 10 + script_buffer[buf++] - '0';
                }
                else break;
                if (script_buffer[buf] != ',')
                {
                    while (buf < script_buffer_length && script_buffer[buf++] != '\n') { }
                    break;
                }
                buf++;
            }

            if (buf < script_buffer_length && script_buffer[buf] == ';' && game_identifier == null)
            {
                buf++;
                while (buf < script_buffer_length && (script_buffer[buf] == ' ' || script_buffer[buf] == '\t')) ++buf;
                if (match(buf, "gameid "))
                {
                    buf += 7;
                    int start = buf;
                    while (buf < script_buffer_length && script_buffer[buf] != '\n') buf++;
                    game_identifier = new string(script_buffer, start, buf - start).Trim();
                }
            }

            return labelScript();
        }

        static bool match(char[] buf, string s)
        {
            if (buf.Length < s.Length) return false;
            for (int i = 0; i < s.Length; i++) if (buf[i] != s[i]) return false;
            return true;
        }

        bool match(int off, string s)
        {
            if (off + s.Length > script_buffer_length) return false;
            for (int i = 0; i < s.Length; i++) if (script_buffer[off + i] != s[i]) return false;
            return true;
        }

        public static string DecodeScript(byte[] data)
        {
            // Prefer UTF-8 when the data is valid UTF-8, otherwise use the configured codepage.
            try
            {
            	//FIXME:
                //var strict = new UTF8Encoding(false, true);//FIXME:
                var strict = Encoding.GetEncoding("gbk");
                return strict.GetString(data);
            }
            catch
            {
                return script_encoding.GetString(data);
            }
        }

        static byte[] readScriptBytes(string path, int encrypt_mode)
        {
            byte[] raw;
            try { raw = File.ReadAllBytes(path); }
            catch (Exception e) { throw new OnsError("can't open script " + path + ": " + e.Message); }

            byte[] magic = { 0x79, 0x57, 0x0d, 0x80, 0x04 };
            int magic_counter = 0;
            var result = new List<byte>(raw.Length + 16);
            bool cr_flag = false;

            for (int i = 0; i < raw.Length; i++)
            {
                byte ch = raw[i];
                if (encrypt_mode == 1) ch ^= 0x84;
                else if (encrypt_mode == 2)
                {
                    ch = (byte)((ch ^ magic[magic_counter++]) & 0xff);
                    if (magic_counter == 5) magic_counter = 0;
                }
                else if (encrypt_mode == 3) ch = (byte)(scriptKeyTableStatic[(byte)ch] ^ 0x84);

                if (cr_flag && ch != 0x0a)
                {
                    result.Add(0x0a);
                    cr_flag = false;
                }
                if (ch == 0x0d) { cr_flag = true; continue; }
                if (ch == 0x0a) { result.Add(0x0a); cr_flag = false; }
                else result.Add(ch);
            }
            result.Add(0x0a);
            return result.ToArray();
        }

        static byte[] scriptKeyTableStatic = new byte[0];

        public int labelScript()
        {
            int label_counter = -1;
            int current_line = 0;
            int buf = 0;
            label_info = new LabelInfo[num_of_labels + 1];
            for (int i = 0; i <= num_of_labels; i++) label_info[i] = new LabelInfo();

            while (buf < script_buffer_length)
            {
                SKIP_SPACE(script_buffer, ref buf);
                if (buf >= script_buffer_length) break;

                if (script_buffer[buf] == '*')
                {
                    setCurrent(buf);
                    readLabel();
                    label_info[++label_counter].name = getStringBuffer().Substring(1);
                    label_info[label_counter].label_header = buf;
                    label_info[label_counter].num_of_lines = 1;
                    label_info[label_counter].start_line = current_line;
                    buf = getNext();
                    if (at(buf) == 0x0a)
                    {
                        buf++;
                        SKIP_SPACE(script_buffer, ref buf);
                        current_line++;
                    }
                    label_info[label_counter].start_address = buf;
                }
                else
                {
                    if (label_counter >= 0) label_info[label_counter].num_of_lines++;
                    while (buf < script_buffer_length && script_buffer[buf] != 0x0a) buf++;
                    buf++;
                    current_line++;
                }
            }

            if (label_info.Length > num_of_labels) label_info[num_of_labels].start_address = -1;
            return 0;
        }

        public int getNext() { return next_script; }

        public LabelInfo lookupLabel(string label)
        {
            int i = findLabel(label);
            findAndAddLog(log_info[LABEL_LOG], label_info[i].name, true);
            return label_info[i];
        }

        public LabelInfo lookupLabelNext(string label)
        {
            int i = findLabel(label);
            if (i + 1 < num_of_labels)
            {
                findAndAddLog(log_info[LABEL_LOG], label_info[i + 1].name, true);
                return label_info[i + 1];
            }
            return label_info[num_of_labels];
        }

        int findLabel(string label)
        {
            string cap = label.ToLowerInvariant();
            for (int i = 0; i < num_of_labels; i++)
                if (label_info[i].name == cap) return i;
            errorAndExit("Label \"*" + label + "\" not found.", null, "Label Error");
            return -1;
        }

        public LogLink findAndAddLog(LogInfo info, string name, bool add_flag)
        {
            string capital = name.ToUpperInvariant().Replace('/', '\\');
            var cur = info.root_log.next;
            while (cur != null)
            {
                if (cur.name == capital) break;
                cur = cur.next;
            }
            if (!add_flag || cur != null) return cur;

            var link = new LogLink { name = capital };
            info.current_log.next = link;
            info.current_log = link;
            info.num_logs++;
            return link;
        }

        public void resetLog(LogInfo info)
        {
            info.root_log.next = null;
            info.current_log = info.root_log;
            info.num_logs = 0;
        }

        // ---- errors --------------------------------------------------------
        public void errorAndExit(string str, string detail = null, string title = null, bool is_warning = false)
        {
            processError(str, detail, title, is_warning, false);
        }

        public void simpleErrorAndExit(string str, string title = null, string detail = null, bool is_warning = false)
        {
            processError(str, detail, title, is_warning, true);
        }

        public void processError(string str, string title = null, string detail = null, bool is_warning = false, bool is_simple = false)
        {
            string type = is_warning ? "Warning" : "Fatal";
            if (title == null) title = "Error";
            Console.Error.WriteLine(" ***[" + type + "] " + title + ": " + str + " ***");
            if (detail != null) Console.Error.WriteLine("\t" + detail);

            if (is_warning && !strict_warnings) return;

            string message = str + (detail != null ? "\n" + detail : "");
            try {
            	if (ons != null) {
                	ons.doErrorBox(title, message, is_simple, is_warning);
            	}
            } catch {
            	
            }
            if (is_warning) return;
            throw new OnsError("" + title + ": " + str + "");
        }

        // ---- aliases -------------------------------------------------------
        public void addNumAlias(string str, int no)
        {
            last_num_alias.next = new Alias { alias = str, num = no };
            last_num_alias = last_num_alias.next;
        }

        public void addStrAlias(string str1, string str2)
        {
            last_str_alias.next = new Alias { alias = str1, str = str2 };
            last_str_alias = last_str_alias.next;
        }

        public bool findNumAlias(string str, out int value)
        {
            value = 0;
            var p = root_num_alias.next;
            while (p != null)
            {
                if (p.alias == str) { value = p.num; return true; }
                p = p.next;
            }
            return false;
        }

        public bool findStrAlias(string str, out string buffer)
        {
            buffer = null;
            var p = root_str_alias.next;
            while (p != null)
            {
                if (p.alias == str) { buffer = p.str; return true; }
                p = p.next;
            }
            return false;
        }

        public ArrayVariable getRootArrayVariable() { return root_array_variable; }

        public VariableData getVariableData(int no)
        {
            if (no >= 0 && no < VARIABLE_RANGE) return variable_data[no];

            for (int i = 0; i < num_extended_variable_data; i++)
                if (extended_variable_data[i].no == no) return extended_variable_data[i].vd;

            num_extended_variable_data++;
            if (num_extended_variable_data >= max_extended_variable_data)
            {
                var tmp = extended_variable_data;
                extended_variable_data = new ExtendedVariableData[max_extended_variable_data * 2];
                Array.Copy(tmp, extended_variable_data, max_extended_variable_data);
                max_extended_variable_data *= 2;
            }
            extended_variable_data[num_extended_variable_data - 1] = new ExtendedVariableData { no = no };
            return extended_variable_data[num_extended_variable_data - 1].vd;
        }

        // ---- expression parsing -------------------------------------------
        string parseStr(ref int buf)
        {
            SKIP_SPACE(script_buffer, ref buf);
            char c = at(buf);

            if (c == '(')
            {
                buf++;
                string first = parseStr(ref buf);
                SKIP_SPACE(script_buffer, ref buf);
                if (at(buf) != ')') errorAndExit("parseStr: missing ')'.");
                buf++;
                if (findAndAddLog(log_info[FILE_LOG], first, false) != null)
                {
                    string a = parseStr(ref buf);
                    parseStr(ref buf);
                    current_variable.type |= VAR_CONST;
                    return a;
                }
                parseStr(ref buf);
                string b = parseStr(ref buf);
                current_variable.type |= VAR_CONST;
                return b;
            }
            if (c == '$')
            {
                buf++;
                int no = parseInt(ref buf);
                var vd = getVariableData(no);
                current_variable.type = VAR_STR;
                current_variable.var_no = no;
                return vd.str ?? "";
            }
            if (c == '"')
            {
                buf++;
                var sb = new StringBuilder();
                while (at(buf) != '"' && at(buf) != 0x0a) sb.Append(at(buf++));
                if (at(buf) == '"') buf++;
                current_variable.type |= VAR_CONST;
                return sb.ToString();
            }
            if (c == '`')
            {
                buf++;
                var sb = new StringBuilder();
                while (at(buf) != '`' && at(buf) != 0x0a) sb.Append(at(buf++));
                if (at(buf) == '`') buf++;
                current_variable.type |= VAR_CONST;
                end_status |= END_1BYTE_CHAR;
                return sb.ToString();
            }
            if (c == '#')
            {
                var sb = new StringBuilder();
                for (int i = 0; i < 7 && buf < script_buffer_length; i++) sb.Append(at(buf++));
                current_variable.type = VAR_NONE;
                return sb.ToString();
            }
            if (c == '*')
            {
                var sb = new StringBuilder();
                sb.Append(at(buf++));
                SKIP_SPACE(script_buffer, ref buf);
                char ch = at(buf);
                while ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') ||
                       (ch >= '0' && ch <= '9') || ch == '_')
                {
                    if (ch >= 'A' && ch <= 'Z') ch = (char)(ch + 'a' - 'A');
                    sb.Append(ch);
                    ch = at(++buf);
                }
                current_variable.type |= VAR_CONST;
                return sb.ToString();
            }
            else
            {
                var sb = new StringBuilder();
                bool first_flag = true;
                while (true)
                {
                    if (sb.Length == 511) break;
                    char ch = at(buf);
                    if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || ch == '_')
                    {
                        if (ch >= 'A' && ch <= 'Z') ch = (char)(ch + 'a' - 'A');
                        first_flag = false;
                        sb.Append(ch);
                    }
                    else if (ch >= '0' && ch <= '9')
                    {
                        if (first_flag) errorAndExit("parseStr: string alias cannot start with a digit.");
                        first_flag = false;
                        sb.Append(ch);
                    }
                    else break;
                    buf++;
                }
                string alias = sb.ToString();
                if (alias.Length == 0)
                {
                    current_variable.type = VAR_NONE;
                    return "";
                }
                string val;
                if (!findStrAlias(alias, out val))
                    errorAndExit("Undefined string alias '" + alias + "'");
                current_variable.type |= VAR_CONST;
                return val ?? "";
            }
        }

        string lastParsedString = "";

        public int parseInt(ref int buf)
        {
            SKIP_SPACE(script_buffer, ref buf);
            char c = at(buf);

            if (c == '%')
            {
                buf++;
                current_variable.var_no = parseInt(ref buf);
                current_variable.type = VAR_INT;
                return getVariableData(current_variable.var_no).num;
            }
            if (c == '?')
            {
                var av = new ArrayVariable();
                current_variable.var_no = parseArray(ref buf, av);
                current_variable.type = VAR_ARRAY;
                current_variable.array = av;
                return getArrayPtr(current_variable.var_no, current_variable.array, 0).Value;
            }

            int buf_start = buf;
            bool direct_num_flag = false;
            bool num_alias_flag = false;
            int alias_no = 0;
            var alias = new StringBuilder();

            while (true)
            {
                char ch = at(buf);
                if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || ch == '_')
                {
                    if (ch >= 'A' && ch <= 'Z') ch = (char)(ch + 'a' - 'A');
                    if (direct_num_flag) break;
                    num_alias_flag = true;
                    alias.Append(ch);
                }
                else if (ch >= '0' && ch <= '9')
                {
                    if (!num_alias_flag) direct_num_flag = true;
                    if (direct_num_flag) alias_no = alias_no * 10 + ch - '0';
                    else alias.Append(ch);
                }
                else break;
                buf++;
            }

            if (buf == buf_start)
            {
                current_variable.type = VAR_NONE;
                return 0;
            }

            if (num_alias_flag)
            {
                if (!findNumAlias(alias.ToString(), out alias_no))
                {
                    current_variable.type = VAR_NONE;
                    buf = buf_start;
                    return 0;
                }
            }
            current_variable.type = VAR_INT | VAR_CONST;
            SKIP_SPACE(script_buffer, ref buf);
            return alias_no;
        }

        public int parseIntExpression(ref int buf)
        {
            var num = new int[3];
            var op = new int[2];

            SKIP_SPACE(script_buffer, ref buf);
            readNextOp(ref buf, false, ref op[0], ref num[0]);
            readNextOp(ref buf, true, ref op[0], ref num[1]);
            if (op[0] == 0) return num[0];

            while (true)
            {
                readNextOp(ref buf, true, ref op[1], ref num[2]);
                if (op[1] == 0) break;
                if ((op[0] & 0x04) == 0 && (op[1] & 0x04) != 0)
                    num[1] = calcArithmetic(num[1], op[1], num[2]);
                else
                {
                    num[0] = calcArithmetic(num[0], op[0], num[1]);
                    op[0] = op[1];
                    num[1] = num[2];
                }
            }
            return calcArithmetic(num[0], op[0], num[1]);
        }

        void readNextOp(ref int buf, bool has_op, ref int op, ref int num)
        {
            const int OP_INVALID = 0, OP_PLUS = 2, OP_MINUS = 3, OP_MULT = 4, OP_DIV = 5, OP_MOD = 6;
            bool minus_flag = false;
            SKIP_SPACE(script_buffer, ref buf);
            int buf_start = buf;

            if (has_op)
            {
                char c = at(buf);
                if (c == '+') op = OP_PLUS;
                else if (c == '-') op = OP_MINUS;
                else if (c == '*') op = OP_MULT;
                else if (c == '/') op = OP_DIV;
                else if (c == 'm' && at(buf + 1) == 'o' && at(buf + 2) == 'd' &&
                         (at(buf + 3) == ' ' || at(buf + 3) == '\t' || at(buf + 3) == '$' ||
                          at(buf + 3) == '%' || at(buf + 3) == '?' ||
                          (at(buf + 3) >= '0' && at(buf + 3) <= '9')))
                    op = OP_MOD;
                else { op = OP_INVALID; return; }

                if (op == OP_MOD) buf += 3;
                else buf++;
                SKIP_SPACE(script_buffer, ref buf);
            }
            else
            {
                if (at(buf) == '-') { minus_flag = true; buf++; SKIP_SPACE(script_buffer, ref buf); }
            }

            if (at(buf) == '(')
            {
                buf++;
                num = parseIntExpression(ref buf);
                if (minus_flag) num = -num;
                SKIP_SPACE(script_buffer, ref buf);
                if (at(buf) != ')') errorAndExit("Missing ')' in expression");
                buf++;
            }
            else
            {
                num = parseInt(ref buf);
                if (minus_flag) num = -num;
                if (current_variable.type == VAR_NONE)
                {
                    if (has_op) op = OP_INVALID;
                    buf = buf_start;
                }
            }
        }

        static int calcArithmetic(int num1, int op, int num2)
        {
            switch (op)
            {
                case 2: return num1 + num2;
                case 3: return num1 - num2;
                case 4: return num1 * num2;
                case 5: return num2 != 0 ? num1 / num2 : 0;
                case 6: return num2 != 0 ? num1 % num2 : 0;
            }
            return 0;
        }

        public int parseArray(ref int buf, ArrayVariable array)
        {
            SKIP_SPACE(script_buffer, ref buf);
            buf++; // skip '?'
            int no = parseInt(ref buf);
            SKIP_SPACE(script_buffer, ref buf);
            array.num_dim = 0;
            while (at(buf) == '[')
            {
                buf++;
                array.dim[array.num_dim] = parseIntExpression(ref buf);
                array.num_dim++;
                SKIP_SPACE(script_buffer, ref buf);
                if (at(buf) != ']') errorAndExit("parseArray: missing ']'.");
                buf++;
            }
            for (int i = array.num_dim; i < 20; i++) array.dim[i] = 0;
            return no;
        }

        public class IntRef
        {
            public int[] Array;
            public int Index;
            public int Value { get { return Array[Index]; } set { Array[Index] = value; } }
        }

        IntRef getArrayPtr(int no, ArrayVariable array, int offset)
        {
            var av = root_array_variable;
            while (av != null)
            {
                if (av.no == no) break;
                av = av.next;
            }
            if (av == null) errorAndExit("Undeclared array number " + no + "", null, "Array access error");

            int dim = 0, i;
            for (i = 0; i < av.num_dim; i++)
            {
                if (av.dim[i] <= array.dim[i]) errorAndExit("Array access out of bounds", "dim[i] <= array.dim[i]", "Array access error");
                dim = dim * av.dim[i] + array.dim[i];
            }
            if (av.dim[i - 1] <= array.dim[i - 1] + offset) errorAndExit("Array access out of bounds", "dim[i-1] <= array.dim[i-1] + offset", "Array access error");
            return new IntRef { Array = av.data, Index = dim + offset };
        }

        public void declareDim()
        {
            current_script = next_script;
            int buf = current_script;

            if (current_array_variable != null)
            {
                current_array_variable.next = new ArrayVariable();
                current_array_variable = current_array_variable.next;
            }
            else
            {
                root_array_variable = new ArrayVariable();
                current_array_variable = root_array_variable;
            }

            var array = new ArrayVariable();
            current_array_variable.no = parseArray(ref buf, array);

            int dim = 1;
            current_array_variable.num_dim = array.num_dim;
            for (int i = 0; i < array.num_dim; i++)
            {
                current_array_variable.dim[i] = array.dim[i] + 1;
                dim *= array.dim[i] + 1;
            }
            current_array_variable.data = new int[Math.Max(1, dim)];
            next_script = buf;
        }

        // ---- file io -------------------------------------------------------
        public FileStream fopen(string path, string mode, bool save = false, bool usesavedir = false)
        {
            string full = null;
            if (usesavedir && savedir != null) full = savedir + path;
            else if (save) full = save_path + path;
            else
            {
                for (int n = 0; n < archive_path.get_num_paths(); n++)
                {
                    string candidate = archive_path.get_path(n) + path;
                    if (File.Exists(candidate)) { full = candidate; break; }
                }
            }
            if (full == null) return null;
            try
            {
                return new FileStream(full, mode.Contains("w") ? FileMode.Create : FileMode.Open,
                                      mode.Contains("w") ? FileAccess.Write : FileAccess.Read);
            }
            catch { return null; }
        }

        public FileStream fopen(string root, string path, string mode)
        {
            try
            {
                return new FileStream(root + path, mode.Contains("w") ? FileMode.Create : FileMode.Open,
                                      mode.Contains("w") ? FileAccess.Write : FileAccess.Read);
            }
            catch { return null; }
        }

        public void setSavedir(string dir)
        {
            savedir = save_path + dir + "\\";
            try { Directory.CreateDirectory(savedir); } catch { }
        }

        public void setKeyTable(byte[] table)
        {
            if (table != null)
            {
                key_table_flag = true;
                Array.Copy(table, key_table, 256);
                scriptKeyTableStatic = (byte[])key_table.Clone();
            }
            else
            {
                key_table_flag = false;
                for (int i = 0; i < 256; i++) key_table[i] = (byte)i;
            }
        }

        public void setOns(ONScripterLabel newons) { ons = newons; }
    }
}
