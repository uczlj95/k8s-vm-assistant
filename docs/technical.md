# 技术说明

## 主页与会话

Program.cs 统一启动 Workspace.cs。Lab.exe、--split 和 --manage 都进入同一个主页。单个 WebView2 宿主通过仅本地虚拟域名加载 ui 中的 xterm.js，禁止跳转和打开外部窗口。页面通过 WebMessage 与 WinForms 通信。每个启用节点使用 Pty.cs 创建独立 ConPTY 和 Windows OpenSSH 进程，ssh -tt 在远端启动交互 Bash。登录后通过终端标题标识就绪，窗口大小变化触发 ResizePseudoConsole。保活间隔 30 秒，连续 3 次无响应后断开。

app.js 根据当前焦点及广播状态分发输入。默认关闭广播，单独处理 SSH 认证和 SCP。断开任一窗格会取消广播。剪贴板操作通过 WinForms STA 线程访问 Windows 剪贴板，页面捕获复制和粘贴快捷键，并提供工具栏与右键菜单。粘贴交给 xterm.js 处理，沿用当前同步状态。关闭窗口逐个释放本窗口持有的进程句柄和伪控制台，不按进程名批量终止。退出单个窗格可重新连接，其他窗格保留当前目录。Windows Terminal 的快捷键配置不影响主页。

## 设置与认证

ConfigStore.cs 在 %LOCALAPPDATA%\K8sVmAssistant\nodes.txt 读写 master、node1、node2。每行格式为 IP|用户名|端口，停用时前置 !，空节点用 -。临时文件写入后替换。修改地址会断开变更节点的连接。WebView2 用户数据放在同一目录的 WebView 子目录。

RemoteService.cs 直接管理 SSH 公钥安装、SCP 文件传输及子进程状态。任务结束返回输出和退出码，关闭主页时会终止正在运行的本地任务。首次登录前可在虚拟机控制台用 ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub 核对指纹。助手通过 SSH_ASKPASS 获取密码，公钥追加到远端账户的 authorized_keys。本机密钥路径为用户目录下 .ssh/k8s_lab。主会话只使用已知主机与非交互认证，不向终端广播登录密码。进入 shell 后主动输入的任何内容都会受同步开关控制。

## 构建与验证

restore.ps1 恢复 WebView2 SDK 1.0.2903.40、xterm.js 5.5.0 和 addon-fit 0.10.0，校验下载包 SHA256。首次构建后可复用 deps 中的十个运行资源和许可证。下载包和完整 SDK 解压目录仅在恢复依赖时临时存在。build.ps1 生成 x64 WinForms 程序与本地资源。需安装 WebView2 运行时。同步或关闭验收应在实验环境中验证各窗格的 hostname、Vim 空白缓冲区、top 以及关闭前后的 SSH 子进程。自动检查覆盖配置读写、参数校验、文件路径引号、子进程输出和退出码，不等同于真实 SSH 端到端测试。
