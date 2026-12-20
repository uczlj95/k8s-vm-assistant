using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class Connections:Form {
    public Node[] Result;
    public Connections(Node[] current, Node[] saved) {
        Text="K8s Lab   /   连接设置";
        Font=new Font("Microsoft YaHei UI",10);
        ClientSize=new Size(660,365);
        FormBorderStyle=FormBorderStyle.FixedDialog;
        StartPosition=FormStartPosition.CenterScreen;
        MaximizeBox=MinimizeBox=false;
        BackColor=Color.White;
        Controls.Add(new Label{Text="选择要管理的虚拟机",Font=new Font(Font.FontFamily,16,FontStyle.Bold),Left=25,Top=20,AutoSize=true});
        Controls.Add(new Label{Text="勾选机器并确认地址。下一步会检查登录权限，首次使用请点击「首次登录」。",Left=26,Top=65,AutoSize=true,ForeColor=Color.SlateGray});
        int[] left={28,175,390,545};
        string[] headings={"启用节点","IPv4 地址","SSH 用户名","端口"};
        for(int j=0;j<4;j++)Controls.Add(new Label{Text=headings[j],Left=left[j],Top=108,AutoSize=true});
        var enabled=new CheckBox[3];
        var fields=new TextBox[3,3];
        for(int i=0;i<3;i++){
            int row=i,y=138+46*i;
            Node x=saved==null?null:saved[i];
            enabled[i]=new CheckBox{Text=Node.Names[i],Checked=current==null||current[i]!=null,Left=left[0],Top=y,Width=130};
            Controls.Add(enabled[i]);
            string[] values=x==null?new[]{current==null?"192.168.79."+(100+i):"","root","22"}:new[]{x.Ip,x.User,x.Port.ToString()};
            for(int j=0;j<3;j++){
                fields[i,j]=new TextBox{Text=values[j],Left=left[j+1],Top=y,Width=new[]{190,130,85}[j],Enabled=enabled[i].Checked};
                Controls.Add(fields[i,j]);
            }
            enabled[i].CheckedChanged+=(s,e)=>{for(int j=0;j<3;j++)fields[row,j].Enabled=enabled[row].Checked;};
        }
        var cancel=new Button{Text="取消",Left=372,Top=298,Width=100,Height=40,DialogResult=DialogResult.Cancel};
        var save=new Button{Text="保存并检查登录",Left=485,Top=298,Width=145,Height=40,BackColor=Color.FromArgb(32,92,186),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
        Controls.AddRange(new Control[]{cancel,save});AcceptButton=save;CancelButton=cancel;
        save.Click+=(s,e)=>{
            try{
                var rows=Enumerable.Range(0,3).Select(i=>enabled[i].Checked?
                    string.Join("|",Enumerable.Range(0,3).Select(j=>fields[i,j].Text.Trim())):"-").ToArray();
                var result=Node.Decode(rows);
                var stored=(Node[])result.Clone();
                for(int i=0;i<3;i++)if(result[i]==null){
                    try{stored[i]=Node.Parse(fields[i,0].Text.Trim(),fields[i,1].Text.Trim(),fields[i,2].Text.Trim());}
                    catch(ArgumentException){stored[i]=saved==null?null:saved[i];}
                }
                ConfigStore.Save(result,stored);Result=result;DialogResult=DialogResult.OK;
            }catch(Exception ex){MessageBox.Show(this,ex.Message,"无法保存");}
        };
    }
}
