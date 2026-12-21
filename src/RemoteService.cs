using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

sealed class RemoteService : IDisposable {
    const string TimeoutOptions = "-o ConnectTimeout=6 -o ServerAliveInterval=15 -o ServerAliveCountMax=2 ";
    Process current;
    bool disposed;
    public bool Busy { get { return current != null; } }

    public static string Executable(string name) {
        return Path.Combine(Environment.SystemDirectory, "OpenSSH", name + ".exe");
    }

    public static string Quote(string value) {
        var result = new StringBuilder("\"");
        int slashes = 0;
        foreach (char c in value) {
            if (c == '\\') { slashes++; continue; }
            result.Append('\\', c == '"' ? slashes * 2 + 1 : slashes);
            result.Append(c);
            slashes = 0;
        }
        return result.Append('\\', slashes * 2).Append('"').ToString();
    }

    public async Task<string> InstallKey(Node node) {
        string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ssh", "k8s_lab");
        if (!File.Exists(file) && !File.Exists(file + ".pub")) {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var generated = await Run(Executable("ssh-keygen"), "-q -t ed25519 -C k8s-lab -N \"\" -f " + Quote(file), null, null);
            if (generated.ExitCode != 0) return generated.ToString();
        }
        if (!File.Exists(file) || !File.Exists(file + ".pub"))
            throw new IOException("密钥文件不完整，请检查 " + file);

        string key = File.ReadAllText(file + ".pub").Trim();
        if (!System.Text.RegularExpressions.Regex.IsMatch(key, @"\Assh-ed25519 [A-Za-z0-9+/=]+ k8s-lab\z"))
            throw new IOException("公钥格式不匹配");

        string script = "set -e\numask 077\nmkdir -p .ssh\nchmod 700 .ssh\ntouch .ssh/authorized_keys\nchmod 600 .ssh/authorized_keys\ngrep -qxF '" + key +
            "' .ssh/authorized_keys || printf '\\n%s\\n' '" + key + "' >> .ssh/authorized_keys\nhostname";
        var result = await Run(Executable("ssh"), TimeoutOptions + node.Options +
            "-o StrictHostKeyChecking=ask -o NumberOfPasswordPrompts=1 " + node.Target + " bash -s", script, node.Address);
        if (result.ExitCode == 0) return result + "\n请点击对应终端的「连接」。";
        return result.ToString();
    }

    public Task<RemoteResult> Transfer(Node node, string localPath, string remotePath, bool upload) {
        string local = Quote(Path.GetFullPath(localPath));
        string remote = node.Target + ":" + remotePath;
        string arguments = TimeoutOptions + node.Options + "-o BatchMode=yes -o StrictHostKeyChecking=yes " +
            (upload ? local + " " + remote : remote + " " + local);
        return Run(Executable("scp"), arguments, null, null);
    }

    static async Task<string> ReadOutput(StreamReader reader) {
        const int limit = 8192;
        var text = new StringBuilder();
        var buffer = new char[2048];
        int count;
        while ((count = await reader.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0) {
            text.Append(buffer, 0, count);
            if (text.Length > limit) text.Remove(0, text.Length - limit);
        }
        return text.ToString();
    }

    public async Task<RemoteResult> Run(string executable, string arguments, string input, string promptHost) {
        if (disposed) throw new ObjectDisposedException("RemoteService");
        if (Busy) throw new InvalidOperationException("已有文件或登录操作正在进行。");
        using (var process = new Process()) {
            current = process;
            try {
                var info = process.StartInfo;
                info.FileName = executable;
                info.Arguments = arguments;
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                info.RedirectStandardInput = info.RedirectStandardOutput = info.RedirectStandardError = true;
                info.StandardOutputEncoding = info.StandardErrorEncoding = Encoding.UTF8;
                if (promptHost != null) {
                    info.EnvironmentVariables["SSH_ASKPASS"] = Application.ExecutablePath;
                    info.EnvironmentVariables["SSH_ASKPASS_REQUIRE"] = "force";
                    info.EnvironmentVariables["DISPLAY"] = "localhost";
                    info.EnvironmentVariables["LAB_HOST"] = promptHost;
                }

                var exit = new TaskCompletionSource<bool>();
                process.EnableRaisingEvents = true;
                process.Exited += (sender, e) => exit.TrySetResult(true);
                process.Start();
                var stdout = ReadOutput(process.StandardOutput);
                var stderr = ReadOutput(process.StandardError);
                try {
                    if (input != null) {
                        byte[] data = Encoding.UTF8.GetBytes(input + "\n");
                        await process.StandardInput.BaseStream.WriteAsync(data, 0, data.Length).ConfigureAwait(false);
                    }
                } finally { process.StandardInput.Close(); }
                await Task.WhenAll(stdout, stderr, exit.Task).ConfigureAwait(false);
                return new RemoteResult(process.ExitCode, stdout.Result, stderr.Result);
            } catch {
                Terminate(process);
                throw;
            } finally { current = null; }
        }
    }

    static void Terminate(Process process) {
        try { if (!process.HasExited) process.Kill(); }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception) { }
    }

    public void Dispose() {
        disposed = true;
        var process = current;
        if (process != null) Terminate(process);
    }
}

sealed class RemoteResult {
    public readonly int ExitCode;
    public readonly string Output, Error;
    public RemoteResult(int exitCode, string output, string error) {
        ExitCode = exitCode;
        Output = output;
        Error = error;
    }

    public override string ToString() {
        return ((Output + "\n" + Error).Trim() + "\n" +
            (ExitCode == 0 ? "成功" : "失败") + "  ·  退出码 " + ExitCode).Trim();
    }
}
