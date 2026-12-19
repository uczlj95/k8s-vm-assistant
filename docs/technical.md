# 技术说明

## 运行结构

src/Lab.cs 包含 WinForms 主窗口、网络探测、子进程管理和 SSH 密码提示窗口。build.ps1 调用系统自带的 64 位 Framework C# 编译器，引用 Microsoft.VisualBasic 的输入框组件，无需安装 NuGet 包。程序直接调用 Windows OpenSSH，不依赖 Kubernetes API，集群初始化前也可使用。

| 入口 | 行为 |
| --- | --- |
| Probe | 启动后每 8 秒探测三台主机的 TCP 22，单次等待约 2.2 秒。可达只表示端口响应。 |
| Execute | 读取勾选项，多机确认后逐台启动异步任务。同一主机已有任务时拒绝重复启动。 |
| Run / ReadLines | 通过标准输入传入 UTF-8 脚本，分别异步读取 stdout 和 stderr，等待两路结束与进程退出。 |
| Setup | 读取本机公钥，调用 SSH 在远端用户目录创建 .ssh 并按行去重追加 authorized_keys。 |
| Transfer | 通过 scp 单机上传至 /root/ 或按远程绝对路径下载。下载路径限英文、数字、点、斜线、下划线和短横线。 |
| K8s.cmd | 检查宿主机是否占用 .100，再通过 wt 打开三个交互式 SSH 窗格。 |

## 认证与地址迁移

1. 用 VMware 控制台确认各机地址。实验环境的 Windows VMnet8 为 192.168.79.1/24，NAT 网关为 192.168.79.2。其他环境无需照搬网关。
2. 将 examples/ssh_config 中对应段落合并到用户目录的 .ssh/config，保留原配置。具体主机段应放在通配默认值前。用 `ssh -G master` 核对 hostname、user 和 identityfile。
3. 新电脑缺少专用密钥时在 PowerShell 运行下列命令，已有密钥请勿覆盖。助手读取固定文件名与公钥注释。

```powershell
ssh-keygen -t ed25519 -C k8s-lab -f "$HOME\.ssh\k8s_lab"
```

4. 在各虚拟机控制台运行 `ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub`，将 SHA256 指纹与首次 SSH 提示逐一比对。遇到主机密钥变更应先查明原因。
5. 图形安装借助 SSH_ASKPASS 调用同一 exe 的提示窗口。若系统客户端未弹窗，打开根目录 Setup-SSH.cmd 手动完成。使用带口令的私钥时须先将密钥加载到 ssh-agent。日常命令启用 BatchMode 与严格主机检查，不会自动接受未知指纹。
6. 执行 `ssh -o BatchMode=yes node1 hostname` 检验登录。若更换网段，同步修改 SSH 配置、Lab.cs 中的探测地址和标签、K8s.cmd 中的地址及冲突检查，再重新构建。修改别名时也要检查 Setup-SSH.cmd 与 VS Code 任务。

## 输出与故障定位

- 使用 ssh 运行 bash -s，每次调用独立。脚本默认返回最后一条命令的状态，要求前一步成功才继续时使用 &&。命令文本也会显示在窗口中，请勿把密码或令牌写进命令。
- 两条输出流按行刷新，相对顺序不保证。程序自身缓冲或没有换行时可能延迟显示。单栏超过约 18 万字符会在后续追加时清空。窗口内容不自动写入日志文件。
- 退出码 0 表示进程报告成功。255 常见于 SSH 连接或认证失败，请结合错误文本判断。连接超时为 6 秒，远端命令本身没有总时限。「断开任务」只终止本地连接，远程后台进程可能继续运行。
- 端口不可达时先在控制台检查 `ip -4 addr` 和 `systemctl status sshd`。认证失败时核对用户、密钥、远端 .ssh 目录权限 700 与 authorized_keys 权限 600。
- 当前实验使用 root，适合隔离实验网。上传前核对目标路径，避免覆盖文件。不要将含凭据的配置加入版本控制。

## 测试边界

tests/Check.cs 在隐藏窗体中通过反射调用实际 Run 方法，启动三个本地 cmd 子进程，检查各栏独立输出与退出码 0、1、2。最长等待 15 秒。测试不连接虚拟机，不验证密码弹窗、真实 SSH、SCP 或分屏。修改方法签名、字段或状态文字时需同步维护断言。GitHub Actions 在推送、拉取请求或手动触发时运行相同测试。
