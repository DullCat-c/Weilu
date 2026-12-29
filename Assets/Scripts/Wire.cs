using System;
using System.IO;
using System.Globalization;
using System.Net.WebSockets;
using System.Collections.Concurrent;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Wildveil {
[Serializable] public class Settings {
    public int map,day=120,count=32,decoys=3;
    public string role="rotate";
}
[Serializable] public class Member { public string id,name;public bool online;public int score; }
[Serializable] public class Point { public float x,y,z; }
[Serializable] public class Burst:Point { public int id;public string type;public float[] from; }
[Serializable] public class Message {
    public string t,name,code,id,token,msg,seer,phase,win,why,fruit,sound;
    public int me,left,index,health,focus,port,unit,slot;
    public float time,charge,x,z,range;
    public bool solo,playing,self,landed,run;
    public Settings o;
    public Point gate;public Burst spark;
    public string[] lan;
    public Member[] people;
    public float[] stats;
    [NonSerialized] public Pose[] actors;
    [NonSerialized] public float arrived;
}
[Serializable] public class Command {
    public string t,name,code,token;
    public Settings o;
    public float yaw,pitch,x,z;
    public float[] aim;
    public bool run,eat,hold,release,cancel,use,jump,call;
}
public struct Pose {
    public float x,z,angle,speed,jump,swing;
    public string kind;
    public bool eat,noise;
}
public static class Protocol {
    // The browser protocol packs each unit into a small heterogeneous array.
    static float Number(string s,ref int i){
        int sign=1,n=0,scale=1;
        if(s[i]=='-'){sign=-1;i++;}
        while(char.IsDigit(s[i]))n=n*10+s[i++]-48;
        if(s[i]=='.'){i++;while(char.IsDigit(s[i])){n=n*10+s[i++]-48;scale*=10;}}
        if(s[i]!=','&&s[i]!=']')throw new FormatException();
        i++;return sign*(float)n/scale;
    }
    public static Pose[] ReadUnits(string s){
        int i=s.IndexOf("\"units\":[",StringComparison.Ordinal);
        if(i<0)return null;
        i+=9;
        var list=new System.Collections.Generic.List<Pose>(60);
        while(s[i]=='['&&list.Count<64){
            i++;
            var p=new Pose();
            p.x=Number(s,ref i);p.z=Number(s,ref i);p.angle=Number(s,ref i);
            int start=++i;
            i=s.IndexOf('"',start);
            p.kind=s.Substring(start,i-start);i+=2;
            p.speed=Number(s,ref i);p.eat=Number(s,ref i)>0;p.jump=Number(s,ref i);
            p.noise=Number(s,ref i)>0;p.swing=Number(s,ref i);
            list.Add(p);
            if(s[i]!=',')break;i++;
        }
        return list.ToArray();
    }
}
public sealed class Wire:IDisposable {
    readonly ClientWebSocket client=new ClientWebSocket();
    readonly CancellationTokenSource stop=new CancellationTokenSource();
    readonly ConcurrentQueue<string> pending=new ConcurrentQueue<string>();
    readonly SemaphoreSlim wake=new SemaphoreSlim(0);
    public readonly ConcurrentQueue<string> inbox=new ConcurrentQueue<string>();
    public volatile string error;
    public volatile bool online;
    public Wire(string url){Task.Run(()=>Listen(url));}
    public void Send(string s){
        if(!online||pending.Count>120)return;
        pending.Enqueue(s);wake.Release();
    }
    async Task Flush(){
        try{
            while(!stop.IsCancellationRequested){
                await wake.WaitAsync(stop.Token).ConfigureAwait(false);
                string s;
                if(pending.TryDequeue(out s)){
                    var data=new ArraySegment<byte>(Encoding.UTF8.GetBytes(s));
                    await client.SendAsync(data,WebSocketMessageType.Text,true,stop.Token).ConfigureAwait(false);
                }
            }
        }catch(Exception e){if(!stop.IsCancellationRequested)error=e.Message;}
    }
    async Task Listen(string url){
        try{
            client.Options.Proxy=null;
            using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop.Token)){
                timeout.CancelAfter(5500);
                await client.ConnectAsync(new Uri(url),timeout.Token).ConfigureAwait(false);
            }
            online=true;
            var writer=Flush();
            byte[] buf=new byte[65536];
            while(!stop.IsCancellationRequested){
                int len=0;
                WebSocketReceiveResult res;
                do{
                    res=await client.ReceiveAsync(new ArraySegment<byte>(buf,len,buf.Length-len),stop.Token).ConfigureAwait(false);
                    if(res.MessageType==WebSocketMessageType.Close)throw new IOException((int?)res.CloseStatus==4001?"session moved":"connection closed");
                    len+=res.Count;
                    if(len>=buf.Length||inbox.Count>450)throw new IOException("message limit");
                }while(!res.EndOfMessage);
                inbox.Enqueue(Encoding.UTF8.GetString(buf,0,len));
            }
            await writer;
        }catch(Exception e){if(!stop.IsCancellationRequested)error=e.GetBaseException().Message;}
        finally{online=false;stop.Cancel();}
    }
    public void Dispose(){online=false;stop.Cancel();client.Abort();client.Dispose();}
}
}
