using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

static class Program {
    [STAThread]
    static void Main(string[] args) {
        Application.EnableVisualStyles();
        string host = Environment.GetEnvironmentVariable("LAB_HOST");
        if (args.Length > 0 && host != null) {
            ReadPassword(host, args[0]);
            return;
        }

        if (args.Length > 0 && args[0] == "--upload") {
            UploadFile(args);
            return;
        }

        // Existing shortcuts using --split or --manage open the same workspace.
        Application.Run(new Workspace());
    }

    static void ReadPassword(string host, string prompt) {
        if (prompt.Contains("fingerprint") || prompt.Contains("yes/no")) {
            if (MessageBox.Show(prompt, "核对主机指纹 " + host, MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                Console.WriteLine("yes");
            else Environment.ExitCode = 1;
            return;
        }
        using (var form = new Form {
            Text = host + "  登录", Size = new Size(480, 180),
            StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false
        }) {
            var password = new TextBox { Top = 48, Left = 15, Width = 425, UseSystemPasswordChar = true };
            var ok = new Button { Top = 85, Left = 330, Text = "确定", DialogResult = DialogResult.OK };
            var cancel = new Button { Top = 85, Left = 240, Text = "取消", DialogResult = DialogResult.Cancel };
            var label = new Label { Text = prompt.Contains("password") ? "请输入虚拟机账户密码（仅本次使用）" : prompt,
                Left = 15, Top = 10, Width = 430, Height = 35 };
            form.Controls.AddRange(new Control[] { label, password, cancel, ok });
            form.AcceptButton = ok;
            form.CancelButton = cancel;
            if (form.ShowDialog() == DialogResult.OK) Console.WriteLine(password.Text);
            else Environment.ExitCode = 1;
        }
    }

    static void UploadFile(string[] args) {
        try {
            if (args.Length != 2 || !File.Exists(args[1]))
                throw new ArgumentException("请选择要上传的文件");
            if (!File.Exists(ConfigStore.FileName))
                throw new InvalidOperationException("请先打开助手并保存主机设置");
            Node master = ConfigStore.Active()[0];
            if (master == null) throw new InvalidOperationException("请先启用 master");
            if (MessageBox.Show("上传至 " + master.Address + " 主目录，可能覆盖同名文件。",
                "上传", MessageBoxButtons.OKCancel) != DialogResult.OK) {
                Environment.ExitCode = 1;
                return;
            }
            using (var service = new RemoteService()) {
                var result = service.Transfer(master, args[1], "./", true).GetAwaiter().GetResult();
                Environment.ExitCode = result.ExitCode;
                MessageBox.Show(result.ToString(), "上传结果");
            }
        } catch (Exception ex) {
            MessageBox.Show(ex.Message, "上传失败");
            Environment.ExitCode = 1;
        }
    }
}
