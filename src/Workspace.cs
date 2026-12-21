using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Text;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

sealed class Workspace:Form {
    readonly WebView2 web=new WebView2();
    readonly Pty[] sessions=new Pty[3];
    readonly RemoteService remote=new RemoteService();
    Node[] nodes;
    bool closing;
    public Workspace(){
        Text="K8s Lab   ·   常驻终端";
        Size=new Size(1320,840);MinimumSize=new Size(960,620);
        WindowState=FormWindowState.Maximized;
        BackColor=Color.FromArgb(12,20,32);
        web.Dock=DockStyle.Fill;web.DefaultBackgroundColor=BackColor;Controls.Add(web);
        Shown+=(s,e)=>Start();
        FormClosing+=(s,e)=>{closing=true;remote.Dispose();for(int i=0;i<3;i++)Stop(i);};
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
    async System.Threading.Tasks.Task RemoteTask(int index,string task) {
        if(remote.Busy) {
            MessageBox.Show(this,"请等待当前文件或登录操作完成。","操作进行中");
            return;
        }

        Node node=nodes[index];
        string result;
        if(task=="login") {
            if(MessageBox.Show(this,"允许将本机公钥添加至 "+node.Address+"？请核对主机指纹。密码不会保存。",
                "首次登录",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
            string keyPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".ssh","k8s_lab");
            if(!File.Exists(keyPath)&&!File.Exists(keyPath+".pub") &&
                MessageBox.Show(this,"创建本机专用的无口令 Ed25519 密钥？","创建密钥",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
            Post("notice|"+Node.Names[index]+" 正在设置登录");
            result=await remote.InstallKey(node);
        } else {
            bool upload=task=="upload";
            string remotePath=upload?"./":Microsoft.VisualBasic.Interaction.InputBox("远程文件绝对路径","下载文件","/");
            if(!upload && !System.Text.RegularExpressions.Regex.IsMatch(remotePath,@"\A/[a-zA-Z0-9_./-]*[a-zA-Z0-9_.-]\z"))return;
            using(FileDialog dialog=upload?(FileDialog)new OpenFileDialog():new SaveFileDialog()) {
                if(!upload)dialog.FileName=Path.GetFileName(remotePath);
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                if(upload && MessageBox.Show(this,"上传至 "+node.Address+" 主目录，可能覆盖同名文件。",
                    "上传",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
                Post("notice|"+Node.Names[index]+" 正在"+(upload?"上传":"下载")+"文件");
                result=(await remote.Transfer(node,dialog.FileName,remotePath,upload)).ToString();
            }
        }
        if(!closing) {
            Post("notice|"+Node.Names[index]+" 操作结束");
            MessageBox.Show(this,result,Node.Names[index]+" · 操作结果");
        }
    }
    static async System.Threading.Tasks.Task<string> ReadClipboard(){
        for(int attempt=0;;attempt++){
            try{return Clipboard.GetText(TextDataFormat.UnicodeText);}
            catch(System.Runtime.InteropServices.ExternalException){
                if(attempt>=4)throw;
            }
            await System.Threading.Tasks.Task.Delay(40);
        }
    }
    async void HandleMessage(string msg){
        try{
            string[] f=msg.Split('|');
            if(f[0]=="init"){ListNodes();return;}
            if(f[0]=="settings"){
                if(remote.Busy){MessageBox.Show(this,"请等待当前文件或登录操作完成。");return;}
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
                case "paste":
                    string text=await ReadClipboard();
                    if(string.IsNullOrEmpty(text))Post("notice|剪贴板中没有文字");
                    else Post("paste|"+i+"|"+Convert.ToBase64String(Encoding.UTF8.GetBytes(text)));
                    break;
                case "copy":
                    string selection=Encoding.UTF8.GetString(Convert.FromBase64String(f[2]));
                    if(!string.IsNullOrEmpty(selection)){
                        Clipboard.SetDataObject(selection,true,5,40);
                        Post("notice|已复制选中文字");
                    }
                    break;
                case "login":case "upload":case "download":
                    await RemoteTask(i,f[0]);
                    break;
            }
        }catch(Exception ex){if(!closing)Post("error|"+ex.Message);}
    }
}
