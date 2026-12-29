using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Globalization;
using Wildveil;
class LinkTest {
 static readonly string server="ws://127.0.0.1:18760/";
 static string Next(Wire w,string kind){
  var stop=DateTime.UtcNow.AddSeconds(11);
  while(DateTime.UtcNow<stop){
   string s;
   if(w.inbox.TryDequeue(out s)){
    if(s.Contains("\"t\":\"error\""))throw new Exception(s);
    if(s.StartsWith("{\"t\":\""+kind+"\""))return s;
   }else if(w.error!=null)throw new Exception(w.error);
   else Thread.Sleep(3);
  }throw new Exception("timeout "+kind);
 }
 static string Get(string s,string name){return Regex.Match(s,"\""+name+"\":\"([^\"]*)\"").Groups[1].Value;}
 static float F(string s,string name){return float.Parse(Regex.Match(s,"\""+name+"\":([.0-9]+)").Groups[1].Value);}
 static Wire Open(string action){
  var w=new Wire(server);Next(w,"hello");
  w.Send("{\"t\":"+action+"}");return w;
 }
 static void Main(){Run();Thread.Sleep(350);} static void Run(){
  Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
  using(var a=Open("\"create\",\"o\":{\"day\":60,\"map\":0,\"count\":32,\"role\":\"seer\"}")){
   var code=Get(Next(a,"welcome"),"code");
   using(var b=Open("\"join\",\"code\":\""+code+"\"")){
    var token=Get(Next(b,"welcome"),"token");
    Next(b,"room");
    using(var c=Open("\"resume\",\"code\":\""+code+"\",\"token\":\""+token+"\"")){
     Next(c,"welcome");Next(c,"room");Console.WriteLine("joined and transferred seat");
     a.Send("{\"t\":\"start\"}");
     int turn=0,kills=0,n=0,health=100;bool held=false;float next=60;bool night=false;
     DateTime deadline=DateTime.UtcNow.AddSeconds(110);
     double detour=0,prev=100;
     while(DateTime.UtcNow<deadline){
      string ack;while(a.inbox.TryDequeue(out ack)){} string s=Next(c,"frame");string phase=Get(s,"phase");var u=Protocol.ReadUnits(s);
      if(u.Length!=34)throw new Exception("protocol mismatch n="+u.Length+" me="+F(s,"me")+" "+s.Substring(0,290));
      n++;
      int me=(int)F(s,"me");var h=Array.Find(u,p=>p.kind=="seer");var d=u[me];
      if(phase=="ready")continue;
      if(phase=="over"){
       string win=Get(s,"win");Console.WriteLine("win="+win+" frames="+n);
       if(!night||win!="spirit"||F(s,"health")!=0)throw new Exception("expected spirit win");
       a.Send("{\"t\":\"lobby\"}");string lobby;
       do{lobby=Next(c,"room");}while(lobby.Contains("\"playing\":true"));
       Console.WriteLine("back in lobby");return;
      }
      float t=F(s,"time");
      if(phase=="day"){
       if(t<next){
        if(!held){a.Send("{\"t\":\"input\",\"hold\":true}");held=true;next=t-.89f;}
        else{
         var j=turn++%34;while(j==me||u[j].kind=="seer")j=(j+1)%34;
         var q=u[j];double x=q.x-h.x,z=q.z-h.z,len=Math.Sqrt(x*x+z*z);
         double y=(1+.28*0)*(Math.Sin(q.x*.13)*Math.Cos(q.z*.11)*1.12+Math.Sin(q.z*.21+q.x*.09)*.39+Math.Sin(.27*q.x-.15*q.z)*.18)+1.1-1.7;
         a.Send("{\"t\":\"input\",\"release\":true,\"yaw\":"+Math.Atan2(x,-z)+",\"pitch\":"+Math.Atan2(y,len)+",\"aim\":[0,1.7,0,"+j+","+Math.Sqrt(len*len+y*y)+"]}");
         held=false;next=t-1.09f;
        }
       }else a.Send("{\"t\":\"input\"}");
       if(s.Contains("\"type\":\"wrong\"")&&kills<turn){kills=turn;Console.WriteLine("wild hit, focus="+F(s,"focus"));}
      }else{
       if(d.kind!="spirit")throw new Exception("not transformed");
       if(!night){Console.WriteLine("transformed");night=true;}
       if(t>32)continue;
       double dx=h.x-d.x,dz=h.z-d.z,dist=Math.Sqrt(dx*dx+dz*dz);
       if(dist>2.3&&Math.Abs(prev-dist)<.05&&detour==0)detour=6;
       prev=dist;
       double ang=Math.Atan2(dx,-dz)+(detour>0?1.36:0);
       if(detour>0)detour--;
       c.Send("{\"t\":\"input\",\"yaw\":"+ang+",\"z\":"+(dist>1.25?1:0)+",\"run\":true,\"use\":"+(dist<2.2?"true":"false")+"}");
       if(health!=(int)F(s,"health")){health=(int)F(s,"health");Console.WriteLine("hp="+health);}
      }
     }
     throw new Exception("no result");
    }
   }
  }
 }
}



