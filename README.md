# K8s 虚拟机助手

在 Windows 桌面上管理三台用于学习 Kubernetes 的 CentOS 虚拟机。勾选目标后按 Ctrl+Enter 执行命令，每台机器独立显示标准输出、错误、退出码和耗时。默认只选择第一个启用的节点。

## 本机使用

双击桌面「K8s 虚拟机助手」或运行 `bin\Lab.exe`。每次打开主程序先显示连接设置，首次预填下表地址，之后回显上次保存的值。可启用 1 至 3 台机器，分别填写 IPv4、SSH 用户名及端口。点击「保存并连接」后检测端口，之后点击「刷新状态」手动更新。助手不维持后台 SSH 会话。点击「配置目录」可备份 nodes.txt，停用节点也保留地址、用户名和端口。文件不含密码或私钥。使用工具栏的「连接设置」可随时修改空闲节点配置。先选一台机器，点「配置免密」，核对指纹后输入该机密码，再点「验证登录」。对其余节点重复操作。已配置过的机器可直接验证。

| 节点名称 | 实验地址 | 用途 |
| --- | --- | --- |
| master | 192.168.79.100 | 控制平面 |
| node1 | 192.168.79.101 | 工作节点 |
| node2 | 192.168.79.102 | 工作节点 |

试运行 `hostname && uptime`。每次运行都会新建 Bash 会话，要保留目录请在同一次执行中写 `cd /etc && pwd`。vi、交互式提问和持续刷新请使用「交互终端」。批量执行使用 root 权限，确认前请核对目标和命令。

## 从源码构建

需要 64 位 Windows、.NET Framework 4.8 和 Windows OpenSSH 客户端。交互终端和分屏需要 Windows Terminal。VS Code 为可选组件。

在项目根目录打开 PowerShell。

```powershell
.\build.ps1 -Test
.\bin\Lab.exe
```

仅编译时使用 `.\build.ps1`。更新前先关闭运行中的助手。桌面分屏快捷方式通过 K8s.cmd 调用 bin 下的程序，直接使用上次保存的配置。

新电脑请先按[技术说明](docs/technical.md)准备 节点名称与密钥。仓库不含私钥和编译产物。个人 YAML 可放在忽略提交的 local 目录。VS Code 任务「Upload current YAML to master」会将当前文件传到 已启用的 master 用户主目录，可能覆盖同名文件。

## 维护

- [架构、认证与排障](docs/technical.md)
- [命令行可选 SSH 别名样例](examples/ssh_config)
- [Windows 自动检查](.github/workflows/windows.yml)

提交问题时请附操作步骤、退出码和脱敏输出。不要上传密码、私钥或 kubeconfig。
