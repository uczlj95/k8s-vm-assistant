using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Linq;

class Lab:Form {
 string[] hosts=Node.Names;
 Node[] nodes=new Node[3];
 bool[] probing=new bool[3];
 void RefreshNodes(){
    for(int i=0;i<3;i++)if(nodes[i]!=null)Probe(i);
 }
 void Configure(){
    if(jobs.Any(p=>p!=null)){MessageBox.Show("请等待任务完成后再修改连接。");return;}

    bool first=nodes.All(x=>x==null);
    Node[] previous=first?null:nodes;
    Node[] saved=previous; if(File.Exists(ConfigStore.FileName)){
        try{var active=ConfigStore.Load(out saved);if(first)previous=active;}
        catch(Exception ex){MessageBox.Show("无法读取原配置，请重新填写。\n"+ex.Message);}
    }
    using(var dialog=new Connections(previous,saved)){
        if(dialog.ShowDialog(this)!=DialogResult.OK){
            if(first)Close();
            return;
        }else{
            nodes=dialog.Result;
            bool selected=false;
            for(int i=0;i<3;i++){
                var n=nodes[i];
                pick[i].Enabled=n!=null; if(n==null)Status(i,"已停用","",Color.Gray);
                pick[i].Checked=n!=null&&!selected;
                selected|=n!=null;
                pick[i].Text=hosts[i]+(n==null?"   已停用":"   "+n.Ip+":"+n.Port);
                pick[i].ForeColor=Color.SlateGray;
                state[i].Text=n==null?"已停用":"等待执行";
                state[i].ForeColor=Color.SlateGray;
                buffers[i].Flush();log[i].Clear();
                if(n!=null)Print(i,n.Address+"\n运行结果会显示在这里。",Color.LightSteelBlue);
            }
        }
    }
    RefreshNodes();
 }
 string Terminal(int i){return "ssh -tt "+nodes[i].Options+nodes[i].Target;}
 void Split(){SplitTerminal.Open(nodes);}
 CheckBox[] pick=new CheckBox[3];
 RichTextBox[] log=new RichTextBox[3];
 Label[] state=new Label[3];
 Process[] jobs=new Process[3];
 TextBox cmd=new TextBox();
 Color blue=Color.FromArgb(32,92,186);
 FlowLayoutPanel bar=new FlowLayoutPanel();
 Button Add(string title,Action action){
 var b=new Button{Text=title,AutoSize=true,Height=34,FlatStyle=FlatStyle.Flat,BackColor=blue,ForeColor=Color.White,Cursor=Cursors.Hand};
 b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>{try{action();}catch(Exception x){MessageBox.Show(x.Message);}};
 bar.Controls.Add(b);return b;
 }
 readonly OutputBuffer[] buffers={new OutputBuffer(),new OutputBuffer(),new OutputBuffer()};
 void Print(int i,string line,Color color){
    if(!IsDisposed)buffers[i].Append(log[i],line+"\n",color);
 }
 readonly Button[] login=new Button[3];
 readonly Label[] access=new Label[3];
 readonly bool[] ready=new bool[3], needsLogin=new bool[3];
 void Status(int i,string text,string action,Color color,bool auth=false){
    ready[i]=auth;
    needsLogin[i]=action=="首次登录";
    access[i].Text=text;
    access[i].ForeColor=color;
    login[i].Text=action;
    login[i].Enabled=action.Length>0;
    login[i].BackColor=needsLogin[i]?blue:Color.SlateGray;
 }
 void LoginOrCheck(int i){
    if(probing[i]||jobs[i]!=null)return;
    if(!needsLogin[i]){Probe(i);return;}
    try{
        if(MessageBox.Show(this,"登录 "+nodes[i].Address+"\n\n核对主机指纹后，按提示输入这台虚拟机的密码。助手会将本机公钥添加到该账户，方便以后直接运行命令。密码不会保存。","允许这台电脑登录 "+hosts[i]+"？",MessageBoxButtons.OKCancel)==DialogResult.OK)
            Setup(i);
    }catch(Exception ex){MessageBox.Show(this,ex.Message,"登录准备失败");}
 }
 async void Probe(int i){
    if(probing[i]||jobs[i]!=null)return;
    var n=nodes[i];
    probing[i]=true;
    Status(i,"正在验证登录…","",blue);
    try{
        string error="";
        using(var p=new Process()){
            await RemoteService.Execute(p,"ssh",opts+n.Options+"-o BatchMode=yes -o StrictHostKeyChecking=yes "+n.Target+" true",null,null,
                value=>{},value=>{if(error.Length<4096)error+=value;});
            if(IsDisposed||nodes[i]!=n)return;
            if(p.ExitCode==0)Status(i,"已验证 · 可以运行命令","重新检查",Color.Teal,true);
            else if(error.Contains("Permission denied")||error.Contains("is known for"))
                Status(i,"未登录 · 请先授权","首次登录",Color.DarkGoldenrod);
            else{
                Status(i,error.Contains("HOST IDENTIFICATION")?"主机指纹变更，请核实":"连接失败，请检查地址和网络","重试",Color.Firebrick);
                Print(i,error,Color.LightSalmon);buffers[i].Flush();
            }
        }
    }catch(Exception ex){
        if(!IsDisposed&&nodes[i]==n){Status(i,"检查失败，请查看下方提示","重试",Color.Firebrick);Print(i,ex.Message,Color.Salmon);}
    }finally{
        probing[i]=false;
        if(!IsDisposed&&nodes[i]!=null&&nodes[i]!=n)Probe(i);
    }
 }
 string opts="-o ConnectTimeout=6 -o ServerAliveInterval=15 -o ServerAliveCountMax=2 ";
 async void Run(int i,string app,string args,string input,string title,bool ask=false){
 if(jobs[i]!=null){Print(i,"已有任务，未启动 "+title,Color.Gold);return;}
 var p=new Process();jobs[i]=p;
 if(ask)Status(i,"请在弹窗中完成登录","",blue);state[i].Text=ask?"正在设置登录…":"执行中…";state[i].ForeColor=blue;
 Print(i,DateTime.Now.ToString("HH:mm:ss")+"  $ "+title,Color.LightSkyBlue);
 var sw=Stopwatch.StartNew();
 try{
 await RemoteService.Execute(p,app,args,input,ask?nodes[i].Address:null,
     value=>buffers[i].Append(log[i],value,Color.WhiteSmoke),
     value=>buffers[i].Append(log[i],value,Color.LightSalmon));
 if(IsDisposed||Disposing)return;
 bool good=p.ExitCode==0;
 state[i].Text=(good?"成功":"失败")+"   退出码 "+p.ExitCode+"   "+sw.Elapsed.TotalSeconds.ToString("0.0")+" 秒";
 state[i].ForeColor=good?Color.Teal:Color.Firebrick;
 Print(i,state[i].Text,good?Color.Aquamarine:Color.LightSalmon);
 if(!good && p.ExitCode==255)Print(i,ask?"登录未完成，请检查密码和上方提示。":"SSH 连接异常，请点击重新检查。",Color.Gold);
 }catch(Exception ex){Print(i,ex.Message,Color.Salmon);state[i].Text="执行异常";try{p.Kill();}catch{}}
 finally{buffers[i].Flush();jobs[i]=null;p.Dispose();if(ask&&Visible&&!IsDisposed)Probe(i);}
 }
 int[] Targets(bool one=false,bool check=true){
 var ids=Enumerable.Range(0,3).Where(i=>nodes[i]!=null&&pick[i].Checked).ToArray();
 if(ids.Length==0||(one&&ids.Length!=1))throw new Exception(one?"请只勾选一台机器":"请勾选目标机器"); foreach(int i in ids)if(check&&!ready[i]){
    MessageBox.Show(this,hosts[i]+"："+access[i].Text+"。\n请先完成登录检查，或取消勾选这台机器。本次未执行命令。","检查所选机器");
    return new int[0];
 }
 return ids;
 }
 void OpenEditor(int i,string text){
    var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"OpenSSH","ssh.exe"),
        InteractiveCommand.Arguments(nodes[i],text)){UseShellExecute=true,WindowStyle=ProcessWindowStyle.Normal};
    using(var terminal=Process.Start(info)){}
    Print(i,"已请求打开独立终端："+text+"\n按 i 编辑，Esc 后输入 :wq 保存退出，:q! 放弃修改。回到命令行后输入 exit 断开。",Color.LightSkyBlue);
    state[i].Text="请在新终端操作 · 退出编辑器后保留命令行";
    state[i].ForeColor=blue;
 }
 void Execute(string text){
 if(string.IsNullOrWhiteSpace(text))return;
 var ids=Targets();if(ids.Length==0)return;
 if(InteractiveCommand.IsEditor(text)){
    if(ids.Length!=1){MessageBox.Show(this,"编辑文件时，请只勾选一台虚拟机。");return;}
    if(text.Trim().IndexOfAny(new[]{'\r','\n'})>=0){MessageBox.Show(this,"请单独运行编辑器命令，或打开交互终端逐行执行。");return;}
    OpenEditor(ids[0],text);
    return;
 }
 if(ids.Length>1&&MessageBox.Show(string.Join(", ",ids.Select(i=>nodes[i].Address))+"\n"+text,"批量执行？",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
 foreach(int i in ids)Run(i,"ssh",opts+nodes[i].Options+"-o BatchMode=yes -o StrictHostKeyChecking=yes "+nodes[i].Target+" bash -s",text.Replace("\r",""),text);
 }
 void Setup(int i){
 string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".ssh","k8s_lab");
 if(!File.Exists(file)&&!File.Exists(file+".pub")){
    if(MessageBox.Show("未找到实验密钥。创建本机专用的无口令 Ed25519 密钥？","配置免密",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
    Directory.CreateDirectory(Path.GetDirectoryName(file));
    var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"OpenSSH","ssh-keygen.exe"),
        "-q -t ed25519 -C k8s-lab -N \"\" -f \""+file+"\""){UseShellExecute=false,CreateNoWindow=true};
    using(var p=Process.Start(info)){p.WaitForExit();if(p.ExitCode!=0)throw new Exception("生成密钥失败");}
 }
 if(!File.Exists(file)||!File.Exists(file+".pub"))throw new Exception("密钥文件不完整，请检查 "+file);
 string key=File.ReadAllText(file+".pub").Trim();
 if(!System.Text.RegularExpressions.Regex.IsMatch(key,@"^ssh-ed25519 [A-Za-z0-9+/=]+ k8s-lab$"))throw new Exception("公钥格式不匹配");
 string script="set -e\numask 077\nmkdir -p .ssh\nchmod 700 .ssh\ntouch .ssh/authorized_keys\nchmod 600 .ssh/authorized_keys\ngrep -qxF '"+key+"' .ssh/authorized_keys || printf '\\n%s\\n' '"+key+"' >> .ssh/authorized_keys\nhostname";
 Run(i,"ssh",opts+nodes[i].Options+"-o StrictHostKeyChecking=ask -o NumberOfPasswordPrompts=1 "+nodes[i].Target+" bash -s",script,"安装实验公钥",true);
 }
 void Transfer(bool upload){
 var selected=Targets(true);if(selected.Length==0)return;int i=selected[0];
 FileDialog d=upload?(FileDialog)new OpenFileDialog():new SaveFileDialog();
 string path=upload?"./":Microsoft.VisualBasic.Interaction.InputBox("远程文件绝对路径","下载文件","/");
 if(!upload&&!System.Text.RegularExpressions.Regex.IsMatch(path,@"^/[a-zA-Z0-9_./-]+[^/]$"))return;
 if(!upload){if(path.Any(c=>!"abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_./-".Contains(c)))return;d.FileName=Path.GetFileName(path);}
 if(d.ShowDialog()!=DialogResult.OK)return;
 if(upload&&MessageBox.Show("上传至 "+nodes[i].Address+" 主目录，已有同名文件将被覆盖。继续？","上传",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
 string local="\""+d.FileName+"\"",remote=nodes[i].Target+":"+path;
 Run(i,"scp",opts+nodes[i].Options+"-o BatchMode=yes -o StrictHostKeyChecking=yes "+(upload?local+" "+remote:remote+" "+local),null,(upload?"上传 ":"下载 ")+d.FileName);
 }
 public async Task HomeTask(int i,Node[] current,string task,Form owner){
    nodes=current;
    for(int j=0;j<3;j++)pick[j].Checked=i==j;
    ready[i]=true;
    if(task=="login"){
        if(MessageBox.Show(owner,"允许将本机公钥添加至 "+current[i].Address+"？请先核对主机指纹。密码不会保存。","首次登录",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
        Setup(i);
    }else Transfer(task=="upload");
    while(jobs[i]!=null&&!owner.IsDisposed)await Task.Delay(100);
    if(!owner.IsDisposed&&log[i].TextLength>0)
        MessageBox.Show(owner,log[i].Text+(task=="login"?"\n成功后请点对应终端的「连接」。":""),Node.Names[i]+" · 操作结果");
    foreach(var b in buffers)b.Dispose();
 }
 public Lab(){
 Text="K8s Lab   /   虚拟机助手";Font=new Font("Microsoft YaHei UI",10);Size=new Size(1190,730);MinimumSize=new Size(850,580);StartPosition=FormStartPosition.CenterScreen;BackColor=Color.AliceBlue;
 var grid=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=7,Padding=new Padding(10)};
 Controls.Add(grid);
 for(int i=0;i<3;i++)grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33.33f));
 foreach(int h in new[]{86,32,66,34,42,30,0})grid.RowStyles.Add(new RowStyle(h==0?SizeType.Percent:SizeType.Absolute,h==0?100:h));
 bar.Dock=DockStyle.Fill;bar.AutoScroll=true;grid.Controls.Add(bar,0,0);grid.SetColumnSpan(bar,3);
 Add("运行命令  Ctrl+Enter",()=>Execute(cmd.Text));Add("连接设置",Configure);Add("检查登录",RefreshNodes);Add("配置目录",()=>Process.Start("explorer.exe",Path.GetDirectoryName(ConfigStore.FileName)));Add("全选 / 取消",()=>{bool v=!pick.All(c=>!c.Enabled||c.Checked);foreach(var c in pick)c.Checked=c.Enabled&&v;});
 Add("查看用户和 IP",()=>Execute("whoami; hostname; ip -4 -o addr show scope global"));
 Add("系统信息",()=>Execute("hostname; uptime; free -h; df -h /; top -bn1 | head -5"));
 Add("上传文件",()=>Transfer(true));Add("下载文件",()=>Transfer(false));
 Add("交互终端",()=>{foreach(int i in Targets(false,false))Process.Start("wt.exe",Terminal(i));});
 Add("返回常驻分屏",Split);
 Add("断开任务",()=>{foreach(int i in Targets(false,false))if(jobs[i]!=null)jobs[i].Kill();});
 Add("清屏",()=>{foreach(int i in Targets(false,false)){buffers[i].Flush();log[i].Clear();}});
 cmd.Multiline=true;cmd.Dock=DockStyle.Fill;cmd.Text="cat /etc/redhat-release";cmd.ScrollBars=ScrollBars.Vertical;
 cmd.KeyDown+=(s,e)=>{if(e.Control&&e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;((Button)bar.Controls[0]).PerformClick();}};
 var guide=new Label{Dock=DockStyle.Fill,ForeColor=blue,Text="勾选已登录的机器，按 Ctrl+Enter 运行。vi / vim 自动打开独立终端；连续操作请点「返回常驻分屏」。"};
 grid.Controls.Add(guide,0,1);grid.SetColumnSpan(guide,3);
 grid.Controls.Add(cmd,0,2);grid.SetColumnSpan(cmd,3);
 for(int i=0;i<3;i++){
 pick[i]=new CheckBox{Dock=DockStyle.Fill,Text=hosts[i],Checked=i==0};grid.Controls.Add(pick[i],i,3);
 int index=i;
 var row=new Panel{Dock=DockStyle.Fill};
 login[i]=new Button{Dock=DockStyle.Right,Width=98,FlatStyle=FlatStyle.Flat,ForeColor=Color.White};
 login[i].Click+=(s,e)=>LoginOrCheck(index);
 access[i]=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
 row.Controls.Add(access[i]);row.Controls.Add(login[i]);grid.Controls.Add(row,i,4);
 state[i]=new Label{Text="等待执行",Dock=DockStyle.Fill};grid.Controls.Add(state[i],i,5);
 log[i]=new RichTextBox{Dock=DockStyle.Fill,BackColor=Color.FromArgb(19,30,47),ForeColor=Color.White,ReadOnly=true,Font=new Font("Consolas",11),DetectUrls=false,BorderStyle=BorderStyle.None};grid.Controls.Add(log[i],i,6);

 }
 Shown+=(s,e)=>Configure();
 FormClosing+=(s,e)=>{foreach(var b in buffers)b.Dispose();foreach(var p in jobs)if(p!=null)try{p.Kill();}catch{}};
 }
 [STAThread] static void Main(string[] args){
 Application.EnableVisualStyles();
 if(args.Length>0&&Environment.GetEnvironmentVariable("LAB_HOST")!=null){
 string prompt=args[0];string host=Environment.GetEnvironmentVariable("LAB_HOST");
 if(prompt.Contains("fingerprint")||prompt.Contains("yes/no")){
 if(MessageBox.Show(prompt,"核对主机指纹 "+host,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)Console.WriteLine("yes");else Environment.ExitCode=1;return;}
 using(var f=new Form{Text=host+"  登录",Width=480,Height=180,StartPosition=FormStartPosition.CenterScreen}){
 var pass=new TextBox{Top=48,Left=15,Width=425,UseSystemPasswordChar=true};
 var ok=new Button{Top=85,Left=330,Text="确定",DialogResult=DialogResult.OK};
 f.Controls.AddRange(new Control[]{new Label{Text=prompt.Contains("password")?"请输入虚拟机账户密码（仅本次使用）":prompt,Left=15,Top=10,Width=430,Height=35},pass,ok});f.AcceptButton=ok;
 if(f.ShowDialog()==DialogResult.OK)Console.WriteLine(pass.Text);else Environment.ExitCode=1;}return;}
 if(args.Length==0||args[0]=="--split"||args[0]=="--manage"){Application.Run(new Workspace());return;}
 if(args.Length>0&&args[0]=="--upload"){
    try{
        if(!File.Exists(ConfigStore.FileName)){MessageBox.Show("请先保存连接设置，再重新启动此操作。");Application.Run(new Lab());return;}
        var lab=new Lab();lab.nodes=ConfigStore.Active();

        if(args[0]=="--upload"&&args.Length==2){
            var n=lab.nodes[0];
            if(n==null||!File.Exists(args[1]))throw new Exception("请启用 master 并选择有效文件");
            if(MessageBox.Show("上传至 "+n.Address+" 主目录，可能覆盖同名文件。","上传",MessageBoxButtons.OKCancel)!=DialogResult.OK){Environment.ExitCode=1;return;}
            var p=Process.Start("scp.exe",n.Options+"-o BatchMode=yes -o StrictHostKeyChecking=yes \""+Path.GetFullPath(args[1])+"\" "+n.Target+":./");
            p.WaitForExit();Environment.ExitCode=p.ExitCode;
            MessageBox.Show("SCP 退出码 "+p.ExitCode);return;
        }
    }catch(Exception ex){MessageBox.Show(ex.Message);Environment.ExitCode=1;return;}
 }
 Application.Run(new Lab());
 }
}
