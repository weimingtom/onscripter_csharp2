using System;
using System.Collections.Generic;

namespace ONScripter
{
    /// <summary>Port of resize_image.cpp — bilinear smoothing + resampling.</summary>
    public static class ResizeImage
    {
        static long[] pixel_accum = new long[0];
        static long[] pixel_accum_num = new long[0];

        static void ensureAccum(int size)
        {
            if (pixel_accum.Length < size)
            {
                pixel_accum = new long[size];
                pixel_accum_num = new long[size];
            }
            else
            {
                Array.Clear(pixel_accum, 0, size);
                Array.Clear(pixel_accum_num, 0, size);
            }
        }

        static void calcWeightedSumColumnInit(byte[] src, int interpolation_height,
                                              int image_width, int image_height,
                                              int image_pixel_width, int byte_per_pixel)
        {
            int y_end = -interpolation_height / 2 + interpolation_height;

            ensureAccum(image_width * byte_per_pixel);
            for (int s = 0; s < byte_per_pixel; s++)
            {
                for (int i = 0; i < y_end - 1; i++)
                {
                    if (i >= image_height) break;
                    int pa = image_width * s;
                    int p = image_pixel_width * i + s;
                    for (int j = image_width; j != 0; j--, p += byte_per_pixel)
                    {
                        pixel_accum[pa] += src[p];
                        pixel_accum_num[pa]++;
                        pa++;
                    }
                }
            }
        }

        static void calcWeightedSumColumn(byte[] src, int y, int interpolation_height,
                                          int image_width, int image_height,
                                          int image_pixel_width, int byte_per_pixel)
        {
            int y_start = y - interpolation_height / 2;
            int y_end = y - interpolation_height / 2 + interpolation_height;

            for (int s = 0; s < byte_per_pixel; s++)
            {
                if ((y_start - 1) >= 0 && (y_start - 1) < image_height)
                {
                    int pa = image_width * s;
                    int p = image_pixel_width * (y_start - 1) + s;
                    for (int j = image_width; j != 0; j--, p += byte_per_pixel)
                    {
                        pixel_accum[pa] -= src[p];
                        pixel_accum_num[pa]--;
                        pa++;
                    }
                }

                if ((y_end - 1) >= 0 && (y_end - 1) < image_height)
                {
                    int pa = image_width * s;
                    int p = image_pixel_width * (y_end - 1) + s;
                    for (int j = image_width; j != 0; j--, p += byte_per_pixel)
                    {
                        pixel_accum[pa] += src[p];
                        pixel_accum_num[pa]++;
                        pa++;
                    }
                }
            }
        }

        static void calcWeightedSum(byte[] dst, ref int dst_off, int x_start, int x_end,
                                    int image_width, int cell_start, int next_cell_start,
                                    int byte_per_pixel, long[] tmp_acc, long[] tmp_acc_num)
        {
            for (int s = 0; s < byte_per_pixel; s++)
            {
                if (x_start >= cell_start && x_start < next_cell_start)
                {
                    tmp_acc[s] -= pixel_accum[image_width * s + x_start];
                    tmp_acc_num[s] -= pixel_accum_num[image_width * s + x_start];
                }
                if (x_end >= cell_start && x_end < next_cell_start)
                {
                    tmp_acc[s] += pixel_accum[image_width * s + x_end];
                    tmp_acc_num[s] += pixel_accum_num[image_width * s + x_end];
                }
                switch (tmp_acc_num[s])
                {
                    case 1: dst[dst_off++] = (byte)tmp_acc[s]; break;
                    case 2: dst[dst_off++] = (byte)(tmp_acc[s] >> 1); break;
                    case 4: dst[dst_off++] = (byte)(tmp_acc[s] >> 2); break;
                    default:
                    case 3: dst[dst_off++] = (byte)(tmp_acc[s] / tmp_acc_num[s]); break;
                }
            }
        }

