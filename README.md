# onscripter_csharp2
[WIP] port onscripter-en to csharp by AI DeepSeek V4.1 Flash for back porting to weimingtom/onscripter_csharp

## **注意注意注意：我已经把这个项目手工改回去.NET 4.5了**

# ONScripter C# / WinForms 移植

把 `vc6/` 目录中的 **ONScripter-EN**（C++ / SDL 1.2）移植为 **C# (.NET 8) + WinForms** 工程。

![运行截图](./screenshot.png)

## 1. 构建与运行

需要 .NET 8 SDK（Windows）。

```powershell
# 构建
dotnet build csharp/ONScripter.sln -c Release

# 运行（-r 指定游戏/脚本目录，目录内需有 0.txt 或 nscript.dat 等）
dotnet run --project csharp/ONScripter -c Release -- -r csharp/demo
```

也可以直接运行生成的可执行文件：

```powershell
csharp/ONScripter/bin/Release/net8.0-windows/ONScripter.exe -r csharp/demo
```

### 命令行选项

| 选项 | 说明 |
| --- | --- |
| `-r, --root <path>` | 脚本/资源根目录 |
| `-s, --save <path>` | 存档目录 |
| `-f, --font <file>` | 指定 TTF 字体（缺省使用系统字体） |
| `--window` / `--fullscreen` | 窗口 / 全屏 |
| `--window-width <n>` | 初始窗口宽度 |
| `--encoding <codepage>` | 脚本编码，缺省自动：UTF-8 优先，否则代码页 936（GBK） |
| `--gameid <id>` | 游戏标识（覆盖 game.id） |
| `--debug` | 输出调试信息 |
| `--screenshot <file.bmp>` | 每次刷新画面时导出 BMP（用于无头验证） |
| `-v, --version` / `-h, --help` | 版本 / 帮助 |

> 脚本编码：`vc6` 工程中 `drawGlyph` 使用代码页 936 转换字符，本移植默认也按 GBK 解码非 UTF-8 脚本；日文游戏可用 `--encoding 932`。

## 2. 工程结构

```
csharp/
├─ ONScripter.sln
├─ ONScripter/
│  ├─ ONScripter.csproj          # net8.0-windows + WinForms
│  ├─ Program.cs                 # 入口、命令行、引擎线程
│  ├─ Sdl/
│  │  ├─ SDL.cs                  # SDL_Surface / SDL_Rect / 事件 / 像素运算
│  │  ├─ SDLWindow.cs            # WinForms 窗口与输入→SDL 事件
│  │  ├─ TTF.cs                  # SDL_ttf 替代（GDI+ 字形点阵）
│  │  ├─ IMG.cs                  # SDL_image 替代（BMP/PNG/JPG）
│  │  └─ Audio.cs                # MCI 音频后端（BGM/WAVE）
│  ├─ Core/
│  │  ├─ DirPaths.cs  DirtyRect.cs  FontInfo.cs  ResizeImage.cs  Types.cs
│  ├─ Reader/
│  │  ├─ BaseReader.cs  SarReader.cs  NsaReader.cs   # SAR/NSA/NS2 + SPB/LZSS
│  └─ Engine/
│     ├─ AnimationInfo.cs        # 图像/动画/alpha 混合
│     ├─ ScriptHandler.cs        # 脚本缓冲、分词、变量、别名、标签
│     ├─ ScriptParser.cs         # 命令分发表 + 流程/算术命令
│     ├─ ONScripterLabel.cs      # 引擎主体：初始化、主循环、文字/图像合成、事件
│     └─ ONScripterLabel.Commands.cs  # 图像/文字/声音/系统命令实现
└─ demo/                         # 可运行示例（GBK 脚本 + BMP 精灵）
```

## 3. 架构说明

- **SDL 兼容层**：`Surface` 用 `uint[]`（32bpp ARGB，掩码与 `graphics_common.h` 一致）和 `byte[]`（8bpp 字形覆盖度）直接保存像素，`SDL.BlitSurface / FillRect`、`AnimationInfo` 的混合逻辑都作用在原始像素上，便于与 C++ 版本一一对应。
- **窗口**：引擎运行在工作线程，窗口消息泵在主线程；输入被翻译成 SDL 事件放入队列，`waitEvent()` 消费。
- **文字**：`TTF` 用 GDI+ 把单个字符渲染为 8bpp 覆盖度面，`alphaBlendText` 按覆盖度把文字颜色混合到 32bpp 画布，等价于 `TTF_RenderGlyph_Shaded` + `BLEND_TEXT_ALPHA`。
- **脚本**：保留 `char[]` 脚本缓冲与整数游标（对应原 `char*`），分词、变量、表达式、数组、别名、标签、`if/goto/gosub/for/next` 等按原逻辑移植。
- **图像**：支持 `:a/:c/:l/:r/:d/:m/:s` 等标签、老式 NScripter 右半掩码、PNG alpha、多 cell 动画信息。

## 4. 移植范围与已知限制

已移植并验证：脚本读取（0.txt/00.txt/nscript.dat/nscr_sec.dat）、标签与流程控制、变量/表达式/数组/别名、文字显示（换行、clickwait `\`、newpage `@`）、背景色/图片、精灵 `sp/lsp/csp/vsp/amsp/msp`、文字窗口/字体/定位、`wait/delay/click/end`、基础音频命令、截图导出。`csharp/demo` 可正常渲染并退出。

**尚未完整移植**（接口保留、行为简化或为空实现）：

- `ONScripterLabel_effect.cpp`：转场效果目前立即完成，没有逐帧动画。
- `ONScripterLabel_rmenu.cpp` / 系统菜单：右键菜单、存档/读档界面为简化实现。
- `ONScripterLabel_file*.cpp`：存档序列化仅有接口骨架。
- `Layer.cpp`（oldmovie/furu 滤镜）、`ScriptParser_command.cpp` 中的部分冷门命令、LUA、MPEG/AVI 播放。
- `ONScripterLabel_sound.cpp` 中 OGG/MP3 解码：改用 Windows MCI 播放。

更细的文件级对照见 [PORTING.md](PORTING.md)。
