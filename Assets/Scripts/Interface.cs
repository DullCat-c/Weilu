using UnityEngine;
using System;
using System.Collections.Generic;
using M=UnityEngine.Mathf;
namespace Wildveil {
public sealed partial class WildGame {
    Font face;
    Texture2D cover,gradient,shade,diamond;
    readonly Color gold=new Color(.884f,.753f,.55f),cream=new Color(1,.976f,.87f),mint=new Color(.707f,.78f,.641f),
        ink=new Color(.038f,.054f,.049f,.946f),slate=new Color(.105f,.129f,.117f,.84f),
        pale=new Color(.769f,.838f,.808f),red=new Color(1,.44f,.31f);
    readonly string[] maps={"暮金松谷","霜白山麓","红枫密林"};
    float W,H,X,Y;
    Dictionary<int,GUIStyle> styles=new Dictionary<int,GUIStyle>();
    GUIStyle field;
    void InitUI(){
        face=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},26);
        cover=Art.Image("Host/web/weilu.png",false);
        gradient=new Texture2D(256,1,TextureFormat.RGBA32,false);
        for(int i=0;i<256;i++)gradient.SetPixel(i,0,new Color(.009f,.018f,.015f,M.Lerp(.934f,.025f,M.SmoothStep(0,1,i/185f))));
        gradient.wrapMode=TextureWrapMode.Clamp;gradient.Apply();
        shade=new Texture2D(256,144,TextureFormat.RGBA32,false);
        for(int y=0;y<144;y++)for(int x=0;x<256;x++){
            float u=M.Abs(x/127.5f-1),v=y/143f;
            float a=.14f*M.Pow(u,4)+.49f*M.Pow(1-v,7)+.59f*M.Pow(v,9);
            shade.SetPixel(x,y,new Color(.012f,.032f,.042f,M.Min(.82f,a)));
        }
        diamond=new Texture2D(32,32,TextureFormat.RGBA32,false);
        for(int j=0;j<32;j++)for(int i=0;i<32;i++)
            diamond.SetPixel(i,j,new Color(1,1,1,M.Clamp01(16-M.Abs(i-15.5f)-M.Abs(j-15.5f))));
        diamond.wrapMode=TextureWrapMode.Clamp;diamond.Apply();
        shade.wrapMode=TextureWrapMode.Clamp;shade.Apply();
    }
    void Box(float x,float y,float w,float h,Color c,Texture texture=null){
        GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),texture?texture:Texture2D.whiteTexture);GUI.color=Color.white;
    }
    GUIStyle Style(int size,int align){
        int key=size*10+align;
        GUIStyle st;
        if(!styles.TryGetValue(key,out st)){
            st=new GUIStyle{font=face,fontSize=size,alignment=(TextAnchor)(3+align),clipping=TextClipping.Clip,richText=false};
            styles.Add(key,st);
        }
        return st;
    }
    void Label(float x,float y,float w,float h,string text,int size,Color color,int align=0){
        var s=Style(size,align);s.normal.textColor=color;
        GUI.Label(new Rect(x,y,w,h),text,s);
    }
    bool Button(float x,float y,float w,float h,string title,bool main=false,int size=20){
        Rect r=new Rect(x,y,w,h);
        bool hover=r.Contains(Event.current.mousePosition);
        Color back=main?(hover?cream:gold):(hover?new Color(.19f,.326f,.315f):slate);
        Box(x,y,w,h,back);
        if(!main)Box(x,y+h-1,w,1,new Color(.8f,.91f,.79f,.23f));
        if(hover)Box(x,y,4,h,main?mint:gold);
        Label(x,y,w,h,title,size,main?ink:hover?gold:cream,1);
        if(!GUI.Button(r,GUIContent.none,GUIStyle.none))return false;
        GUI.FocusControl(null);Play(chime,.1f);return true;
    }
    string Edit(float x,float y,float w,string text,int max){
        Box(x,y,w,52,slate);Box(x,y+50,w,2,new Color(.85f,.8f,.63f,.5f));
        if(field==null){
            field=new GUIStyle(Style(22,0));
            field.normal.textColor=field.focused.textColor=field.hover.textColor=field.active.textColor=cream;
            GUI.skin.settings.cursorColor=gold;
        }
        return GUI.TextField(new Rect(x+15,y,w-30,52),text,max,field);
    }
    void Panel(float x,float y,float w,float h){
        Box(x,y,w,h,ink);Box(x,y,w,2,gold);
    }
    void Backdrop(){
        float k=M.Max(W/cover.width,H/cover.height);
        Box(X-cover.width*k/2,Y-cover.height*k/2,cover.width*k,cover.height*k,Color.white,cover);
        Box(0,0,W,H,Color.white,gradient);
        Label(62,H-68,800,40,"F A L S E    S T A G     /     "+Application.version+"      +      WINDOWS   x64",15,pale);
        Label(W-475,H-68,415,40,"F11   全屏      F3   帧率      ESC   返回",16,cream,2);
    }
    void Home(){
        float x=W*.092f,y=Y-316;
        Box(x,y+15,56,2,gold);Label(x+76,y,400,30,"F A L S E    S T A G",21,gold);
        Label(x-7,y+24,480,154,"伪  鹿",110,cream);
        Label(x+2,y+183,510,40,"白昼隐于群鹿，长夜猎人亦是猎物。",21,pale);
        if(Button(x,y+276,368,68,"单 人 练 习",true,23)){page="solo";rules.role="seer";}
        if(Button(x,y+358,368,64,"创建局域网房间")){page="create";rules.role="rotate";}
        if(Button(x,y+436,368,64,"加入房间"))page="join";
        if(Button(x,y+535,178,50,"操作与设置",false,18))page="settings";
        if(Button(x+190,y+535,178,50,"退出游戏",false,18))Application.Quit();
    }
    string Role(){
        switch(rules.role){case "rotate":return "轮流担任";case "random":return "随机";case "deer":return "伪鹿";default:return "猎人";}
    }
    void Options(float x,float y,bool solo){
        int changed=0;
        string[] labels={"森林","白昼时长","野鹿数量",solo?"我的角色":"房主角色","伪鹿数量"};
        string[] vals={maps[rules.map],rules.day+" 秒",rules.count+" 只",Role(),rules.decoys+" 只"};
        int gap=solo?56:62;
        for(int i=0;i<(solo?5:4);i++){
            Label(x,y+i*gap,140,46,labels[i],19,pale);
            if(i==4){
                if(Button(x+141,y+i*gap,63,46,"−"))rules.decoys=rules.decoys==1?9:rules.decoys-1;
                Label(x+204,y+i*gap,159,46,vals[i],21,gold,1);
                if(Button(x+363,y+i*gap,63,46,"+"))rules.decoys=rules.decoys%9+1;
            }else if(Button(x+141,y+i*gap,285,46,vals[i]+"    ›",false,19))changed=i+1;
        }
        if(changed==1)rules.map=(rules.map+1)%3;
        if(changed==2)rules.day=rules.day%180+60;
        if(changed==3)rules.count=rules.count==18?32:rules.count==32?48:18;
        if(changed==4)rules.role=rules.role=="seer"?"deer":rules.role=="deer"?(solo?"seer":"rotate"):rules.role=="rotate"?"random":"seer";
        if(changed>0&&room!=null)Send(new Command{t="settings",o=rules});
    }
    void SetupPage(){
        bool solo=page=="solo",join=page=="join";
        float x=W*.09f,y=Y-324;
        Panel(x-40,y-30,508,660);
        Label(x,y,450,63,join?"加入房间":solo?"单人练习":"创建房间",38,cream);
        Label(x,y+72,445,36,join?"自动搜索同一局域网内的房间":solo?"伪鹿共 1 至 9 只，选择伪鹿时包含自己":"支持 2 至 10 人，网页玩家也可加入",18,gold);
        Label(x,y+128,130,52,"玩家昵称",19,pale);username=Edit(x+141,y+128,285,username,12);
        if(join)RoomList(x,y);else Options(x,y+211,solo);
        if(Button(x,y+525,124,60,"返回"))page="home";
        if(!join&&Button(x+139,y+525,287,60,solo?"进入森林":"创建房间",true))StartRoom(solo?"solo":"create");
    }
    void Lobby(){
        float x=X-538,y=Y-304;
        Panel(x-40,y-30,1156,670);
        Label(x,y,470,48,"林间营地   /   "+room.people.Length+" 人",30,cream);
        Label(x,y+55,780,48,"同一局域网的朋友点击「加入房间」，选择房主昵称即可",19,mint);
        Label(x+674,y,396,65,"房主   "+room.people[0].name,24,gold,2);
        if(Button(x+802,y+72,268,41,"复制网页邀请链接",false,17)){
            GUIUtility.systemCopyBuffer="http://"+localAddresses.Split(' ')[0]+"/?room="+code;Info("网页邀请链接已复制");
        }
        Box(x,y+132,1072,1,slate);
        for(int i=0;i<room.people.Length;i++){
            var p=room.people[i];float yy=y+145+i*45;
            Label(x,yy,95,42,i==0?"房主":p.id==identity?"我":(i+1).ToString("00"),18,gold);
            Label(x+102,yy,290,42,p.name,22,cream);
            Label(x+396,yy,135,42,p.online?p.score+"  胜":"重连中",18,p.online?mint:red,2);
        }
        x+=644;
        if(host)Options(x,y+174,room.solo);
        else{
            Label(x,y+175,442,65,maps[rules.map],34,cream);
            Label(x,y+266,442,42,"白昼 "+rules.day+" 秒   /   野鹿 "+rules.count+" 只",22,pale);
            Label(x,y+320,442,42,"房主角色    "+Role(),22,pale);
        }
        if(host){
            if(Button(x,y+462,426,59,"开始对局",true))Send("start");
        }else Label(x,y+462,426,59,"等待房主开始",22,gold,1);
        if(Button(x,y+537,426,52,child!=null?"关闭房间":"离开房间"))Leave();
    }
    void SettingsPanel(bool ingame){
        float x=X-355,y=Y-305;Panel(x-42,y-35,794,680);
        Label(x,y,700,62,ingame?"操作设置    /    对局继续计时":"操作与设置",31,cream);
        Label(x,y+84,300,48,"鼠标灵敏度     "+sensitivity.ToString("0.00"),20,pale);
        float s=GUI.HorizontalSlider(new Rect(x+285,y+101,422,35),sensitivity,.25f,2.5f);
        if(s!=sensitivity){sensitivity=s;Apply();}
        if(Button(x,y+151,226,52,fast?"画质    流畅":"画质    精细")){fast=!fast;Apply();}
        if(Button(x+242,y+151,226,52,quiet?"音效    关":"音效    开")){quiet=!quiet;Apply();}
        if(Button(x+484,y+151,226,52,Screen.fullScreen?"切换为窗口":"切换为全屏"))Screen.fullScreen=!Screen.fullScreen;
        string[] lines={
            "WASD 移动    空格跳跃    鼠标转向    Esc 菜单",
            "猎人    右键瞄准，按住左键蓄力，松开射箭。命中即死，误杀扣理智。",
            "辨鹿    只有伪鹿能吃掉浆果。留意咀嚼声、腹鸣和喷射声。",
            "伪鹿    停下按 E 吃浆果。饱腹耗尽后 10 秒内须进食。Q 喷射。",
            "入夜    幸存伪鹿化为林灵。Q 突进，按住左键，近身自动挥爪。",
            "胜负    林灵一击制胜。猎人需抵达灯塔或撑至天亮。"
        };
        for(int i=0;i<lines.Length;i++)Label(x,y+227+i*47,725,47,lines[i],19,i==5?gold:pale);
        if(Button(x,y+536,ingame?345:710,62,ingame?"继续对局":"返回",true)){
            if(ingame)Pause(false);else page="home";
        }
        if(ingame&&Button(x+365,y+536,345,62,child!=null&&!room.solo?"关闭房间并退出":"退出对局"))Leave();
    }
    void Type(float x,float y,float w,float h,string msg,int size,Color tint,int align=0){
        Label(x+1,y+2,w,h,msg,size,new Color(0,0,0,.8f),align);
        Label(x,y,w,h,msg,size,tint,align);
    }
    void Gem(float x,float y,float r,Color col){
        Box(x-r*1.4f,y-r*1.4f,r*2.8f,r*2.8f,col,diamond);
    }
    void Meter(float x,float y,string title,float val,Color c){
        Type(x,y,62,27,title,16,cream);
        Box(x+51,y+11,164,6,ink);
        Box(x+52,y+12,162*M.Clamp01(val*.01f),4,c);
    }
    void Direction(string text,float dx,float dz,Color tint){
        float distance=M.Sqrt(dx*dx+dz*dz);
        float relative=M.DeltaAngle(yaw*M.Rad2Deg,M.Atan2(dx,-dz)*M.Rad2Deg);
        string side=M.Abs(relative)<10?"正前方":relative<0?"左 "+M.RoundToInt(-relative)+"°":"右 "+M.RoundToInt(relative)+"°";
        Type(X-166,94,332,32,text+"    "+distance.ToString("0.0")+" m     "+side,17,tint,1);
    }
    void BeaconHint(){
        var g=frame.gate; Vector3 target=Grove.At(g.x,g.z,world.map)+Vector3.up*7.94f;
        var p=cam.WorldToViewportPoint(target);
        float meters=Vector2.Distance(local,new Vector2(g.x,g.z));
        bool outside=p.z<=0||p.x<.074f||p.x>.926f;
        float side=Vector3.Dot(cam.transform.right,target-cam.transform.position)>=0?1:-1;
        float x=outside?X+side*(X-106):M.Clamp(W*p.x,106,W-106);
        float y=outside?H*.415f:M.Clamp(H*(1-p.y)-63,151,H-201);
        if(M.Abs(x-X)<245&&y>H-260&&frame.time>32)y=H-260;
        Color amber=new Color(1,.79f,.29f);
        float pulse=.5f+.5f*M.Sin(now*4);
        for(int i=4;i>0;i--)Gem(x,y,14+i*4,new Color(1,.5f,.095f,.044f+.04f*pulse));
        Gem(x,y,16,amber);Gem(x,y,14,ink);
        Box(x-4,y-4,8,4,amber);Box(x-3,y+1,6,6,amber);Box(x-6,y+7,12,2,amber);
        Gem(x,y-7,2,amber);
        if(outside)for(int k=-5;k<=5;k++)Box(x+side*(37-M.Abs(k)*2)-2,y+k*2-1,5,3,amber);
        Box(x-64,y+24,128,32,new Color(.045f,.034f,.027f,.81f));
        Type(x-66,y+23,132,32,"灯塔  "+M.CeilToInt(meters)+" m",17,amber,1);
    }
    void Compass(bool night){
        if(night&&seer&&frame.gate!=null){
            var dir=Grove.At(frame.gate.x,frame.gate.z,world.map)-cam.transform.position;
            if(Vector3.Dot(dir.normalized,cam.transform.forward)<.7f)Direction("灯塔",frame.gate.x-local.x,frame.gate.z-local.y,gold);
            return;
        }
        if(!night&&!seer){
            Point nearest=null;float best=1e5f;
            for(int i=0;i<world.grove.fruit.Length;i++){
                if(frame.fruit[i]!='1')continue;
                var v=world.grove.fruit[i];float d=(new Vector2(v.x,v.z)-local).sqrMagnitude;
                if(d<best){nearest=v;best=d;}
            }
            if(nearest!=null)Direction("浆果",nearest.x-local.x,nearest.z-local.y,mint);
            return;
        }
        foreach(var q in frame.actors){
            if(night?q.kind=="seer":q.noise&&new Vector2(q.x-local.x,q.z-local.y).sqrMagnitude<256){Direction(night?"猎人":"腹鸣",q.x-local.x,q.z-local.y,red);break;}
        }
    }
    void StrikeHint(){
        if(frame.stats[2]>0||frame.time>32)return;
        foreach(var hunter in frame.actors){
            if(hunter.kind!="seer")continue;
            var delta=new Vector2(hunter.x,hunter.z)-local;
            float d=delta.magnitude;
            if(d>2.65f)return;
            bool clear=world.grove.StrikeLine(hunter,local,world.map);
            Type(X-120,Y+57,240,43,!clear?"前方有遮挡":"左键   一击击杀",19,clear?mint:gold,1);
            return;
        }
    }
    void Hud(){
        var p=frame.actors[frame.me];bool night=frame.phase=="night",outcast=p.kind=="out",ready=frame.phase=="ready";
        var accent=night?mint:gold;
        if(now<impact)Box(0,0,W,H,new Color(.9f,.16f,0,(impact-now)*.56f));
        Box(0,0,W,H,Color.white,shade);
        int t=M.CeilToInt(frame.time);
        int left=frame.left;
        if(night){left=0;foreach(var q in frame.actors)if(q.kind=="spirit")left++;}
        Type(X-76,16,152,46,(t/60).ToString("00")+":"+(t%60).ToString("00"),34,cream,1);
        Gem(X-70,41,3,accent);Gem(X+70,41,3,accent);
        Type(X-194,20,99,40,ready?"集   结":night?"长   夜":"白   昼",19,accent,2);
        Type(X+95,20,125,40,(night?"林灵  ":"伪鹿  ")+left,18,cream);
        if(!night){
            Type(X-132,64,50,25,"理智",16,cream);
            Box(X-82,73,216,7,ink);
            Box(X-81,74,214*frame.focus/100f,5,frame.focus<25?red:gold);
        }else Type(X-211,58,422,35,seer?"抵达灯塔或活到天亮":"一击击杀猎人",18,accent,1);
        if(!ready&&!outcast){Compass(night);if(night&&frame.gate!=null)BeaconHint();}
        if(p.kind=="spirit"&&night)StrikeHint();
        if(!seer&&!outcast&&frame.phase=="day"&&frame.stats[0]<=25){
            int seconds=frame.stats.Length>4?M.CeilToInt(frame.stats[4]):0;
            string text=seconds>0?"距饿死还有 "+seconds+" 秒":"饱腹不足";
            Panel(X-250,H-207,500,59);
            Label(X-250,H-207,500,59,text+"   /   停在浆果旁按 E 进食",21,seconds>0?red:gold,1);
        }
        string role=outcast?"观战":seer?"猎人":night?"林灵":"伪鹿";
        string task=outcast?"已阵亡，等待本轮结束":seer?(night?"抵达灯塔，或撑到天亮":"留意咀嚼声、腹鸣和喷射声"):night?"追上并击杀猎人":"混入鹿群，活到入夜";
        Gem(47,H-109,6,accent);
        Type(68,H-131,100,40,role,24,cream);
        Type(150,H-129,220,40,maps[rules.map],16,pale);
        if(!outcast){
            Meter(41,H-84,"体力",frame.stats[1],mint);
            if(!seer&&!night)Meter(41,H-54,"饱腹",frame.stats[0],frame.stats[0]<25?red:gold);
            else Type(41,H-54,332,31,task,16,cream);
        }
        string action=outcast?"观战中":seer?(night?"逃往灯塔":"右键  瞄准      左键  蓄力"):night?"按住左键  近身挥爪":"E   进食";
        if(frame.stats[2]>.05f)action+="   "+frame.stats[2].ToString("0.0")+" s";
        if(!seer&&!outcast)action+=night?"      Q   突进":"      Q   火箭喷射";
        if(!seer&&frame.stats[3]>0)action+="   "+frame.stats[3].ToString("0.0")+" s";
        Type(W-488,H-82,444,50,action,18,cream,2);
        if(night&&frame.time>32){
            Panel(X-214,H-199,428,51);
            Label(X-214,H-199,428,51,role+"   /   "+task+"    "+(t-32),20,accent,1);
        }else if(ready){
            Panel(X-276,Y-114,552,189);
            Label(X-276,Y-100,552,77,role+"   /   "+(ready?t:t-32),40,accent,1);
            Label(X-276,Y-15,552,49,task,22,cream,1);
            Label(X-276,Y+31,552,31,seer?"留意喷射、咀嚼声和饥饿的腹鸣":"听脚步避开猎人，停下按 E 立即进食",17,pale,1);
        }else if(!outcast&&((seer&&!night)||p.kind=="spirit")){
            Color aim=frame.stats[2]>.05f?pale:night&&!seer?mint:cream;
            float g=9+(1-power)*5;
            for(int i=-1;i<=1;i+=2){
                Box(X+i*g-4,Y-2,8,4,ink);Box(X+i*g-3,Y-1,6,2,aim);
            }
            Box(X-2,Y-2,4,4,ink);Box(X-1,Y-1,2,2,aim);
            if(drawing){
                Box(X-46,Y+38,92,4,ink);Box(X-45,Y+39,90*power,2,gold);
                if(power>=.99f){Gem(X-49,Y+40,2,gold);Gem(X+49,Y+40,2,gold);}
            }
        }
        if(paused)SettingsPanel(true);
    }
    void Result(){
        bool draw=frame.win=="draw",win=(frame.win=="seer")==seer;
        float x=X-318,y=Y-163;Panel(x-36,y-33,708,394);
        Label(x,y,636,45,"第 "+room.index+" 局     /     "+maps[rules.map],19,pale,1);
        Label(x,y+50,636,87,draw?"对局中止":(win?"胜利   ·   ":"落败   ·   ")+(frame.win=="seer"?"猎人获胜":"林灵获胜"),42,win?gold:cream,1);
        Label(x,y+148,636,50,frame.why,22,pale,1);
        if(host){
            if(Button(x,y+246,300,62,"再来一局",true))Send("start");
            if(Button(x+328,y+246,308,62,room.solo?"返回主菜单":"返回房间")){if(room.solo)Leave();else Send("lobby");}
        }else{
            Label(x,y+246,300,62,"等待房主操作",20,gold,1);
            if(Button(x+328,y+246,308,62,"离开房间"))Leave();
        }
    }
    void OnGUI(){
        float k=M.Min(Screen.width/1440f,Screen.height/860f);
        if(k<=0)return;
        GUI.matrix=Matrix4x4.Scale(new Vector3(k,k,1));
        W=Screen.width/k;H=Screen.height/k;X=W*.5f;Y=H*.5f;
        if(page!="game"||frame==null)Backdrop();
        switch(page){
            case "home":Home();UpdateBadge();break;
            case "updates":case "updating":UpdatePanel();break;
            case "solo":case "join":case "create":SetupPage();break;
            case "lobby":Lobby();break;
            case "settings":SettingsPanel(false);break;
            case "game":
                if(frame==null)Label(X-310,Y-48,620,96,"正 在 进 入 森 林",30,cream,1);
                else if(live)Hud();
                else if(now-finishedAt<1.08f){
                    Box(0,0,W,H,Color.white,shade);
                    if(now-finishedAt>.18f)Type(X-360,H*.72f,720,56,frame.why,26,gold,1);
                }else Result();break;
            default:
                Panel(X-250,Y-100,500,200);
                Label(X-230,Y-76,460,60,page=="leaving"?"正在离开":token==null?"正在连接营地…":"正在恢复连接…",26,cream,1);
                if(Button(X-123,Y+15,246,52,"取消"))ExitRoom();break;
        }
        if(now<noticeUntil&&!string.IsNullOrEmpty(notice)){
            if(page!="game"||live)Type(X-330,H-127,660,52,notice,18,gold,1);
        }
        if(showRate){Box(10,10,128,35,ink);Label(10,10,128,35,M.RoundToInt(rate)+" FPS",17,mint,1);}
    }
}
}