        public static void resizeImage(byte[] dst_buffer, int dst_width, int dst_height, int dst_total_width,
                                       byte[] src_buffer, int src_width, int src_height, int src_total_width,
                                       int byte_per_pixel, byte[] tmp_buffer, int tmp_total_width,
                                       int num_cells = 1, bool no_interpolate = false)
        {
            if (dst_width == 0 || dst_height == 0) return;

            byte[] tbuf = tmp_buffer;
            int tmp_off = 0;
            int mx = 0, my = 0;

            if (src_width > 1) mx = byte_per_pixel;
            if (src_height > 1) my = tmp_total_width;

            int interpolation_width = src_width / dst_width;
            if (interpolation_width == 0) interpolation_width = 1;
            int interpolation_height = src_height / dst_height;
            if (interpolation_height == 0) interpolation_height = 1;

            int cell_width = src_width / num_cells;
            src_width = cell_width * num_cells;
            int tmp_offset = tmp_total_width - src_width * byte_per_pixel;

            if (!no_interpolate && byte_per_pixel >= 3)
            {
                calcWeightedSumColumnInit(src_buffer, interpolation_height, src_width,
                                          src_height, src_total_width, byte_per_pixel);
                var tmp_acc = new long[byte_per_pixel];
                var tmp_acc_num = new long[byte_per_pixel];
                for (int i = 0; i < src_height; i++)
                {
                    calcWeightedSumColumn(src_buffer, i, interpolation_height, src_width,
                                          src_height, src_total_width, byte_per_pixel);
                    for (int c = 0; c < src_width; c += cell_width)
                    {
                        for (int s = 0; s < byte_per_pixel; s++)
                        {
                            tmp_acc[s] = 0;
                            tmp_acc_num[s] = 0;
                            for (int j = 0; j < -interpolation_width / 2 + interpolation_width - 1; j++)
                            {
                                if (j >= cell_width) break;
                                tmp_acc[s] += pixel_accum[src_width * s + c + j];
                                tmp_acc_num[s] += pixel_accum_num[src_width * s + c + j];
                            }
                        }

                        int x_start = c - interpolation_width / 2 - 1;
                        int x_end = x_start + interpolation_width;
                        for (int j = cell_width; j != 0; j--, x_start++, x_end++)
                            calcWeightedSum(tbuf, ref tmp_off, x_start, x_end,
                                            src_width, c, c + cell_width,
                                            byte_per_pixel, tmp_acc, tmp_acc_num);
                    }
                    tmp_off += tmp_offset;
                }
            }
            else
            {
                tbuf = src_buffer;
                tmp_off = 0;
            }

            int[] dst_to_src = new int[dst_width];
            for (int j = 0; j < dst_width; j++)
                dst_to_src[j] = (j << 3) * src_width / dst_width;

            int dst_buf = 0;
            if (!no_interpolate && byte_per_pixel >= 3)
            {
                for (int i = 0; i < dst_height; i++)
                {
                    int y = (i << 3) * src_height / dst_height;
                    int dy = y & 0x7;
                    y >>= 3;
                    int iy = 0;
                    if (y < src_height - 1) iy = my;

                    for (int j = 0; j < dst_width; j++)
                    {
                        int x = dst_to_src[j];
                        int dx = x & 0x7;
                        x >>= 3;
                        int ix = mx;
                        if (((x + 1) % cell_width) == 0) ix = 0;

                        int k = tmp_total_width * y + x * byte_per_pixel;

                        for (int s = byte_per_pixel; s != 0; s--, k++)
                        {
                            uint p;
                            p = (uint)((8 - dx) * (8 - dy) * tbuf[k]);
                            p += (uint)(dx * (8 - dy) * tbuf[k + ix]);
                            p += (uint)((8 - dx) * dy * tbuf[k + iy]);
                            p += (uint)(dx * dy * tbuf[k + ix + iy]);
                            dst_buffer[dst_buf++] = (byte)(p >> 6);
                        }
                    }
                    for (int j = dst_total_width - dst_width * byte_per_pixel; j > 0; j--)
                        dst_buffer[dst_buf++] = 0;
                }
            }
            else
            {
                for (int i = 0; i < dst_height; i++)
                {
                    int y = (i << 3) * src_height / dst_height;
                    y >>= 3;

                    for (int j = 0; j < dst_width; j++)
                    {
                        int x = dst_to_src[j] >> 3;
                        int k = tmp_total_width * y + x * byte_per_pixel;

                        for (int s = byte_per_pixel; s != 0; s--, k++)
                            dst_buffer[dst_buf++] = tbuf[k];
                    }
                    for (int j = dst_total_width - dst_width * byte_per_pixel; j != 0; j--)
                        dst_buffer[dst_buf++] = 0;
                }
            }

            int dst_cell_width = byte_per_pixel * dst_width / num_cells;
            cell_width *= byte_per_pixel;
            for (int c = 0; c < num_cells; c++)
            {
                for (int i = 0; i < byte_per_pixel; i++)
                {
                    dst_buffer[c * dst_cell_width + i] = src_buffer[c * cell_width + i];
                    dst_buffer[(c + 1) * dst_cell_width - byte_per_pixel + i] =
                        src_buffer[(c + 1) * cell_width - byte_per_pixel + i];
                    dst_buffer[(dst_height - 1) * dst_total_width + c * dst_cell_width + i] =
                        src_buffer[(src_height - 1) * src_total_width + c * cell_width + i];
                    dst_buffer[(dst_height - 1) * dst_total_width + (c + 1) * dst_cell_width - byte_per_pixel + i] =
                        src_buffer[(src_height - 1) * src_total_width + (c + 1) * cell_width - byte_per_pixel + i];
                }
            }
        }
    }
}
