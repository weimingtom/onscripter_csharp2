using System;
using System.Collections.Generic;

namespace ONScripter
{
    /// <summary>Port of FontInfo.h/.cpp — font metrics and cursor position.</summary>
    public sealed class Fontinfo
    {
        public const int YOKO_MODE = 0;
        public const int TATE_MODE = 1;

        public object ttf_font;

        public uchar3 color;
        public uchar3 on_color, off_color, nofile_color;
        public int[] font_size_xy = new int[2];
        public int[] top_xy = new int[2];
        public int[] num_xy = new int[2];
        public int[] xy = new int[2];
        public int[] pitch_xy = new int[2];
        public int wait_time;
        public bool is_bold;
        public bool is_shadow;
        public bool is_transparent;
        public bool is_newline_accepted;
        public uchar3 window_color;

        public int[] line_offset_xy = new int[2];
        public int[] ruby_offset_xy = new int[2];
        public bool rubyon_flag;
        public int tateyoko_mode;

        static readonly Dictionary<string, object> font_cache = new Dictionary<string, object>();

        public Fontinfo()
        {
            ttf_font = null;

            color = new uchar3(0xff, 0xff, 0xff);
            on_color = new uchar3(0xff, 0xff, 0xff);
            off_color = new uchar3(0xaa, 0xaa, 0xaa);
            nofile_color = new uchar3(0x55, 0x55, 0x99);

            reset();
        }

        public void reset()
        {
            tateyoko_mode = YOKO_MODE;
            rubyon_flag = false;
            ruby_offset_xy[0] = ruby_offset_xy[1] = 0;
            clear();

            is_bold = true;
            is_shadow = true;
            is_transparent = true;
            is_newline_accepted = false;
        }

        public object openFont(string font_file, int ratio1, int ratio2)
        {
            int font_size;
            if (font_size_xy[0] < font_size_xy[1]) font_size = font_size_xy[0];
            else font_size = font_size_xy[1];

            int pixel_size = font_size * ratio1 / ratio2;
            string key = (font_file ?? "") + "|" + pixel_size;
            object font;
            if (!font_cache.TryGetValue(key, out font))
            {
                font = TTF.OpenFont(font_file, pixel_size);
                font_cache[key] = font;
            }

            ttf_font = font;
            return font;
        }

        public void setTateyokoMode(int mode)
        {
            tateyoko_mode = mode;
            clear();
        }

        public int getTateyokoMode() { return tateyoko_mode; }

        public int getRemainingLine()
        {
            if (tateyoko_mode == YOKO_MODE) return num_xy[1] - xy[1] / 2;
            return num_xy[1] - num_xy[0] + xy[0] / 2 + 1;
        }

        public int x() { return xy[0] * pitch_xy[0] / 2 + top_xy[0] + line_offset_xy[0] + ruby_offset_xy[0]; }
        public int y() { return xy[1] * pitch_xy[1] / 2 + top_xy[1] + line_offset_xy[1] + ruby_offset_xy[1]; }

        public void setXY(int x = -1, int y = -1)
        {
            if (x != -1) xy[0] = x * 2;
            if (y != -1) xy[1] = y * 2;
        }

        public void clear()
        {
            if (tateyoko_mode == YOKO_MODE) setXY(0, 0);
            else setXY(num_xy[0] - 1, 0);
            line_offset_xy[0] = line_offset_xy[1] = 0;
            setRubyOnFlag(rubyon_flag);
        }

        public void newLine()
        {
            if (tateyoko_mode == YOKO_MODE)
            {
                xy[0] = 0;
                xy[1] += 2;
            }
            else
            {
                xy[0] -= 2;
                xy[1] = 0;
            }
            line_offset_xy[0] = line_offset_xy[1] = 0;
        }

        public void setLineArea(int num)
        {
            num_xy[tateyoko_mode] = num;
            num_xy[1 - tateyoko_mode] = 1;
        }

        public bool isEndOfLine(int margin = 0)
        {
            if (pitch_xy[tateyoko_mode] == 0) return false;

            int offset = 2 * line_offset_xy[tateyoko_mode] / pitch_xy[tateyoko_mode];
            if (((2 * line_offset_xy[tateyoko_mode]) % pitch_xy[tateyoko_mode]) > 0) offset++;
            if (xy[tateyoko_mode] + offset + margin >= num_xy[tateyoko_mode] * 2) return true;

            return false;
        }

