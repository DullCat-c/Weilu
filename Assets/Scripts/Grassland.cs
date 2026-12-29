using UnityEngine;
using UnityEngine.Rendering;
using M=UnityEngine.Mathf;
namespace Wildveil {
static class Grassland {
    // A tile is culled at the same range as fern undergrowth. Each tuft is a fan of curved blades.
    public static void Sow(Transform parent,int map){
        var rng=new System.Random(21011+map);
        float R()=>(float)rng.NextDouble();
        const int size=10;
        var points=new System.Collections.Generic.List<Vector3>(16000);
        var color=new System.Collections.Generic.List<Color32>(16000);
        var normals=new System.Collections.Generic.List<Vector3>(16000);
        var uv=new System.Collections.Generic.List<Vector2>(16000);
        var tris=new System.Collections.Generic.List<int>(29000);
        var mat=Art.Mat("",0,false,"sedge");
        mat.SetFloat("_Wind",.056f);
        void Vertex(Vector3 p,Vector3 n,Color c,float w){
            points.Add(p);normals.Add(n);color.Add(c);uv.Add(new Vector2(0,w));
        }
        for(int a=-5;a<5;a++)for(int b=-5;b<5;b++){
            if((a+.5f)*(a+.5f)+(b+.5f)*(b+.5f)>31)continue;
            points.Clear();normals.Clear();color.Clear();uv.Clear();tris.Clear();
            int clusters=map==1?52:303;
            for(int t=0;t<clusters;t++){
                float x=(a+R())*size,z=(b+R())*size;
                float road=M.Min(M.Abs(x-6*M.Sin(z*.18f))*.83f,M.Abs(z+x*.48f-4*M.Sin(x*.17f)));
                float density=M.PerlinNoise(x*.235f+56,z*.235f+18);
                if(road<1.27f||density<.24f)continue;
                float height=(.126f+.317f*density*R())*M.Clamp01(road-1)*(map==1?.69f:1);
                Vector3 anchor=Grove.At(x,z,map);
                Color leaf=map==1?Craft.C(0x887660):Color.Lerp(Craft.C(0x465336),Craft.C(map==2?0x9a703b:0x9a944f),R()*.59f);
                for(int j=0;j<10;j++){
                    float r=R()*.21f,theta=j*2.39f+R()*.678f,reach=height*(.61f+.74f*R());
                    Vector3 dir=new Vector3(M.Cos(theta),0,M.Sin(theta));
                    Vector3 n=(Vector3.up+dir*.23f).normalized;
                    Vector3 w=Vector3.Cross(Vector3.up,dir)*(.004f+.0071f*R());
                    Vector3 p=anchor+dir*r-Vector3.up*.023f;
                    Vector3 mid=p+reach*(Vector3.up*.576f+dir*.146f);
                    Vector3 end=p+reach*(Vector3.up*(.74f+R()*.32f)+dir*(.26f+.51f*R()));
                    int k=points.Count;
                    Vertex(p-w,n,leaf*.39f,0);Vertex(p+w,n,leaf*.39f,0);
                    Vertex(mid-w*.8f,n,leaf*.86f,.39f);Vertex(mid+w*.8f,n,leaf*.86f,.39f);Vertex(end,n,leaf*1.28f,1);
                    tris.Add(k);tris.Add(k+1);tris.Add(k+3);tris.Add(k+3);tris.Add(k+2);tris.Add(k);
                    tris.Add(k+2);tris.Add(k+3);tris.Add(k+4);
                }
            }
            if(points.Count==0)continue;
            var m=new Mesh{name="Woodland grass"};
            m.SetVertices(points);m.SetUVs(0,uv);m.SetNormals(normals);m.SetColors(color);m.SetTriangles(tris,0);m.UploadMeshData(true);
            var tile=Art.Child(parent,"Sedge",Vector3.zero);
            tile.gameObject.layer=24;tile.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
            var renderer=tile.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
    }
    public static void Release(Transform parent){
        foreach(Transform t in parent)if(t.name=="Sedge")Object.Destroy(t.GetComponent<MeshFilter>().sharedMesh);
    }
}
}
