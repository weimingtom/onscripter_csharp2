using System;
using System.Drawing;

namespace ONScripter
{
    /// <summary>Port of AnimationInfo — image storage, animation, blending.</summary>
    public class AnimationInfo
    {
        public const int TRANS_ALPHA = 1;
        public const int TRANS_TOPLEFT = 2;
        public const int TRANS_COPY = 3;
        public const int TRANS_STRING = 4;
        public const int TRANS_DIRECT = 5;
        public const int TRANS_PALLETTE = 6;
        public const int TRANS_TOPRIGHT = 7;
        public const int TRANS_MASK = 8;
        public const int TRANS_LAYER = 9;

        public const int BLEND_NORMAL = 0;
        public const int BLEND_ADD = 1;
        public const int BLEND_SUB = 2;

        public const int TRANSBTN_CUTOFF = 15;

        const uint RMASK = 0x00ff0000;
        const uint GMASK = 0x0000ff00;
        const uint BMASK = 0x000000ff;
        const uint AMASK = 0xff000000;
        const uint RGBMASK = 0x00ffffff;
        const uint MEDGRAY = 0x00888888;

        static readonly uint[] inv_alpha_lut = new uint[512];

        static AnimationInfo()
        {
            inv_alpha_lut[0] = 255;
            for (int i = 1; i < 255; i++)
                inv_alpha_lut[i] = (uint)(0xffff / i);
        }

        public bool is_copy;
        public bool stale_image = true;

        public Rect orig_pos;
        public Rect pos;

        public int trans_mode;
        public uchar3 direct_color;
        public int pallette_number;
        public uchar3 color;
        public int num_of_cells;
        public int current_cell;
        public int direction;
        public int[] duration_list;
        public uchar3[] color_list;
        public int loop_mode;
        public bool is_animatable;
        public bool is_single_line;
        public bool is_tight_region;
        public bool is_ruby_drawable;
        public bool skip_whitespace;
        public int layer_no;

        public string file_name;
        public string mask_file_name;

        public bool visible;
        public bool abs_flag;
        public bool affine_flag;
        public int trans;
        public string image_name;
        public Surface image_surface;
        public byte[] alpha_buf;

        public int scale_x, scale_y, rot;
        public int[][] mat = new int[2][] { new int[2], new int[2] };
        public int[][] inv_mat = new int[2][] { new int[2], new int[2] };
        public int[][] corner_xy = new int[4][] { new int[2], new int[2], new int[2], new int[2] };
        public Rect bounding_rect;

        public int blending_mode;
        public int cos_i, sin_i;

        public int[] font_size_xy = new int[2];
        public int font_pitch;
        public int remaining_time;

        public int param;
        public int max_param;
        public int max_width;

        public AnimationInfo()
        {
            reset();
        }

        public AnimationInfo(AnimationInfo anim)
        {
            deepcopyTag(anim);
            is_copy = false;
        }

        public void reset()
        {
            remove();

            trans = 256;
            orig_pos = new Rect(0, 0, 0, 0);
            pos = new Rect(0, 0, 0, 0);
            visible = false;
            abs_flag = true;
            scale_x = scale_y = rot = 0;
            blending_mode = BLEND_NORMAL;

            font_size_xy[0] = font_size_xy[1] = -1;
            font_pitch = -1;

            mat[0][0] = 1024; mat[0][1] = 0;
            mat[1][0] = 0; mat[1][1] = 1024;

            layer_no = -1;
        }

        public void deleteImageName()
        {
            image_name = null;
        }

        public void setImageName(string name)
        {
            deleteImageName();
            image_name = name;
        }

        public void deleteImage()
        {
            if (!is_copy)
            {
            	if (image_surface != null) {
            		image_surface.Dispose();
            	}
            }
            image_surface = null;
            alpha_buf = null;
            stale_image = true;
        }

        public void remove()
        {
            deleteImageName();
            deleteImage();
            removeTag();
        }

        public void removeTag()
        {
            if (!is_copy)
            {
                duration_list = null;
                color_list = null;
                file_name = null;
                mask_file_name = null;
            }
            duration_list = null;
            color_list = null;
            file_name = null;
            mask_file_name = null;
            current_cell = 0;
            num_of_cells = 0;
            remaining_time = 0;
            is_animatable = false;
            is_single_line = true;
            is_tight_region = true;
            is_ruby_drawable = false;
            skip_whitespace = true;
            direction = 1;
            color = new uchar3(0, 0, 0);
        }

