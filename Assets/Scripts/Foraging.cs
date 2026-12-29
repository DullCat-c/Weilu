using System;
using System.IO;
using UnityEngine;
using M=UnityEngine.Mathf;

namespace Wildveil {
public sealed partial class WildGame {
    // The origin of a step or bite stays put. Only a jet follows its moving source.
    sealed class FieldVoice {
        public AudioSource speaker;
        public AudioLowPassFilter filter;
        public Vector2 origin;
        public bool self,foot;
        public int follow;
        public float until,range,gain,pan;
    }
    readonly FieldVoice[] fieldVoices=new FieldVoice[22];
    readonly AudioClip[] steps=new AudioClip[24];
    AudioClip biteClip,boostClip,stomachClip;

    static float[] ReadWave(string name,int rate){
        var data=File.ReadAllBytes(Art.PathOf("Host/web/"+name+".wav"));
        if(data.Length<=44||BitConverter.ToInt32(data,40)!=data.Length-44||
           BitConverter.ToInt16(data,20)!=1||BitConverter.ToInt16(data,22)!=1||
           BitConverter.ToInt16(data,34)!=16||BitConverter.ToInt32(data,24)!=rate)
            throw new InvalidDataException("Expected mono PCM16 "+name);
        var wave=new float[(data.Length-44)/2];
        for(int i=0;i<wave.Length;i++)wave[i]=BitConverter.ToInt16(data,44+i*2)/32768f;
        return wave;
    }
    static AudioClip Portion(string name,float[] pcm,int offset,int samples,int rate){
        var part=new float[samples];Array.Copy(pcm,offset,part,0,samples);
        var clip=AudioClip.Create(name,samples,1,rate,false);
        clip.SetData(part,0);return clip;
    }
    void InitFieldSounds(){
        var growl=ReadWave("stomach",24000);
        stomachClip=Portion("Stomach",growl,0,growl.Length,24000);
        var fruit=ReadWave("bite",44100);
        biteClip=Portion("Berry bite",fruit,0,fruit.Length,44100);
        // Same bank as the browser client: 8 half-second steps per map, then the jet.
        var trail=ReadWave("trail",24000);
        for(int i=0;i<steps.Length;i++)steps[i]=Portion("Boot "+i,trail,12000*i,12000,24000);
        boostClip=Portion("Jet",trail,12000*steps.Length,24000,24000);
        for(int i=0;i<fieldVoices.Length;i++){
            var node=new GameObject("Field sound");
            node.transform.SetParent(transform,false);
            var speaker=node.AddComponent<AudioSource>();
            speaker.playOnAwake=false;speaker.spatialBlend=0;speaker.priority=48;
            var filter=node.AddComponent<AudioLowPassFilter>();
            filter.lowpassResonanceQ=1;
            fieldVoices[i]=new FieldVoice{speaker=speaker,filter=filter};
        }
    }
    void HearField(Message m){
        if(quiet||frame.actors[frame.me].kind=="out")return;
        bool bite=m.t=="bite",jet=m.sound=="jet",foot=m.sound=="step";
        if(!bite&&!jet&&!foot&&m.sound!="stomach")return;
        if(bite&&m.self)foreach(var v in fieldVoices)
            if(v.self&&v.speaker.clip==stomachClip){v.speaker.Stop();v.until=0;}
        if(foot&&(m.slot<0||m.slot>=steps.Length))return;
        if(jet&&(m.unit<0||m.unit>=frame.actors.Length))return;
        var origin=new Vector2(m.x,m.z);
        float range=bite?30:m.range;
        if(range<=2||(!jet&&!m.self&&(origin-local).sqrMagnitude>=range*range))return;
        var b=fieldVoices[0];
        foreach(var v in fieldVoices)if(v.until<b.until)b=v;
        b.origin=origin;b.self=m.self;b.foot=foot;b.range=range;
        b.follow=jet&&!m.self?m.unit:-1;
        b.pan=foot&&m.self?(m.slot%2==0?-.075f:.075f):0;
        float pitch=1;
        if(foot){
            float load=m.landed?1:m.run?.89f:range<15?.39f:.68f;
            b.gain=load*(m.self?.64f:1)*UnityEngine.Random.Range(.93f,1f);
            pitch=m.landed?.86f:m.run?1.09f:.985f;
        }else b.gain=jet?(m.self?.48f:.67f):(m.self?.76f:.96f);
        var a=b.speaker;
        a.clip=foot?steps[m.slot]:jet?boostClip:bite?biteClip:stomachClip;
        a.pitch=pitch*UnityEngine.Random.Range(.95f,1.045f);
        b.until=now+a.clip.length/a.pitch+.08f;
        MixField(b);a.Play();
        if(lanTest&&a.clip==stomachClip&&m.self&&a.isPlaying)growls++;
        if(biteTest&&bite)ObserveBite(b);
        if(trailTest)ObserveTrail(m,b);
    }
    void MixField(FieldVoice v){
        Vector2 offset=v.self?Vector2.zero:v.origin-local;
        float d=offset.magnitude;
        float side=(offset.x*M.Cos(yaw)+offset.y*M.Sin(yaw))/M.Max(d,1);
        float behind=M.Max(0,offset.y*M.Cos(yaw)-offset.x*M.Sin(yaw))/M.Max(d,1);
        float near=1-M.Clamp01((d-2)/(v.range-2));
        v.speaker.panStereo=M.Clamp(side*.9f+v.pan,-.9f,.9f);
        v.speaker.volume=v.gain*near*near*(1-.16f*behind)*(paused?.26f:1);
        v.filter.cutoffFrequency=1250+14900*near*near*(1-.57f*behind);
    }
    void UpdateFieldSounds(){
        foreach(var v in fieldVoices){
            if(v.until<=0)continue;
            if(quiet||page!="game"||!live||(!v.foot&&frame.phase!="day")||now>=v.until){
                v.speaker.Stop();v.until=0;continue;
            }
            if(v.follow>=0&&v.follow<frame.actors.Length){
                var a=frame.actors[v.follow];
                v.origin=Vector2.Lerp(v.origin,new Vector2(a.x,a.z),1-M.Exp(-Time.unscaledDeltaTime*31));
            }
            MixField(v);
        }
    }
    void StopFieldSounds(){
        foreach(var v in fieldVoices)if(v!=null){v.speaker.Stop();v.until=0;}
    }
}
}
