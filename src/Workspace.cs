using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Text;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

sealed class Workspace:Form {
    readonly WebView2 web=new WebView2();
    readonly Pty[] sessions=new Pty[3];
    Node[] nodes;
    bool closing;
    public Workspace(){
        Text="K8s Lab   ·   常驻终端";
        Size=new Size(1320,840);MinimumSize=new Size(960,620);
        WindowState=FormWindowState.Maximized;
        BackColor=Color.FromArgb(12,20,32);
        web.Dock=DockStyle.Fill;web.DefaultBackgroundColor=BackColor;Controls.Add(web);
        Shown+=(s,e)=>Start();
        FormClosing+=(s,e)=>{closing=true;for(int i=0;i<3;i++)Stop(i);};
    }
    async void Start(){
        try{
            if(File.Exists(ConfigStore.FileName))nodes=ConfigStore.Active();
            else using(var d=new Connections(null,null)){
                if(d.ShowDialog()!=DialogResult.OK){Close();return;}
                nodes=d.Result;
            }
            string dir=Path.Combine(Path.GetDirectoryName(ConfigStore.FileName),"WebView");
            var env=await CoreWebView2Environment.CreateAsync(null,dir,null);
            await web.EnsureCoreWebView2Async(env);
            if(closing)return;
            var core=web.CoreWebView2;
            core.Settings.AreDevToolsEnabled=false;
            core.Settings.AreDefaultContextMenusEnabled=false;
            core.Settings.AreBrowserAcceleratorKeysEnabled=false;
            core.Settings.AreHostObjectsAllowed=false;
            core.SetVirtualHostNameToFolderMapping("terminal.invalid",Path.Combine(Application.StartupPath,"ui"),CoreWebView2HostResourceAccessKind.Deny);
            const string home="https://terminal.invalid/index.html";
            core.NavigationStarting+=(s,e)=>{if(e.Uri!=home)e.Cancel=true;};
            core.NewWindowRequested+=(s,e)=>e.Handled=true;
            core.WebMessageReceived+=(s,e)=>{if(e.Source==home&&!closing)HandleMessage(e.TryGetWebMessageAsString());};
            core.Navigate(home);
        }catch(Exception ex){if(!closing){MessageBox.Show(ex.Message,"终端启动失败");Close();}}
    }
    void Post(string text){if(!closing)web.CoreWebView2.PostWebMessageAsString(text);}
    void ListNodes(){
        string[] values=new string[3];
        for(int i=0;i<3;i++)values[i]=nodes[i]==null?"":nodes[i].Address;
        Post("nodes|"+string.Join("|",values));
    }
    void Stop(int i){
        var old=sessions[i];sessions[i]=null;
        if(old!=null)old.Dispose();
        Post("end|"+i);
    }
    void Connect(int i,int cols,int rows){
        if(sessions[i]!=null)return;
        Node n=nodes[i];
        string command="-tt -o BatchMode=yes -o StrictHostKeyChecking=yes -o ConnectTimeout=10 -o ServerAliveInterval=30 -o ServerAliveCountMax=3 "+n.Options+n.Target+
            " \"export TERM=xterm-256color; printf '\\033]0;K8SLAB_READY\\007'; exec bash -il\"";
        var session=new Pty(Path.Combine(Environment.SystemDirectory,"OpenSSH","ssh.exe"),command,cols,rows);
        sessions[i]=session;
        session.Pump(data=>{
            if(!closing)Invoke((Action)(()=>{if(sessions[i]==session)Post("data|"+i+"|"+data);}));
        },()=>{
            if(!closing&&IsHandleCreated)try{BeginInvoke((Action)(()=>{if(sessions[i]==session)Stop(i);}));}catch(InvalidOperationException){}
        });
    }
    async void HandleMessage(string msg){
        try{
            string[] f=msg.Split('|');
            if(f[0]=="init"){ListNodes();return;}
            if(f[0]=="settings"){
                Node[] saved;var active=ConfigStore.Load(out saved);
                using(var d=new Connections(active,saved)){
                    if(d.ShowDialog(this)!=DialogResult.OK)return;
                    for(int k=0;k<3;k++){
                        var a=nodes[k];var b=d.Result[k];
                        if(a!=null&&(b==null||a.Address!=b.Address))Stop(k);
                    }
                    nodes=d.Result;ListNodes();
                }
                return;
            }
            int i=int.Parse(f[1]);
            if(i<0||i>=3||nodes[i]==null)return;
            var session=sessions[i];
            switch(f[0]){
                case "connect":Connect(i,int.Parse(f[2]),int.Parse(f[3]));break;
                case "stop":Stop(i);break;
                case "resize":if(session!=null)session.Resize(int.Parse(f[2]),int.Parse(f[3]));break;
                case "key":if(session!=null)await session.Send(Convert.FromBase64String(f[2]));break;
                case "paste":if(Clipboard.ContainsText())Post("paste|"+i+"|"+Convert.ToBase64String(Encoding.UTF8.GetBytes(Clipboard.GetText())));break;
                case "copy":Clipboard.SetText(Encoding.UTF8.GetString(Convert.FromBase64String(f[2])));break;
                case "login":case "upload":case "download":
                    using(var helper=new Lab())await helper.HomeTask(i,nodes,f[0],this);
                    break;
            }
        }catch(Exception ex){if(!closing)Post("error|"+ex.Message);}
    }
}
