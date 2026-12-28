# K8s 虚拟机助手

双击项目根目录的 Start.cmd，直接在主页使用三个常驻 SSH 终端。已配置的节点会自动尝试密钥登录。无需打开 Windows Terminal。

## Windows 一键启动

1. [下载最新版源码 ZIP](https://github.com/uczlj95/k8s-vm-assistant/archive/refs/heads/main.zip)，或在 GitHub 仓库点击 **Code → Download ZIP**。
2. 右键 ZIP 选择「全部解压」，打开包含 build.ps1 的目录。
3. 双击 **Start.cmd**。首次运行会从 NuGet 和 npm 下载依赖、校验 SHA256、编译并启动。以后可直接双击同一文件。无需安装 Git、Node.js 或 Visual Studio。

运行环境为 Windows 10 1809 及以上 x64、.NET Framework 4.8、Windows OpenSSH 客户端和 [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。首次构建需联网。启动失败时窗口会保留报错，便于排查。

首次使用请填写虚拟机 IP、SSH 用户和端口。更新时关闭旧窗口，将新版 ZIP 解压到新目录，再双击 Start.cmd。主机配置保存在用户目录，升级后自动读取。要制作离线运行包，可将首次构建生成的整个 bin 文件夹复制到目标电脑，再打开 Lab.exe。

## 使用

1. **连接**　点「主机设置」选择主机、地址、账户和端口。首次连接失败时，可点窗格上的「首次登录」，核实主机指纹，输入密码安装公钥，再点「连接」。
2. **终端**　单击窗格即可输入。蓝框表示当前窗格。可切换布局、放大当前窗格、清屏。拖选终端文字后按 Ctrl+C 复制，Ctrl+V 粘贴。也可使用 Ctrl+Shift+C/V、工具栏按钮或右键菜单。没有选中文字时 Ctrl+C 仍用于中断当前命令。
3. **同步**　所有启用的节点均已连接且至少两台时，点右上角「同步输入」或按 Ctrl+Alt+B。橙色边框表示输入将发往全部窗格。先试 hostname。输入密码或执行各机不同的操作前，请先关闭同步。
4. **文件**　上传和下载只操作工具栏标出的当前主机。上传到登录用户主目录，注意同名文件覆盖。

Vim 按 i 编辑，Esc 后输入 :wq 保存退出，:q! 放弃。top 按 q 退出。同步只复制按键，各机的文件、光标位置与程序状态可能不同。放大或断开任一主机会取消同步。

输入 exit 结束当前会话。关闭助手将终止本窗口创建的全部 SSH 会话，请先保存文件。已在远端独立运行的后台服务不会随之关闭。

## 构建

需要 Windows 10 1809 或更新的 64 位系统、.NET Framework 4.8、OpenSSH 客户端、WebView2 Runtime。关闭助手后在项目根目录运行以下命令。

```powershell
.\build.ps1 -Test
.\bin\Lab.exe
```

第一次构建需联网下载固定版本依赖。deps 只保留构建与运行所需的 DLL、终端资源和许可证。部署时复制整个 bin 目录，包含 ui 和 DLL。配置文件保存在 %LOCALAPPDATA%\K8sVmAssistant\nodes.txt，不含密码。详见[技术说明](docs/technical.md)。