        public bool isLineEmpty() { return xy[tateyoko_mode] == 0; }

        public void advanceCharInHankaku(int offset) { xy[tateyoko_mode] += offset; }
        public void addLineOffset(int offset) { line_offset_xy[tateyoko_mode] += offset; }

        public void setRubyOnFlag(bool flag)
        {
            rubyon_flag = flag;
            ruby_offset_xy[0] = ruby_offset_xy[1] = 0;
            if (rubyon_flag && tateyoko_mode == TATE_MODE)
                ruby_offset_xy[0] = font_size_xy[0] - pitch_xy[0];
            if (rubyon_flag && tateyoko_mode == YOKO_MODE)
                ruby_offset_xy[1] = pitch_xy[1] - font_size_xy[1];
        }

        public Rect calcUpdatedArea(int[] start_xy, int ratio1, int ratio2)
        {
            var rect = new Rect();

            if (tateyoko_mode == YOKO_MODE)
            {
                if (start_xy[1] == xy[1])
                {
                    rect.x = top_xy[0] + pitch_xy[0] * start_xy[0] / 2;
                    rect.w = pitch_xy[0] * (xy[0] - start_xy[0]) / 2 + 1;
                }
                else
                {
                    rect.x = top_xy[0];
                    rect.w = pitch_xy[0] * num_xy[0];
                }
                rect.y = top_xy[1] + start_xy[1] * pitch_xy[1] / 2;
                rect.h = pitch_xy[1] * (xy[1] - start_xy[1] + 2) / 2;
            }
            else
            {
                rect.x = top_xy[0] + pitch_xy[0] * xy[0] / 2;
                rect.w = pitch_xy[0] * (start_xy[0] - xy[0] + 2) / 2;
                if (start_xy[0] == xy[0])
                {
                    rect.y = top_xy[1] + pitch_xy[1] * start_xy[1] / 2;
                    rect.h = pitch_xy[1] * (xy[1] - start_xy[1]) / 2 + 1;
                }
                else
                {
                    rect.y = top_xy[1];
                    rect.h = pitch_xy[1] * num_xy[1];
                }
                num_xy[0] = (xy[0] - start_xy[0]) / 2 + 1;
            }

            rect.x = rect.x * ratio1 / ratio2;
            rect.y = rect.y * ratio1 / ratio2;
            rect.w = (rect.w * ratio1 % ratio2 == 0) ? rect.w * ratio1 / ratio2 : rect.w * ratio1 / ratio2 + 1;
            rect.h = (rect.h * ratio1 % ratio2 == 0) ? rect.h * ratio1 / ratio2 : rect.h * ratio1 / ratio2 + 1;

            return rect;
        }

        public void addShadeArea(ref Rect rect, int[] shade_distance)
        {
            if (is_shadow)
            {
                if (shade_distance[0] > 0) rect.w += shade_distance[0];
                else { rect.x += shade_distance[0]; rect.w -= shade_distance[0]; }
                if (shade_distance[1] > 0) rect.h += shade_distance[1];
                else { rect.y += shade_distance[1]; rect.h -= shade_distance[1]; }
            }
        }

        public int initRuby(Fontinfo body_info, int body_count, int ruby_count)
        {
            top_xy[0] = body_info.x();
            top_xy[1] = body_info.y();
            pitch_xy[0] = font_size_xy[0];
            pitch_xy[1] = font_size_xy[1];

            int margin = 0;

            if (tateyoko_mode == YOKO_MODE)
            {
                top_xy[1] -= font_size_xy[1];
                num_xy[0] = ruby_count;
                num_xy[1] = 1;
            }
            else
            {
                top_xy[0] += body_info.font_size_xy[0];
                num_xy[0] = 1;
                num_xy[1] = ruby_count;
            }

            if (ruby_count * font_size_xy[tateyoko_mode] >= body_count * body_info.pitch_xy[tateyoko_mode])
            {
                margin = (ruby_count * font_size_xy[tateyoko_mode] - body_count * body_info.pitch_xy[tateyoko_mode] + 1) / 2;
            }
            else
            {
                int offset = 0;
                if (ruby_count > 0)
                    offset = (body_count * body_info.pitch_xy[tateyoko_mode] - ruby_count * font_size_xy[tateyoko_mode]) / ruby_count;
                top_xy[tateyoko_mode] += (offset + 1) / 2;
                pitch_xy[tateyoko_mode] += offset;
            }

            clear();
            return margin;
        }
    }
}
