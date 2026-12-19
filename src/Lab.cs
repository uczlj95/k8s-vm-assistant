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
 Timer timer=new Timer{Interval=8000};
 void RefreshNodes(){
    for(int i=0;i<3;i++)if(nodes[i]!=null)Probe(i);
 }
 void Configure(){
    if(jobs.Any(p=>p!=null)){MessageBox.Show("请等待任务完成后再修改连接。");return;}
    timer.Stop();
    bool first=nodes.All(x=>x==null);
    Node[] previous=first?null:nodes;
    if(first&&File.Exists(Node.FileName)){
        try{previous=Node.Decode(File.ReadAllLines(Node.FileName));}
        catch(Exception ex){MessageBox.Show("无法读取原配置，请重新填写。\n"+ex.Message);}
    }
    using(var dialog=new Connections(previous)){
        if(dialog.ShowDialog(this)!=DialogResult.OK){
            if(first){Close();return;}
        }else{
            nodes=dialog.Result;
            bool selected=false;
            for(int i=0;i<3;i++){
                var n=nodes[i];
                pick[i].Enabled=n!=null;
                pick[i].Checked=n!=null&&!selected;
                selected|=n!=null;
                pick[i].Text=hosts[i]+(n==null?"   已停用":"   "+n.Ip+":"+n.Port);
                pick[i].ForeColor=Color.SlateGray;
                state[i].Text=n==null?"已停用":"等待执行";
                state[i].ForeColor=Color.SlateGray;
                log[i].Clear();
                if(n!=null)Print(i,n.Address+"\n每次执行均启动新的 Bash 会话。",Color.LightSteelBlue);
            }
        }
    }
    RefreshNodes();timer.Start();
 }
 string Terminal(int i){return "ssh "+nodes[i].Options+nodes[i].Target;}
 void Split(){
    var active=Enumerable.Range(0,3).Where(i=>nodes[i]!=null);
    Process.Start("wt.exe","-w new "+string.Join(" ; ",active.Select((i,j)=>
        (j==0?"new-tab ":j==1?"split-pane -H ":"split-pane -V ")+"--title "+hosts[i]+" "+Terminal(i))));
 }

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
 void Print(int i,string line,Color color){
 if(IsDisposed)return;
 var r=log[i];if(r.TextLength>180000)r.Clear();
 r.SelectionStart=r.TextLength;r.SelectionLength=0;r.SelectionColor=color;r.AppendText(line+"\n");r.ScrollToCaret();
 }
 async void Probe(int i){
 var n=nodes[i];var c=new TcpClient();bool ok=false;
 try{var t=c.ConnectAsync(n.Ip,n.Port);if(await Task.WhenAny(t,Task.Delay(2200))==t){await t;ok=true;}}catch{}finally{c.Close();}
 if(IsDisposed)return;
 if(nodes[i]!=n)return; pick[i].Text=hosts[i]+"  "+n.Ip+":"+n.Port+(ok?"   ● SSH 可达":"   ○ 未连接");
 pick[i].ForeColor=ok?Color.Teal:Color.Firebrick;
 }
 string opts="-o ConnectTimeout=6 -o ServerAliveInterval=15 -o ServerAliveCountMax=2 ";
 async void Run(int i,string app,string args,string input,string title,bool ask=false){
 if(jobs[i]!=null){Print(i,"已有任务，未启动 "+title,Color.Gold);return;}
 var p=new Process();jobs[i]=p;
 var a=p.StartInfo;a.FileName=Path.Combine(Environment.SystemDirectory,"OpenSSH",app+".exe");a.Arguments=args;
 a.UseShellExecute=false;a.CreateNoWindow=true;a.RedirectStandardOutput=a.RedirectStandardError=a.RedirectStandardInput=true;
 a.StandardOutputEncoding=a.StandardErrorEncoding=Encoding.UTF8;
 if(ask){a.EnvironmentVariables["SSH_ASKPASS"]=Application.ExecutablePath;a.EnvironmentVariables["SSH_ASKPASS_REQUIRE"]="force";a.EnvironmentVariables["DISPLAY"]="localhost";a.EnvironmentVariables["LAB_HOST"]=nodes[i].Address;}
 state[i].Text="执行中…";state[i].ForeColor=blue;
 Print(i,DateTime.Now.ToString("HH:mm:ss")+"  $ "+title,Color.LightSkyBlue);
 var sw=Stopwatch.StartNew();
 try{
 p.Start();
 var output=ReadLines(i,p.StandardOutput,Color.WhiteSmoke);
 var error=ReadLines(i,p.StandardError,Color.LightSalmon);
 if(input!=null){var data=Encoding.UTF8.GetBytes(input+"\n");await p.StandardInput.BaseStream.WriteAsync(data,0,data.Length);}
 p.StandardInput.Close();
 await Task.WhenAll(output,error,Task.Run(()=>p.WaitForExit()));
 bool good=p.ExitCode==0;
 state[i].Text=(good?"成功":"失败")+"   退出码 "+p.ExitCode+"   "+sw.Elapsed.TotalSeconds.ToString("0.0")+" 秒";
 state[i].ForeColor=good?Color.Teal:Color.Firebrick;
 Print(i,state[i].Text,good?Color.Aquamarine:Color.LightSalmon);
 if(!good && p.ExitCode==255)Print(i,"请检查网络、主机指纹或免密登录。",Color.Gold);
 }catch(Exception ex){Print(i,ex.Message,Color.Salmon);state[i].Text="执行异常";try{p.Kill();}catch{}}
 finally{jobs[i]=null;p.Dispose();}
 }
 async Task ReadLines(int i,StreamReader reader,Color color){
 string line;while((line=await reader.ReadLineAsync())!=null)Print(i,line,color);
 }
 int[] Targets(bool one=false){
 var ids=Enumerable.Range(0,3).Where(i=>nodes[i]!=null&&pick[i].Checked).ToArray();
 if(ids.Length==0||(one&&ids.Length!=1))throw new Exception(one?"请只勾选一台机器":"请勾选目标机器");return ids;
 }
 void Execute(string text){
 if(string.IsNullOrWhiteSpace(text))return;
 var ids=Targets();
 if(ids.Length>1&&MessageBox.Show(string.Join(", ",ids.Select(i=>nodes[i].Address))+"\n"+text,"批量执行？",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
 foreach(int i in ids)Run(i,"ssh",opts+nodes[i].Options+"-o BatchMode=yes -o StrictHostKeyChecking=yes "+nodes[i].Target+" bash -s",text.Replace("\r",""),text);
 }
 void Setup(){
 int i=Targets(true)[0];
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
 int i=Targets(true)[0];
 FileDialog d=upload?(FileDialog)new OpenFileDialog():new SaveFileDialog();
 string path=upload?"./":Microsoft.VisualBasic.Interaction.InputBox("远程文件绝对路径","下载文件","/");
 if(!upload&&!System.Text.RegularExpressions.Regex.IsMatch(path,@"^/[a-zA-Z0-9_./-]+[^/]$"))return;
 if(!upload){if(path.Any(c=>!"abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_./-".Contains(c)))return;d.FileName=Path.GetFileName(path);}
 if(d.ShowDialog()!=DialogResult.OK)return;
 if(upload&&MessageBox.Show("上传至 "+nodes[i].Address+" 主目录，已有同名文件将被覆盖。继续？","上传",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
 string local="\""+d.FileName+"\"",remote=nodes[i].Target+":"+path;
 Run(i,"scp",opts+nodes[i].Options+"-o BatchMode=yes -o StrictHostKeyChecking=yes "+(upload?local+" "+remote:remote+" "+local),null,(upload?"上传 ":"下载 ")+d.FileName);
 }
 Lab(){
 Text="K8s Lab   /   虚拟机助手";Font=new Font("Microsoft YaHei UI",10);Size=new Size(1190,730);MinimumSize=new Size(850,580);StartPosition=FormStartPosition.CenterScreen;BackColor=Color.AliceBlue;
 var grid=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=5,Padding=new Padding(10)};
 Controls.Add(grid);
 for(int i=0;i<3;i++)grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33.33f));
 foreach(int h in new[]{88,78,42,32,0})grid.RowStyles.Add(new RowStyle(h==0?SizeType.Percent:SizeType.Absolute,h==0?100:h));
 bar.Dock=DockStyle.Fill;bar.AutoScroll=true;grid.Controls.Add(bar,0,0);grid.SetColumnSpan(bar,3);
 Add("执行 Ctrl+Enter",()=>Execute(cmd.Text));Add("连接设置",Configure);Add("全选 / 取消",()=>{bool v=!pick.All(c=>!c.Enabled||c.Checked);foreach(var c in pick)c.Checked=c.Enabled&&v;});
 Add("配置免密",Setup);Add("验证登录",()=>Execute("whoami; hostname; ip -4 -o addr show scope global"));
 Add("系统信息",()=>Execute("hostname; uptime; free -h; df -h /; top -bn1 | head -5"));
 Add("上传",()=>Transfer(true));Add("下载",()=>Transfer(false));
 Add("交互终端",()=>{foreach(int i in Targets())Process.Start("wt.exe",Terminal(i));});
 Add("多机分屏",Split);
 Add("断开任务",()=>{foreach(int i in Targets())if(jobs[i]!=null)jobs[i].Kill();});
 Add("清屏",()=>{foreach(int i in Targets())log[i].Clear();});
 cmd.Multiline=true;cmd.Dock=DockStyle.Fill;cmd.Text="hostname && ip -4 -o addr show scope global";cmd.ScrollBars=ScrollBars.Vertical;
 cmd.KeyDown+=(s,e)=>{if(e.Control&&e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;((Button)bar.Controls[0]).PerformClick();}};
 grid.Controls.Add(cmd,0,1);grid.SetColumnSpan(cmd,3);
 for(int i=0;i<3;i++){
 pick[i]=new CheckBox{Dock=DockStyle.Fill,Text=hosts[i],Checked=i==0};grid.Controls.Add(pick[i],i,2);
 state[i]=new Label{Text="等待执行",Dock=DockStyle.Fill};grid.Controls.Add(state[i],i,3);
 log[i]=new RichTextBox{Dock=DockStyle.Fill,BackColor=Color.FromArgb(19,30,47),ForeColor=Color.White,ReadOnly=true,Font=new Font("Consolas",11),DetectUrls=false,BorderStyle=BorderStyle.None};grid.Controls.Add(log[i],i,4);

 }
 timer.Tick+=(s,e)=>RefreshNodes();Shown+=(s,e)=>Configure();
 FormClosing+=(s,e)=>{timer.Stop();foreach(var p in jobs)if(p!=null)try{p.Kill();}catch{}};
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
 f.Controls.AddRange(new Control[]{new Label{Text=prompt,Left=15,Top=10,Width=430,Height=35},pass,ok});f.AcceptButton=ok;
 if(f.ShowDialog()==DialogResult.OK)Console.WriteLine(pass.Text);else Environment.ExitCode=1;}return;}
 if(args.Length>0){
    try{
        if(!File.Exists(Node.FileName)){MessageBox.Show("请先保存连接设置，再重新启动此操作。");Application.Run(new Lab());return;}
        var lab=new Lab();lab.nodes=Node.Decode(File.ReadAllLines(Node.FileName));
        if(args[0]=="--split"){lab.Split();return;}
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
