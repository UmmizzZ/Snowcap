# Snowcap 🎅

给 Windows 版 Codex 的输入框戴上圣诞帽。帽檐下有一层薄雪，角落会结霜。点帽子，收一张飘雪的圣诞贺卡。

贺卡、雪花和冰霜默认跟随 Codex 输入框的明暗。需要固定配色时，右击托盘红帽，在「外观」中选择「浅色」或「深色」。

![Snowcap 浅色祝福卡效果示意](docs/light.png)

![Snowcap 深色祝福卡效果示意](docs/preview.png)

## 复制这句话，交给本机 Codex

```text
帮我安装 https://github.com/UmmizzZ/Snowcap 里的 Snowcap 插件，并开启圣诞帽。
```

在 Windows 桌面应用的**本地对话**里发送。安装包已包含显示装饰的程序，无需另外下载 EXE。首次安装和启动可能需要确认权限。如果客户端尚未识别新插件，新开一个本地对话或重启应用。

| 想做什么 | 在对话里说 |
| --- | --- |
| 戴上帽子 | 开启圣诞帽 |
| 恢复原样 | 关闭圣诞帽 |

右击任务栏通知区域的红帽图标，可以缩小帽子、只保留帽子、开启鼠标穿透、关闭贺卡飘雪、暂停或退出。设置仅在本次运行中有效。贺卡点击后收起，也会在 18 秒后自动收起。装饰不影响账号额度。

![Snowcap 日常显示效果示意](docs/hat.png)

## 下载 ZIP

[下载完整插件和源码](https://github.com/UmmizzZ/Snowcap/archive/refs/heads/master.zip)。也可以把 ZIP 直接转发给朋友。让 Codex 访问下载好的文件，发送以下指令即可。

> 请解压我提供的 Snowcap 插件 ZIP，保留解压目录，安装其中的 Codex 插件并开启圣诞帽。

## 安装细节

以下步骤供本地 Codex 在用户要求安装并开启时使用，也可以在 PowerShell 中手动执行。需要支持 `codex plugin` 的当前版 CLI。Git 仓库方式需要 Git。若本机已经安装了 Snowcap，可直接通过技能开启或关闭。只安装时可以省去最后的启动命令。

```powershell
codex plugin marketplace add https://github.com/UmmizzZ/Snowcap.git
if ($LASTEXITCODE -ne 0) { throw 'Unable to add the Snowcap marketplace' }
$installed = codex plugin add snowcap@snowcap-plugins --json | ConvertFrom-Json
if ($LASTEXITCODE -ne 0 -or !$installed.installedPath) { throw 'Unable to install Snowcap' }
$exe = Join-Path $installed.installedPath 'Snowcap.exe'
if ((Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash -ne 'D340F99509C2E0C95A2828F272431A07D10648A8628C3692646C301E896F7F09') { throw 'Unexpected Snowcap.exe checksum for v1.0.1' }
Start-Process -FilePath $exe -WindowStyle Hidden
```

如果是 ZIP 方式，先解压到可长期保留的文件夹。在包含 `.agents` 和 `plugins` 的那一层，把第一条命令替换为 `codex plugin marketplace add .`。没有配置命令行路径时，也可使用 Windows 桌面应用自带的 `app\resources\codex.exe` 的完整路径调用相同命令。某些版本需要在插件目录中选择 Snowcap 并安装。不要关闭系统防护来运行程序。

## 工作方式与限制

- Windows 10 22H2 或 Windows 11，含 .NET Framework 4.8。已在 Windows 11 的当前 Codex 桌面窗口验证。不适用于网页版、手机、云端会话、macOS 和 Linux。
- 插件通过技能调用内置的 `Snowcap.exe`。程序通过 Windows 辅助功能接口读取前台 Codex 或 ChatGPT 桌面窗口的控件类型、布局、焦点与缩放，绘制透明悬浮层。它不读取聊天内容、不截图、不联网，不修改客户端文件，也不会设置开机启动。
- 「跟随 Codex」模式仅在目标窗口位于前台且留白充足时，检测输入框上边缘留白处三个点的明暗，通常两秒一次。只保留明暗判断，不保存像素。遇到遮挡或判断不明确时沿用上次结果，首次显示以窗口外观为参考。手动选择「浅色」或「深色」会停止颜色检测。
- 帽子默认可以点击。积雪和冰霜允许鼠标穿透。切换到其他应用时隐藏，切回来后继续显示。程序会在通知区域等待，直到主动退出或注销系统。
- 输入框需要能被识别。新版客户端改动布局后可能需要适配。没有显示时，打开本地聊天，确认托盘中没有暂停，再等两秒。狭窄窗口或上方空间不足时贺卡会自动隐藏。多栏聊天一次装饰一个输入框。
- 随包程序没有代码签名。请确认下载来源，也可查看源码并自行编译。这是独立开发的节日装饰，与 OpenAI 和 Google 无隶属关系。

## 退出与卸载

说“关闭圣诞帽”，或在托盘菜单退出程序。再从插件目录卸载 Snowcap。也可以在退出后用以下命令删除插件及其专属市场。

```powershell
codex plugin remove snowcap@snowcap-plugins
codex plugin marketplace remove snowcap-plugins
```

## 从源代码构建

在 Windows 上从仓库根目录运行 `src\build.cmd`，使用系统 .NET Framework 编译器生成 `plugins\snowcap\Snowcap.exe`。编译时请退出正在使用这份文件的程序。重新构建的文件可能具有不同的校验值。图示使用示例输入框和程序实际绘图代码生成，不含真实聊天内容。

[插件打包说明](https://developers.openai.com/plugins/build/plugins) · [桌面插件说明](https://developers.openai.com/plugins/deploy/desktop-only)

