using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

static class RemoteService {
    public static async Task<bool> Probe(Node node) {
        using(var client=new TcpClient()){
            try{
                var task=client.ConnectAsync(node.Ip,node.Port);
                if(await Task.WhenAny(task,Task.Delay(2200))!=task)return false;
                await task;
                return true;
            }catch(SocketException){return false;}
        }
    }

    // Bound each read even if the remote process never emits a newline.
    static async Task Drain(StreamReader reader,Action<string> append) {
        var buffer=new char[4096];
        int count;
        while((count=await reader.ReadAsync(buffer,0,buffer.Length))>0){
            append(new string(buffer,0,count));
            await Task.Yield();
        }
    }
    public static async Task Execute(Process p,string app,string args,string input,
        string promptHost,Action<string> stdout,Action<string> stderr){
        var a=p.StartInfo;
        a.FileName=Path.Combine(Environment.SystemDirectory,"OpenSSH",app+".exe");
        a.Arguments=args;
        a.UseShellExecute=false;
        a.CreateNoWindow=true;
        a.RedirectStandardOutput=a.RedirectStandardError=a.RedirectStandardInput=true;
        a.StandardOutputEncoding=a.StandardErrorEncoding=Encoding.UTF8;
        if(promptHost!=null){
            a.EnvironmentVariables["SSH_ASKPASS"]=System.Windows.Forms.Application.ExecutablePath;
            a.EnvironmentVariables["SSH_ASKPASS_REQUIRE"]="force";
            a.EnvironmentVariables["DISPLAY"]="localhost";
            a.EnvironmentVariables["LAB_HOST"]=promptHost;
        }
        var exit=new TaskCompletionSource<bool>();
        p.EnableRaisingEvents=true;
        p.Exited+=(sender,e)=>exit.TrySetResult(true);
        p.Start();
        var output=Drain(p.StandardOutput,stdout);
        var error=Drain(p.StandardError,stderr);
        try{
            if(input!=null){
                var data=Encoding.UTF8.GetBytes(input+"\n");
                await p.StandardInput.BaseStream.WriteAsync(data,0,data.Length);
            }
        }finally{p.StandardInput.Close();}
        await Task.WhenAll(output,error,exit.Task);
    }
}
