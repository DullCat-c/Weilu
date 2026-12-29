using UnityEngine;
using M=UnityEngine.Mathf;
namespace Wildveil {
public sealed partial class WildGame {
    // -wildBite runs the stock room and input protocol. Only the berry voice is
    // left in the audio mix to measure its output on each stereo channel.
    bool biteTest,nibbleTest,testEatPressed,peerPressed,sentTap;
    float stoppedAt,lowestHead=10,ownPeakBite;
    int fullBelly;
    void NibbleTest(ref float z,ref bool run){
        testEatPressed=false;
        if(ended)return;
        sound.mute=birds.mute=wind.mute=crickets.mute=true;
        if(audioWindow==null)audioWindow=new float[1024];
        Point bush=world.grove.fruit[30];
        var goal=new Vector2(bush.x,bush.z);
        float dist=Vector2.Distance(local,goal);
        if(stoppedAt==0&&dist>1.37f){
            yaw=Seek(local,goal);z=1;run=dist>2.9f;return;
        }
        if(stoppedAt==0){stoppedAt=now;yaw+=M.PI*.46f;pitch=-.18f;}
        if(now-stoppedAt<.72f){
            if(now-stoppedAt>.45f)SaveFrame("beforeMeal");
            return;
        }
        if(!sentTap){testEatPressed=sentTap=true;return;}
        if(biteAt==0)return;
        float t=now-biteAt;
        fullBelly=M.Max(fullBelly,(int)frame.stats[0]);
        float head=world.herd[frame.me].root.Find("Head").localPosition.y;
        lowestHead=M.Min(lowestHead,head);
        ownPeakBite=M.Max(ownPeakBite,ChannelPeak(0),ChannelPeak(1));
        if(t>.76f)SaveFrame("chewing");
        if(t<2.4f)return;
        bool ok=biteOK&&receivedBites==1&&peerBites==1&&fullBelly>=99&&frame.fruit[30]=='0'&&ownPeakBite>.02f&&lowestHead<.91f&&head>1.42f;
        Debug.LogFormat("WildRun single tap consumed={0} full={1} headLow={2:F2} headRest={3:F2} soundPeak={4:F4} peer={5} passed={6}",receivedBites,fullBelly,lowestHead,head,ownPeakBite,peerBites,ok);
        ended=true;Application.Quit(ok?0:9);
    }
    int receivedBites,peerBites,peerMeals;
    float biteAt,nearPeak;
    bool biteOK=true;
    float[] audioWindow;
    readonly float[] peaks=new float[4];
    void ObserveBite(FieldVoice v){
        receivedBites++;
        float dist=Vector2.Distance(local,v.origin);
        Debug.LogFormat("WildRun bite #{0} distance={1:F2} volume={2:F3} pan={3:F2} cutoff={4:F0}Hz",receivedBites,dist,v.speaker.volume,v.speaker.panStereo,v.filter.cutoffFrequency);
        biteOK&=nibbleTest?v.self:!v.self&&((receivedBites==1&&dist<8)||(receivedBites==2&&dist>13));
        biteAt=now;System.Array.Clear(peaks,0,peaks.Length);
    }
    void ForageTest(Vector2 peerPos,float towards){
        if(ended)return;
        sound.mute=birds.mute=wind.mute=crickets.mute=true;
        if(audioWindow==null)audioWindow=new float[1024];
        if(frame.time<59.9f)SaveFrame("forage");
        bool listening=biteAt>0;
        int n=listening?receivedBites-1:receivedBites;
        // Two reference bushes in the first map, 6 and 16.5 metres from spawn.
        int k=n==0?30:24;
        Point fruit=world.grove.fruit[k];
        var dest=new Vector2(fruit.x,fruit.z);
        float dist=Vector2.Distance(dest,peerPos);
        bool eat=dist<1.25f||listening;
        float t=now-biteAt;
        bool turned=listening&&t>=.89f;
        yaw=towards+(eat?(turned?1:-1)*M.PI*.5f:0);
        pitch=-.09f;
        if(now>=nextPeer){
            nextPeer=now+.042f;
            bool tap=eat&&!peerPressed;
            peerPressed=eat;
            peer.Send(JsonUtility.ToJson(new Command{t="input",z=eat?0:1,yaw=Seek(peerPos,dest),run=dist>2.1f,eat=tap}));
        }
        if(!listening)return;
        lowestHead=M.Min(lowestHead,world.herd[peerId].root.Find("Head").localPosition.y);
        if(t<.86f||t>1.03f){
            for(int channel=0;channel<2;channel++){
                int index=(t<.86f?0:2)+channel;
                AudioListener.GetOutputData(audioWindow,channel);
                foreach(float a in audioWindow)peaks[index]=M.Max(peaks[index],M.Abs(a));
            }
        }
        if(t<2.3f)return;
        Debug.LogFormat("WildRun bite output initial L={0:F4} R={1:F4} after turn L={2:F4} R={3:F4}",peaks[0],peaks[1],peaks[2],peaks[3]);
        Debug.LogFormat("WildRun remote single tap headLow={0:F2}",lowestHead);
        biteOK&=lowestHead<.91f;lowestHead=10;
        biteOK&=frame.fruit[k]=='0'&&peaks[1]>peaks[0]*1.5f&&peaks[2]>peaks[3]*1.5f;
        biteAt=0;
        if(n==0){nearPeak=peaks[1];return;}
        biteOK&=nearPeak>1.5f*peaks[1]&&peerBites==2&&peerMeals==2&&receivedBites==2;
        Debug.LogFormat("WildRun bite passed={0} hunter={1} deer={2} consumed={3}",biteOK,receivedBites,peerBites,peerMeals);
        Report();ended=true;Application.Quit(biteOK?0:7);
    }
}
}
