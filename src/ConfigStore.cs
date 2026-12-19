using System;
using System.IO;
using System.Linq;

static class ConfigStore {
    public static string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"K8sVmAssistant","nodes.txt");

    public static Node[] Load(out Node[] saved) {
        string[] rows=File.ReadAllLines(FileName);
        var active=Node.Decode(rows.Select(r=>r.StartsWith("!")?"-":r).ToArray());
        saved=(Node[])active.Clone();
        for(int i=0;i<rows.Length;i++){
            if(!rows[i].StartsWith("!"))continue;
            string[] f=rows[i].Substring(1).Split('|');
            if(f.Length!=3)throw new FormatException("停用节点配置格式错误");
            saved[i]=Node.Parse(f[0],f[1],f[2]);
        }
        return active;
    }
    public static Node[] Active(){
        Node[] saved;
        return Load(out saved);
    }
    public static void Save(Node[] active, Node[] saved) {
        Directory.CreateDirectory(Path.GetDirectoryName(FileName));
        string temp=FileName+"."+Guid.NewGuid()+".tmp";
        try{
            File.WriteAllLines(temp,active.Select((n,i)=>{
                var x=n??saved[i];
                return x==null?"-":(n==null?"!":"")+x.Ip+"|"+x.User+"|"+x.Port;
            }));
            if(File.Exists(FileName))File.Replace(temp,FileName,null);
            else File.Move(temp,FileName);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
}
