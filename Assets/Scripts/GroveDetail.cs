using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using M=UnityEngine.Mathf;
using static Wildveil.Craft;
namespace Wildveil {
sealed class GroveDetail {

    static readonly Dictionary<string,Texture2D> masks=new Dictionary<string,Texture2D>();
    public GroveDetail(Grove grove,int map,Transform forest,Camera cam){
        var plants=Art.Get("Wild/Grove");
        var limits=cam.layerCullDistances;limits[24]=24;limits[25]=20;limits[26]=32;
        cam.layerCullDistances=limits;cam.layerCullSpherical=true;
        for(int i=0;i<plants.Length;i++){

            var p=plants[i];var m=p.mat;
            if(p.label=="Stump")continue;
            if(!masks.TryGetValue(p.label,out var alpha))masks[p.label]=alpha=Art.Image("Wild/"+p.label+"Alpha.jpg");
            m.SetTexture("_Mask",alpha);m.SetFloat("_Masked",1);m.SetFloat("_Cut",.34f);
            m.SetFloat("_Wind",p.label=="Pine"?.033f:.017f);
            m.SetColor("_Tint",p.label=="Pine"?new Color(1.14f,1.24f,1.14f):new Color(1.13f,1.23f,1.02f));
        }
        var rng=new System.Random(map+710);
        float R()=>(float)rng.NextDouble();
        void Put(int i,float x,float z,float size){
            Vector3 center=Grove.At(x,z,map);
            if(i==4)center.y-=.068f;
            var t=plants[i].Show(forest);
            t.position=center;t.localRotation=Quaternion.Euler(0,360*R(),0);
            t.localScale=Vector3.one*size;t.gameObject.layer=i==4?25:i==5?26:24;
        }
        foreach(var o in grove.objects){
            if(R()<.19f)Put(4,o.x+o.r+.355f,o.z,.73f+R()*.6f);
            if(R()<.59f)Put(5,o.x-o.r-.55f,o.z+.64f,.48f+R());
            int count=map==1?1:6;
            for(int j=0;j<count;j++){
                float a=R()*M.PI*2,r=o.r+.33f+R()*2.1f;
                Put(rng.Next(4),o.x+r*M.Cos(a),o.z+r*M.Sin(a),(.9f+.98f*R())*(map==1?.7f:1));
            }
        }
    }
}
sealed class SignalTower {
    readonly Transform turn;
    readonly Material shafts;
    public void Dispose(){Object.Destroy(shafts);}
    public SignalTower(Transform gate){
        var b=new Craft();int brass=0xca8444,dark=0x43232a;
        b.Profile(0xbba479,V(-.49f,1.48f,1.48f),V(.28f,1.39f,1.39f),V(6.96f,.99f,.99f));
        for(int j=0;j<3;j++){
            float h=.61f+j*2.17f,r=1.42f-h*.059f;
            b.Profile(0x913721,V(h,r,r),V(h+.81f,r-.046f,r-.046f));
        }
        b.Profile(dark,V(6.4f,1.11f,1.11f),V(6.8f,1.63f,1.63f),V(6.98f,1.63f,1.63f));
        b.Profile(brass,V(6.94f,1.66f,1.66f),V(7.04f,1.66f,1.66f));
        for(int i=0;i<12;i++){
            float a=i*M.PI/6;var p=V(M.Cos(a),0,M.Sin(a));var q=V(M.Cos(a+M.PI/6),0,M.Sin(a+M.PI/6));
            b.Rod(p*.93f+Vector3.up*7,p*.93f+Vector3.up*8.74f,.057f,.057f,dark);
            b.Rod(p*1.48f+Vector3.up*7,p*1.48f+Vector3.up*7.69f,.036f,.036f,dark);
            b.Rod(p*1.48f+Vector3.up*7.69f,q*1.48f+Vector3.up*7.69f,.041f,.041f,brass);
        }
        b.Profile(0x632a27,V(8.68f,1.27f,1.27f),V(8.84f,1.29f,1.29f),V(9.73f,.08f,.08f));
        b.Rod(Vector3.up*9.65f,Vector3.up*10.24f,.091f,.028f,brass);
        b.Oval(0,10.26f,0,.13f,.13f,.13f,brass);
        b.Place(gate,"Cape light",Vector3.zero,"tower");
        var lamp=new Craft();lamp.Profile(0xffcf64,V(7.05f,.86f,.86f),V(8.63f,.86f,.86f));
        lamp.Place(gate,"Lantern glass",Vector3.zero,"cinder");
        turn=Art.Child(gate,"Fresnel",Vector3.up*7.86f);
        shafts=new Material(Resources.Load<Shader>("Beacon"));
        void Ray(Vector3 end,float start,float finish,float alpha){
            var l=Art.Child(turn,"Fan",Vector3.zero).gameObject.AddComponent<LineRenderer>();
            l.useWorldSpace=false;l.sharedMaterial=shafts;l.positionCount=2;l.SetPosition(0,Vector3.zero);l.SetPosition(1,end);
            l.startWidth=start;l.endWidth=finish;l.startColor=new Color(1,.65f,.18f,alpha);l.endColor=new Color(1,.49f,.12f,0);
        }
        Ray(Vector3.up*55,1.35f,4.8f,1);Ray(Vector3.up*52,5,14,.46f);
        Ray(V(42,2,0),1.2f,10,.8f);Ray(V(-42,2,0),1.2f,10,.8f);
        var ring=Art.Child(gate,"Escape radius",Vector3.up*.16f).gameObject.AddComponent<LineRenderer>();
        ring.sharedMaterial=shafts;ring.loop=true;ring.useWorldSpace=false;ring.positionCount=64;
        ring.startWidth=ring.endWidth=.19f;ring.startColor=ring.endColor=new Color(1,.69f,.24f,.89f);
        for(int k=0;k<64;k++)ring.SetPosition(k,V(M.Sin(k*M.PI/32)*3,0,M.Cos(k*M.PI/32)*3));
    }
    public void Show(){turn.localRotation=Quaternion.Euler(0,Time.time*41,0);}
}
}
