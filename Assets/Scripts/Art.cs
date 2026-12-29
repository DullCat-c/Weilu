using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
using System.Text;
using M=UnityEngine.Mathf;
using System.Collections.Generic;
using System;
namespace Wildveil {
[Serializable] public class Obstacle {public float x,z,r,s,h;public bool rock;}
[Serializable] public class Grove {
    public Point[] fruit; public Obstacle[] objects;
    public static float H(float x,float z,int map){
        return (1+.28f*map)*(Mathf.Sin(x*.13f)*Mathf.Cos(z*.11f)*1.12f+Mathf.Sin(z*.21f+x*.09f)*.39f+Mathf.Sin(.27f*x-.15f*z)*.18f);
    }
    public Vector2 Slide(Vector2 p){
        foreach(var o in objects){
            float dx=p.x-o.x,dz=p.y-o.z,r=o.r+.46f;
            if(dx>r||dx< -r||dz>r||dz< -r)continue;
            float d=dx*dx+dz*dz;
            if(d<r*r&&d>1e-8f)p+=new Vector2(dx,dz)*(r/Mathf.Sqrt(d)-1);
        }
        return Vector2.ClampMagnitude(p,49);
    }
    public static Vector3 At(float x,float z,int map){return new Vector3(x,H(x,z,map),-z);}
    // Same sightline as the host. A swing still resolves there, after wind-up.
    public bool StrikeLine(Pose hunter,Vector2 player,int zone){
        Vector2 origin=new Vector2(hunter.x,hunter.z),v=player-origin;
        float d=v.magnitude;if(d<.001f)return true;
        v/=d;
        float start=H(origin.x,origin.y,zone)+1.7f,end=H(player.x,player.y,zone)+1.18f;
        foreach(var o in objects){
            float x=o.x-origin.x,z=o.z-origin.y,t=x*v.x+z*v.y;
            if(t>0&&t<d&&Mathf.Abs(x*v.y-z*v.x)<o.r&&H(o.x,o.z,zone)+o.h>Mathf.Lerp(start,end,t/d))return false;
        }
        return d<=2||H(origin.x+v.x*2,origin.y+v.y*2,zone)<=Mathf.Lerp(start,end,2/d);
    }
}
public sealed class Part {
    public Mesh mesh;public Material mat; public Vector3 pos,size;public Quaternion rot;
    public string label; public bool cast;public int[] parent;public string[] bone;public Vector3[] rest;
    public Transform Show(Transform root){
        var t=Art.Child(root,label,pos);
        t.localRotation=rot;t.localScale=size;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var mr=t.gameObject.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;
        mr.shadowCastingMode=cast?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
        return t;
    }
}
public static class Art {
    static Dictionary<string,Part[]> db=new Dictionary<string,Part[]>();
    static Dictionary<string,Material> materials=new Dictionary<string,Material>();
    static Shader shader;
    static Texture2D humus,bump,spruce;
    static bool Needle(string path)=>path=="Forest0_3.png"||path=="Forest1_8.png"||path=="Forest2_12.png";
    static void Boughs(ref Vector3[] xyz,ref Vector3[] norms,ref Color32[] cols,ref Vector2[] uv,ref int[] index){
        int count=xyz.Length,tri=index.Length;
        Array.Resize(ref xyz,count+tri);
        Array.Resize(ref norms,count+tri);
        Array.Resize(ref cols,count+tri);Array.Resize(ref uv,count+tri);
        Array.Resize(ref index,tri*2);
        for(int i=0;i<count;i++){
            Vector3 n=norms[i];n.y=M.Abs(n.y)*.52f+.23f;
            norms[i]=n.normalized;
            Color old=cols[i];
            if(old.b>.68f)cols[i]=new Color(.88f,.94f,.996f);
            else cols[i]=Color.Lerp(new Color(.52f,.57f,.47f),new Color(.95f,1,.85f),old.g*.87f);
        }
        // Recover each branch origin from the UV frame, including triangles crossing a cell boundary.
        for(int i=0;i<tri;i+=3){
            int a=index[i],b=index[i+1],c=index[i+2];
            Vector2 x=uv[b]-uv[a],y=uv[c]-uv[a],baseUv=new Vector2(.5f,0)-uv[a];
            float det=x.x*y.y-y.x*x.y;
            Vector3 origin=xyz[a];
            if(M.Abs(det)>.1f)origin+=(xyz[b]-xyz[a])*((baseUv.x*y.y-baseUv.y*y.x)/det)+(xyz[c]-xyz[a])*((x.x*baseUv.y-x.y*baseUv.x)/det);
            float turn=.89f+.42f*M.Sin(origin.y*11+origin.x);
            var q=Quaternion.Euler(0,turn*57.3f,0);
            for(int j=i;j<i+3;j++){
                int k=index[j],h=count+j;
                Vector3 d=xyz[k]-origin;
                d.x*=1.06f;d.z*=1.06f;
                d.y=.67f*d.y+.19f-.34f*uv[k].y;
                xyz[h]=origin+q*d;
                norms[h]=q*norms[k];cols[h]=(Color)cols[k]*.88f;
                uv[h]=uv[k];index[tri+j]=h;
            }
        }
    }
    static readonly Dictionary<string,Texture2D> scans=new Dictionary<string,Texture2D>();
    static Texture2D Scan(string file){if(!scans.TryGetValue(file,out var t))scans[file]=t=Image("Wild/"+file+".jpg");return t;}
    public static string PathOf(string file){return Path.Combine(Application.streamingAssetsPath,file);}
    public static Transform Child(Transform root,string name,Vector3 position){
        var o=new GameObject(name);o.transform.SetParent(root,false);o.transform.localPosition=position;return o.transform;
    }
    public static Texture2D Image(string file,bool repeat=true){
        var t=new Texture2D(2,2,TextureFormat.RGBA32,repeat);t.name=file;
        if(!t.LoadImage(File.ReadAllBytes(PathOf(file)),true))throw new IOException(file);
        t.wrapMode=repeat?TextureWrapMode.Repeat:TextureWrapMode.Clamp;t.anisoLevel=4;
        t.filterMode=FilterMode.Trilinear;return t;
    }
    public static Material Mat(string tex,int type,bool creature,string label){
        string key=tex+":"+type+":"+creature+":"+label;
        Material m;
        if(materials.TryGetValue(key,out m)&&m)return m;
        if(!shader)shader=Resources.Load<Shader>("Canopy");
        m=new Material(shader){name=key,enableInstancing=true};
        if(Needle(tex)){
            if(!spruce)spruce=Image("Wild/Spruce.png");
            m.mainTexture=spruce;
        }else if(tex!="")m.mainTexture=Image(tex);
        if(label=="ground"){
            if(!humus){humus=Image("Wild/Humus.jpg");bump=Image("Wild/HumusNormal.jpg");}
            m.SetTexture("_Humus",humus);m.SetTexture("_Bump",bump);
        }
        m.SetFloat("_Surface",label=="ground"?1:label=="detail"?2:label=="tree"&&tex==""?3:label=="ranger"||label=="bronze"||label=="fruit"?4:label=="herb"?5:0);
        string scan=label=="tree"?(tex==""?"mossy_rock":"pine_bark"):label=="ground"?"forest_floor":label=="glove"||label=="ranger"||label=="weapon"?"brown_leather":null;
        if(scan!=null){
            m.SetTexture("_Scan",Scan(scan+"_Diffuse"));m.SetTexture("_ScanNormal",Scan(scan+"_nor_gl"));
            m.SetFloat("_Photo",scan=="pine_bark"?1:scan=="mossy_rock"?2:scan=="brown_leather"?3:4);
        }
        m.SetFloat("_Glow",label=="cinder"?4.5f:label=="ivory"?.28f:label=="seer"?.17f:type==2?1.05f:0);
        if(label=="deer"&&creature)m.SetFloat("_Coat",1);
        m.SetFloat("_Wind",type==1?.095f:0);
        m.SetFloat("_Soft",creature?1:0);
        m.SetFloat("_Occluder",label=="tree"||label=="leaf"?1:0);
        m.SetFloat("_Cut",Needle(tex)?.235f:type==1?.43f:0);
        materials[key]=m;return m;
    }
    static Texture2D coat,leather,grain;
    public static Material Flesh(string kind){
        if(materials.TryGetValue("body-"+kind,out var active))return active;
        if(!coat){
            coat=Image("Wild/Coat.png");
            leather=Scan("brown_leather_Diffuse");
            grain=Scan("brown_leather_nor_gl");
        }
        var m=new Material(Resources.Load<Shader>("Pelage")){name="Anatomy "+kind};
        m.SetTexture("_Scour",Scan("pine_bark_Diffuse"));
          m.SetTexture("_Pelt",coat);m.SetTexture("_Grain",grain);m.SetTexture("_Rawhide",leather);
        m.SetFloat("_Prey",kind=="deer"?1:kind=="spirit"?-1:0);
        materials["body-"+kind]=m;return m;
    }
    static string S(BinaryReader r){return Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));}
    static Vector3 V(BinaryReader r){return new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}
    public static Part[] Get(string name){
        Part[] parts;
        if(db.TryGetValue(name,out parts)&&parts[0].mesh)return parts;
        using(var r=new BinaryReader(new BufferedStream(File.OpenRead(PathOf(name+".bin")),262144))){
            if(r.ReadInt32()!=114)throw new InvalidDataException(name);
            parts=new Part[r.ReadInt32()];
            for(int j=0;j<parts.Length;j++){
                var a=parts[j]=new Part();
                a.label=S(r);string tex=S(r);int type=r.ReadInt32();a.cast=r.ReadInt32()!=0;
                a.mat=Mat(tex,type,name=="seer"||name=="spirit"||name.StartsWith("Stag"),name=="bow"?"weapon":name.StartsWith("Forest")?a.label:"world");
                a.pos=V(r);a.rot=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());a.size=V(r);
                int count=r.ReadInt32();
                a.parent=new int[count];a.rest=new Vector3[count];a.bone=new string[count];
                var bind=new Matrix4x4[count];
                for(int k=0;k<count;k++){
                    a.bone[k]=S(r);a.parent[k]=r.ReadInt32();a.rest[k]=V(r);
                    bind[k]=Matrix4x4.Translate(-a.rest[k])*(a.parent[k]<0?Matrix4x4.identity:bind[a.parent[k]]);
                }
                int n=r.ReadInt32(),nt=r.ReadInt32();
                var m=a.mesh=new Mesh{name=name+"."+j};
                if(n>65534)m.indexFormat=IndexFormat.UInt32;
                var points=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var colors=new Color32[n];
                var weights=count>0?new BoneWeight[n]:null;
                var data=new float[n*(count>0?15:11)];
                Buffer.BlockCopy(r.ReadBytes(data.Length*4),0,data,0,data.Length*4);
                for(int k=0,q=0;k<n;k++){
                    points[k]=new Vector3(data[q++],data[q++],data[q++]);normals[k]=new Vector3(data[q++],data[q++],data[q++]);
                    uv[k]=new Vector2(data[q++],data[q++]);colors[k]=new Color(data[q++],data[q++],data[q++],1);
                    if(count>0)weights[k]=new BoneWeight{boneIndex0=(int)data[q++],boneIndex1=(int)data[q++],weight0=data[q++],weight1=data[q++]};
                }
                var indices=new int[nt];Buffer.BlockCopy(r.ReadBytes(nt*4),0,indices,0,nt*4);
                if(a.label=="detail"&&n==nt){
                    for(int k=0;k<n;k+=3){
                        float span=(points[k]-points[k+1]).magnitude;
                        if(span>.16f||uv[k+2].y<.9f)continue;
                        var mid=(points[k]+points[k+1])*.5f;
                        points[k]=Vector3.Lerp(mid,points[k],.33f);
                        points[k+1]=Vector3.Lerp(mid,points[k+1],.33f);
                        points[k+2]=Vector3.Lerp(mid,points[k+2],.83f);
                    }
                }
                // Extend the distant ring of pines to the canopy tips.
                if(a.label=="tree"&&tex==""&&name.StartsWith("Forest")){
                    int map=name[name.Length-1]-'0';
                    for(int k=0;k<points.Length;k++){
                        Vector3 v=points[k];
                        if(v.x*v.x+v.z*v.z<52*52||v.y<3)continue;
                        float y=Grove.H(v.x,-v.z,map);
                        points[k].y=y+(v.y-y)*1.37f;
                    }
                }
                if(Needle(tex)){
                    Boughs(ref points,ref normals,ref colors,ref uv,ref indices);
                    if(points.Length>=65535)m.indexFormat=IndexFormat.UInt32;
                }
                m.vertices=points;m.normals=normals;m.uv=uv;m.colors32=colors;m.triangles=indices;
                if(count>0){m.boneWeights=weights;m.bindposes=bind;}
                else m.UploadMeshData(true);
            }
        }
        db[name]=parts;
        return parts;
    }
    public static Transform Model(string name,Transform parent){
        Transform root=Child(parent,name,Vector3.zero);
        foreach(var part in Get(name))part.Show(root);return root;
    }
    public static Transform Joint(Transform node,Transform par,Vector3 pivot,string prefix){
        var t=Child(node,"joint "+prefix,pivot);
        for(int i=node.childCount-1;i>=0;i--){
            Transform item=node.GetChild(i);
            if(item!=t&&(item.name==prefix||item.name.StartsWith(prefix+".")))item.SetParent(t,true);
        }
        if(par!=node)t.SetParent(par,true);return t;
    }
}
}
