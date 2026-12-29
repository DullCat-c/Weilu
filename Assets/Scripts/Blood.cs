using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using M=UnityEngine.Mathf;
namespace Wildveil {
// One batched mesh for ballistic droplets, another for stains following the height field.
sealed class Blood {
    struct Drop {public Vector3 p,v;public float r;public Color c;}
    readonly List<Drop> drops=new List<Drop>(420);
    readonly Mesh wet=new Mesh{name="Impact mist"},dry=new Mesh{name="Ground stains"};
    sealed class Buffer {
        public readonly List<Vector3> points=new List<Vector3>(1800);
        public readonly List<Color32> color=new List<Color32>(1800);
        public readonly List<int> facets=new List<int>(4800);
        public void Clear(){points.Clear();color.Clear();facets.Clear();}
        public int Add(Vector3 v,Color c){points.Add(v);color.Add(c);return points.Count-1;}
        public void Tri(int a,int b,int c){facets.Add(a);facets.Add(b);facets.Add(c);}
        public void Apply(Mesh m){
            m.Clear();
            if(points.Count==0)return;
            m.SetVertices(points);m.SetColors(color);m.SetTriangles(facets,0);
        }
    }
    readonly Buffer film=new Buffer(),spray=new Buffer();
    readonly System.Random rng=new System.Random(8461);
    readonly int map;readonly Material ink;
    bool changed;
    float R()=>(float)rng.NextDouble();
    public Blood(int zone,Transform root,Material mat){
        map=zone;ink=mat;wet.MarkDynamic();
        Paint(root,wet);Paint(root,dry);
    }
    void Paint(Transform root,Mesh mesh){
        var t=Art.Child(root,mesh.name,Vector3.zero);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=ink;
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
    }
    public void Dispose(){Object.Destroy(wet);Object.Destroy(dry);}
    public void Reset(){wet.Clear();dry.Clear();film.Clear();drops.Clear();changed=false;}
    Vector3 Ground(Vector3 p){
        p.y=Grove.H(p.x,-p.z,map)+.042f;return p;
    }
    void Stain(Vector3 p,float size){
        if(film.points.Count>60500)return;
        int n=size>.11f?47:8;
        Color claret=new Color(.16f+R()*.073f,.009f,.014f,.94f);
        int c=film.Add(Ground(p),claret);
        float a=R()*6.283f;
        for(int i=0;i<n;i++){
            float theta=a+i*6.283185f/n;
            float r=size*(.65f+R()*.54f);
            var v=p+new Vector3(M.Sin(theta)*r,0,M.Cos(theta)*r*.75f);
            film.Add(Ground(v),new Color(.282f,.012f,.019f,.79f));
            film.Tri(c,c+i+1,c+1+(i+1)%n);
        }
        changed=true;
    }
    public void Hit(Vector3 point,Vector3 dir,float size){
        dir.y=.06f;dir.Normalize();
        int n=(int)(76*size);
        for(int i=0;i<n&&drops.Count<540;i++){
            float t=R()*6.283f;
            Vector3 fan=new Vector3(M.Cos(t),R()-.5f,M.Sin(t));
            Vector3 v=fan*(R()*3.5f)+dir*(R()*4-.82f);
            v.y+=R()*2.27f;
            drops.Add(new Drop{p=point+fan*.086f,v=v,r=(.005f+.031f*R()*R())*size,
                c=new Color(.23f+.335f*R(),.006f+R()*.018f,.012f+R()*.018f,.91f)});
        }
        Stain(point,.3f*size);
        for(int i=0;i<8;i++){
            float a=R()*6.28f;
            Stain(point+new Vector3(M.Sin(a),0,M.Cos(a))*(R()*.69f*size),(.05f+R()*.143f)*size);
        }
    }
    public void Frame(float dt,Camera camera){
        if(drops.Count==0&&!changed)return;
        spray.Clear();
        for(int j=drops.Count-1;j>=0;j--){
            var d=drops[j];d.v.y-=dt*13.8f;d.p+=d.v*dt;
            if(d.p.y<Ground(d.p).y){
                Stain(d.p,d.r*1.6f);int last=drops.Count-1;drops[j]=drops[last];drops.RemoveAt(last);continue;
            }
            drops[j]=d;
            if((d.p-camera.transform.position).sqrMagnitude<.46f){drops[j]=d;continue;}
            var across=Vector3.Cross(camera.transform.forward,d.v).normalized*d.r;
            var step=d.v*(d.r*.94f);
            int a=spray.Add(d.p+across,d.c);
            spray.Add(d.p-across,d.c);spray.Add(d.p+step*.6f,d.c);spray.Add(d.p-step*1.29f,d.c);
            spray.Tri(a,a+1,a+2);spray.Tri(a+1,a,a+3);
        }
        spray.Apply(wet);
        if(changed){film.Apply(dry);changed=false;}
    }
}
}
