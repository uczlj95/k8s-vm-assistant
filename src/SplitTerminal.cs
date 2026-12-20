using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

static class SplitTerminal {
    delegate bool Visitor(IntPtr window,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visitor visit,IntPtr data);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr w,StringBuilder title,int max);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr w);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr w,int mode);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr w);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w,out uint pid);

    static string Marker(Node[] nodes) {
        string layout=string.Join("|",nodes.Select(n=>n==null?"-":n.Address));
        using(var hash=System.Security.Cryptography.SHA256.Create())
            return "K8sLab-"+BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(layout)),0,5).Replace("-","");
    }
    public static string Arguments(Node[] nodes){
        string tag=Marker(nodes);
        var active=Enumerable.Range(0,nodes.Length).Where(i=>nodes[i]!=null);
        return "-w new "+string.Join(" ; ",active.Select((i,j)=>
            (j==0?"new-tab ":j==1?"split-pane -H ":"split-pane -V ")+
            "--suppressApplicationTitle --title "+Node.Names[i]+"-"+tag+
            " ssh.exe -tt -o ServerAliveInterval=30 -o ServerAliveCountMax=3 -o ConnectTimeout=10 "+
            nodes[i].Options+nodes[i].Target));
    }
    static bool Activate(string tag){
        IntPtr found=IntPtr.Zero;
        EnumWindows((w,d)=>{
            var title=new StringBuilder(512);
            GetWindowText(w,title,title.Capacity);
            if(!title.ToString().Contains(tag))return true;
            uint pid;
            GetWindowThreadProcessId(w,out pid);
            try{
                using(var process=Process.GetProcessById((int)pid)){
                    if(process.ProcessName!="WindowsTerminal")return true;
                }
            }catch{return true;}
            found=w;
            return false;
        },IntPtr.Zero);
        if(found==IntPtr.Zero)return false;
        if(IsIconic(found))ShowWindowAsync(found,9);
        SetForegroundWindow(found);
        return true;
    }
    public static void Open(Node[] nodes){
        string tag=Marker(nodes);
        bool first;
        using(var guard=new Mutex(false,tag,out first)){
            if(!first||Activate(tag))return;
            Process.Start("wt.exe",Arguments(nodes));
            for(int i=0;i<20;i++){Thread.Sleep(100);if(Activate(tag))break;}
        }
    }
}
