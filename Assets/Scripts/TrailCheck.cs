using UnityEngine;
using M=UnityEngine.Mathf;
namespace Wildveil {
public sealed partial class WildGame {
    // Two real seats, with non-test ambience muted for stereo output measurements.
    bool trailTest,listenAsHunter;
    float closeAt,jetAt;
    int stepsHeard,jetsHeard,peerJets;
    float ownPeak,remoteLeft,remoteRight,closeLeft,closeRight,boostPeak;
    void ObserveTrail(Message m,FieldVoice v){
        if(m.sound=="jet"){
            jetsHeard++;jetAt=now;
            Debug.LogFormat("WildRun jet self={0} distance={1:F2} pan={2:F2} gain={3:F3}",m.self,Vector2.Distance(local,v.origin),v.speaker.panStereo,v.speaker.volume);
        }
        if(m.sound=="step"&&m.self==seer){
            stepsHeard++;
            Debug.LogFormat("WildRun boot {0} distance={1:F2} pan={2:F2} gain={3:F3} cutoff={4:F0}",m.slot,Vector2.Distance(local,v.origin),v.speaker.panStereo,v.speaker.volume,v.filter.cutoffFrequency);
        }
    }
    float ChannelPeak(int channel){
        AudioListener.GetOutputData(audioWindow,channel);
        float peak=0;
        foreach(float a in audioWindow)peak=M.Max(peak,M.Abs(a));
        return peak;
    }
    void TrailStep(Vector2 other,float towards,float d,ref bool call,ref float z){
        if(ended)return;
        sound.mute=birds.mute=crickets.mute=wind.mute=true;
        if(audioWindow==null)audioWindow=new float[1024];
        float radius=seer?6:2.4f;
        if(d<radius&&closeAt==0)closeAt=now;
        if(jetAt==0)yaw=seer?towards-.78f:towards+(d<9?1:-1)*M.PI*.5f;
        if(seer&&frame.time>58.84f){z=1;yaw=towards;}
        bool ignite=closeAt>0&&now>closeAt+.95f&&jetAt==0;
        if(now>=nextPeer){
            nextPeer=now+.04f;
            float angle=Seek(other,local);
            if(seer&&closeAt>0)angle=towards+M.PI-.49f;
            peer.Send(JsonUtility.ToJson(new Command{t="input",z=closeAt>0||(seer&&frame.time>58.5f)?0:1,yaw=angle,call=seer&&ignite}));
        }
        if(!seer&&ignite)call=true;
        float l=ChannelPeak(0),r=ChannelPeak(1);
        if(seer&&closeAt==0)ownPeak=M.Max(ownPeak,M.Max(l,r));
        if(jetAt>0){
            boostPeak=M.Max(boostPeak,M.Max(l,r));
            if(now-jetAt<1.3f)return;
            bool ok=jetsHeard==1&&peerJets==1&&boostPeak>.01f;
            if(seer){
                Debug.LogFormat("WildRun local hunter steps={0} peak={1:F4}",stepsHeard,ownPeak);
                ok&=stepsHeard>=2&&ownPeak>.01f;
            }else ok&=stepsHeard>=3&&remoteRight>remoteLeft*1.5f&&closeLeft>closeRight*1.5f&&closeLeft>remoteRight*1.25f;
            Debug.LogFormat("WildRun trail role={0} footsteps={1} far L/R={2:F4}/{3:F4} near L/R={4:F4}/{5:F4} jet={6:F4} peerJets={7} passed={8}",seer?"hunter":"deer",stepsHeard,remoteLeft,remoteRight,closeLeft,closeRight,boostPeak,peerJets,ok);
            Report();ended=true;Application.Quit(ok?0:8);
        }else if(!seer&&d>9.45f){
            remoteLeft=M.Max(remoteLeft,l);remoteRight=M.Max(remoteRight,r);
        }else if(!seer&&d<6){
            closeLeft=M.Max(closeLeft,l);closeRight=M.Max(closeRight,r);
        }
    }
}
}
