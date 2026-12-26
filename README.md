# 桌面钉板 pindesk

把图片、便签、Word / Excel / PDF **钉在 Windows 桌面层**的小工具。按 `Win + D` 显示桌面时它不会消失，也不会被误拖动；双击任意窗口即可编辑。

单文件 C# WinForms 实现（`Program.cs` 一个文件即可编译，无需 NuGet、无需 Visual Studio）。

**v4.6**：面板「去黑边」——按钮不再描边，宽度输入框换成无边框圆角白托，字色/字体两个系统下拉框换成自绘选择按钮 + 自绘菜单，透明底勾选框换成自绘圆角勾选，整块面板不再有一圈深色线。

**v4.5**：解锁不再弹模态框（改为面板标题下的文字提示条，不挡拖动、没有提示音），便签高度随文字自适应（一行就一行高），删除确认换成自绘无边框静音小窗，便签编辑框里按 `\` 键可直接出「、」。

**v4.4**：界面改成 macOS 风格（无边框圆角窗口 + 红黄绿交通灯 + 圆角按钮），加了 GitHub Releases 自动升级；钉在桌面的窗口解锁后可直接拖四条边、四个角改大小。

![截图](docs/screenshot.jpg)

便签可以做出这种「文字直接浮在壁纸上」的透明效果：

![透明底便签](docs/transparent.jpg)

v4.1 的苹果风格控制面板：

![苹果风格面板](docs/panel-apple.jpg)

## 功能

| 能力 | 说明 |
|---|---|
| 钉图片 | 选一张图钉在桌面，按宽度等比缩放 |
| 钉文档 | Word / Excel / PDF 用系统缩略图钉在桌面，双击用默认程序打开 |
| 便签 | 可打字 + 手写涂鸦，两部分同时显示在桌面便签上 |
| 双击编辑 | 双击任意钉窗打开编辑器，改完立刻重绘 |
| 多开 | 便签、图片、文档都可以钉很多个，各存各的 |
| 桌面层 | 挂在桌面视图（`SHELLDLL_DefView`）之下，`Win + D` 不消失 |
| 锁定 / 解锁 | 默认锁定不可拖动，防止误碰挪位；解锁后可拖动，也可拖四条边四个角改大小 |
| 静音提示 | 解锁/锁定/选错项只在面板标题下的小字里提示，不弹框、不响、不挡拖动；删除用自绘确认窗 |
| 便签自适应高度 | 高度跟着文字走：一行就一行高、两行就两行高，改完文字自动重算，宽度保持不变 |
| 拖边改大小 | 解锁后鼠标移到边/角变双向箭头，按住即改；便签宽高独立（文字按宽度重排、超出高度裁切），图片和文档卡片保持原比例 |
| 透明底便签 | 从壁纸按坐标裁一块当底色，文字直接浮在壁纸上（桌面层窗口不能设 `Opacity<1`，这是等效实现） |
| 字体 / 字号 | 系统全部字体可选，12 / 14 / 16 / 20 / 24 号，随便签保存 |
| 颜色自由 | 字色、底色都能取色器任选；深底自动配白字浅边，浅底自动配黑字灰边 |
| 缩到托盘 | 红/黄圆点或最小化只收进右下角托盘，双击图标恢复，右键退出 |
| 苹果风面板 | 无边框圆角窗口、`ReleaseCapture + WM_NCLBUTTONDOWN` 拖动、自绘圆角按钮、`CS_DROPSHADOW` |
| 无黑边控件 | 按钮/输入框/下拉/勾选框全部自绘不描边（系统 `TextBox`/`ComboBox`/`CheckBox` 的 1px 深色边框在浅底上会被看成黑边） |
| 自动升级 | 比对 GitHub Releases 最新 tag，下载新 exe 就地替换自身并重启，失败自动回滚 |

## 环境要求

- Windows 10 / 11
- .NET Framework 4.x（系统自带，无需额外安装）

## 编译

仓库里没有提交 exe，请自己编译（约 2 秒）：

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 ^
  /target:winexe /platform:anycpu /out:"桌面钉板.exe" ^
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "Program.cs"
```

或直接双击 `编译并重启.bat`：它会先关掉正在运行的旧版，再编译并启动。

> `/codepage:65001` 不能省，否则源码里的中文会乱码。
> 编译前必须先退出正在运行的程序，否则报 `CS0016` 文件被占用。

## 使用

运行 `桌面钉板.exe`，弹出控制面板：

- **新建便签（可写可画）** —— 用鼠标手写、键盘打字
- **钉图片** —— 选图片文件
- **钉 Word / Excel / PDF** —— 选文档
- **编辑选中** —— 等价于双击钉窗
- **移动 / 锁定** —— 切换是否可拖动（解锁后还能直接拖边、拖角改大小）
- **宽度** —— 改选中钉窗的宽度并重新排版
- **透明底 / 字色 / 字体 / 底色** —— 改选中便签的样式，立即生效
- **检查更新** —— 手动比对 GitHub 上的最新版本

