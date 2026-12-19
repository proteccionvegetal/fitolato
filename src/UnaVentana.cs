using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace FitoLab {
 internal sealed class OneWindow : IDisposable {
  readonly EventWaitHandle requested;
  readonly Mutex gate;
  readonly MemoryMappedFile owner;
  readonly System.Windows.Forms.Timer timer;
  internal readonly bool IsPrimary;
  [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int processId);
  static string Key(bool test) { return @"Local\LemarScience.FitoLab.064df63e" + (test?".Test":""); }
  internal OneWindow(bool test){
   var key=Key(test);
   requested=new EventWaitHandle(false,EventResetMode.AutoReset,key+".Activate");
   gate=new Mutex(false,key+".Instance");
   try { IsPrimary=gate.WaitOne(0); } catch(AbandonedMutexException){ IsPrimary=true; }
   if(!IsPrimary){
    try {
     using(var map=MemoryMappedFile.OpenExisting(key+".Owner",MemoryMappedFileRights.Read))
     using(var view=map.CreateViewAccessor(0,4,MemoryMappedFileAccess.Read)){
      int pid=view.ReadInt32(0);
      if(pid>0) AllowSetForegroundWindow(pid);
     }
    } catch(FileNotFoundException) { }
    requested.Set();return;
   }
   owner=MemoryMappedFile.CreateOrOpen(key+".Owner",4);
   using(var view=owner.CreateViewAccessor()) using(var current=Process.GetCurrentProcess()) view.Write(0,current.Id);
   timer=new System.Windows.Forms.Timer{Interval=80};
  }
  internal void Listen(Action activation){
   if(!IsPrimary)throw new InvalidOperationException();
   timer.Tick+=(s,e)=>{if(requested.WaitOne(0))activation();};
   timer.Start();
  }
  internal void Listen(Form form){
   Listen(()=>{
    var window=form.OwnedForms.Length==0?form:form.OwnedForms[form.OwnedForms.Length-1];
    if(form.WindowState==FormWindowState.Minimized)form.WindowState=FormWindowState.Normal;
    window.Activate();
   });
  }
  internal static int Test(string marker){
   using(var single=new OneWindow(true)){
    if(!single.IsPrimary)return 7;
    using(var form=new Form{ShowInTaskbar=false,Opacity=0})
    using(var watchdog=new System.Windows.Forms.Timer{Interval=12000}){
     int result=8;
     single.Listen(()=>{File.WriteAllText(marker+".activated","1");result=0;form.Close();});
     form.Shown+=(s,e)=>{File.WriteAllText(marker+".ready","1");watchdog.Start();};
     watchdog.Tick+=(s,e)=>form.Close();
     Application.Run(form);
     return result;
    }
   }
  }
  public void Dispose(){
   if(timer!=null)timer.Dispose();
   if(owner!=null)owner.Dispose();
   if(IsPrimary)gate.ReleaseMutex();
   gate.Dispose();
   requested.Dispose();
  }
 }
}
