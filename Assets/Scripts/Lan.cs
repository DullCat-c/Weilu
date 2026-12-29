using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace Wildveil {
public sealed partial class WildGame {
    [Serializable] sealed class LanRoom {
        public string t,code,name;
        public int port,map,count;
        [NonSerialized] public string ip;
        [NonSerialized] public float seen;
        public bool Valid(){
            if(t!="weilu-lan-27"||string.IsNullOrEmpty(code)||code.Length!=6||
               string.IsNullOrEmpty(name)||name.Length>12||name.IndexOfAny(new[]{'<','>','\n','\r','\t'})>=0||
               port<1||port>65535||map<0||map>=3||count<1||count>=10)return false;
            foreach(char c in code)if(c<'0'||c>'9')return false;
            return true;
        }
    }
    UdpClient locator;
    readonly List<LanRoom> found=new List<LanRoom>();
    int firstRoom;
    float retryLan;
    void StopLan(){
        if(locator!=null){locator.Close();locator=null;}
        firstRoom=0;found.Clear();
    }
    void PollLan(){
        if(page!="join"&&!(lanTest&&peer==null&&page=="lobby")){
            if(locator!=null)StopLan();
            return;
        }
        if(now<retryLan)return;
        try{
            if(locator==null){
                locator=new UdpClient(AddressFamily.InterNetwork);
                locator.Client.ExclusiveAddressUse=false;
                locator.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.ReuseAddress,true);
                locator.Client.Bind(new IPEndPoint(IPAddress.Any,48742));
                locator.Client.Blocking=false;
            }
            var from=new IPEndPoint(IPAddress.Any,0);
            for(int i=0;i<24&&locator.Available>0;i++){
                byte[] b=locator.Receive(ref from);
                if(b.Length<30||b.Length>768)continue;
                LanRoom item;
                try{item=JsonUtility.FromJson<LanRoom>(Encoding.UTF8.GetString(b));}
                catch(ArgumentException){continue;}
                if(item==null||!item.Valid())continue;
                item.ip=from.Address.ToString();item.seen=now;
                int j=found.FindIndex(q=>q.code==item.code&&q.port==item.port&&q.name==item.name);
                if(j<0){if(found.Count<64)found.Add(item);}
                else if(found[j].ip!="127.0.0.1"||item.ip=="127.0.0.1")found[j]=item;
            }
            found.RemoveAll(q=>now-q.seen>3.6f);
            if(firstRoom>=found.Count)firstRoom=0;
        }catch(SocketException e){
            if(e.SocketErrorCode==SocketError.WouldBlock)return;
            StopLan();retryLan=now+2;Info("无法监听局域网，将自动重试");
        }
    }
    void JoinFound(LanRoom q){
        code=q.code;addr=q.ip+":"+q.port;
        StartRoom("join");
    }
    void RoomList(float x,float y){
        if(found.Count==0){
            Label(x,y+247,426,52,"正在搜索局域网房间…",23,cream,1);
            Label(x,y+314,426,40,"请让房主创建房间，留在营地等待",18,pale,1);
            Label(x,y+354,426,40,"两台电脑需接入同一局域网",18,pale,1);
        }
        for(int i=firstRoom;i<found.Count&&i<firstRoom+4;i++){
            var q=found[i];float yy=y+204+(i-firstRoom)*77;
            Label(x,yy,290,33,q.name,21,cream);
            Label(x,yy+31,290,29,maps[q.map]+"    "+q.count+" / 10 人",16,pale);
            if(Button(x+302,yy+5,124,48,"加入",true,18)){
                JoinFound(q);return;
            }
        }
        if(found.Count>4&&Button(x+139,y+525,136,60,"下一页",false,18))
            firstRoom=firstRoom+4>=found.Count?0:firstRoom+4;
        if(Button(x+290,y+525,136,60,"刷新",false,18)){StopLan();retryLan=0;}
    }
}
}
