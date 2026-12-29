using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using M=UnityEngine.Mathf;
namespace Wildveil {
// Clips store parent-composed joint poses in a common bind space, in metres.
// Each instance owns its pose only. Geometry, inverse binds and tracks are shared.
sealed class CharacterRig {
    public struct Joint {
        public Vector3 p;
        public Quaternion q;
        public static Joint Blend(Joint a,Joint b,float t){
            return new Joint{p=Vector3.Lerp(a.p,b.p,t),q=Quaternion.Slerp(a.q,b.q,t)};
        }
    }
    sealed class Track{
        public float duration;
        public int frames,count;
        public Joint[] data;
        public Joint At(int k,float phase){
            float x=M.Clamp01(phase)*frames;
            int i=M.Min((int)x,frames-1);
            return Joint.Blend(data[i*count+k],data[(i+1)*count+k],x-i);
        }
    }
    sealed class Asset {
        public string[] names;
        public Vector3[] bind;
        public Mesh fine,low;
        public Track[] clips;
    }
    static Dictionary<string,Asset> assets=new Dictionary<string,Asset>();
    static Vector3 V(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static string Text(BinaryReader r)=>Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
    static Mesh ReadMesh(BinaryReader r,Matrix4x4[] bind,string name){
        int n=r.ReadInt32(),nt=r.ReadInt32();
        var points=new Vector3[n];var colors=new Color32[n];var uv=new Vector2[n];
        var weights=new BoneWeight[n];var aux=new Vector2[n];
        for(int k=0;k<n;k++){
            Vector3 p=points[k]=V(r),c=V(r);
            colors[k]=new Color(c.x,c.y,c.z,1);
            aux[k]=new Vector2(p.x,r.ReadSingle());
            uv[k]=new Vector2(p.z,p.y);
            weights[k]=new BoneWeight{
                boneIndex0=r.ReadInt32(),weight0=r.ReadSingle(),boneIndex1=r.ReadInt32(),weight1=r.ReadSingle(),
                boneIndex2=r.ReadInt32(),weight2=r.ReadSingle(),boneIndex3=r.ReadInt32(),weight3=r.ReadSingle()};
        }
        var indices=new int[nt];Buffer.BlockCopy(r.ReadBytes(nt*4),0,indices,0,nt*4);
        var m=new Mesh{name=name,vertices=points,uv=uv,uv2=aux,colors32=colors,triangles=indices,boneWeights=weights,bindposes=bind};
        m.RecalculateNormals();
        if(name.StartsWith("deer"))BuildMuscles(m,points,aux);
        return m;
    }
    static float Bell(float v)=>M.Exp(-v*v);
    static void BuildMuscles(Mesh m,Vector3[] pts,Vector2[] surfaces){
        var move=new Vector3[pts.Length];
        for(int part=0;part<5;part++){
            for(int i=0;i<pts.Length;i++){
                move[i]=Vector3.zero;
                var v=pts[i];if(surfaces[i].y!=1||v.y<.63f)continue;
                float s=M.Sign(v.x);
                if(part<4){
                    if((part%2==0)!=(s>0))continue;
                    bool front=part<2;
                    float z=v.z-(front?.46f:-.51f);
                    float intensity=Bell(z/.206f)*Bell((v.y-1.101f)/.273f)*M.Clamp01(M.Abs(v.x)*5);
                    move[i]=new Vector3(s*(front?.031f:.04f),.028f,front?-.015f:.017f)*intensity;
                }else{
                    float lungs=Bell(v.z/.41f)*Bell((v.y-1.1f)/.33f);
                    move[i]=new Vector3(.045f*v.x,.024f*(v.y-1.1f),0)*lungs;
                }
            }
            m.AddBlendShapeFrame("Muscle"+part,100,move,null,null);
        }
    }
    public static void Prepare(string name){
        if(assets.ContainsKey(name))return;
        using(var r=new BinaryReader(new BufferedStream(File.OpenRead(Art.PathOf("Wild/"+name+".rig")),262144))){
            if(r.ReadInt32()!=220)throw new InvalidDataException(name);
            int n=r.ReadInt32();
            var a=new Asset{names=new string[n],bind=new Vector3[n]};
            var matrices=new Matrix4x4[n];
            for(int i=0;i<n;i++){
                a.names[i]=Text(r);a.bind[i]=V(r);matrices[i]=Matrix4x4.Translate(-a.bind[i]);
            }
            // Original skin is retained in the source rig for motion editing.
            for(int i=0;i<2;i++){
                long vertexCount=r.ReadInt32(),indices=r.ReadInt32();
                r.BaseStream.Seek(vertexCount*56+indices*4,SeekOrigin.Current);
            }
            using(var form=new BinaryReader(new BufferedStream(File.OpenRead(Art.PathOf("Wild/"+name+".form")),262144))){
                if(form.ReadInt32()!=230||form.ReadInt32()!=n)throw new InvalidDataException(name+" shape");
                a.low=ReadMesh(form,matrices,name+" distant");a.fine=ReadMesh(form,matrices,name);
            }
            a.clips=new Track[r.ReadInt32()];
            for(int i=0;i<a.clips.Length;i++){
                Text(r);
                var c=a.clips[i]=new Track{count=n,frames=r.ReadInt32(),duration=r.ReadSingle()};
                c.data=new Joint[(c.frames+1)*n];
                for(int j=0;j<c.data.Length;j++)
                    c.data[j]=new Joint{p=V(r),q=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle())};
            }
            assets.Add(name,a);
        }
    }
    readonly Asset asset;
    readonly Transform[] bones;
    readonly Joint[] last;
    readonly bool stag,ghost;
    public readonly SkinnedMeshRenderer renderer;
    public Transform Bone(string name)=>bones[Array.IndexOf(asset.names,name)];
    float step,idle,pace,run,bite,feeding,turn,lastLift,dead=-1;
    bool descending;
    public CharacterRig(Transform root,string kind,int id){
        Prepare(kind);asset=assets[kind];stag=kind=="deer";ghost=kind=="spirit";
        int n=asset.bind.Length;
        bones=new Transform[n];last=new Joint[n];
        for(int i=0;i<n;i++)bones[i]=Art.Child(root,asset.names[i],asset.bind[i]);
        renderer=root.gameObject.AddComponent<SkinnedMeshRenderer>();
        renderer.sharedMesh=asset.fine;renderer.bones=bones;renderer.rootBone=root;
        renderer.sharedMaterial=Art.Flesh(kind);
        renderer.localBounds=new Bounds(Vector3.up*1.4f,new Vector3(4.8f,4.9f,5.2f));
        renderer.quality=SkinQuality.Bone4;
        idle=step=M.Repeat(id*.618f,1);
        if(stag){
            var tint=new MaterialPropertyBlock();
            tint.SetColor("_Tint",Color.Lerp(new Color(.8f,.69f,.61f),new Color(1.09f,1.06f,.95f),M.Repeat(id*.373f+.2f,1)));
            renderer.SetPropertyBlock(tint);
        }
        Regalia.Add(this,kind,id);
    }
    public void Fall(float dt){
        dead=M.Max(0,dead)+dt;
        if(dead>1.14f)return;
        Track clip=asset.clips[stag?4:3];float t=M.Min(1,dead/(stag?.82f:.91f));
        for(int k=0;k<bones.Length;k++){
            Joint d=Joint.Blend(last[k],clip.At(k,t),M.SmoothStep(0,1,t*4));
            bones[k].localPosition=d.p;bones[k].localRotation=d.q;
        }
    }
    public void Animate(float dt,float distance,float speed,float height,bool eat,float lean,float slope,float swing,float night,bool low,int map){
        Mesh lod=low?asset.low:asset.fine;
        if(renderer.sharedMesh!=lod)renderer.sharedMesh=lod;
        var clips=asset.clips;
        float mix=1-M.Exp(-dt*11);
        idle=M.Repeat(idle+dt/clips[0].duration,1);
        pace=M.Lerp(pace,M.Clamp01(speed/1.4f),mix);
        run=M.Lerp(run,M.SmoothStep(0,1,(speed-2.1f)/(stag?2.85f:3.9f)),mix);
        float stride=stag?M.Lerp(1.56f,3.49f,run):M.Lerp(1.62f,3.12f,run);
        step=M.Repeat(step+M.Min(distance/stride,dt*2.68f),1);
        if(stag){
            float flex=pace*(.51f+.49f*run),cycle=2*step*M.PI;
            for(int j=0;j<4;j++){
                float offset=j<2?.39f:.13f;
                float phase=offset+(j%2==1?M.Lerp(.5f,.105f,run):0);
                float t=.5f+.5f*M.Cos(cycle-2*M.PI*phase);
                renderer.SetBlendShapeWeight(j,100*flex*t*t);
            }
            renderer.SetBlendShapeWeight(4,48+37*M.Lerp(M.Sin(2*M.PI*idle),M.Sin(cycle),run));
            // Sample the grazing section of the long clip. Blend from the live
            // pose, keeping the last sample during release to avoid a head snap.
            bool grazing=eat&&speed<.5f&&height<.03f;
            bite=M.Lerp(bite,grazing?1:0,1-M.Exp(-dt*(grazing?7f:10f)));
            if(grazing)feeding=M.Repeat(feeding+dt/clips[3].duration,.51f);
            else if(bite<.002f)feeding=0;
        }
        if(height<.03f||height>lastLift+.02f)descending=false;
        else if(height<lastLift-.005f)descending=true;
        lastLift=height;
        float air=stag?M.SmoothStep(0,1,height/.31f):0;
        float progress=M.Asin(M.Clamp01(height/.94f))/M.PI;
        float jumpPhase=M.Lerp(.23f,.81f,descending?1-progress:progress);
        float rootOffset=air>0?clips[5].At(3,jumpPhase).p.y-1.1f:0;
        float swipe=M.Clamp01(1-swing/.58f);
        float attack=ghost&&swing>0?M.SmoothStep(0,1,swipe*8)*M.SmoothStep(0,1,swing*7):0;
        float crawl=ghost?1-M.SmoothStep(0,1,(night-.22f)/1.15f):0;
        turn=M.Lerp(turn,M.Clamp(lean,-9,9),mix);
        var bank=Quaternion.Euler(stag?-slope:0,0,turn*pace*.66f);
        var center=Vector3.up*(stag?1.1f:.88f);
        for(int k=0;k<bones.Length;k++){
            Joint v=clips[0].At(k,idle);
            if( pace>.002f ){
                var walk=run>.998f?clips[2].At(k,step):clips[1].At(k,step);
                if(run>.002f&&run<=.998f)walk=Joint.Blend(walk,clips[2].At(k,step),run);
                v=Joint.Blend(v,walk,pace);
            }
            if(stag&&bite>.002f)v=Joint.Blend(v,clips[3].At(k,.14f+feeding),bite);
            if(air>0){
                var flying=clips[5].At(k,jumpPhase);flying.p.y-=rootOffset;
                v=Joint.Blend(v,flying,air);
            }
            if(attack>0)v=Joint.Blend(v,clips[3].At(k,M.Pow(swipe,.72f)),attack);
            if(crawl>0)v=Joint.Blend(v,clips[4].At(k,idle),crawl);
            v.p=bank*(v.p-center)+center+Vector3.up*height;v.q=bank*v.q;
            if(stag&&k>=30&&height<.04f&&!low){
                var foot=bones[k].parent.TransformPoint(v.p);
                float floor=Grove.H(foot.x,-foot.z,map)-bones[k].parent.position.y;
                float sole=k%2==0?.145f:.053f;
                float lift=v.p.y-sole;
                v.p.y+=M.Clamp(floor-lift,-.105f,.135f)*(1-M.SmoothStep(0,1,(lift-.012f)/.099f));
            }
            if(!ghost&&!stag&&k>=8&&k<54){
                // Open the elbows and support the bow while the lower body follows the gait.
                float s=asset.bind[k].x>0?1:-1;
                float reach=M.Clamp01((M.Abs(asset.bind[k].x)-.147f)/.409f);
                v.p+=new Vector3(.081f*s,.033f,s>0?.19f:.031f)*reach;
            }
            if(ghost){
                float twitch=M.Pow(M.Max(0,M.Sin(Time.time*3.93f)),15)*M.Sin(Time.time*47);
                if(k==7)v.q*=Quaternion.Euler(-8*attack,5*twitch,20*twitch-7+8*M.Sin(Time.time*1.83f));
                float rise=M.Clamp01((v.p.y-.91f)/.81f);
                v.p.y+=rise*(.21f+.1f*attack+.045f*M.Sin(Time.time*5));
            }
            last[k]=v;bones[k].localPosition=v.p;bones[k].localRotation=v.q;
        }
    }
}
}