        public void deepcopyTag(AnimationInfo anim)
        {
            if (this == anim) return;
            reset();
            is_copy = false;
            stale_image = anim.stale_image;
            orig_pos = anim.orig_pos;
            pos = anim.pos;
            trans_mode = anim.trans_mode;
            direct_color = anim.direct_color;
            pallette_number = anim.pallette_number;
            color = anim.color;
            num_of_cells = anim.num_of_cells;
            current_cell = anim.current_cell;
            direction = anim.direction;
            loop_mode = anim.loop_mode;
            is_animatable = anim.is_animatable;
            is_single_line = anim.is_single_line;
            is_tight_region = anim.is_tight_region;
            is_ruby_drawable = anim.is_ruby_drawable;
            skip_whitespace = anim.skip_whitespace;
            layer_no = anim.layer_no;
            visible = anim.visible;
            abs_flag = anim.abs_flag;
            affine_flag = anim.affine_flag;
            trans = anim.trans;
            scale_x = anim.scale_x; scale_y = anim.scale_y; rot = anim.rot;
            blending_mode = anim.blending_mode;
            font_size_xy[0] = anim.font_size_xy[0];
            font_size_xy[1] = anim.font_size_xy[1];
            font_pitch = anim.font_pitch;
            remaining_time = anim.remaining_time;
            param = anim.param;
            max_param = anim.max_param;
            max_width = anim.max_width;
            for (int i = 0; i < 2; i++)
                for (int j = 0; j < 2; j++) { mat[i][j] = anim.mat[i][j]; inv_mat[i][j] = anim.inv_mat[i][j]; }
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 2; j++) corner_xy[i][j] = anim.corner_xy[i][j];
            bounding_rect = anim.bounding_rect;

            if (anim.duration_list != null)
            {
                duration_list = new int[num_of_cells];
                Array.Copy(anim.duration_list, duration_list, num_of_cells);
            }
            if (anim.color_list != null)
            {
                color_list = new uchar3[num_of_cells];
                Array.Copy(anim.color_list, color_list, num_of_cells);
            }
            image_name = anim.image_name;
            file_name = anim.file_name;
            mask_file_name = anim.mask_file_name;
            image_surface = null;
            alpha_buf = null;
        }

        public void deepcopy(AnimationInfo anim)
        {
            if (this == anim) return;
            deepcopyTag(anim);
            if (anim.image_surface != null)
            {
                int w = anim.image_surface.w, h = anim.image_surface.h;
                allocImage(w, h);
                copySurface(anim.image_surface, null, null);
            }
        }

        public bool proceedAnimation()
        {
            bool is_changed = false;

            if (loop_mode != 3 && num_of_cells > 1)
            {
                current_cell += direction;
                is_changed = true;
            }

            if (current_cell < 0)
            {
                current_cell = 1;
                direction = 1;
            }
            else if (current_cell >= num_of_cells)
            {
                if (loop_mode == 0) current_cell = 0;
                else if (loop_mode == 1)
                {
                    current_cell = num_of_cells - 1;
                    is_changed = false;
                }
                else
                {
                    current_cell = num_of_cells - 2;
                    direction = -1;
                }
            }
            if (duration_list != null && current_cell >= 0 && current_cell < duration_list.Length)
                remaining_time = duration_list[current_cell];

            return is_changed;
        }

        public void setCell(int cell)
        {
            if (cell < 0) cell = 0;
            else if (cell >= num_of_cells) cell = num_of_cells - 1;
            current_cell = cell;
        }

        public static int doClipping(ref Rect dst, Rect clip, out Rect clipped)
        {
            clipped = new Rect(0, 0, 0, 0);

            if (dst.x >= clip.x + clip.w || dst.x + dst.w <= clip.x ||
                dst.y >= clip.y + clip.h || dst.y + dst.h <= clip.y)
                return -1;

            if (dst.x < clip.x)
            {
                dst.w -= clip.x - dst.x;
                clipped.x = clip.x - dst.x;
                dst.x = clip.x;
            }
            if (clip.x + clip.w < dst.x + dst.w)
                dst.w = clip.x + clip.w - dst.x;

            if (dst.y < clip.y)
            {
                dst.h -= clip.y - dst.y;
                clipped.y = clip.y - dst.y;
                dst.y = clip.y;
            }
            if (clip.y + clip.h < dst.y + dst.h)
                dst.h = clip.y + clip.h - dst.y;

            clipped.w = dst.w;
            clipped.h = dst.h;
            return 0;
        }

