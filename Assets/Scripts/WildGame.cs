using UnityEngine;
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using Process=System.Diagnostics.Process;
using M=UnityEngine.Mathf;
namespace Wildveil {
public sealed partial class WildGame:MonoBehaviour {
    Camera cam;
    Woods world;
    Process child;
    Wire wire;
    Message room,frame;
    Settings rules=new Settings();
    string username,addr,code="",page="home",entry,url,token,identity,localAddresses="",notice="";
    float finishedAt,deadline,retry,nextSend,noticeUntil,drawStart,yaw,pitch,power,rate,impact,step;
    bool joined,paused,drawing,zoom,fast,quiet,showRate;
    float sensitivity;
    Vector2 local;
    AudioSource sound;
    AudioClip chime,bow,hoof,hit;
    float now{get{return Time.unscaledTime;}}
    bool host{get{return room!=null&&room.people[0].id==identity;}}
    bool seer{get{return room!=null&&room.seer==identity;}}
    bool live{get{return frame!=null&&frame.phase!="over";}}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){
        if(FindObjectOfType<WildGame>())return;
        foreach(var c in Camera.allCameras)c.gameObject.SetActive(false);
        foreach(var l in FindObjectsOfType<Light>())l.gameObject.SetActive(false);
        new GameObject("Wildveil").AddComponent<WildGame>();
    }
    AudioClip Tone(float hz,float length,float noise,float glide){
        float[] samples=new float[(int)(length*24000)];
        var rng=new System.Random(32);float pos=0,r=0;
        for(int i=0;i<samples.Length;i++){
            float t=(float)i/samples.Length;
            pos+=hz*(1+t*glide)*2*M.PI/24000;
            r=M.Lerp(r,(float)rng.NextDouble()*2-1,.32f);
            samples[i]=M.Min(1,t*65)*M.Exp(-5*t)*(M.Sin(pos)*(1-noise)+r*noise);
        }
        var clip=AudioClip.Create("Forest",samples.Length,1,24000,false);
        clip.SetData(samples,0);return clip;
    }
    void Play(AudioClip c,float volume){if(!quiet)sound.PlayOneShot(c,volume);}
    void Awake(){
        Application.runInBackground=true;
        username=PlayerPrefs.GetString("wildName","松林旅人");
        sensitivity=PlayerPrefs.GetFloat("wildMouse",1);
        fast=PlayerPrefs.GetInt("wildFast",SystemInfo.graphicsDeviceName.Contains("Intel")?1:0)==1;
        quiet=PlayerPrefs.GetInt("wildQuiet",0)==1;
        cam=gameObject.AddComponent<Camera>();cam.nearClipPlane=.026f;cam.farClipPlane=155;
        cam.backgroundColor=new Color(.036f,.081f,.09f);cam.clearFlags=CameraClearFlags.SolidColor;
        gameObject.AddComponent<AudioListener>();
        sound=gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;
        chime=Tone(680,.54f,.08f,.23f);hoof=Tone(122,.18f,.78f,-.65f);
        hit=Tone(164,.53f,.6f,-.85f);bow=Tone(487,.4f,.84f,-.77f);
        Apply();InitUI();StartSoundscape();InitFieldSounds();Grab(false);
        StartProbe();CheckUpdates();
    }
    void Apply(){
        QualitySettings.vSyncCount=0;Application.targetFrameRate=120;
        QualitySettings.antiAliasing=fast?0:4;
        QualitySettings.shadowDistance=fast?26:56;
        QualitySettings.shadowCascades=fast?0:2;
        QualitySettings.shadows=fast?ShadowQuality.HardOnly:ShadowQuality.All;
        QualitySettings.shadowResolution=fast?ShadowResolution.Low:ShadowResolution.High;
        QualitySettings.pixelLightCount=fast?1:2;
        PlayerPrefs.SetFloat("wildMouse",sensitivity);PlayerPrefs.SetInt("wildFast",fast?1:0);
        PlayerPrefs.SetInt("wildQuiet",quiet?1:0);
    }
    void Grab(bool on){
        bool lockIt=on&&Application.isFocused&&!check;
        Cursor.lockState=lockIt?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!lockIt;
    }
    void Info(string msg){notice=msg;noticeUntil=now+3.4f;}
    void Send(Command cmd){if(wire!=null)wire.Send(JsonUtility.ToJson(cmd));}
    void Send(string t){Send(new Command{t=t});}
    void StartRoom(string mode){
        try{
            entry=mode;
            PlayerPrefs.SetString("wildName",username.Trim());
            if(mode=="join"){
                url="ws://"+addr+"/";StopLan();
            }else{
                int port=8740;
                for(;port<8840;port++){
                    var s=new TcpListener(IPAddress.Any,port);
                    try{s.Start();break;}catch(SocketException){}finally{s.Stop();}
                }
                string dir=Art.PathOf("Host");
                var launch=new System.Diagnostics.ProcessStartInfo(Path.Combine(dir,"node.exe"),"server.mjs"){
                    WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true
                };
                launch.EnvironmentVariables["WILD_PORT"]=port.ToString();
                launch.EnvironmentVariables["WILD_PARENT"]=Process.GetCurrentProcess().Id.ToString();
                launch.EnvironmentVariables["WILD_SOLO"]=mode=="solo"||rehearsal?"1":"0";
                if(lanTest)launch.EnvironmentVariables["WILD_TEST_LAN"]="1";
                child=Process.Start(launch);
                url="ws://127.0.0.1:"+port+"/";
            }
            page="connecting";noticeUntil=0;deadline=now+10;retry=now+(child!=null?.35f:0);
        }catch(Exception e){ExitRoom(e.Message);}
    }
    void Shutdown(){
        StopLan();
        if(peer!=null){peer.Dispose();peer=null;}
        if(wire!=null){wire.Dispose();wire=null;}
        if(child!=null){
            try{if(!child.HasExited)child.Kill();}catch(Exception e){Debug.LogWarning(e.Message);}
            child.Dispose();child=null;
        }
    }
    void ClearGame(){
        Grab(false);paused=false;drawing=false;frame=null;
        StopFieldSounds();
        if(world!=null){world.Close();world=null;}
        cam.clearFlags=CameraClearFlags.SolidColor;
    }
    void ExitRoom(string msg=""){
        Shutdown();ClearGame();room=null;joined=false;token=null;identity=null;page="home";Info(msg);
    }
    void Leave(){
        if(child!=null||!joined){ExitRoom();return;}
        Send("leave");page="leaving";deadline=now+1;Grab(false);
    }
    void OnApplicationQuit(){Shutdown();Grab(false);}
    void OnDestroy(){Shutdown();Grab(false);}
    void Network(){
        if(page=="leaving"&&now>deadline){ExitRoom();return;}
        if(page=="connecting"&&now>deadline){ExitRoom("连接超时，请确认房主仍在营地，并检查局域网连接");return;}
        if(wire==null&&page=="connecting"&&now>=retry)wire=new Wire(url);
        if(wire==null)return;
        string raw;
        while(wire!=null&&wire.inbox.TryDequeue(out raw)){
            var m=JsonUtility.FromJson<Message>(raw);
            switch(m.t){
            case "hello":
                if(token==null){
                    if(entry!="join")localAddresses=m.lan==null||m.lan.Length==0?"127.0.0.1:"+m.port:string.Join("    ",Array.ConvertAll(m.lan,a=>a+":"+m.port));
                    else localAddresses=url.Substring(5).TrimEnd('/');
                }
                Send(new Command{t=token!=null?"resume":entry,code=code.Trim(),token=token,name=username,o=rules});
                break;
            case "welcome":
                identity=m.id;token=m.token;code=m.code;joined=true;break;
            case "room":
                bool fresh=room==null||!room.playing||m.index!=room.index;
                room=m;rules=m.o;
                if(!m.playing){if(world!=null)ClearGame();page="lobby";}
                else {
                    if(fresh){
                        frame=null;noticeUntil=0;
                        if(world!=null&&world.map!=rules.map)ClearGame();
                        if(world==null)world=new Woods(rules.map,cam);else world.Reset();
                        cam.clearFlags=CameraClearFlags.Skybox;
                        yaw=0;pitch=seer?-.045f:-.21f;power=0;drawing=paused=false;
                    }
                    page="game";Grab(!paused&&(frame==null||live));
                }
                break;
            case "frame":
                if(world==null||page!="game")break;
                m.actors=Protocol.ReadUnits(raw);m.arrived=now;
                if(m.actors==null||m.me<0||m.me>=m.actors.Length)break;
                if(frame==null||m.phase=="ready")local=new Vector2(m.actors[m.me].x,m.actors[m.me].z);
                if(seer&&frame!=null&&m.health<frame.health)impact=now+.38f;
                if(m.phase!="day")drawing=false;
                if(m.phase=="over"&&(live||frame==null)){finishedAt=now;Grab(false);paused=false;}
                frame=m;world.Packet(m);break;
            case "trail":
            case "bite":
                // The eater has a private confirmation. Positional packets are
                // for listeners, so hearing both messages never doubles a bite.
                if(page=="game"&&live&&!(m.t=="bite"&&m.self))HearField(m);
                break;
            case "event":
                Info(m.sound=="wrong"?"误杀野鹿 · 理智下降":m.msg);
                if(m.sound=="eat"){
                    if(page=="game"&&live)HearField(new Message{t="bite",self=true,x=local.x,z=local.y});
                    break;
                }
                if(m.sound=="jet"||m.sound=="starved")break;
                if(m.sound=="miss")noticeUntil=now+.94f;
                Play(m.sound=="hurt"||m.sound=="wrong"?hit:chime,.37f);break;
            case "error":
                if(!joined)ExitRoom(m.msg);else Info(m.msg);break;
            case "bye":ExitRoom();return;
            }
        }
        if(wire==null||wire.error==null)return;
        if(page=="leaving"){ExitRoom();return;}
        if(wire.error=="session moved"){ExitRoom("已在另一窗口登录");return;}
        if(child!=null&&child.HasExited){ExitRoom("本机房间服务未启动，请检查 Host 目录");return;}
        Debug.LogWarning(wire.error);
        wire.Dispose();wire=null;
        if(joined){joined=false;page="connecting";deadline=now+27;drawing=false;Grab(false);}
        retry=now+.6f;
    }
    void Pause(bool on){
        paused=on;Grab(!on);drawing=false;
        Send(new Command{t="input",yaw=yaw,pitch=pitch,cancel=true});
    }
    void OnApplicationFocus(bool active){if(!active&&!check&&live&&page=="game")Pause(true);}
    void Update(){
        float dt=M.Min(.05f,Time.unscaledDeltaTime);
        rate=M.Lerp(rate,1/M.Max(.001f,Time.unscaledDeltaTime),1-M.Exp(-dt*3));
        if(Input.GetKeyDown(KeyCode.F3))showRate=!showRate;
        if(Input.GetKeyDown(KeyCode.F11))Screen.fullScreen=!Screen.fullScreen;
        PollPatch();
        try{PollLan();Network();}catch(Exception e){Debug.LogException(e);ExitRoom("加载失败 · "+e.Message);return;}
        if(page!="updating"&&Input.GetKeyDown(KeyCode.Escape)){
            if(page=="game"&&live)Pause(!paused);
            else if(page=="connecting")ExitRoom();
            else if(page!="game"&&page!="lobby")page="home";
        }
        if(page=="game"&&frame!=null)Simulate(dt);
        Soundscape(dt);
        UpdateFieldSounds();
        Probe();
    }
    void Simulate(float dt){
        var p=frame.actors[frame.me];bool spirit=p.kind=="spirit";
        bool controls=live&&!paused&&(check||Application.isFocused);
        bool active=controls&&frame.phase!="ready"&&p.kind!="out";
        bool archery=seer&&frame.phase=="day";
        zoom=controls&&archery&&Input.GetMouseButton(1);
        float oldYaw=yaw,oldPitch=pitch;
        if(controls&&!check){
            if(Cursor.lockState!=CursorLockMode.Locked)Grab(true);
            float gain=.022f*sensitivity*(zoom?.56f:1);
            yaw=M.Repeat(yaw+Input.GetAxisRaw("Mouse X")*gain+M.PI,2*M.PI)-M.PI;
            pitch=M.Clamp(pitch+Input.GetAxisRaw("Mouse Y")*gain,-1.24f,1.24f);
        }
        float x=active?(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0):0;
        float z=active?(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0):0;
        bool run=false;
        if(check&&frame.phase=="day"){z=1;yaw+=dt*.78f;}
        bool pressed=active&&archery&&(Input.GetMouseButtonDown(0)||Input.GetKeyDown(KeyCode.F));
        if(active&&spirit)pressed=Input.GetMouseButton(0)||Input.GetKey(KeyCode.F);
        bool release=drawing&&(Input.GetMouseButtonUp(0)||Input.GetKeyUp(KeyCode.F));
        bool call=active&&Input.GetKeyDown(KeyCode.Q),jump=active&&Input.GetKeyDown(KeyCode.Space);
        if(rehearsal){
            DriveTest(dt,ref x,ref z,ref run,ref pressed,ref release,ref call);
            if(!seer&&frame.phase=="day"&&frame.time<41.2f&&frame.time>41.08f)jump=true;
        }
        bool hold=pressed&&archery&&frame.stats[2]<=0&&!drawing;
        if(hold){drawing=true;drawStart=now;noticeUntil=0;}
        if(release){drawing=false;Play(bow,.66f);}
        bool eatDown=active&&(rehearsal?testEatPressed:Input.GetKeyDown(KeyCode.E));
        if(live&&(now>=nextSend||(pressed&&(!spirit||rehearsal||Input.GetMouseButtonDown(0)||Input.GetKeyDown(KeyCode.F)))||release||call||jump||eatDown)){
            Send(new Command{t="input",x=x,z=z,yaw=release?oldYaw:yaw,pitch=release?oldPitch:pitch,
                hold=hold,release=release,aim=release?world.Release():null,use=pressed&&spirit,
                eat=eatDown||(active&&!check&&Input.GetKey(KeyCode.E)),jump=jump,call=call});
            nextSend=now+1f/32;
        }
        power=drawing?M.Clamp01((now-drawStart)/.82f):0;
        run=spirit&&(x!=0||z!=0);
        float speed=seer?4.35f:spirit?6.55f:1.95f;
        if(drawing)speed=M.Min(speed,2.4f);
        float a=yaw+M.Atan2(x,z);
        if(x==0&&z==0)speed=0;
        if(!seer&&p.speed>10){speed=16;a=yaw;}
        Vector2 v=new Vector2(M.Sin(a),-M.Cos(a))*speed;
        var anchor=new Vector2(p.x,p.z);
        if(active&&now-frame.arrived<.35f){
            Vector2 projected=local+v*dt;
            Vector2 gap=anchor+v*M.Min(.13f,now-frame.arrived+.036f)-projected;
            float correction=gap.magnitude;
            if(correction>.028f)projected+=gap*(correction>2?1:1-M.Exp(-dt*(correction>.52f?16:5)));
            local=world.grove.Slide(projected);
        }else local=anchor;
        world.PlayerDir=v;
        world.Render(frame,local,yaw,pitch,zoom,run,power,dt);
        if(!seer&&speed>0&&p.speed<10&&p.jump<.02f&&live){
            step+=speed*dt;
            if(step>(run?1.74f:1.21f)){step=0;Play(hoof,.17f);}
        }
    }
    partial void Probe();
    partial void StartProbe();
}
}
