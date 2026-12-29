using UnityEngine;
using M=UnityEngine.Mathf;
namespace Wildveil {
public sealed partial class WildGame {
    Material grade;
    AudioSource birds,crickets,wind;
    AudioClip cry,beat;
    bool roaring,dashing;
    float nextBeat,echoBeat=-1,lastBeat=-10;
    static AudioClip HollowWind(){
        const int rate=22050;
        var a=new float[rate*16*2];
        var random=new System.Random(6712);
        float hiss=0,low=0;
        for(int i=0;i<a.Length/2;i++){
            float t=i/(float)rate;
            float x=(float)random.NextDouble()*2-1;
            hiss+=.093f*(x-hiss);low+=.019f*(x-low);
            float w=t*M.PI*2;
            float breath=.5f-.5f*M.Cos(w*3/16);
            float veil=(hiss-low)*breath*.26f+low*.91f+.106f*M.Sin(w*46)+.065f*M.Sin(w*46.375f);
            float cry=.11f*M.Pow(M.Sin(w/16),8)*M.Sin(93*w+3*M.Sin(w*1.5f)+7*M.Cos(w*.5f));
            a[2*i]=veil+cry;
            a[2*i+1]=veil+.79f*cry+.034f*M.Sin(w*69.5f);
        }
        var clip=AudioClip.Create("Boughs",a.Length/2,2,rate,false);clip.SetData(a,0);return clip;
    }
    void StartSoundscape(){
        grade=new Material(Resources.Load<Shader>("Twilight"));
        AudioSource Loop(string name){
            var a=gameObject.AddComponent<AudioSource>();a.playOnAwake=false;
            a.clip=Resources.Load<AudioClip>(name);a.volume=0;a.loop=true;a.Play();
            Debug.LogFormat("WildRun audio {0} length={1:F1}s channels={2}",name,a.clip.length,a.clip.channels);
            return a;
        }
        birds=Loop("Birds");crickets=Loop("Crickets");
        wind=gameObject.AddComponent<AudioSource>();wind.playOnAwake=false;
        wind.loop=true;wind.volume=0;wind.clip=HollowWind();wind.Play();
        cry=NightCall();beat=Tone(65,.44f,.16f,-.64f);
    }
    static AudioClip NightCall(){
        const int rate=32000;float len=3.26f;
        float[] samples=new float[(int)(rate*len)];float air=0,phase=0;
        var rng=new System.Random(71);
        for(int i=0;i<samples.Length;i++){
            float t=i/(float)rate,u=t/len;
            air=M.Lerp(air,(float)rng.NextDouble()*2-1,.14f);
            float pitch=58+21*M.Sin(u*4.4f)+3*M.Sin(t*26);
            phase+=2*M.PI*pitch/rate;
            var envelope=M.Min(1,t*19)*M.Min(1,(1-u)*6.2f);
            float v=(.24f*M.Sin(phase)+.15f*M.Sin(phase*2.011f)+.12f*M.Sin(phase*4.47f+.7f*air)+.53f*air)*(.8f+.19f*M.Sin(t*19))*(1-u);
            samples[i]=v*envelope;
        }
        var clip=AudioClip.Create("Call",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
    }
    void Soundscape(float dt){
        bool play=live&&world!=null&&page=="game";
        float night=play?world.Night:0;
        float mix=play&&!quiet?(paused?.26f:1):0;
        birds.volume=M.MoveTowards(birds.volume,mix*(1-night)*.55f,dt);
        crickets.volume=M.MoveTowards(crickets.volume,mix*night*.49f,dt);
        bool after=play&&frame.phase=="night";
        if(after&&!roaring){Play(cry,.88f);nextBeat=now+1.12f;}
        float near=0;
        if(after){
            foreach(var body in frame.actors){
                if(body.kind!=(seer?"spirit":"seer"))continue;
                float d=Vector2.Distance(local,new Vector2(body.x,body.z));
                near=M.Max(near,M.Clamp01(1-(d-2.6f)/14));
            }
            if(now>nextBeat){
                Play(beat,.27f+.21f*near);lastBeat=now;nextBeat=now+M.Lerp(1.19f,.624f,near);
                echoBeat=now+.151f;
            }
            if(echoBeat>0&&now>=echoBeat){Play(beat,.18f+.11f*near);echoBeat=-1;}
        }else echoBeat=-1;
        wind.volume=M.MoveTowards(wind.volume,mix*night*(.43f+near*.29f),dt);
        bool jetting=play&&frame.phase=="day"&&frame.actors[frame.me].speed>10;
        roaring=after;dashing=jetting;
    }
    void OnRenderImage(RenderTexture src,RenderTexture dst){
        if(world==null||page!="game"||!grade){Graphics.Blit(src,dst);return;}
        float shock=frame!=null&&frame.phase=="night"?M.Clamp01((frame.time-33.05f)/1.91f):0;
        var sun=cam.WorldToViewportPoint(cam.transform.position+new Vector3(-67,59,80));
        grade.SetVector("_Sun",new Vector4(sun.x,sun.y,M.Clamp01(sun.z*.017f),0));
        grade.SetFloat("_Wound",seer&&frame!=null&&frame.health==0?M.Clamp01(1.24f-(now-finishedAt)*.71f):0);
        grade.SetVector("_State",new Vector4(world.Night,shock,dashing?1:0,M.Max(0,1-M.Abs(now-lastBeat-.045f)*6)));
        if(fast){grade.SetTexture("_Bloom",Texture2D.blackTexture);Graphics.Blit(src,dst,grade,2);return;}
        int w=M.Max(1,src.width/4),h=M.Max(1,src.height/4);
        var a=RenderTexture.GetTemporary(w,h,0);var b=RenderTexture.GetTemporary(w,h,0);
        a.filterMode=b.filterMode=FilterMode.Bilinear;
        Graphics.Blit(src,a,grade,0);
        grade.SetVector("_Axis",new Vector4(1.45f/w,0,0,0));Graphics.Blit(a,b,grade,1);
        grade.SetVector("_Axis",new Vector4(0,1.45f/h,0,0));Graphics.Blit(b,a,grade,1);
        grade.SetTexture("_Bloom",a);Graphics.Blit(src,dst,grade,2);
        RenderTexture.ReleaseTemporary(a);RenderTexture.ReleaseTemporary(b);
    }
}
}
