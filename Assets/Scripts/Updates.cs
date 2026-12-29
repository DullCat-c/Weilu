using System;
using System.IO;
using System.Collections.Concurrent;
using UnityEngine;
using Process=System.Diagnostics.Process;
namespace Wildveil {
public sealed partial class WildGame {
    readonly ConcurrentQueue<string> patchEvents=new ConcurrentQueue<string>();
    Process patch;
    string patchState="",newVersion="",downloadSize="",patchChannel="";
    int patchPercent;
    bool requestedInstall,applying;
    const string releasesUrl="https://github.com/DullCat-c/Weilu/releases/latest";
    void CheckUpdates(){
        if(Application.isEditor||check||browseTest)return;
        BeginPatch(false);
    }
    void BeginPatch(bool install){
        if(patch!=null)return;
        requestedInstall=install;patchPercent=0;patchChannel="";
        patchState=install?"download":"check";
        try{
            string root=Path.GetDirectoryName(Application.dataPath);
            string file=Path.Combine(root,"Weilu.Update.exe");
            if(install){
                // Run outside the files we are about to replace.
                string dir=Path.Combine(root,".weilu-helper");
                Directory.CreateDirectory(dir);
                if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)throw new IOException();
                string copy=Path.Combine(dir,Guid.NewGuid().ToString("N")+".exe");
                File.Copy(file,copy,false);file=copy;
            }
            var info=new System.Diagnostics.ProcessStartInfo(file,install?"--install "+Process.GetCurrentProcess().Id+" "+newVersion:"--check"){
                UseShellExecute=false,WorkingDirectory=root,CreateNoWindow=true,
                RedirectStandardOutput=true,RedirectStandardInput=true
            };
            patch=new Process{StartInfo=info};
            patch.OutputDataReceived+=(sender,e)=>patchEvents.Enqueue(e.Data??"end");
            patch.Start();patch.BeginOutputReadLine();
        }catch(Exception){
            if(patch!=null)patch.Dispose();
            patch=null;patchState="failed";
        }
    }
    void PollPatch(){
        string line;
        while(!applying&&patchEvents.TryDequeue(out line)){
            var p=line.Split(' ');
            switch(p[0]){
            case "available":
                newVersion=p[1];downloadSize=(long.Parse(p[2])/1048576f).ToString("0.0")+" MB";
                patchState="available";break;
            case "current":patchState="current";break;
            case "progress":int.TryParse(p[1],out patchPercent);break;
            case "mirror":patchChannel="备用下载 · ";break;
            case "verify":patchState="verify";break;
            case "ready":
                if(page=="updating"&&requestedInstall){
                    try{
                        patch.StandardInput.WriteLine("apply");patch.StandardInput.Flush();
                        applying=true;Application.Quit();
                    }catch(IOException){patchState="failed";}
                }
                break;
            case "failed":patchState="failed";break;
            case "end":
                if(patchState!="available"&&patchState!="current")patchState="failed";
                if(patch!=null){patch.Dispose();patch=null;}
                if(page=="updating")page="updates";
                break;
            }
        }
    }
    void UpdateBadge(){
        if(patchState=="")return;
        bool available=patchState=="available";
        string label=available?"升级至 "+newVersion:patchState=="check"?"正在检查更新":patchState=="current"?"已是最新版":"检查更新";
        if(Button(W-288,43,226,48,label,available,18))page="updates";
    }
    void UpdatePanel(){
        float x=X-277,y=Y-158;
        Panel(x-42,y-38,638,391);
        Label(x,y,540,63,"游戏更新",34,cream);
        Label(x,y+66,540,40,"当前版本  "+Application.version,18,pale);
        bool ready=patchState=="available",failed=patchState=="failed";
        string text=ready?"发现新版  "+newVersion+"     /     "+downloadSize:failed?"暂时无法完成更新，可重试或手动下载":
            patchState=="current"?"已是最新版本":patchState=="check"?"正在检查 GitHub 新版本…":patchState=="verify"?"正在校验并解压更新包…":
            patchChannel+"正在下载  "+patchPercent+"%";
        Label(x,y+122,560,45,text,22,gold);
        if(page=="updating"){
            Box(x,y+190,554,7,slate);Box(x,y+190,5.54f*patchPercent,7,mint);
            Label(x,y+240,555,52,"更新完成后游戏将自动重启",19,pale,1);
            return;
        }
        Label(x,y+173,555,40,ready?"校验通过后自动重启，旧版将保留在游戏目录。":"无法连接时仍可单人练习或局域网联机。",17,pale);
        if(Button(x,y+248,121,57,"返回",false,18))page="home";
        if(Button(x+133,y+248,177,57,"发布页面",false,18))Application.OpenURL(releasesUrl);
        if(patch==null&&Button(x+322,y+248,232,57,ready?"更新并重启":"重新检查",true,18)){
            if(ready)page="updating";
            BeginPatch(ready);
        }
    }
}
}
