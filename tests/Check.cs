using System;
using System.IO;
using System.Windows.Forms;
using System.Reflection;

class Check {
    [STAThread] static int Main() {
        var t = Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Lab.exe")).GetType("Lab");
        using (var form = (Form)Activator.CreateInstance(t, true)) {
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var logs = (RichTextBox[])t.GetField("log", flags).GetValue(form);
            var jobs = (System.Diagnostics.Process[])t.GetField("jobs", flags).GetValue(form);
            for (int i = 0; i < 3; i++) {
                string args = "/d /c \"echo out-" + i + " & echo err-" + i + " 1>&2 & exit /b " + i + "\"";
                t.GetMethod("Run", flags).Invoke(form, new object[] {
                    i, Path.Combine(Environment.SystemDirectory, "cmd"), args, null, "check", false
                });
            }
            var timer = System.Diagnostics.Stopwatch.StartNew();
            while (Array.Exists(jobs, p => p != null) && timer.Elapsed.TotalSeconds < 15) {
                Application.DoEvents();
                System.Threading.Thread.Sleep(20);
            }
            for (int i = 0; i < 3; i++) {
                string line = logs[i].Text;
                Console.WriteLine(line);
                if (jobs[i] != null || !line.Contains("out-" + i) || !line.Contains("err-" + i)
                    || !line.Contains((i == 0 ? "成功" : "失败") + "   退出码 " + i)) return 1;
                for (int j = 0; j < 3; j++)
                    if (i != j && (line.Contains("out-" + j) || line.Contains("err-" + j))) return 1;
            }
            return 0;
        }
    }
}