双击桌面上的便签即可重新编辑；点面板左上角红点只是收进托盘。

## 自动升级

做法和 [zhiniao-helper](https://github.com/AiMsTaR0506/zhiniao-helper) 一样：启动 4 秒后静默查一次，也可手动点「检查更新」。

```
GET https://api.github.com/repos/AiMsTaR0506/pindesk/releases/latest
```

- **版本号来自程序集**（`[assembly: AssemblyVersion("4.1.0.0")]`），界面显示的是读出来的，不是手写常量。
- **附件按名字精确匹配** `pindesk.exe`，并拿 `size` 校验字节数。GitHub 会把中文附件名压成 `default.exe`，所以附件名必须是 ASCII。
- **4 条下载通道**：GitHub 直连 → `ghproxy.net` → `gh-proxy.com` → `ghfast.top`，每条 `curl --speed-limit` 卡最低速度，太慢自动换道（GitHub 资产 302 到 Azure，国内直连基本断流）。
- **先写 `.part`**，字节数合格才改名，避免半个 exe。
- **替换**：把自己改名成 `*.exe.old` → 复制新文件回原路径 → `Process.Start` 重启；失败回滚。bat 只在改名失败时兜底。

命令行无界面升级（适合另一台电脑批量同步）：

```bat
桌面钉板.exe --update
:: 日志 %TEMP%\pindesk_update\update.log
```

发版一条命令：

```powershell
.\release.ps1 -Ver 4.2 -Note "修了xxx"
```

> 体积代价：55296 → 76288 字节，**+20992 字节（20.5 KB，约 +38%）**，只用 System.Net 和系统自带 curl.exe，无第三方依赖。
>
> 另外两条踩过的坑：
> - **通道顺序**：实测国内直连 GitHub 资产常常直接 TLS 超时（不是慢，是连不上），所以直连降级成兜底，镜像优先、`--connect-timeout 8`。
> - **单实例锁**：新进程由旧进程拉起，跑得比旧进程退出还快，会被单实例锁当成"重复实例"退掉，表现就是"更新完程序消失了"。现在新进程带 `--resume`，等锁最多 10 秒再接管；用户手滑再开一次则等 3 秒后只唤醒已有实例。

## 数据位置

所有钉窗内容存在：

```
%APPDATA%\PinDesktop\items\<id>\
```

每个目录包含 `meta.ini`（位置、宽度、样式）、`content.txt`（文字）、`ink.png`（手写）、`source.png`（原图）、`preview.png`（缩略图）。想彻底清空就把整个 `PinDesktop` 目录删掉。

## 实现要点（踩过的坑）

- 桌面层窗口**不能**用 `Form.Opacity < 1`，整窗会不渲染 —— 透明底改用「裁壁纸当底色」的等效做法。
- 不要把宿主 `WorkerW` 做 `ShowWindow` / `SetWindowPos` 提权，会导致桌面图标全部消失。
- 顶层穿透窗口定时回位扛不住「显示桌面」，DWM 在显示桌面态不渲染这类窗口。
- 退出前必须先 `NotifyIcon.Visible = false`，否则托盘残留一个僵尸图标。
- 无边框窗口拖动别手写 `mouseMove` 累加坐标（会跳），用 `ReleaseCapture()` + `SendMessage(WM_NCLBUTTONDOWN, HTCAPTION)`，由系统接管。
- 圆角窗口用 `CreateParams` 加 `CS_DROPSHADOW` 会掉阴影，改用 `Region = GraphicsPath` 裁圆角 + 自绘描边；编辑态要把 `Region` 还原成矩形，否则红框被裁。
- 自升级别开 `cmd /c` 起 `bat` 换文件：中文路径 + 杀进程时序都容易翻车。直接改名自身 → 复制新文件 → 启动，失败再改回来。
- 钉窗是 `SHELLDLL_DefView` 的子窗口，**收不到鼠标消息**，双击编辑和拖边缩放都只能走 `WH_MOUSE_LL` 全局钩子 + 屏幕坐标命中。
- 但这条钩子只保证收到按键消息：`WM_MOUSEMOVE` 并不可靠（本机实测连 `SendInput` 之外的注入移动都收不到），所以拖拽过程用 20ms 定时器轮询 `Cursor.Position` + `GetAsyncKeyState(VK_LBUTTON)`，松手靠按键状态回落判定，不依赖 mousemove。
- 另外**不能吞掉 `WM_LBUTTONDOWN`**：一旦在钩子里 `return 1`，系统就不再更新按键状态，`GetAsyncKeyState` 永远报"已松开"，拖动会立刻结束。既然不吞，就得给 `PinForm` 加 `NoDrag` 标记，让这一按不触发整窗拖动，否则改大小和挪位置会同时发生。
- 自绘圆角按钮要把圆角外的区域先用 `Parent.BackColor` 填一遍，否则按钮四角会露出黑色直角。

## 许可

自用工具，随手写的，随便改。