        public static int doClipping(ref Rect dst, Rect clip) {
        	Rect _p;
        	return doClipping(ref dst, clip, out _p); 
        }

        public static int doClippingCheck(Rect dst, Rect clip) { return doClipping(ref dst, clip); }

        public Rect findOpaquePoint(Rect? clip)
        {
            if (image_surface == null) return new Rect(0, 0, 0, 0);
            int cell_width = image_surface.w / Math.Max(1, num_of_cells);
            Rect cliprect = new Rect(0, 0, cell_width, image_surface.h);
            if (clip.HasValue && clip.Value.w > 0) cliprect = clip.Value;

            Rect ret = new Rect(0, 0, 0, 0);
            for (int i = cliprect.y; i < cliprect.h; i++)
            {
                for (int j = cliprect.x; j < cliprect.w; j++)
                {
                    int alpha = (int)((image_surface.pixels32[image_surface.w * i + j] >> 24) & 0xff);
                    if (alpha > TRANSBTN_CUTOFF)
                    {
                        ret.x = j; ret.y = i;
                        i = cliprect.h;
                        break;
                    }
                }
            }

            int xstart = ret.x;
            for (int i = ret.y; i < cliprect.h; i++)
            {
                for (int j = xstart; j < cliprect.w; j++)
                {
                    bool is_opaque = true;
                    for (int k = 0; k < num_of_cells; k++)
                    {
                        int alpha = (int)((image_surface.pixels32[image_surface.w * i + cell_width * k + j] >> 24) & 0xff);
                        if (alpha <= TRANSBTN_CUTOFF) { is_opaque = false; break; }
                    }
                    if (is_opaque)
                    {
                        ret.x = j; ret.y = i;
                        i = cliprect.h;
                        break;
                    }
                    xstart = cliprect.x;
                }
            }
            return ret;
        }

        public int getPixelAlpha(int x, int y)
        {
            if (image_surface == null) return 0;
            int total_width = image_surface.w;
            int idx = total_width * current_cell / Math.Max(1, num_of_cells) + total_width * y + x;
            if (idx < 0 || idx >= image_surface.pixels32.Length) return 0;
            return (int)((image_surface.pixels32[idx] >> 24) & 0xff);
        }

        public void blendOnSurface(Surface dst_surface, int dst_x, int dst_y, Rect clip, int alpha = 256)
        {
            if (image_surface == null) return;

            Rect dst_rect = new Rect(dst_x, dst_y, pos.w, pos.h);
            Rect src_rect;
            if (doClipping(ref dst_rect, clip, out src_rect) != 0) return;
            if (dst_rect.w <= 0 || dst_rect.h <= 0) return;

            int total_width = image_surface.w;
            int cell_offset = total_width * current_cell / Math.Max(1, num_of_cells);
            int dst_w = dst_surface.w;

            for (int i = 0; i < dst_rect.h; i++)
            {
                int src_row = (src_rect.y + i) * total_width + cell_offset + src_rect.x;
                int dst_row = (dst_rect.y + i) * dst_w + dst_rect.x;
                if (src_row < 0 || src_row + src_rect.w > image_surface.pixels32.Length) continue;
                if (dst_row < 0 || dst_row + dst_rect.w > dst_surface.pixels32.Length) continue;

                for (int j = 0; j < dst_rect.w; j++)
                {
                    uint sp = image_surface.pixels32[src_row + j];
                    if (blending_mode == BLEND_NORMAL)
                    {
                        if (trans_mode == TRANS_COPY && alpha == 256)
                            dst_surface.pixels32[dst_row + j] = (sp & RGBMASK) | 0xff000000;
                        else if (alpha != 0)
                            dst_surface.pixels32[dst_row + j] = BlendNormal(dst_surface.pixels32[dst_row + j], sp, alpha);
                    }
                    else if (blending_mode == BLEND_ADD)
                        dst_surface.pixels32[dst_row + j] = BlendAdd(dst_surface.pixels32[dst_row + j], sp, alpha);
                    else if (blending_mode == BLEND_SUB)
                        dst_surface.pixels32[dst_row + j] = BlendSub(dst_surface.pixels32[dst_row + j], sp, alpha);
                }
            }
        }

