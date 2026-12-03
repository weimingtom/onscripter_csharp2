# ONScripter C# / WinForms 移植总结

已在 `csharp/` 下生成可编译、可运行的 **.NET 8 + WinForms** 工程，并实测通过（截图见 `csharp/demo/screenshot.png`：背景色、BMP 精灵、GBK 中文文字均正确渲染）。

## 完成情况

**构建**：`dotnet build csharp/ONScripter.sln -c Release` → 0 错误 0 警告。

**运行**：

```powershell
dotnet run --project csharp/ONScripter -c Release -- -r csharp/demo
```

**已验证**：Release 版启动 → 读取 `0.txt` → 解析标签/命令 → 加载背景与精灵 → 渲染文字 → 执行 `end` 正常退出，并导出 `demo/screenshot.png`。

## 主要移植内容

| 模块 | 对应 C# |
|---|---|
| SDL 1.2 / SDL_image / SDL_ttf 子集 | `Sdl/SDL.cs`、`IMG.cs`、`TTF.cs`、`SDLWindow.cs` |
| SAR/NSA/NS2 归档、SPB/LZSS 解压 | `Reader/*.cs` |
| 脚本缓冲、分词、变量、表达式、数组、别名、标签 | `Engine/ScriptHandler.cs` |
| 命令分发表、流程/算术命令、效果定义 | `Engine/ScriptParser.cs` |
| 图像/动画/alpha 混合/缩放 | `Engine/AnimationInfo.cs` |
| 引擎主体（初始化、主循环、文字与画面合成、事件） | `Engine/ONScripterLabel.cs` |
| 图像、文字、声音、系统常用命令 | `Engine/ONScripterLabel.Commands.cs` |
| `DirPaths` / `DirtyRect` / `FontInfo` / `resize_image` | `Core/*.cs` |

保留了原工程的结构和命名（`ONScripterLabel`、`ScriptHandler`、`AnimationInfo`、`uchar3` 等），像素格式固定 32bpp ARGB，与 `graphics_common.h` 的 32 位分支一致；脚本编码默认 UTF-8 优先、否则 GBK（可用 `--encoding 932` 切日文）。

## 重要说明（不是 100% 逐行完整移植）

`vc6` 原有约 **25,000 行 C++**，本次产出约 **7,500 行手写 C#**，重点保证“能跑起来”的核心链路。以下模块目前是**接口保留 / 简化实现**，完整清单见 `csharp/PORTING.md`：

- **转场效果**（`ONScripterLabel_effect.cpp`）：立即完成，无逐帧动画；
- **右键/系统菜单、按钮/select**：简化；
- **存档/读档**（`file.cpp`、`file2.cpp`）：仅骨架；
- **Layer 滤镜**（oldmovie/furu）、MPEG/AVI、LUA：未移植；
- **音频**：OGG/MP3 改用 Windows MCI 播放；
- **文字 ruby、部分冷门命令**：从简。

如需继续补齐，建议优先顺序：转场效果 → 按钮/select → 存档/读档 → Layer 滤镜；`PORTING.md` 已按源文件列出对应关系，便于接着移植。
