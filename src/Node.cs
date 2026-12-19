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
}
