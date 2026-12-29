using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Collections;
using M=UnityEngine.Mathf;
namespace Wildveil {
public sealed partial class WildGame {
    // Exercises the stock room protocol on a private loopback host, with a second seat.
    bool beaconRun,lanTest;
    int growls;
    float peerFood=75;
    string discovered;
    bool maulRun;
    bool jetUsed,jetSeen,rehearsal,begun,ended,arrowHit,clawWin,capturing,miss,rangeCheck;
    Wire peer;
    int peerId=-1,lastHealth=100,swings,shots;
    float nextPeer,nextSwing,startAgain=-1,previousRelease=-10;
    readonly HashSet<string> photos=new HashSet<string>();
    readonly Dictionary<string,List<float>> timings=new Dictionary<string,List<float>>();
    double lastStamp;
    float onFoot,atSpeed;
    void RunTest(){
        rehearsal=check=true;timeout=now+(lanTest||biteTest||trailTest?45:195);
        rules.role=lanTest||nibbleTest?"deer":trailTest?(listenAsHunter?"seer":"deer"):"rotate";rules.day=60;
        Debug.LogFormat("WildRun {0} {1}x{2} fast={3} MSAA={4}",SystemInfo.graphicsDeviceName,Screen.width,Screen.height,fast,QualitySettings.antiAliasing);
        StartRoom("create");
    }
    void SaveFrame(string label){
        if(capturing||!photos.Add(label))return;
        capturing=true;StartCoroutine(ReadFrame(label));
    }
    IEnumerator ReadFrame(string label){
        yield return new WaitForEndOfFrame();
        var screen=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        screen.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
        File.WriteAllBytes(Path.Combine(Application.persistentDataPath,"QA-"+label+".png"),screen.EncodeToPNG());
        Destroy(screen);capturing=false;lastStamp=0;
    }
    void Record(){
        double stamp=Time.realtimeSinceStartupAsDouble;
        double diff=stamp-lastStamp;
        bool valid=lastStamp>0&&!capturing;lastStamp=stamp;
        if(!valid||!live||frame.phase=="ready"||frame.time>59)return;
        string tag=trailTest?"tracking":biteTest?"foraging":beaconRun?"beacon_"+frame.phase:seer?"archery":frame.phase=="night"?"night":frame.actors[frame.me].speed>6?"jet":"walk";
        List<float> a;if(!timings.TryGetValue(tag,out a))timings[tag]=a=new List<float>(4096);
        a.Add((float)diff*1000);
    }
    void Report(){
        foreach(var entry in timings){
            var a=entry.Value;
            a.Sort();double sum=0;int hitches=0;
            foreach(float ms in a){sum+=ms;if(ms>25)hitches++;}
            Debug.LogFormat("WildRun {0} frames={1} seconds={2:F2} fps={3:F2} p95ms={4:F2} p99ms={5:F2} maxms={6:F2} over25={7}",entry.Key,a.Count,sum/1000,1000*a.Count/sum,a[(a.Count-1)*95/100],a[(a.Count-1)*99/100],a[a.Count-1],hitches);
        }
        if(!lanTest&&!beaconRun&&!biteTest&&!trailTest)Debug.LogFormat("WildRun result targetedShots={0} catch={1} swings={2} kill={3} travel={4:F1}m jet={5:F1}s offTarget={6} outOfReach={7}",shots,arrowHit,swings,clawWin,onFoot,atSpeed,miss,rangeCheck);
    }
    float Seek(Vector2 src,Vector2 dst){
        Vector2 dir=dst-src;float length=dir.magnitude;dir.Normalize();
        float best=length,off=0;
        foreach(var ob in world.grove.objects){
            Vector2 rel=new Vector2(ob.x,ob.z)-src;
            float z=Vector2.Dot(dir,rel),x=dir.x*rel.y-dir.y*rel.x;
            float radius=ob.r+.65f;
            if(z<.02f||z>=best||z>radius+2.2f||M.Abs(x)>radius)continue;
            best=z;
            off=(x>0?-1:1)*M.Max(.12f,M.Asin(M.Clamp(radius/rel.magnitude,0,1))-M.Atan2(M.Abs(x),z)+.05f);
        }
        return M.Atan2(dir.x,-dir.y)+off;
    }
    bool TestForage(Vector2 src,float food,ref float heading,ref float forward){
        if(food>52)return false;
        Vector2 pick=src;float best=999;
        for(int i=0;i<world.grove.fruit.Length;i++){
            if(frame.fruit[i]!='1')continue;
            var berry=world.grove.fruit[i];
            var pos=new Vector2(berry.x,berry.z);
            float d=Vector2.Distance(pos,src);
            if(d<best){best=d;pick=pos;}
        }
        if(best<2.1f){forward=0;return true;}
        forward=1;heading=Seek(src,pick);return false;
    }
    void DriveTest(float dt,ref float x,ref float z,ref bool run,ref bool press,ref bool release,ref bool call){
        x=z=0;run=press=release=call=false;
        if(!live||frame.phase=="ready"||peerId<0)return;
        var other=frame.actors[peerId];
        var pos=new Vector2(other.x,other.z);
        var diff=pos-local;float d=diff.magnitude;
        float towards=M.Atan2(diff.x,-diff.y);
        if(lanTest)return;
        if(trailTest){TrailStep(pos,towards,d,ref call,ref z);return;}
        if(nibbleTest){NibbleTest(ref z,ref run);return;}
        if(biteTest){ForageTest(pos,towards);return;}
        if(beaconRun){
            if(frame.phase=="day"){
                yaw=towards;pitch=-.035f;
                if(now>=nextPeer){
                    nextPeer=now+.04f;
                    float heading=Seek(pos,local),forward=d>5?1:0;
                    bool eat=TestForage(pos,peerFood,ref heading,ref forward);
                    peer.Send(JsonUtility.ToJson(new Command{t="input",z=forward,eat=eat,yaw=heading}));
                }
                if(frame.time<3)SaveFrame("portrait");
            }else if(frame.gate!=null){
                var gate=new Vector2(frame.gate.x,frame.gate.z);
                yaw=towards;pitch=0;
                if(frame.time<33.4f)SaveFrame("specter");
                if(frame.time<32.55f)SaveFrame("mask");
                if(maulRun){
                    if(frame.time<31.87f&&now>=nextPeer){
                        nextPeer=now+.04f;
                        peer.Send(JsonUtility.ToJson(new Command{t="input",z=d>1.64f?1:0,use=d<2.36f,yaw=Seek(pos,local)}));
                    }
                    return;
                }
                if(frame.time<32){
                    yaw=Seek(local,gate);z=1;run=true;
                    if(Vector2.Distance(local,gate)<13)SaveFrame("escape");
                    if(Vector2.Distance(local,gate)<6)SaveFrame("lantern");
                }
            }
            return;
        }
        if(seer){
            var deer=world.herd[peerId];
            if(deer==null)return;
            Vector3 sight=deer.root.position+Vector3.up*(deer.height+1.13f)-cam.transform.position;
            yaw=M.Atan2(sight.x,sight.z);
            pitch=M.Atan2(sight.y,new Vector2(sight.x,sight.z).magnitude);
            if(frame.time>57.5f){
                pitch=.55f;
                if(!drawing&&previousRelease<0&&frame.time<59.85f)press=true;
                if(drawing&&now-drawStart>.89f){
                    release=true;previousRelease=now;
                    Debug.Log("WildRun deliberate high shot mesh="+world.Aim()[3]);
                }
                if(!miss&&frame.spark!=null&&frame.spark.type=="fade"){miss=true;Debug.Log("WildRun high shot confirmed miss");}
                return;
            }
            zoom=d<15;
            if(d<16&&!drawing&&frame.stats[2]<=0&&now-previousRelease>1.4f)press=true;
            if(drawing&&now-drawStart>.9f&&d<9&&!photos.Contains("aim")){
                SaveFrame("aim");return;
            }
            if(drawing&&now-drawStart>1&&d<9){
                var candidate=world.Aim();
                if(candidate[3]==peerId||now-drawStart>4){
                    release=true;shots++;previousRelease=now;
                    Debug.LogFormat("WildRun release mesh={0} intended={1} depth={2:F2} moving={3:F1}",candidate[3],peerId,candidate[4],other.speed);
                }
            }
            if(now>=nextPeer){
                nextPeer=now+.033f;
                float angle=Seek(pos,local);
                if(d<8.4f)angle=towards+1.50f;
                peer.Send(JsonUtility.ToJson(new Command{t="input",z=1,run=d>10,yaw=angle}));
            }
        }else if(frame.phase=="day"){
            if(frame.time>48){
                yaw=Seek(local,pos);
                z=d>5?1:0;run=d>6;
                if(z==0){z=1;yaw=towards+1.5f;}
            }else if(frame.time>5){
                // Circle the hunter between trips to a berry bush.
                float angle=towards+M.PI*.5f-M.Clamp((d-4)*.48f,-1.32f,1.32f);
                run=false;
                yaw=angle;z=1;
                if(frame.time<38&&!jetUsed){call=jetUsed=true;}
                if(frame.actors[frame.me].speed>10&&frame.time<37.67f&&!jetSeen){
                    jetSeen=true;SaveFrame("jet");Debug.LogFormat("WildRun Jet speed={0} cooldown={1}",frame.actors[frame.me].speed,frame.stats[3]);
                }
                if(frame.time<46.9f&&frame.time>46.4f)SaveFrame("gallop");
                if(frame.time<26&&frame.time>25){yaw=towards-.49f;run=false;z=0;if(frame.time<25.37f)SaveFrame("ranger");}
                if(frame.actors[frame.me].jump>.68f)SaveFrame("leap");
                if(frame.time<37.55f&&frame.time>37.36f)SaveFrame("boost");
                if(frame.actors[frame.me].speed>6){
                    atSpeed+=dt;
                    if(atSpeed>.6f)SaveFrame("run");
                    if(atSpeed>1.2f)SaveFrame("stride");
                }
                if(frame.time<41&&!run)SaveFrame("walk");
            }else{yaw=towards;z=d>4?1:0;}
            testEatPressed=TestForage(local,frame.stats[0],ref yaw,ref z);
            onFoot+=frame.actors[frame.me].speed*dt;
        }else if(frame.phase=="night"){
            yaw=d>2.45f?Seek(local,pos):towards;
            if(frame.time<34.5f&&frame.time>34)SaveFrame("rise");
            if(frame.time<34&&frame.time>32)SaveFrame("change");
            if(frame.time<33.5f&&frame.time>32.55f&&frame.gate!=null){
                yaw=M.Atan2(frame.gate.x-local.x,local.y-frame.gate.z);
                if(frame.time<33.24f)SaveFrame("beacon");
            }
            if(frame.time<32){
                if(frame.time>30.5f){
                    if(nextSwing==0&&d>2.65f){
                        nextSwing=now+1.18f;press=true;
                        Debug.LogFormat("WildRun deliberate distant swing d={0:F2}",d);
                    }
                    if(nextSwing>0&&frame.time<31.1f&&frame.health==100&&frame.stats[2]==0)rangeCheck=true;
                    return;
                }
                if(d>1.65f)z=1;
                if(d>4.5f&&frame.stats[3]<=0)call=true;
                if(d<2.25f&&frame.stats[2]<=0&&now>nextSwing){
                    press=true;nextSwing=now+1.18f;swings++;
                    Debug.LogFormat("WildRun strike d={0:F2} kind={1} hp={2}",d,frame.actors[frame.me].kind,frame.health);
                }
                if(frame.health<100&&frame.actors[frame.me].swing>.15f&&frame.actors[frame.me].swing<.43f)SaveFrame("attack");
                if(frame.health!=lastHealth){lastHealth=frame.health;Debug.Log("WildRun hp="+lastHealth);}
            }
        }
    }
    void TestStep(){
        if(ended)return;
        Record();
        if(page=="home"||now>timeout||peer!=null&&peer.error!=null){
            Debug.LogError("WildRun failed "+notice+" "+(peer==null?"":peer.error));
            Report();ended=true;Application.Quit(2);return;
        }
        if(page=="lobby"&&peer==null){
            if(lanTest){
                var q=found.Find(item=>item.code==code&&item.ip=="127.0.0.1");
                if(q==null)return;
                discovered=q.code;peer=new Wire("ws://"+q.ip+":"+q.port+"/");
                Debug.LogFormat("WildRun discovered {0} seats={1}",q.name,q.count);
            }else peer=new Wire(url);
        }
        if(peer==null)return;
        string packet;
        while(peer.inbox.TryDequeue(out packet)){
            var msg=JsonUtility.FromJson<Message>(packet);
            if(msg.t=="hello")peer.Send(JsonUtility.ToJson(new Command{t="join",code=lanTest?discovered:code,name="练习搭档"}));
            if(msg.t=="frame"){peerId=msg.me;peerFood=msg.stats[0];}
            if(trailTest&&msg.t=="trail"&&msg.sound=="jet")peerJets++;
            if(biteTest&&msg.t=="bite"&&msg.self!=nibbleTest)peerBites++;
            if(biteTest&&msg.t=="event"&&msg.sound=="eat")peerMeals++;
        }
        if(page=="lobby"&&!begun&&room.people.Length==2){begun=true;Send("start");}
        if(frame==null)return;
        if(lanTest){
            if(frame.phase=="day"&&frame.stats[4]>0&&frame.stats[4]<7.8f)SaveFrame("hunger");
            if(frame.phase!="over")return;
            bool good=frame.win=="seer"&&frame.actors[frame.me].kind=="out"&&growls==2&&frame.why.Contains("饿死");
            Debug.LogFormat("WildRun LAN joined={0} growls={1} result={2} passed={3}",room.people.Length,growls,frame.why,good);
            ended=true;Report();Application.Quit(good?0:4);return;
        }
        if(frame.phase!="over"){
            if(biteTest&&!nibbleTest&&frame.phase=="ready"&&frame.time<3)SaveFrame("track");
            startAgain=-1;return;
        }
        if(startAgain<0){
            Debug.LogFormat("WildRun over round={0} win={1} hp={2} reason={3} spark={4}",room.index,frame.win,frame.health,frame.why,frame.spark==null?"":frame.spark.type);
            if(room.index==1)arrowHit=frame.win=="seer"&&frame.spark!=null&&frame.spark.type=="catch";
            else clawWin=frame.win=="spirit"&&frame.health==0&&swings==1;
            startAgain=now+1.72f;return;
        }
        if(!beaconRun&&now-finishedAt>.19f&&now-finishedAt<.52f)SaveFrame(room.index==1?"fall":"attack");
        if(!beaconRun&&now-finishedAt>.74f&&now-finishedAt<1.02f)SaveFrame("down"+room.index);
        if(now-finishedAt>1.18f)SaveFrame(maulRun?"lost":beaconRun?"safe":"result"+room.index);
        if(maulRun&&now-finishedAt>.17f)SaveFrame("wounded");
        if(now<startAgain)return;
        if(maulRun){Report();ended=true;Application.Quit(frame.win=="spirit"&&frame.health==0?0:5);return;}
        if(beaconRun){
            float distance=Vector2.Distance(local,new Vector2(frame.gate.x,frame.gate.z));
            Debug.LogFormat("WildRun hunter escape={0} distance={1:F2}",frame.win,distance);
            Report();ended=true;Application.Quit(frame.win=="seer"&&distance<3.5f?0:4);return;
        }
        if(room.index==1){Send("start");startAgain=now+3;peerId=-1;return;}
        Debug.LogFormat("WildRun tip frames={0} peakPixels={1:F5}",world.TipSamples,world.PeakError);
        Report();ended=true;Application.Quit(jetSeen&&arrowHit&&clawWin&&rangeCheck&&miss&&swings==1&&world.TipSamples>0&&world.PeakError<.1f?0:3);
    }
}
}