        static uint BlendNormal(uint d, uint s, int alpha)
        {
            int sa = (int)((s >> 24) & 0xff);
            int a = sa * alpha >> 8;
            if (a <= 0) return d;
            if (a >= 255) return s | 0xff000000;
            int ia = 255 - a;
            int dr = (int)((d >> 16) & 0xff), dg = (int)((d >> 8) & 0xff), db = (int)(d & 0xff);
            int sr = (int)((s >> 16) & 0xff), sg = (int)((s >> 8) & 0xff), sb = (int)(s & 0xff);
            int r = (sr * a + dr * ia) / 255;
            int g = (sg * a + dg * ia) / 255;
            int b = (sb * a + db * ia) / 255;
            return 0xff000000u | (uint)(r << 16 | g << 8 | b);
        }

        static uint BlendAdd(uint d, uint s, int alpha)
        {
            if ((s & RGBMASK) == 0 || alpha == 0) return d;
            int a = ((int)((s >> 24) & 0xff) * alpha) >> 8;
            int dr = (int)((d >> 16) & 0xff), dg = (int)((d >> 8) & 0xff), db = (int)(d & 0xff);
            int sr = (int)((s >> 16) & 0xff), sg = (int)((s >> 8) & 0xff), sb = (int)(s & 0xff);
            int r = dr + (sr * a >> 8); if (r > 255) r = 255;
            int g = dg + (sg * a >> 8); if (g > 255) g = 255;
            int b = db + (sb * a >> 8); if (b > 255) b = 255;
            return (d & AMASK) | (uint)(r << 16 | g << 8 | b);
        }

        static uint BlendSub(uint d, uint s, int alpha)
        {
            if ((s & RGBMASK) == 0 || alpha == 0) return d;
            int a = ((int)((s >> 24) & 0xff) * alpha) >> 8;
            int dr = (int)((d >> 16) & 0xff), dg = (int)((d >> 8) & 0xff), db = (int)(d & 0xff);
            int sr = (int)((s >> 16) & 0xff), sg = (int)((s >> 8) & 0xff), sb = (int)(s & 0xff);
            int r = dr - (sr * a >> 8); if (r < 0) r = 0;
            int g = dg - (sg * a >> 8); if (g < 0) g = 0;
            int b = db - (sb * a >> 8); if (b < 0) b = 0;
            return (d & AMASK) | (uint)(r << 16 | g << 8 | b);
        }

