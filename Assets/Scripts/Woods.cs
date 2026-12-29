using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using M=UnityEngine.Mathf;
namespace Wildveil {
public sealed class Woods {
    public Camera cam;
    Camera hands;
    public Grove grove;
    public readonly int map;
    public Transform group;
    public Animal[] herd;
    Transform forest,cast,bow,arrow,gate,upper,lower;
    LineRenderer stringLine,trail,slash;
    Material sky,glow,footing;
    Mesh patch;
    Matrix4x4[] roots;
    Transform[] berry;
    Light sun,lantern;
    readonly SignalTower tower;
    readonly GroveDetail flora;
    readonly Plume plume;
    readonly Blood stains;
    bool bleed,slain;
    public float Night=>dusk;
    ParticleSystem motes;
    float dusk,hold,closeCombat,shotAt=-10;
    Mesh pick=new Mesh();
    readonly List<Vector3> vertices=new List<Vector3>();
    readonly List<int> faces=new List<int>();
    int sparkId;
    Vector3 flightStart,flightEnd,releasedTip;
    float releasedAt=-10;
    Transform[] flecks=new Transform[12];
    static readonly Color[] haze={new Color(.96f,.826f,.61f),new Color(.78f,.88f,.96f),new Color(.99f,.717f,.476f)};
    public Woods(int zone,Camera camera){
        cam=camera;map=zone;
        group=Art.Child(null,"Wildveil forest",Vector3.zero);
        grove=JsonUtility.FromJson<Grove>(File.ReadAllText(Art.PathOf("Map"+zone+".json")));
        footing=new Material(Resources.Load<Shader>("Footing")){enableInstancing=true};
        footing.SetFloat("_Map",map);
        patch=ContactMesh();
        forest=Art.Model("Forest"+zone,group);
        Craft.Understory(forest,grove,map);
        Grassland.Sow(forest,map);
        roots=new Matrix4x4[grove.objects.Length];
        for(int k=0;k<roots.Length;k++){
            var o=grove.objects[k];float r=o.r*(o.rock?1.72f:4.2f);
            roots[k]=Matrix4x4.TRS(Grove.At(o.x,o.z,map),Quaternion.identity,new Vector3(r/.68f,1,r/1.24f));
        }
        berry=new Transform[grove.fruit.Length];
        for(int i=0;i<berry.Length;i++){
            var v=grove.fruit[i];
            berry[i]=i==0?Craft.Bramble(forest):UnityEngine.Object.Instantiate(berry[0],forest);berry[i].position=Grove.At(v.x,v.z,map);
        }
        sun=Art.Child(group,"Sun",Vector3.zero).gameObject.AddComponent<Light>();
        sun.type=LightType.Directional;sun.transform.rotation=Quaternion.LookRotation(new Vector3(.67f,-.59f,-.8f));
        sun.shadows=LightShadows.Soft;sun.shadowStrength=.85f;sun.shadowNormalBias=.28f;sun.shadowBias=.033f;
        sky=new Material(Resources.Load<Shader>("Sky"));RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.sun=sun;
        glow=new Material(Resources.Load<Shader>("Glimmer"));
        gate=Art.Child(group,"Beacon",Vector3.zero);
        tower=new SignalTower(gate);
        flora=new GroveDetail(grove,map,forest,cam);
        plume=new Plume(group,glow);
        stains=new Blood(map,group,glow);
        CharacterRig.Prepare("spirit");
        lantern=Art.Child(gate,"Lantern",Vector3.up*6).gameObject.AddComponent<Light>();
        lantern.type=LightType.Point;lantern.color=new Color(1,.6f,.25f);lantern.intensity=4;lantern.range=17;
        gate.gameObject.SetActive(false);
        motes=Art.Child(group,"Floating pollen",Vector3.up*5).gameObject.AddComponent<ParticleSystem>();
        motes.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=motes.main;main.duration=16;main.startLifetime=16;main.startSpeed=0;main.startSize=zone==1?.045f:.027f;main.maxParticles=1500;
        main.startColor=zone==1?new Color(1,1,1,.86f):new Color(1,.89f,.4f,.63f);main.loop=true;main.prewarm=true;
        var shape=motes.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(95,11,95);
        var velocity=motes.velocityOverLifetime;velocity.enabled=true;velocity.x=.27f;velocity.y=zone==1?-.55f:.07f;velocity.z=.11f;
        motes.GetComponent<ParticleSystemRenderer>().sharedMaterial=glow;
        motes.Play();
        bow=Art.Model("bow",cam.transform);
        Craft.Guard(bow);
        // Separate depth buffer keeps the bow visible against rocks and bark.
        foreach(var part in bow.GetComponentsInChildren<Renderer>()){
            part.gameObject.layer=30;part.shadowCastingMode=ShadowCastingMode.Off;
            part.receiveShadows=false;
        }
        cam.cullingMask&=~(1<<30);
        hands=Art.Child(cam.transform,"First person",Vector3.zero).gameObject.AddComponent<Camera>();
        hands.cullingMask=1<<30;hands.depth=cam.depth+1;
        hands.clearFlags=CameraClearFlags.Depth;hands.nearClipPlane=.012f;hands.farClipPlane=3;
        hands.enabled=false;
        Art.Joint(bow,bow,Vector3.zero,"14").gameObject.SetActive(false);
        arrow=Craft.Arrow(bow);arrow.gameObject.layer=30;
        arrow.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        upper=Art.Joint(bow,bow,new Vector3(0,.078f,0),"2");
        lower=Art.Joint(bow,bow,new Vector3(0,-.078f,0),"0");
        stringLine=Line(bow,.0024f,3,new Color(.64f,.575f,.425f));
        stringLine.gameObject.layer=30;
        trail=Line(group,.025f,2,new Color(.826f,.738f,.512f));trail.enabled=false;
        slash=Line(group,.022f,10,new Color(.43f,.043f,.015f,.67f));slash.enabled=false;
        slash.widthCurve=new AnimationCurve(new Keyframe(0,0),new Keyframe(.58f,.036f),new Keyframe(1,0));slash.widthMultiplier=1;
        trail.startWidth=.004f;trail.endWidth=.019f;
        for(int i=0;i<flecks.Length;i++){flecks[i]=Cube(group,Vector3.zero,Vector3.one*.037f,new Color(1,.83f,.52f),true);flecks[i].gameObject.SetActive(false);}
        Reset();
    }
    public void Reset(){
        if(cast)UnityEngine.Object.Destroy(cast.gameObject);
        stains.Reset();bleed=slain=false;
        down.Clear();cast=Art.Child(group,"Herd",Vector3.zero);herd=null;
        sparkId=0;shotAt=releasedAt=-10;dusk=hold=closeCombat=0;
    }
    public void Close(){
        UnityEngine.Object.Destroy(footing);UnityEngine.Object.Destroy(patch);
        Shader.SetGlobalFloat("_Follow",0);
        UnityEngine.Object.Destroy(bow.gameObject);
        UnityEngine.Object.Destroy(hands.gameObject);
        cam.cullingMask|=1<<30;
        UnityEngine.Object.Destroy(group.gameObject);
        UnityEngine.Object.Destroy(sky);UnityEngine.Object.Destroy(glow);UnityEngine.Object.Destroy(pick);
        Grassland.Release(forest);tower.Dispose();plume.Dispose();stains.Dispose();
        RenderSettings.fog=false;
    }
    static Mesh ContactMesh(){
        const int n=7;
        var p=new Vector3[n*n];var u=new Vector2[n*n];
        var t=new int[(n-1)*(n-1)*6];int k=0;
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            int i=y*n+x;
            u[i]=new Vector2(x/3f-1,y/3f-1);p[i]=new Vector3(.68f*u[i].x,0,1.24f*u[i].y);
            if(x==0||y==0)continue;
            t[k++]=i;t[k++]=i-1;t[k++]=i-n;t[k++]=i-1;t[k++]=i-n-1;t[k++]=i-n;
        }
        var mesh=new Mesh{name="Contact",vertices=p,uv=u,triangles=t};
        mesh.bounds=new Bounds(Vector3.zero,new Vector3(2,2,3));return mesh;
    }
    Transform Cube(Transform parent,Vector3 pos,Vector3 scale,Color color,bool bright=false){
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        UnityEngine.Object.Destroy(obj.GetComponent<Collider>());obj.transform.SetParent(parent,false);
        obj.transform.localPosition=pos;obj.transform.localScale=scale;
        var ren=obj.GetComponent<Renderer>();
        ren.sharedMaterial=bright?glow:Art.Mat("",0,false,"tower");
        var props=new MaterialPropertyBlock();props.SetColor(bright?"_Color":"_Tint",color);ren.SetPropertyBlock(props);
        return obj.transform;
    }
    LineRenderer Line(Transform parent,float width,int count,Color color){
        var line=Art.Child(parent,"Filament",Vector3.zero).gameObject.AddComponent<LineRenderer>();
        line.sharedMaterial=glow;line.useWorldSpace=false;line.startWidth=line.endWidth=width;
        line.positionCount=count;line.startColor=line.endColor=color;line.shadowCastingMode=ShadowCastingMode.Off;return line;
    }
    readonly List<Animal> down=new List<Animal>();
    public float TipError{get;private set;}
    public float PeakError{get;private set;}
    public int TipSamples{get;private set;}
    public void Packet(Message f){
        if(herd==null)herd=new Animal[f.actors.Length];
        for(int i=0;i<herd.Length;i++){
            var p=f.actors[i];
            var o=herd[i];
            if(o!=null&&p.kind=="out"){down.Add(o);herd[i]=null;continue;}
            if(o!=null&&o.kind=="deer"&&p.kind=="spirit")stains.Hit(o.root.position+Vector3.up*1.47f,o.root.forward,1.48f);
            if(o!=null&&o.kind!=p.kind){UnityEngine.Object.Destroy(o.root.gameObject);herd[i]=o=null;}
            if(p.kind=="out")continue;
            if(o==null)herd[i]=o=new Animal(p.kind,i,map,cast,p);
            o.Receive(p);
        }
        for(int i=0;i<berry.Length;i++)berry[i].gameObject.SetActive(i<f.fruit.Length&&f.fruit[i]=='1');
        if(f.spark!=null&&f.spark.id>0&&f.spark.id!=sparkId){
            bleed=f.spark.type=="catch"||f.spark.type=="wrong";
            sparkId=f.spark.id;shotAt=Time.time;var s=f.spark;
            flightStart=new Vector3(s.from[0],s.from[1],-s.from[2]);
            flightEnd=new Vector3(s.x,s.y,-s.z);
            if(Time.time-releasedAt<.75f && f.actors[f.me].kind=="seer" &&
               (flightEnd-flightStart).sqrMagnitude>(releasedTip-flightStart).sqrMagnitude)
                flightStart=releasedTip;
        }
    }
    public void Render(Message f,Vector2 local,float yaw,float pitch,bool zoom,bool run,float power,float dt){
        bool night=f.phase=="night"||f.phase=="over"&&(dusk>0||f.health==0);
        dusk=M.MoveTowards(dusk,night?1:0,dt*.97f);
        Color fog=Color.Lerp(haze[map],new Color(.078f,.106f,.157f),dusk);
        Shader.SetGlobalFloat("_Evening",dusk);
        Shader.SetGlobalColor("_Veil",Color.Lerp(Color.Lerp(new Color(.424f,.476f,.432f),fog,.23f),new Color(.112f,.153f,.167f),dusk));
        sky.SetColor("_Horizon",fog);sky.SetFloat("_Dusk",dusk);
        RenderSettings.fogColor=fog;RenderSettings.fogDensity=.021f+.009f*dusk;
        RenderSettings.ambientSkyColor=Color.Lerp(new Color(.682f,.78f,.856f),new Color(.274f,.364f,.44f),dusk);
        RenderSettings.ambientEquatorColor=Color.Lerp(new Color(.52f,.573f,.544f),new Color(.204f,.294f,.374f),dusk);
        RenderSettings.ambientGroundColor=Color.Lerp(new Color(.39f,.339f,.255f),new Color(.134f,.157f,.202f),dusk);
        sun.intensity=M.Lerp(1.34f,.74f,dusk);
        sun.color=Color.Lerp(new Color(1,.874f,.698f),new Color(.62f,.75f,.86f),dusk);
        gate.gameObject.SetActive(night&&f.gate!=null);
        if(night&&f.gate!=null){gate.position=Grove.At(f.gate.x,f.gate.z,map);tower.Show();}
        Shader.SetGlobalVector("_Firelight",night?gate.position:new Vector3(0,-100,0));
        int follow=f.me;
        if(herd[follow]==null)follow=Array.FindIndex(f.actors,p=>p.kind=="seer");
        if(follow<0||herd[follow]==null)return;
        var owner=herd[follow];bool fp=follow==f.me&&owner.kind=="seer",spirit=owner.kind=="spirit";
        float age=Time.unscaledTime-f.arrived;
        var point=Grove.At(local.x,local.y,map);
        slash.enabled=false;
        if(SystemInfo.supportsInstancing)
            Graphics.DrawMeshInstanced(patch,0,footing,roots,roots.Length,null,ShadowCastingMode.Off,false,0,cam);
        foreach(var body in down)body.Fall(dt);
        for(int i=0;i<herd.Length;i++){
            Animal a=herd[i];if(a==null)continue;
            var pose=f.actors[i];bool self=i==f.me;
            if(self&&pose.swing<=0&&PlayerDir.sqrMagnitude>.001f){
                pose.angle=M.Atan2(PlayerDir.x,-PlayerDir.y);
                if(pose.speed<10)pose.speed=PlayerDir.magnitude;
            }
            bool hidden=i==follow&&fp;
            if(a.root.gameObject.activeSelf==hidden)a.root.gameObject.SetActive(!hidden);
            if(a.kind=="seer"&&f.health==0){
                if(!slain){
                    Vector3 dir=a.root.right;
                    foreach(var q in herd)if(q!=null&&q.kind=="spirit"&&(q.root.position-a.root.position).sqrMagnitude<10){dir=a.root.position-q.root.position;break;}
                    stains.Hit(a.root.position+Vector3.up*1.46f,dir,1.9f);
                    stains.Hit(a.root.position+Vector3.up*1.04f,a.root.right,1.07f);
                    slain=true;
                }
                a.Fall(dt);
            }
            else a.Animate(pose,point,self,dt,(a.root.position-owner.root.position).magnitude,age,35-f.time);
            if(!hidden&&(a.root.position-owner.root.position).sqrMagnitude<900){
                float radius=1-.37f*a.height;
                var size=new Vector3(radius,1,radius*(a.kind=="seer"?.51f:1));
                Graphics.DrawMesh(patch,Matrix4x4.TRS(a.root.position,a.root.rotation,size),footing,0,cam,0,null,ShadowCastingMode.Off,false);
            }
            float remaining=pose.swing-age;
            if(!fp&&pose.kind=="spirit"&&remaining>.15f&&remaining<.47f){
                slash.enabled=true;
                for(int k=0;k<10;k++){
                    float angle=(k-4.5f)*.165f+(remaining-.31f)*5;
                    slash.SetPosition(k,a.root.TransformPoint(new Vector3(M.Sin(angle)*1.95f,1.84f-.077f*k,M.Cos(angle)*1.95f)));
                }
            }
        }
        plume.Render(herd,f,dt);
        float transition=spirit?M.SmoothStep(0,1,dusk):0;
        float approach=0;
        if(spirit)foreach(var other in f.actors){
            if(other.kind!="seer")continue;
            float gap=Vector2.Distance(new Vector2(other.x,other.z),local);
            approach=1-M.SmoothStep(0,1,(gap-2.4f)/3.8f);break;
        }
        closeCombat=M.Lerp(closeCombat,approach*transition,1-M.Exp(-dt*7));
        Vector3 eye=owner.root.position+Vector3.up*((fp?1.7f:1.5f+.6f*transition)+owner.height);
        Quaternion facing=Quaternion.Euler(-pitch*M.Rad2Deg,yaw*M.Rad2Deg,0);
        float side=M.Min(2.26f+1.33f*closeCombat,cam.aspect*2.14f)*transition;
        float back=fp?0:M.Lerp(4.85f,3.92f,transition)-1.21f*closeCombat;
        Vector3 target=eye+facing*new Vector3(side,1.62f*closeCombat,-back);
        if(!fp)target.y=M.Max(target.y,Grove.H(target.x,-target.z,map)+.44f);
        cam.transform.position=target;
        cam.transform.rotation=spirit?Quaternion.LookRotation(eye+facing*Vector3.forward*(3-.96f*closeCombat)-target):facing;

        Shader.SetGlobalFloat("_Follow",Vector3.Distance(eye,target));
        float ease=1-M.Exp(-dt*16);
        cam.fieldOfView=M.Lerp(cam.fieldOfView,fp&&zoom?41:68+(PlayerDir.magnitude>10?12:run?4:0)-power*10,ease);
        bow.gameObject.SetActive(fp&&!night);
        hands.enabled=fp&&!night;
        if(fp&&!night){
            hands.fieldOfView=cam.fieldOfView;
            hold=M.Lerp(hold,power,ease);
            float walk=M.Min(1,PlayerDir.magnitude/4)*(1-hold);
            float scale=M.Tan(cam.fieldOfView*M.Deg2Rad*.5f)/.64f;
            bow.localScale=new Vector3(scale,scale,1);
            bow.localPosition=new Vector3((-.258f+.178f*hold+.005f*M.Sin(Time.time*1.45f))*scale,(-.196f+.094f*hold+walk*.012f*M.Sin(Time.time*11))*scale,.79f-.055f*hold);
            bow.localRotation=Quaternion.Euler(-6+6*hold,-16+16*hold,33-21*hold);
            upper.localRotation=Quaternion.Euler(-hold*11,0,0);lower.localRotation=Quaternion.Euler(hold*11,0,0);
            // Intersect the centre ray with a sphere around the nock in bow space.
            // Non-uniform zoom scale is included by transforming two points.
            Vector3 nock=new Vector3(.019f,.061f,-.098f-.285f*hold);
            Vector3 rayOrigin=bow.InverseTransformPoint(cam.transform.position);
            Vector3 axis=(bow.InverseTransformPoint(cam.transform.position+cam.transform.forward)-rayOrigin).normalized;
            Vector3 nearest=rayOrigin+axis*Vector3.Dot(nock-rayOrigin,axis);
            float rise=M.Sqrt(M.Max(0,Craft.Length*Craft.Length-(nock-nearest).sqrMagnitude));
            Vector3 tip=nearest+axis*rise;
            arrow.localPosition=nock;
            arrow.localRotation=Quaternion.LookRotation(tip-nock,Vector3.up);
            Vector3 pixel=hands.WorldToScreenPoint(arrow.TransformPoint(Vector3.forward*Craft.Length));
            TipError=Vector2.Distance(pixel,new Vector2(Screen.width*.5f,Screen.height*.5f));
            PeakError=M.Max(PeakError,TipError);TipSamples++;
            arrow.gameObject.SetActive(f.stats[2]<.34f&&Time.time-releasedAt>.16f);
            stringLine.SetPosition(0,upper.localPosition+upper.localRotation*new Vector3(0,.387f,-.095f));
            stringLine.SetPosition(1,nock);
            stringLine.SetPosition(2,lower.localPosition+lower.localRotation*new Vector3(0,-.387f,-.095f));
        }
        float t=Time.time-shotAt;
        if(bleed&&t>.102f){stains.Hit(flightEnd,flightEnd-flightStart,1.37f);bleed=false;}
        stains.Frame(dt,cam);
        trail.enabled=t<.145f;
        if(trail.enabled){
            Vector3 start=flightStart;
            trail.SetPosition(0,Vector3.Lerp(start,flightEnd,(t-.043f)/.105f));
            trail.SetPosition(1,Vector3.Lerp(start,flightEnd,t/.105f));
        }
        for(int k=0;k<flecks.Length;k++){
            var q=flecks[k];bool active=t>.104f&&t<.32f&&f.spark!=null&&f.spark.type=="block";
            if(q.gameObject.activeSelf!=active)q.gameObject.SetActive(active);
            if(active){
                float a=k*2.4f,r=(t-.104f)*2.85f;
                q.position=flightEnd+new Vector3(M.Sin(a),M.Sin(k*3.8f)-r*.28f,M.Cos(a))*r*.68f;
                q.localScale=Vector3.one*(1-r)*.064f;
            }
        }
    }
    public Vector2 PlayerDir;
    // Bake only bounding-box candidates on release and test the current pose.
    public float[] Release(){
        releasedTip=arrow.TransformPoint(Vector3.forward*Craft.Length);
        releasedAt=Time.time;
        return Aim();
    }
    public float[] Aim(){
        Vector3 eye=cam.transform.position;
        Ray ray=new Ray(eye,cam.transform.forward);float best=100;int id=-1;
        foreach(var deer in herd){
            if(deer==null||!deer.skin||!deer.skin.bounds.IntersectRay(ray))continue;
            deer.skin.BakeMesh(pick);
            pick.GetVertices(vertices);pick.GetTriangles(faces,0);
            Vector3 o=deer.root.InverseTransformPoint(eye),d=deer.root.InverseTransformDirection(ray.direction);
            for(int k=0;k<faces.Count;k+=3){
                Vector3 v=vertices[faces[k]],e=vertices[faces[k+1]]-v,g=vertices[faces[k+2]]-v;
                Vector3 h=Vector3.Cross(d,g);float det=Vector3.Dot(e,h);
                if(M.Abs(det)<.0000001f)continue;
                Vector3 s=o-v;float u=Vector3.Dot(s,h)/det;
                if(u<0||u>1)continue;
                Vector3 q=Vector3.Cross(s,e);float b=Vector3.Dot(d,q)/det;
                if(b<0||u+b>1)continue;
                float depth=Vector3.Dot(g,q)/det;
                if(depth>.01f&&depth<best){best=depth;id=deer.id;}
            }
        }
        return new float[]{eye.x,eye.y,-eye.z,id,id<0?0:best};
    }
}
}
