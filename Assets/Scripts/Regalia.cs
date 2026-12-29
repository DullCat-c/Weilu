using UnityEngine;
using static Wildveil.Craft;
using M=UnityEngine.Mathf;
namespace Wildveil {
static class Regalia {
    public static void Add(CharacterRig rig,string kind,int id){
        if(kind=="deer")return;
        var b=new Craft();var head=rig.Bone("Head");
        if(kind=="seer"){
            // Angled leather quiver fixed to the rib cage.
            var back=rig.Bone("Chest");
            var a=V(-.115f,-.355f,-.313f);var z=V(.182f,.194f,-.361f);
            b.Rod(a,z,.072f,.105f,0x402a19,16);
            b.Rod(a,Vector3.Lerp(a,z,.09f),.08f,.084f,0xba8547);
            b.Rod(z,Vector3.Lerp(z,a,.085f),.113f,.112f,0x866944,16);
            b.Rod(z,V(.185f,.203f,-.362f),.106f,.102f,0x2a1913,16);
            for(int j=0;j<7;j++){
                Vector3 q=z+V(.077f*M.Cos(j*3.5f),0,.071f*M.Sin(j*3.5f));
                Vector3 e=q+V(.134f+.04f*M.Sin(j),.222f+.067f*M.Cos(j),-.033f);
                b.Rod(q,e,.008f,.006f,0xa57443,6);
                b.Rod(Vector3.Lerp(q,e,.53f),e,.022f,.009f,j%2==1?0xb34421:0xc4b89c,5);
            }
            b.Place(back,"Fletching",Vector3.zero);
            b=new Craft();
            for(int i=-1;i<=1;i+=2){
                var elbow=V(.36f*i,0,-.06f);var tip=V(.677f*i,0,-.253f);
                b.Rod(Vector3.zero,elbow,.024f,.02f,0x814427);b.Rod(elbow,tip,.021f,.01f,0xbd8650);
                b.Rod(tip,V(.72f*i,0,-.24f),.015f,.007f,0xe3c580);
                b.Rod(elbow,elbow*.85f,.025f,.024f,0xc39855);
            }
            b.Rod(V(-.677f,0,-.253f),V(.677f,0,-.253f),.002f,.002f,0xecc992,4);
            b.Place(rig.Bone("Wrist.L"),"Yew",V(.083f,-.014f,.037f)).localRotation=Quaternion.Euler(35,6,-8);
            return;
        }
        for(int i=-1;i<=1;i+=2){
            b.Oval(.122f*i,.035f,.235f,.009f,.007f,.012f,0xb81d08,12);
            b.Oval(.122f*i,.036f,.237f,.0035f,.011f,.011f,0xf73813,9);
        }
        b.Place(head,"Embers",Vector3.zero,"cinder");
    }
}
}
