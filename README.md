# K8s 虚拟机助手

在一个 Windows 窗口中管理 1～3 台 Linux 虚拟机。每个窗格保持独立的 SSH 会话，支持 Vim、top、同步输入和文件传输。

## 首次运行

两种启动方式都需要 64 位 Windows 10 1809 或更新版本、.NET Framework 4.8、Windows OpenSSH 客户端和 [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。虚拟机需要启用 SSH，并且 Windows 能访问对应端口。

### 从 GitHub 下载源码

1. [下载源码 ZIP](https://github.com/uczlj95/k8s-vm-assistant/archive/refs/heads/main.zip)，右键选择「全部解压」。
2. 打开包含 `build.ps1` 的目录，双击 **Start.cmd**。首次启动会从 NuGet 和 npm 下载依赖，校验 SHA-256 后编译并打开助手。无需安装 Git、Node.js 或 Visual Studio。
3. 以后双击同一个 `Start.cmd`。启动脚本会检查程序文件和源码更新时间，必要时重新构建。

### 将已编译的程序复制到另一台电脑

在已成功构建的电脑上关闭助手，复制项目中的**整个 `bin` 文件夹**，包括 `ui` 子目录、DLL 和许可证。确认目标电脑已安装上述运行环境，再双击复制后的 **`bin\Lab.exe`**。这一步可以跳过下载构建依赖和编译。

## 更新与迁移

- **同一台电脑更新**　保存终端中的文件，关闭助手。将新版源码 ZIP 解压到新目录，双击 `Start.cmd`。同一 Windows 账户会自动读取已有主机设置。
- **换电脑**　按 `Win+R` 打开 `%LOCALAPPDATA%\K8sVmAssistant`，将 `nodes.txt` 复制到目标电脑的相同位置，或在新电脑重新填写主机信息。该文件只保存节点状态、IP、用户名和端口。
- **首次授权**　新电脑需要单独完成 SSH 授权。请在对应窗格点击「首次登录」，核对主机指纹后按提示操作。请勿将私钥打包进项目或上传到 GitHub。

## 使用

1. **连接**　点「主机设置」选择主机、地址、账户和端口。首次连接失败时，可点窗格上的「首次登录」，核实主机指纹，输入密码安装公钥，再点「连接」。
2. **终端**　单击窗格即可输入。蓝框表示当前窗格。可切换布局、放大当前窗格、清屏。拖选终端文字后按 Ctrl+C 复制，Ctrl+V 粘贴。也可使用 Ctrl+Shift+C/V、工具栏按钮或右键菜单。没有选中文字时 Ctrl+C 仍用于中断当前命令。
3. **同步**　所有启用的节点均已连接且至少两台时，点右上角「同步输入」或按 Ctrl+Alt+B。橙色边框表示输入将发往全部窗格。先试 hostname。输入密码或执行各机不同的操作前，请先关闭同步。
4. **文件**　上传和下载只操作工具栏标出的当前主机。上传到登录用户主目录，注意同名文件覆盖。

Vim 按 i 编辑，Esc 后输入 :wq 保存退出，:q! 放弃。top 按 q 退出。同步只复制按键，各机的文件、光标位置与程序状态可能不同。放大或断开任一主机会取消同步。

输入 exit 结束当前会话。关闭助手将终止本窗口创建的全部 SSH 会话，请先保存文件。已在远端独立运行的后台服务不会随之关闭。

## 构建与排错

关闭助手后，在项目根目录打开命令提示符或 PowerShell，运行以下命令重新构建并执行测试。测试结束后可双击 `bin\Lab.exe`。

```powershell
.\Start.cmd -Test
```

| 现象 | 检查方法 |
| --- | --- |
| 首次启动下载失败 | 检查是否能访问 api.nuget.org 和 registry.npmjs.org，恢复网络后重新双击 Start.cmd。 |
| 提示找不到 ssh 或 scp | 在 Windows「可选功能」中安装 OpenSSH 客户端。 |
| 终端启动失败或页面空白 | 检查 WebView2 Runtime 和 bin 下的 ui 目录、DLL 是否完整。 |
| SSH 连接超时 | 在虚拟机控制台执行 `ip -4 addr`，核对 IP 和网卡状态，再检查 SSH 端口。 |

详见[技术说明](docs/technical.md)。
