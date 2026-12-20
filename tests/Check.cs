using System;
using System.IO;
using System.Windows.Forms;
using System.Reflection;

class Check {
    [STAThread] static int Main() {
        var t = Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Lab.exe")).GetType("Lab");
        var editor=t.Assembly.GetType("InteractiveCommand");
        Func<string,bool> isEditor=line=>(bool)editor.GetMethod("IsEditor").Invoke(null,new object[]{line});
        foreach(string line in new[]{"vi"," vim /etc/hosts","sudo vim /tmp/test","/usr/bin/vim a","nvim test"})if(!isEditor(line))return 1;
        foreach(string line in new[]{"cat vim","vimtutor","echo vi","visible"})if(isEditor(line))return 1;
        var node=t.Assembly.GetType("Node");
        var decode=node.GetMethod("Decode");
        var rows=new[]{"10.20.30.40|student|2222","-","10.20.30.40|root|22"};
        var parsed=(Array)decode.Invoke(null,new object[]{rows});
        var split=t.Assembly.GetType("SplitTerminal").GetMethod("Arguments");
        var launch=(string)split.Invoke(null,new object[]{parsed});
        if(!launch.Contains("split-pane -H")||launch.Contains("split-pane -V")||
           launch.Contains("node1-")||!launch.Contains("node2-")||!launch.Contains("ssh.exe -tt")||
           !launch.Contains("Port=2222")||launch.Contains("bash -s"))return 1;
        var all=(Array)decode.Invoke(null,new object[]{new[]{rows[0],"10.20.30.41|root|22",rows[2]}});
        if(!((string)split.Invoke(null,new object[]{all})).Contains("split-pane -V"))return 1;
        Console.WriteLine("Persistent split routing passed.");
        var first=parsed.GetValue(0);
        var interactive=(string)editor.GetMethod("Arguments").Invoke(null,new object[]{first,"vim \"a b\""});
        if(!interactive.StartsWith("-tt ")||!interactive.Contains("student@10.20.30.40")||
            !interactive.Contains("vim \\\"a b\\\"\nexec bash -il"))return 1;
        Console.WriteLine("Interactive editor routing passed.");
        if(parsed.GetValue(1)!=null || (string)node.GetProperty("Target").GetValue(first,null)!="student@10.20.30.40"
            || !node.GetProperty("Options").GetValue(first,null).ToString().Contains("Port=2222 "))return 1;
        foreach(string bad in new[]{"-","10.20.30.40|a|22","10.20.30.500|a|22","10.0.0.1|a|65536","10.0.0.2|-x|22"}){
            try{
                decode.Invoke(null,new object[]{new[]{bad,"-",bad=="-"?"-":rows[2]}});
                return 1;
            }catch(TargetInvocationException e){if(!(e.InnerException is ArgumentException))throw;}
        }
        string tmp=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".txt");
        var store=t.Assembly.GetType("ConfigStore");store.GetField("FileName").SetValue(null,tmp);
        try{
            store.GetMethod("Save").Invoke(null,new object[]{parsed,parsed});
            store.GetMethod("Save").Invoke(null,new object[]{parsed,parsed});
            if(!System.Linq.Enumerable.SequenceEqual(rows,File.ReadAllLines(tmp)))return 1;
            var saved=(Array)parsed.Clone();
            saved.SetValue(first,1);
            store.GetMethod("Save").Invoke(null,new object[]{parsed,saved});
            object[] parameters={null};
            var loaded=(Array)store.GetMethod("Load").Invoke(null,parameters);
            if(loaded.GetValue(1)!=null||((Array)parameters[0]).GetValue(1)==null)return 1;
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
        Console.WriteLine("Connection settings checks passed.");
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
