using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

// Accessed only from the WinForms synchronization context.
sealed class OutputBuffer : IDisposable {
    readonly StringBuilder pending=new StringBuilder();
    readonly Timer timer=new Timer{Interval=80};
    Color color;
    RichTextBox box;
    bool disposed;
    public OutputBuffer(){timer.Tick+=(s,e)=>Flush();}
    public void Append(RichTextBox target,string text,Color next){
        if(disposed||target.IsDisposed)return;
        if(color!=next)Flush();
        box=target;
        color=next;
        if(text.Length>32768){pending.Clear();text=text.Substring(text.Length-32768);}
        pending.Append(text);
        if(pending.Length>=8192)Flush();
        else if(!timer.Enabled)timer.Start();
    }
    public void Flush(){
        if(disposed)return;
        timer.Stop();
        if(pending.Length==0||box.IsDisposed)return;
        if(box.TextLength+pending.Length>32768){
            box.Select(0,Math.Max(box.TextLength-16384,box.TextLength+pending.Length-32768));
            box.SelectedText="";
        }
        box.Select(box.TextLength,0);
        box.SelectionColor=color;
        box.SelectedText=pending.ToString();
        pending.Clear();
        box.ScrollToCaret();
    }
    public void Dispose(){disposed=true;timer.Dispose();}
}