        public void blendOnSurface2(Surface dst_surface, int dst_x, int dst_y, Rect clip, int alpha = 256)
        {
            if (image_surface == null) return;
            if (scale_x == 0 || scale_y == 0) return;

            int[] min_xy = { bounding_rect.x, bounding_rect.y };
            int[] max_xy = { bounding_rect.x + bounding_rect.w - 1, bounding_rect.y + bounding_rect.h - 1 };

            if (max_xy[0] < clip.x) return;
            if (max_xy[0] >= clip.x + clip.w) max_xy[0] = clip.x + clip.w - 1;
            if (min_xy[0] >= clip.x + clip.w) return;
            if (min_xy[0] < clip.x) min_xy[0] = clip.x;
            if (max_xy[1] < clip.y) return;
            if (max_xy[1] >= clip.y + clip.h) max_xy[1] = clip.y + clip.h - 1;
            if (min_xy[1] >= clip.y + clip.h) return;
            if (min_xy[1] < clip.y) min_xy[1] = clip.y;

            if (min_xy[1] < 0) min_xy[1] = 0;
            if (max_xy[1] >= dst_surface.h) max_xy[1] = dst_surface.h - 1;

            int total_width = image_surface.w;
            for (int y = min_xy[1]; y <= max_xy[1]; y++)
            {
                int raster_min = min_xy[0], raster_max = max_xy[0];
                for (int i = 0; i < 4; i++)
                {
                    int i2 = (i + 1) & 3;
                    if (corner_xy[i][1] == corner_xy[i2][1]) continue;
                    int x = (corner_xy[i2][0] - corner_xy[i][0]) * (y - corner_xy[i][1]) / (corner_xy[i2][1] - corner_xy[i][1]) + corner_xy[i][0];
                    if (scale_x * scale_y * (corner_xy[i2][1] - corner_xy[i][1]) > 0)
                    {
                        if (raster_min < x) raster_min = x;
                    }
                    else
                    {
                        if (raster_max > x) raster_max = x;
                    }
                }

                if (raster_min < 0) raster_min = 0;
                if (raster_max >= dst_surface.w) raster_max = dst_surface.w - 1;

                int dst_row = dst_surface.w * y + raster_min;

                int x_offset2 = (inv_mat[0][1] * (y - dst_y) >> 9) + pos.w;
                int y_offset2 = (inv_mat[1][1] * (y - dst_y) >> 9) + pos.h;
                for (int x = raster_min - dst_x; x <= raster_max - dst_x; x++, dst_row++)
                {
                    int x2 = ((inv_mat[0][0] * x >> 9) + x_offset2) / 2;
                    int y2 = ((inv_mat[1][0] * x >> 9) + y_offset2) / 2;

                    if (x2 < 0 || x2 >= pos.w || y2 < 0 || y2 >= pos.h) continue;

                    int offset = total_width * y2 + x2 + pos.w * current_cell;
                    if (offset < 0 || offset >= image_surface.pixels32.Length) continue;
                    uint sp = image_surface.pixels32[offset];
                    if (blending_mode == BLEND_NORMAL)
                    {
                        if (trans_mode == TRANS_COPY && alpha == 256)
                            dst_surface.pixels32[dst_row] = (sp & RGBMASK) | 0xff000000;
                        else
                            dst_surface.pixels32[dst_row] = BlendNormal(dst_surface.pixels32[dst_row], sp, alpha);
                    }
                    else if (blending_mode == BLEND_ADD)
                        dst_surface.pixels32[dst_row] = BlendAdd(dst_surface.pixels32[dst_row], sp, alpha);
                    else if (blending_mode == BLEND_SUB)
                        dst_surface.pixels32[dst_row] = BlendSub(dst_surface.pixels32[dst_row], sp, alpha);
                }
            }
        }

