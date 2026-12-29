using System.Collections.Generic;
using UnityEngine;
using M=UnityEngine.Mathf;
namespace Wildveil {
// Geometry is built once per joint, shared by subsequent rounds.
sealed class Craft {
    readonly List<Vector3> pts=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<int> tris=new List<int>();
    static readonly Dictionary<string,Mesh> cache=new Dictionary<string,Mesh>();
    public static Vector3 V(float x,float y,float z){return new Vector3(x,y,z);}
    public static Color C(int c){return new Color((c>>16)/255f,((c>>8)&255)/255f,(c&255)/255f);}
    public void Rings(Vector3 center, Vector3 axis, Vector3 side, int colour, int sides, params Vector3[] sections){
        Vector3 plane=Vector3.Cross(axis,side).normalized;
        int start=pts.Count;
        var c=C(colour);
        for(int i=0;i<sections.Length;i++){
            var p=sections[i];
            for(int j=0;j<sides;j++){
                float angle=2*M.PI*j/sides;
                var radial=side*(p.y*M.Cos(angle))+plane*(p.z*M.Sin(angle));
                int a=pts.Count;
                pts.Add(center+axis*p.x+radial);
                float grain=1+.033f*M.Sin(angle*3+i*.46f);
                colors.Add(c*grain);
                if(i==0)continue;
                int b=j==sides-1?a+1-sides:a+1;
                tris.Add(a-sides);tris.Add(b-sides);tris.Add(b);
                tris.Add(b);tris.Add(a);tris.Add(a-sides);
            }
        }
        for(int j=1;j<sides-1;j++){
            tris.Add(start);tris.Add(start+j+1);tris.Add(start+j);
            int a=pts.Count-sides;tris.Add(a);tris.Add(a+j);tris.Add(a+j+1);
        }
    }
    public void Profile(int c,params Vector3[] rings){Rings(Vector3.zero,Vector3.up,Vector3.right,c,20,rings);}
    public void Rod(Vector3 a,Vector3 b,float ra,float rb,int c,int sides=9){
        Vector3 d=(b-a).normalized;
        var side=Vector3.Cross(M.Abs(d.x)<.9f?Vector3.right:Vector3.forward,d).normalized;
        Rings(a,d,side,c,sides,V(0,ra,ra),V((b-a).magnitude,rb,rb));
    }
    public void Oval(float x,float y,float z,float w,float h,float depth,int c,int sides=14){
        var rings=new Vector3[9];
        for(int i=0;i<9;i++){
            float a=M.PI*(i/8f-.5f);
            rings[i]=V(h*M.Sin(a),w*M.Cos(a),depth*M.Cos(a));
        }
        Rings(V(x,y,z),Vector3.up,Vector3.right,c,sides,rings);
    }
    public Transform Place(Transform parent,string name,Vector3 origin,string surface="ranger"){
        Mesh m;
        if(!cache.TryGetValue(name,out m)||!m){
            m=new Mesh{name=name};m.SetVertices(pts);m.SetColors(colors);m.SetTriangles(tris,0);
            m.RecalculateNormals();m.UploadMeshData(true);cache[name]=m;
        }
        var t=Art.Child(parent,name,origin);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Art.Mat("",0,surface=="ranger",surface);
        return t;
    }
    void Leaf(Vector3 a,Vector3 b,float width,Color c){
        Vector3 w=Vector3.Cross(Vector3.up,b-a).normalized*width,mid=Vector3.Lerp(a,b,.45f);
        int n=pts.Count;
        pts.Add(a);pts.Add(mid+w);pts.Add(mid+Vector3.up*width*.41f);pts.Add(mid-w);pts.Add(b);
        colors.Add(c*.52f);colors.Add(c*.94f);colors.Add(c);colors.Add(c*.78f);colors.Add(c*1.16f);
        tris.Add(n);tris.Add(n+2);tris.Add(n+1);tris.Add(n+1);tris.Add(n+2);tris.Add(n+4);
        tris.Add(n+2);tris.Add(n);tris.Add(n+3);tris.Add(n+2);tris.Add(n+3);tris.Add(n+4);
    }
    public static Transform Bramble(Transform parent){
        var b=new Craft();
        for(int k=0;k<11;k++){
            float a=k*2.4f,spread=.24f+.15f*M.Cos(k*1.54f);
            Vector3 d=V(M.Cos(a),0,M.Sin(a)),w=Vector3.Cross(Vector3.up,d);
            Vector3 top=d*spread+Vector3.up*(.55f+.18f*M.Sin(k*3.74f));
            b.Rod(Vector3.down*.042f,top,.012f,.004f,0x644c29,5);
            for(int j=0;j<10;j++){
                Vector3 start=top*(.32f+.067f*j),dir=(j%2==0?w:-w)*.158f+d*.085f;
                b.Leaf(start,start+dir+Vector3.up*(.087f-.055f*M.Cos(j*4)),.058f,Color.Lerp(C(0x355326),C(0x92ad45),j*.09f));
            }
            for(int j=0;j<4;j++){
                Vector3 fruit=top+V(.052f*M.Cos(j*2.4f),-.025f*j,.052f*M.Sin(j*2.4f));
                b.Oval(fruit.x,fruit.y,fruit.z,.033f,.037f,.033f,j%3==0?0xfd4825:0xc32121,8);
                b.Oval(fruit.x,fruit.y+.033f,fruit.z,.012f,.006f,.012f,0x502b14,5);
            }
        }
        return b.Place(parent,"Lingonberries",Vector3.zero,"fruit");
    }
    public static void Understory(Transform parent,Grove grove,int map){
        // Stable plant clusters leave the two winding trails open.
        var rng=new System.Random(738+map);
        var plant=new Craft();int group=0;
        foreach(var o in grove.objects){
            for(int j=0;j<4;j++){
                float a=(float)rng.NextDouble()*6.283f,r=o.r*(1.18f+(float)rng.NextDouble()*1.47f);
                float x=o.x+r*M.Cos(a),z=o.z+r*M.Sin(a);
                if(M.Min(M.Abs(x-6*M.Sin(z*.18f))*.83f,M.Abs(z+x*.48f-4*M.Sin(x*.17f)))<1.7f)continue;
                Vector3 p=Grove.At(x,z,map)-Vector3.up*.04f;
                float h=.29f+.46f*(float)rng.NextDouble();
                Color shade=map==1?C(0x658480):map==2?C(0xc78a33):Color.Lerp(C(0x548136),C(0x9ca940),(float)rng.NextDouble());
                for(int k=0;k<9;k++){
                    float a2=a+2.4f*k;Vector3 dir=V(M.Cos(a2),0,M.Sin(a2));
                    Vector3 w=Vector3.Cross(dir,Vector3.up);
                    float len=h*(.59f+.51f*(float)rng.NextDouble());
                    Vector3 mid=p+len*(dir*.34f+Vector3.up*.46f);
                    Vector3 end=mid+len*(dir*.48f+Vector3.up*(k%3==0?.29f:.075f));
                    plant.Leaf(p,mid,len*.068f,shade*.76f);
                    plant.Leaf(mid,end,len*.064f,shade);
                    for(int b=0;b<4;b++){
                        Vector3 node=Vector3.Lerp(mid,end,.21f*b);
                        Vector3 wing=w*len*(.157f-.025f*b);
                        plant.Leaf(node,node+wing+dir*.124f*len,len*.036f,shade*.91f);
                        plant.Leaf(node,node-wing+dir*.124f*len,len*.036f,shade);
                    }
                }
                if(j==1&&map!=1){
                    for(int k=0;k<4;k++){
                        Vector3 fl=p+V(.13f*M.Cos(4*k),h*(.81f+.26f*M.Sin(k)),.18f*M.Sin(4*k));
                        plant.Rod(p,fl,.006f,.003f,0x526029,4);
                        for(int t=0;t<6;t++)
                            plant.Leaf(fl,fl+V(M.Cos(t*1.047f)*.055f,.024f,M.Sin(t*1.047f)*.055f),.019f,C(k==0?0xffc03d:0xffefc4));
                    }
                }
                if(plant.pts.Count>47000){
                    plant.Place(parent,"Fern "+map+"."+group++,Vector3.zero,"herb");plant=new Craft();
                }
            }
        }
        if(plant.pts.Count>0)plant.Place(parent,"Fern "+map+"."+group,Vector3.zero,"herb");
    }
    public static void Guard(Transform bow){
        for(int i=16;i<=20;i++)bow.Find(i.ToString()).gameObject.SetActive(false);
        var b=new Craft();
        Vector3 origin=V(-.028f,-.039f,-.041f);
        Vector3 axis=V(-.196f,-.177f,-.405f).normalized;
        Vector3 up=Vector3.ProjectOnPlane(Vector3.back,axis).normalized;
        Vector3 side=Vector3.Cross(axis,up);
        b.Rings(origin,axis,up,0x454637,28,V(0,.036f,.041f),V(.061f,.044f,.043f),V(.14f,.055f,.06f),V(.248f,.079f,.083f),
            V(.277f,.087f,.086f),V(.289f,.081f,.084f),V(.319f,.094f,.09f),V(.345f,.081f,.085f),V(.401f,.097f,.094f),V(.51f,.092f,.09f));
        b.Rings(origin,axis,up,0x4f3425,28,V(.032f,.048f,.046f),V(.048f,.053f,.052f),V(.082f,.052f,.052f),V(.19f,.075f,.077f),V(.235f,.081f,.084f));
        for(int i=0;i<3;i++){
            float u=i==0?.052f:i==1?.154f:.222f,r=i==0?.055f:i==1?.073f:.086f;
            b.Rod(origin+axis*(u-.012f),origin+axis*(u+.013f),r,r+.002f,0x331e19,30);
            b.Rod(origin+axis*(u-.008f),origin+axis*(u-.005f),r+.0015f,r+.002f,0x94693e,30);
            b.Rod(origin+axis*(u+.005f),origin+axis*(u+.008f),r+.002f,r+.003f,0xd9a55e,30);
            for(int j=-3;j<=3;j++){
                float a=j*.38f;
                Vector3 pos=origin+axis*u+(up*M.Cos(a)+side*M.Sin(a))*(r+.001f);
                b.Oval(pos.x,pos.y,pos.z,.0034f,.0034f,.0034f,0xe0af69,9);
            }
        }
        for(int i=0;i<5;i++){
            float t=.077f+.012f*i,r=.053f+i*.0025f;
            for(int k=-1;k<=1;k+=2)
                b.Rod(origin+axis*t+up*r+side*.013f*k,origin+axis*(t+.012f)+up*(r+.0025f)-side*.013f*k,.0018f,.0018f,0xe4bb83,6);
        }
        b.Place(bow,"Stitched leather",Vector3.zero,"glove");
    }
    public const float Length=.716f;
    public static Transform Arrow(Transform parent){
        var a=new Craft();
        a.Rod(V(0,0,0),V(0,0,.654f),.0033f,.0028f,0xbc7942);
        for(int i=0;i<5;i++)a.Rod(V(0,0,.612f+.006f*i),V(0,0,.615f+.006f*i),.0038f,.0038f,0xffcd7b);
        a.Rod(V(0,0,.644f),V(0,0,.663f),.005f,.004f,0x493027);
        // Last ring collapses to the one real point tracked by the camera test.
        a.Rings(Vector3.zero,Vector3.forward,Vector3.right,0xffdfaa,4,V(.65f,.004f,.002f),V(.647f,.013f,.004f),V(.666f,.009f,.003f),V(Length,0,0));
        return a.Place(parent,"Broadhead",Vector3.zero,"bronze");
    }
    public static Transform Ranger(Transform parent,Transform[] limb,out Transform head){
        const int coat=0x335554,welt=0x142e34,hide=0x633824,edge=0xba7441,boot=0x342327,
            brass=0xe4ae60,cloth=0xa94722,wool=0x36373b,skin=0xbc7950,hair=0x382321;
        var body=new Craft();
        body.Profile(coat,V(.795f,.22f,.172f),V(.91f,.195f,.148f),V(1.04f,.166f,.12f),V(1.31f,.215f,.144f),V(1.414f,.235f,.118f),V(1.49f,.119f,.104f));
        body.Profile(welt,V(.79f,.226f,.176f),V(.814f,.222f,.177f));
        body.Profile(0x526e63,V(1.29f,.244f,.168f),V(1.403f,.278f,.164f),V(1.493f,.172f,.123f));
        body.Profile(hide,V(.975f,.189f,.144f),V(1.058f,.185f,.136f));
        body.Oval(0,1.012f,.14f,.057f,.043f,.012f,brass);
        body.Oval(0,1.012f,.15f,.037f,.026f,.009f,boot);
        body.Rod(V(-.185f,1.43f,.106f),V(.135f,1.025f,.128f),.033f,.026f,hide);
        body.Rod(V(-.175f,1.43f,.136f),V(.15f,1.026f,.152f),.004f,.004f,edge);
        body.Oval(-.111f,1.332f,.162f,.026f,.028f,.012f,brass);
        body.Oval(-.17f,.965f,.107f,.077f,.083f,.054f,hide);
        body.Oval(-.17f,.99f,.145f,.068f,.038f,.022f,edge);
        body.Oval(-.17f,.976f,.168f,.011f,.011f,.006f,brass);
        body.Oval(0,1.48f,0,.159f,.086f,.155f,cloth);
        body.Oval(0,1.526f,0,.14f,.048f,.143f,0xd06a30);
        body.Rod(V(.111f,1.47f,.081f),V(.174f,1.21f,.122f),.041f,.013f,cloth);
        body.Oval(0,1.21f,-.181f,.186f,.233f,.131f,hide);
        body.Oval(0,1.292f,-.231f,.178f,.102f,.095f,edge);
        body.Rod(V(-.182f,1.439f,-.195f),V(.182f,1.439f,-.195f),.073f,.073f,0x939478,16);
        for(int k=-1;k<=1;k+=2){
            body.Rod(V(k*.1f,1.439f,-.195f),V(k*.124f,1.439f,-.195f),.076f,.076f,boot);
            body.Rod(V(k*.11f,1.334f,-.292f),V(k*.11f,1.082f,-.27f),.016f,.013f,boot);
        }
        body.Rod(V(-.025f,1.034f,-.292f),V(.24f,1.538f,-.284f),.057f,.082f,boot);
        for(int i=0;i<6;i++){
            Vector3 a=V(.2f+.018f*i,1.49f,-.273f+.025f*(i%2));
            Vector3 d=V(.065f+.019f*i,.201f+.027f*M.Sin(i*7),0);
            body.Rod(a,a+d,.005f,.005f,brass,6);
            body.Rod(a+d*.63f,a+d,.015f,.004f,i%2==0?cloth:0xcfbfa1,5);
        }
        Transform torso=body.Place(parent,"Tracker",Vector3.zero);
        var face=new Craft();
        face.Oval(0,.089f,0,.127f,.164f,.127f,hair);
        face.Oval(0,.077f,.043f,.113f,.138f,.105f,skin);
        face.Oval(0,.03f,.079f,.114f,.104f,.086f,hair);
        face.Oval(0,.102f,.126f,.091f,.046f,.026f,skin);
        face.Oval(0,.079f,.155f,.022f,.031f,.022f,skin);
        for(int k=-1;k<=1;k+=2){
            face.Oval(k*.047f,.106f,.15f,.011f,.01f,.006f,0x261a18);
            face.Rod(V(k*.019f,.118f,.154f),V(k*.083f,.135f,.123f),.009f,.007f,hair);
            face.Oval(k*.111f,.076f,.04f,.021f,.036f,.021f,skin);
            face.Rod(V(k*.109f,.132f,.081f),V(k*.09f,.012f,.119f),.018f,.023f,hair);
        }
        face.Profile(0x795238,V(.171f,.24f,.243f),V(.186f,.249f,.246f),V(.201f,.147f,.158f),V(.296f,.123f,.128f),V(.31f,.092f,.119f));
        face.Profile(boot,V(.195f,.153f,.163f),V(.237f,.145f,.153f));
        face.Oval(.099f,.216f,.111f,.032f,.022f,.013f,brass);
        face.Rod(V(.136f,.211f,-.022f),V(.211f,.377f,-.101f),.026f,.001f,0xb85327);
        head=face.Place(torso,"Tracker hat",V(0,1.51f,0));
        for(int i=0;i<2;i++){
            int k=i*2-1;
            var thigh=new Craft();
            thigh.Profile(wool,V(-.46f,.071f,.071f),V(-.34f,.087f,.084f),V(-.12f,.104f,.117f),V(.059f,.095f,.108f));
            limb[i]=thigh.Place(torso,"Breeches",V(.109f*k,.915f,0));
            var shin=new Craft();
            shin.Oval(0,0,.019f,.076f,.081f,.08f,wool);
            shin.Profile(boot,V(-.383f,.071f,.083f),V(-.299f,.062f,.065f),V(-.116f,.085f,.091f),V(-.051f,.078f,.08f));
            shin.Profile(hide,V(-.114f,.09f,.094f),V(-.062f,.088f,.089f));
            shin.Oval(0,-.405f,.041f,.082f,.068f,.15f,boot);
            shin.Oval(0,-.446f,.041f,.085f,.025f,.151f,0x211c1e);
            limb[i+2]=shin.Place(limb[i],"Gaiters",V(0,-.446f,0));
            var sleeve=new Craft();
            sleeve.Oval(0,0,0,.085f,.087f,.096f,coat);
            sleeve.Profile(coat,V(-.321f,.059f,.065f),V(-.251f,.076f,.072f),V(0,.085f,.092f));
            sleeve.Profile(welt,V(-.162f,.086f,.088f),V(-.129f,.09f,.09f));
            limb[i+4]=sleeve.Place(torso,"Sleeve",V(k*.226f,1.355f,0));
            var arm=new Craft();
            arm.Oval(0,0,0,.066f,.076f,.073f,coat);
            arm.Profile(hide,V(-.262f,.05f,.051f),V(-.04f,.071f,.074f));
            arm.Profile(edge,V(-.25f,.056f,.056f),V(-.227f,.058f,.058f));
            arm.Oval(0,-.299f,.01f,.056f,.079f,.061f,boot);
            if(i==0){
                Vector3 prev=V(-.15f,-.83f,-.095f);
                for(int j=1;j<=18;j++){
                    float t=j/9f-1;
                    Vector3 q=V(.15f*t,-.3f+.53f*t,.058f-.153f*t*t);
                    arm.Rod(prev,q,.014f,.012f,j%4==0?brass:edge);prev=q;
                }
                arm.Rod(V(-.15f,-.83f,-.095f),prev,.002f,.002f,0xf9e7b5,4);
            }
            limb[i+6]=arm.Place(limb[i+4],"Bracer"+i,V(0,-.305f,0));
        }
        return torso;
    }
}
}
