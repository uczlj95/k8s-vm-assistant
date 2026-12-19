using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class Node {
    public string Ip, User;
    public int Port;
    public string Target { get { return User+"@"+Ip; } }
    public string Address { get { return Target+":"+Port; } }
    public string Options {
        get { return "-F none -o Port="+Port+" -o IdentitiesOnly=yes -o IdentityFile=~/.ssh/k8s_lab "; }
    }
    public static Node Parse(string ip, string user, string port) {
        IPAddress addr;
        int n;
        if (!IPAddress.TryParse(ip, out addr) || addr.ToString()!=ip ||
            addr.AddressFamily!=System.Net.Sockets.AddressFamily.InterNetwork ||
            addr.GetAddressBytes()[0]==0 || addr.GetAddressBytes()[0]>=224)
            throw new ArgumentException("请输入完整的 IPv4 地址，例如 192.168.79.100");
        if (!Regex.IsMatch(user, @"\A[a-zA-Z_][a-zA-Z0-9_.-]{0,63}\z"))
            throw new ArgumentException("请检查 SSH 用户名");
        if (!int.TryParse(port,out n) || n<1 || n>65535)
            throw new ArgumentException("端口范围为 1 到 65535");
        return new Node{Ip=ip,User=user,Port=n};
    }
    public static Node[] Decode(string[] rows) {
        if(rows.Length!=3) throw new FormatException("需要三个节点配置行");
        var nodes=new Node[3];
        for(int i=0;i<3;i++) {
            if(rows[i]=="-")continue;
            var fields=rows[i].Split('|');
            if(fields.Length!=3)throw new FormatException("配置行格式错误");
            try {
                nodes[i]=Parse(fields[0],fields[1],fields[2]);
                if(nodes.Take(i).Any(x=>x!=null && x.Ip==nodes[i].Ip && x.Port==nodes[i].Port))
                    throw new ArgumentException("IP 和端口与前面的节点重复");
            } catch(ArgumentException e){throw new ArgumentException(Names[i]+"  "+e.Message);}
        }
        if(nodes.All(x=>x==null))throw new ArgumentException("请至少启用一个节点");
        return nodes;
    }
    public static readonly string[] Names={"master","node1","node2"};
    public static string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"K8sVmAssistant","nodes.txt");
    public static void Save(Node[] nodes) {
        Directory.CreateDirectory(Path.GetDirectoryName(FileName));
        string temp=FileName+"."+Guid.NewGuid()+".tmp";
        File.WriteAllLines(temp,nodes.Select(x=>x==null?"-":x.Ip+"|"+x.User+"|"+x.Port));
        if(File.Exists(FileName))File.Replace(temp,FileName,null);
        else File.Move(temp,FileName);
    }
}

class Connections:Form {
    public Node[] Result;
    public Connections(Node[] current) {
        Text="K8s Lab   /   连接设置";
        Font=new Font("Microsoft YaHei UI",10);
        ClientSize=new Size(660,365);
        FormBorderStyle=FormBorderStyle.FixedDialog;
        StartPosition=FormStartPosition.CenterScreen;
        MaximizeBox=MinimizeBox=false;
        BackColor=Color.White;
        Controls.Add(new Label{Text="配置虚拟机",Font=new Font(Font.FontFamily,16,FontStyle.Bold),Left=25,Top=20,AutoSize=true});
        Controls.Add(new Label{Text="仅连接已启用的节点。保存后开始检测端口，不保存密码。",Left=26,Top=65,AutoSize=true,ForeColor=Color.SlateGray});
        int[] left={28,175,390,545};
        string[] headings={"启用节点","IPv4 地址","SSH 用户名","端口"};
        for(int j=0;j<4;j++)Controls.Add(new Label{Text=headings[j],Left=left[j],Top=108,AutoSize=true});
        var enabled=new CheckBox[3];
        var fields=new TextBox[3,3];
        for(int i=0;i<3;i++){
            int row=i,y=138+46*i;
            Node x=current==null?null:current[i];
            enabled[i]=new CheckBox{Text=Node.Names[i],Checked=current==null||x!=null,Left=left[0],Top=y,Width=130};
            Controls.Add(enabled[i]);
            string[] values=x==null?new[]{current==null?"192.168.79."+(100+i):"","root","22"}:new[]{x.Ip,x.User,x.Port.ToString()};
            for(int j=0;j<3;j++){
                fields[i,j]=new TextBox{Text=values[j],Left=left[j+1],Top=y,Width=new[]{190,130,85}[j],Enabled=enabled[i].Checked};
                Controls.Add(fields[i,j]);
            }
            enabled[i].CheckedChanged+=(s,e)=>{for(int j=0;j<3;j++)fields[row,j].Enabled=enabled[row].Checked;};
        }
        var cancel=new Button{Text="取消",Left=372,Top=298,Width=100,Height=40,DialogResult=DialogResult.Cancel};
        var save=new Button{Text="保存并连接",Left=485,Top=298,Width=145,Height=40,BackColor=Color.FromArgb(32,92,186),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
        Controls.AddRange(new Control[]{cancel,save});AcceptButton=save;CancelButton=cancel;
        save.Click+=(s,e)=>{
            try{
                var rows=Enumerable.Range(0,3).Select(i=>enabled[i].Checked?
                    string.Join("|",Enumerable.Range(0,3).Select(j=>fields[i,j].Text.Trim())):"-").ToArray();
                var result=Node.Decode(rows);
                Node.Save(result);Result=result;DialogResult=DialogResult.OK;
            }catch(Exception ex){MessageBox.Show(this,ex.Message,"无法保存");}
        };
    }
}