        public void blendText(Surface surface, int dst_x, int dst_y, SDL_Color color, Rect? clip, bool rotate_flag)
        {
            if (image_surface == null || surface == null) return;

            Rect dst_rect = new Rect(dst_x, dst_y, surface.w, surface.h);
            if (rotate_flag)
            {
                dst_rect.w = surface.h;
                dst_rect.h = surface.w;
            }
            Rect src_rect = new Rect(0, 0, 0, 0);

            if (clip.HasValue)
            {
            	Rect clipped_rect;
                if (doClipping(ref dst_rect, clip.Value, out clipped_rect) != 0) return;
                src_rect.x += clipped_rect.x;
                src_rect.y += clipped_rect.y;
            }

            Rect clip_rect = new Rect(0, 0, image_surface.w, image_surface.h);
            Rect clipped2;
            if (doClipping(ref dst_rect, clip_rect, out clipped2) != 0) return;
            src_rect.x += clipped2.x;
            src_rect.y += clipped2.y;

            int total_width = image_surface.w;
            uint src_color = (uint)(0xff000000u | (uint)color.r << 16 | (uint)color.g << 8 | color.b);
            int cell_off = total_width * current_cell / Math.Max(1, num_of_cells);

            if (!rotate_flag)
            {
                for (int i = 0; i < dst_rect.h; i++)
                {
                    int dst_off = total_width * (dst_rect.y + i) + cell_off + dst_rect.x;
                    int src_off = surface.pitch * (src_rect.y + i) + src_rect.x;
                    for (int j = 0; j < dst_rect.w; j++)
                    {
                        if (dst_off < 0 || dst_off >= image_surface.pixels32.Length) { dst_off++; src_off++; continue; }
                        if (src_off >= 0 && src_off < surface.pixels8.Length)
                            image_surface.pixels32[dst_off] = BlendTextPixel(image_surface.pixels32[dst_off], surface.pixels8[src_off], src_color);
                        dst_off++; src_off++;
                    }
                }
            }
            else
            {
                for (int i = 0; i < dst_rect.h; i++)
                {
                    int src_off = surface.pitch * (surface.h - src_rect.x - 1) + src_rect.y + i;
                    int dst_off = total_width * (dst_rect.y + i) + cell_off + dst_rect.x;
                    for (int j = 0; j < dst_rect.w; j++)
                    {
                        if (dst_off < 0 || dst_off >= image_surface.pixels32.Length) { dst_off++; src_off -= surface.pitch; continue; }
                        if (src_off >= 0 && src_off < surface.pixels8.Length)
                            image_surface.pixels32[dst_off] = BlendTextPixel(image_surface.pixels32[dst_off], surface.pixels8[src_off], src_color);
                        dst_off++; src_off -= surface.pitch;
                    }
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

        public void calcAffineMatrix()
        {
            int cos_i = 1024, sin_i = 0;
            if (rot != 0)
            {
                cos_i = (int)(1024.0 * Math.Cos(-Math.PI * rot / 180));
                sin_i = (int)(1024.0 * Math.Sin(-Math.PI * rot / 180));
            }
            mat[0][0] = cos_i * scale_x / 100;
            mat[0][1] = -sin_i * scale_y / 100;
            mat[1][0] = sin_i * scale_x / 100;
            mat[1][1] = cos_i * scale_y / 100;

            int[] min_xy = { 0, 0 }, max_xy = { 0, 0 };
            for (int i = 0; i < 4; i++)
            {
                int c_x = (i < 2) ? (-pos.w / 2) : (pos.w / 2);
                int c_y = ((i + 1) & 2) != 0 ? (pos.h / 2) : (-pos.h / 2);
                if (scale_x < 0) c_x = -c_x;
                if (scale_y < 0) c_y = -c_y;
                corner_xy[i][0] = (mat[0][0] * c_x + mat[0][1] * c_y) / 1024 + pos.x;
                corner_xy[i][1] = (mat[1][0] * c_x + mat[1][1] * c_y) / 1024 + pos.y;

                if (i == 0 || min_xy[0] > corner_xy[i][0]) min_xy[0] = corner_xy[i][0];
                if (i == 0 || max_xy[0] < corner_xy[i][0]) max_xy[0] = corner_xy[i][0];
                if (i == 0 || min_xy[1] > corner_xy[i][1]) min_xy[1] = corner_xy[i][1];
                if (i == 0 || max_xy[1] < corner_xy[i][1]) max_xy[1] = corner_xy[i][1];
            }

            bounding_rect = new Rect(min_xy[0], min_xy[1], max_xy[0] - min_xy[0] + 1, max_xy[1] - min_xy[1] + 1);

            int denom = scale_x * scale_y;
            if (denom == 0) return;

            inv_mat[0][0] = mat[1][1] * 10000 / denom;
            inv_mat[0][1] = -mat[0][1] * 10000 / denom;
            inv_mat[1][0] = -mat[1][0] * 10000 / denom;
            inv_mat[1][1] = mat[0][0] * 10000 / denom;
        }

        public static Surface allocSurface(int w, int h)
        {
            return SDL.CreateRGBSurface(SDL.SDL_SWSURFACE, w, h, 32, RMASK, GMASK, BMASK, AMASK);
        }

        public void allocImage(int w, int h)
        {
            if (image_surface == null || image_surface.w != w || image_surface.h != h)
            {
                deleteImage();
                image_surface = allocSurface(w, h);
            }

            abs_flag = true;
            pos.w = w / Math.Max(1, num_of_cells);
            pos.h = h;
        }

        public void copySurface(Surface surface, Rect? src_rect, Rect? dst_rect)
        {
            if (image_surface == null || surface == null) return;

            Rect _dst = dst_rect ?? new Rect(0, 0, image_surface.w, image_surface.h);
            Rect _src = src_rect ?? new Rect(0, 0, surface.w, surface.h);

            if (_src.x >= surface.w || _src.y >= surface.h) return;
            if (_src.x + _src.w >= surface.w) _src.w = surface.w - _src.x;
            if (_src.y + _src.h >= surface.h) _src.h = surface.h - _src.y;
            if (_dst.x + _src.w > image_surface.w) _src.w = image_surface.w - _dst.x;
            if (_dst.y + _src.h > image_surface.h) _src.h = image_surface.h - _dst.y;
            if (_src.w <= 0 || _src.h <= 0) return;

            for (int i = 0; i < _src.h; i++)
            {
                int so = (_src.y + i) * surface.w + _src.x;
                int dobj = (_dst.y + i) * image_surface.w + _dst.x;
                Array.Copy(surface.pixels32, so, image_surface.pixels32, dobj, _src.w);
            }
        }

        public void fill(byte r, byte g, byte b, byte a)
        {
            if (image_surface == null) return;
            //FIXME:overflow
            uint rgb = (uint)(a << 24 | r << 16 | g << 8 | b);
            for (int i = 0; i < image_surface.pixels32.Length; i++) image_surface.pixels32[i] = rgb;
        }

        public Surface setupImageAlpha(Surface surface, Surface surface_m, bool has_alpha)
        {
            if (surface == null) return null;

            int w = surface.w, h = surface.h;
            int w2 = w / Math.Max(1, num_of_cells);
            orig_pos = new Rect(0, 0, w, h);

            uint ref_color = 0;
            if (trans_mode == TRANS_TOPLEFT) ref_color = surface.pixels32[0];
            else if (trans_mode == TRANS_TOPRIGHT) ref_color = surface.pixels32[surface.w - 1];
            else if (trans_mode == TRANS_DIRECT)
                ref_color = (uint)(direct_color[0] << 16 | direct_color[1] << 8 | direct_color[2]);
            ref_color &= RGBMASK;

            if (trans_mode == TRANS_ALPHA && !has_alpha)
            {
                int w22 = w2 / 2;
                int w3 = w22 * num_of_cells;
                orig_pos = new Rect(0, 0, w3, h);
                var surface2 = SDL.CreateRGBSurface(SDL.SDL_SWSURFACE, w3, h, 32, RMASK, GMASK, BMASK, AMASK);
                for (int i = 0; i < h; i++)
                {
                    int buf = surface.w * i;
                    for (int c = 0; c < num_of_cells; c++)
                    {
                        for (int j = 0; j < w22; j++)
                        {
                            uint src = surface.pixels32[buf + j];
                            byte alpha = (byte)(surface.pixels32[buf + j + w22] & 0xff);
                            alpha = (byte)(alpha ^ 0xff);
                            surface2.pixels32[i * w3 + c * w22 + j] = (src & RGBMASK) | ((uint)alpha << 24);
                        }
                        buf += w2;
                    }
                }
                surface.Dispose();
                surface = surface2;
            }
            else if (trans_mode == TRANS_MASK)
            {
                if (surface_m != null)
                {
                    int mw = surface_m.w;
                    int mwh = surface_m.w * surface_m.h;
                    int cw = mw / Math.Max(1, num_of_cells);
                    int i2 = 0;
                    for (int i = 0; i < h; i++)
                    {
                        int mbuf = i2;
                        for (int c = 0; c < num_of_cells; c++)
                        {
                            int j2 = 0;
                            for (int j = 0; j < w2; j++)
                            {
                                uint src = surface.pixels32[i * surface.w + c * w2 + j];
                                byte alpha = (byte)((surface_m.pixels32[mbuf + j2] & 0xff) ^ 0xff);
                                surface.pixels32[i * surface.w + c * w2 + j] = (src & RGBMASK) | ((uint)alpha << 24);
                                if (j2 >= mw) j2 = 0;
                                else j2++;
                            }
                        }
                        i2 += mw;
                        if (i2 >= mwh) i2 = 0;
                    }
                }
            }
            else if (trans_mode == TRANS_TOPLEFT || trans_mode == TRANS_TOPRIGHT || trans_mode == TRANS_DIRECT)
            {
                for (int i = 0; i < surface.pixels32.Length; i++)
                {
                    uint p = surface.pixels32[i];
                    if ((p & RGBMASK) == ref_color)
                        surface.pixels32[i] = MEDGRAY;
                    else
                        surface.pixels32[i] = (p & RGBMASK) | 0xff000000;
                }
            }
            else if (trans_mode == TRANS_STRING)
            {
                // keep existing alpha
                for (int i = 0; i < surface.pixels32.Length; i++)
                    surface.pixels32[i] = (surface.pixels32[i] & RGBMASK) | (surface.pixels32[i] & AMASK);
            }
            else if (trans_mode != TRANS_ALPHA)
            {
                for (int i = 0; i < surface.pixels32.Length; i++)
                    surface.pixels32[i] = (surface.pixels32[i] & RGBMASK) | 0xff000000;
            }

            return surface;
        }

        public Surface resize(Surface surface, int ratio1, int ratio2)
        {
            if (surface == null || ratio1 == ratio2) return surface;

            var src_s = surface;
            const int MAX_PITCH = 16384;
            int h = 0;
            int w = (src_s.w / Math.Max(1, num_of_cells)) * ratio1 / ratio2 * num_of_cells;
            if (w >= MAX_PITCH)
            {
                w = MAX_PITCH;
                h = src_s.h * MAX_PITCH / src_s.w;
                if (h == 0) h = 1;
            }
            else
            {
                if (w == 0) w = num_of_cells;
                h = src_s.h * ratio1 / ratio2;
                if (h == 0) h = 1;
            }
            var dst = SDL.CreateRGBSurface(SDL.SDL_SWSURFACE, w, h, 32, RMASK, GMASK, BMASK, AMASK);
            resizeSurface(src_s, dst, num_of_cells);
            src_s.Dispose();
            return dst;
        }

        public void setImage(Surface surface)
        {
            if (surface == null) return;
            image_surface = surface;
            allocImage(surface.w, surface.h);
        }

        public static void setCpufuncs(uint func) { }
        public static uint getCpufuncs() { return 0; }

        public static void imageFilterMean(byte[] src1, int o1, byte[] src2, int o2, byte[] dst, int od, int length)
        {
            int n = length + 1;
            while (--n > 0)
            {
                dst[od] = (byte)((src1[o1] + src2[o2]) / 2);
                od++; o1++; o2++;
            }
        }

        public static void imageFilterAddTo(byte[] dst, int od, byte[] src, int os, int length)
        {
            int n = length + 1;
            while (--n > 0)
            {
                int v = dst[od] + src[os];
                dst[od] = (byte)(v < 255 ? v : 255);
                od++; os++;
            }
        }

        public static void imageFilterSubFrom(byte[] dst, int od, byte[] src, int os, int length)
        {
            int n = length + 1;
            while (--n > 0)
            {
                int v = dst[od] - src[os];
                dst[od] = (byte)(v > 0 ? v : 0);
                od++; os++;
            }
        }

        public static void imageFilterBlend(uint[] dst_buffer, int od, uint[] src_buffer, int os, byte[] alphap, int ao, int alpha, int length)
        {
            int n = length + 1;
            while (--n > 0)
            {
                int a = alphap[ao] * alpha >> 8;
                dst_buffer[od] = BlendNormal(dst_buffer[od], src_buffer[os], 256 * a / 255);
                od++; os++; ao += 4;
            }
        }

        public static byte[] SurfaceToBytes(Surface s)
        {
            var b = new byte[s.w * s.h * 4];
            for (int i = 0; i < s.pixels32.Length; i++)
            {
                uint p = s.pixels32[i];
                b[i * 4 + 0] = (byte)(p & 0xff);
                b[i * 4 + 1] = (byte)((p >> 8) & 0xff);
                b[i * 4 + 2] = (byte)((p >> 16) & 0xff);
                b[i * 4 + 3] = (byte)((p >> 24) & 0xff);
            }
            return b;
        }

        public static void BytesToSurface(byte[] b, Surface s)
        {
            for (int i = 0; i < s.pixels32.Length; i++)
            {
                s.pixels32[i] = (uint)(b[i * 4 + 0] | b[i * 4 + 1] << 8 | b[i * 4 + 2] << 16 | b[i * 4 + 3] << 24);
            }
        }

        public static int resizeSurface(Surface src, Surface dst, int num_cells = 1)
        {
            var src_b = SurfaceToBytes(src);
            var dst_b = SurfaceToBytes(dst);
            int len = src.w * (src.h + 1) * 4 + 4;
            var tmp = new byte[len];
            ResizeImage.resizeImage(dst_b, dst.w, dst.h, dst.w * 4,
                                    src_b, src.w, src.h, src.w * 4,
                                    4, tmp, src.w * 4, num_cells);
            BytesToSurface(dst_b, dst);
            return 0;
        }
    }
}
