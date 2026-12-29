using UnityEngine;
using UnityEngine.Rendering;
using static Wildveil.Craft;
using M=UnityEngine.Mathf;
namespace Wildveil {
sealed class Plume {
    struct Mote{public Vector3 p,v;public float age,size;public int kind;}
    readonly Mote[] items=new Mote[400];
    readonly Matrix4x4[][] draw=new Matrix4x4[3][];
    readonly Material[] mat=new Material[3];readonly int[] count=new int[3];
    readonly Mesh[] mesh=new Mesh[3];
    readonly Transform parent;
    readonly Transform[][] pool=new Transform[3][];
    readonly int[] previous=new int[3];
    readonly System.Random rng=new System.Random(391);
    int next;float timer;
    float R()=> (float)rng.NextDouble();
    public Plume(Transform parent,Material glow){
        this.parent=parent;
        for(int i=0;i<3;i++){
            pool[i]=new Transform[items.Length];
            var b=new Craft();draw[i]=new Matrix4x4[items.Length];
            b.Oval(0,0,0,.92f,.87f,.98f,i==0?0x613219:i==1?0xff9c22:0x681011,6);
            if(i==0){
                b.Oval(.1f,.75f,0,.67f,.59f,.67f,0x824223,6);
                b.Rod(V(.13f,1.08f,.04f),V(-.23f,1.71f,.03f),.46f,.03f,0x9c5426,6);
            }
            var builder=b.Place(parent,"Sparks"+i,Vector3.zero,"particle");
            mesh[i]=builder.GetComponent<MeshFilter>().sharedMesh;
            mat[i]=i==0?Art.Mat("",0,false,"particle"):new Material(glow){enableInstancing=true};
            Object.Destroy(builder.gameObject);
        }
    }
    public void Dispose(){for(int i=1;i<3;i++)Object.Destroy(mat[i]);}
    void Emit(Vector3 p,Vector3 v,int kind,float size,float life){
        items[next++%items.Length]=new Mote{p=p,v=v,kind=kind,size=size,age=life};
    }
    public void Render(Animal[] herd,Message f,float dt){
        timer+=dt;
        bool spawn=timer>.017f;if(spawn)timer%=.017f;
        if(spawn)foreach(var a in herd){
            if(a==null)continue;
            if(a.kind=="deer"&&f.actors[a.id].speed>10){
                Vector3 origin=a.root.TransformPoint(V(0,1.17f+a.height,-.64f));
                for(int j=0;j<4;j++){
                    var angle=a.root.rotation*V((R()-.5f)*4.5f,-.53f+R()*1.41f,-2-R()*5);
                    Emit(origin,angle,j==0?0:1,j==0?.097f+R()*.069f:.016f+R()*.037f,j==0?.49f:.14f);
                }
            }else if(a.kind=="spirit"&&f.phase=="night"&&(f.time>33.4f||R()<.128f)){
                for(int j=0;j<(f.time>33.4f?2:1);j++){
                    float angle=6.28f*R(),r=.21f+R()*.73f;
                    Emit(a.root.position+V(M.Sin(angle)*r,R()*1.94f,M.Cos(angle)*r),V(.46f*M.Cos(angle),R()*3,-.4f*M.Sin(angle)),2,.008f+R()*.021f,.68f);
                }
            }
        }
        for(int i=0;i<3;i++)count[i]=0;
        for(int i=0;i<items.Length;i++){
            ref Mote x=ref items[i];if(x.age<=0)continue;x.age-=dt;if(x.age<=0)continue;
            x.p+=x.v*dt;if(x.kind==0)x.v.y-=dt*17;
            float s=x.size*M.Clamp01(x.age*8);
            var scale=V(s,s*(x.kind==2?2.8f:1),s);
            draw[x.kind][count[x.kind]++]=Matrix4x4.TRS(x.p,Quaternion.Euler(x.age*470,i*38,0),scale);
        }
        for(int i=0;i<3;i++){
            for(int j=0;j<count[i];j++){
                Transform part=pool[i][j];
                if(!part){
                    part=pool[i][j]=Art.Child(parent,"Trail",Vector3.zero);
                    part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh[i];
                    var r=part.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=mat[i];
                    r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                }
                if(!part.gameObject.activeSelf)part.gameObject.SetActive(true);
                var m=draw[i][j];part.SetPositionAndRotation(m.GetColumn(3),m.rotation);part.localScale=m.lossyScale;
            }
            for(int j=count[i];j<previous[i];j++)pool[i][j].gameObject.SetActive(false);
            previous[i]=count[i];
        }
    }
}
}
