# vc6 → csharp 文件对照

| 原始文件 | C# 对应 | 状态 |
| --- | --- | --- |
| `onscripter.cpp` | `ONScripter/Program.cs` | ✅ 入口与命令行 |
| `version.h` | `Program.cs` / `ScriptParser.version_str` | ✅ |
| `DirPaths.cpp/.h` | `Core/DirPaths.cs` | ✅ 完整移植 |
| `DirtyRect.cpp/.h` | `Core/DirtyRect.cs` | ✅ 完整移植 |
| `FontInfo.cpp/.h` | `Core/FontInfo.cs` | ✅ 完整移植 |
| `resize_image.cpp/.h` | `Core/ResizeImage.cs` | ✅ 完整移植（双线性平滑+重采样） |
| `BaseReader.h` | `Reader/BaseReader.cs` | ✅ |
| `DirectReader.cpp/.h` | `Reader/BaseReader.cs`（DirectReader） | ✅ SPB/LZSS/大小写回退 |
| `SarReader.cpp/.h` | `Reader/SarReader.cs` | ✅ SAR/NSA/NS2 头解析 |
| `NsaReader.cpp/.h` | `Reader/NsaReader.cs` | ✅ arc.nsa / arcN.nsa / ##.ns2 |
| `AnimationInfo.cpp/.h` | `Engine/AnimationInfo.cs` | ✅ 图像/动画/混合/缩放 |
| `Layer.cpp/.h` | — | ⛔ 未移植（oldmovie/furu 滤镜） |
| `graphics_common.h` | `Engine/AnimationInfo.cs` 内联混合 | ✅ 32bpp 等价实现 |
| `ScriptHandler.cpp/.h` | `Engine/ScriptHandler.cs` | ✅ 分词/变量/表达式/数组/别名/标签 |
| `ScriptParser.cpp/.h` | `Engine/ScriptParser.cs` | ✅ 命令分发、流程、算术、效果定义 |
| `ScriptParser_command.cpp` | `Engine/ScriptParser.cs` | ⚠️ 常用命令已移植，冷门命令从简 |
| `ONScripterLabel.cpp/.h` | `Engine/ONScripterLabel.cs` | ✅ 初始化/主循环/合成/事件 |
| `ONScripterLabel_command.cpp` | `Engine/ONScripterLabel.Commands.cs` | ⚠️ 核心命令子集 |
| `ONScripterLabel_text.cpp` | `Engine/ONScripterLabel.cs`（文字部分） | ✅ 基本文字/换行/clickwait/newpage；ruby 简化 |
| `ONScripterLabel_image.cpp` | `Engine/ONScripterLabel.Commands.cs` | ✅ 图片加载/掩码/合成 |
| `ONScripterLabel_animation.cpp` | `Engine/AnimationInfo.cs` | ⚠️ 基础动画；游标/参数动画从简 |
| `ONScripterLabel_event.cpp` | `Engine/ONScripterLabel.cs`（事件部分） | ⚠️ 键盘/鼠标/等待 |
| `ONScripterLabel_effect.cpp` | — | ⛔ 效果立即完成（无逐帧动画） |
| `ONScripterLabel_file.cpp/file2.cpp` | `Engine/ScriptParser.cs`（I/O 骨架） | ⛔ 存档格式未实现 |
| `ONScripterLabel_rmenu.cpp` | — | ⛔ 右键/系统菜单简化 |
| `ONScripterLabel_sound.cpp` | `Engine/ONScripterLabel.Commands.cs` + `Sdl/Audio.cs` | ⚠️ MCI 基础播放 |
| SDL 1.2 / SDL_image / SDL_ttf | `Sdl/SDL.cs`、`Sdl/IMG.cs`、`Sdl/TTF.cs` | ✅ 本项目所需子集 |

## 关键实现约定

- 像素格式固定 32bpp ARGB（`Rmask=0x00ff0000`、`Gmask=0x0000ff00`、`Bmask=0x000000ff`、`Amask=0xff000000`），与 `graphics_common.h` 的 32 位分支一致。
- 原 `char*` 脚本游标改为 `char[] script_buffer` + `int current_script / next_script`。
- 原 `uchar3` 改为 `struct uchar3`（支持索引器，便于逐行对照）。
- 字形面为 8bpp 覆盖度，文字着色在 `alphaBlendText` 中完成。
- 编码：脚本先尝试严格 UTF-8，失败则用 `--encoding`（默认 936/GBK），可在 `Program.cs` 修改。

## 后续可补充

1. 逐帧转场（`ONScripterLabel_effect.cpp`）与 `Layer` 滤镜。
2. 完整存档/读档（`file.cpp` + `file2.cpp` 的二进制布局）。
3. 完整按钮/`select`/右键菜单。
4. 复用原 `0.txt` 示例做回归测试（`vc6/win32_prj/vc6/onscripter/0.txt`）。
