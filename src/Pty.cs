using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

// A Windows pseudoconsole gives ssh a real terminal and propagates window changes.
sealed class Pty : IDisposable {
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Startup {
        public int cb;
        public IntPtr reserved,desktop,title;
        public int x,y,width,height,cols,rows,fill,flags;
        public short show,unused;
        public IntPtr buffer,input,output,error,attributes;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Info { public IntPtr process,thread; public int pid,tid; }
    [DllImport("kernel32",SetLastError=true)] static extern bool CreatePipe(out SafeFileHandle read,out SafeFileHandle write,IntPtr attr,int size);
    [DllImport("kernel32")] static extern int CreatePseudoConsole(int size,SafeFileHandle input,SafeFileHandle output,int flags,out IntPtr console);
    [DllImport("kernel32")] static extern int ResizePseudoConsole(IntPtr console,int size);
    [DllImport("kernel32")] static extern void ClosePseudoConsole(IntPtr console);
    [DllImport("kernel32",SetLastError=true)] static extern bool InitializeProcThreadAttributeList(IntPtr list,int count,int flags,ref IntPtr size);
    [DllImport("kernel32",SetLastError=true)] static extern bool UpdateProcThreadAttribute(IntPtr list,int flags,IntPtr key,IntPtr value,IntPtr size,IntPtr previous,IntPtr result);
    [DllImport("kernel32")] static extern void DeleteProcThreadAttributeList(IntPtr list);
    [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool CreateProcess(string exe,System.Text.StringBuilder command,IntPtr pa,IntPtr ta,bool inherit,int flags,IntPtr env,string dir,ref Startup start,out Info info);
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32")] static extern bool TerminateProcess(IntPtr h,uint code);
    [DllImport("kernel32")] static extern uint WaitForSingleObject(IntPtr h,uint milliseconds);
    static void Check(bool ok){if(!ok)throw new System.ComponentModel.Win32Exception();}
    static int Size(int cols,int rows){return Math.Min(500,Math.Max(10,rows))*65536+Math.Min(500,Math.Max(20,cols));}
    IntPtr console,process;
    FileStream input,output;
    volatile bool closed;
    public void Resize(int cols,int rows){if(!closed)ResizePseudoConsole(console,Size(cols,rows));}
    public Pty(string exe,string args,int cols,int rows){
        SafeFileHandle a=null,b=null,c=null,d=null;
        IntPtr list=IntPtr.Zero,size=IntPtr.Zero;
        bool initialized=false;
        try{
            Check(CreatePipe(out a,out b,IntPtr.Zero,0));
            Check(CreatePipe(out c,out d,IntPtr.Zero,0));
            Marshal.ThrowExceptionForHR(CreatePseudoConsole(Size(cols,rows),a,d,0,out console));
            input=new FileStream(b,FileAccess.Write,4096,false);b=null;
            output=new FileStream(c,FileAccess.Read,4096,false);c=null;
            InitializeProcThreadAttributeList(IntPtr.Zero,1,0,ref size);
            list=Marshal.AllocHGlobal(size);
            Check(InitializeProcThreadAttributeList(list,1,0,ref size));initialized=true;
            Check(UpdateProcThreadAttribute(list,0,(IntPtr)0x20016,console,(IntPtr)IntPtr.Size,IntPtr.Zero,IntPtr.Zero));
            var start=new Startup{cb=Marshal.SizeOf(typeof(Startup)),attributes=list};
            Info pi;
            Check(CreateProcess(exe,new System.Text.StringBuilder("\""+exe+"\" "+args),IntPtr.Zero,IntPtr.Zero,false,0x80000,IntPtr.Zero,null,ref start,out pi));
            process=pi.process;CloseHandle(pi.thread);
        }catch{Dispose();throw;}
        finally{
            if(initialized)DeleteProcThreadAttributeList(list);
            if(list!=IntPtr.Zero)Marshal.FreeHGlobal(list);
            foreach(var h in new[]{a,b,c,d})if(h!=null)h.Dispose();
        }
    }
    readonly SemaphoreSlim gate=new SemaphoreSlim(1,1);
    public async Task Send(byte[] bytes){
        await gate.WaitAsync();
        try{
            if(closed)return;
            await input.WriteAsync(bytes,0,bytes.Length);
            await input.FlushAsync();
        }finally{gate.Release();}
    }
    public void Pump(Action<string> data,Action done){
        Task.Run(()=>{
            try{
                var buf=new byte[16384];
                int count;
                while(!closed&&(count=output.Read(buf,0,buf.Length))>0)data(Convert.ToBase64String(buf,0,count));
            }catch(IOException){}catch(InvalidOperationException){}
            finally{output.Dispose();if(!closed)done();}
        });
        Task.Run(()=>{
            while(!closed){
                if(WaitForSingleObject(process,200)==0){if(!closed)done();return;}
            }
        });
    }
    public void Dispose(){
        if(closed)return;
        closed=true;
        if(process!=IntPtr.Zero)TerminateProcess(process,0);
        var pc=console;var proc=process;
        Task.Run(()=>{
            if(pc!=IntPtr.Zero)ClosePseudoConsole(pc);
            if(input!=null)try{input.Dispose();}catch(IOException){}
            if(proc!=IntPtr.Zero){Thread.Sleep(250);CloseHandle(proc);}
        });
    }
}
