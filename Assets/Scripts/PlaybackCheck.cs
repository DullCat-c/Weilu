using System;
using UnityEngine;
using System.IO;
using System.Collections;
namespace Wildveil {
public sealed partial class WildGame {
    // Optional rendered smoke test. Does not join or listen on a LAN interface.
    bool check,browseTest;
    void CheckBrowser(){
        if(now>timeout||page=="home"){Debug.LogError("WildRun discovery timeout "+notice);Application.Quit(2);return;}
        if(capturing)return;
        if(page=="solo"){
            if(!photos.Contains("solo"))SaveFrame("solo");
            else page="join";
        }else if(page=="join"){
            var q=found.Find(v=>v.ip=="127.0.0.1"&&v.name=="松谷营地"&&v.port==18789);
            if(q==null)return;
            if(!photos.Contains("rooms"))SaveFrame("rooms");
            else JoinFound(q);
        }else if(page=="lobby"){
            if(!photos.Contains("lobby"))SaveFrame("lobby");
            else {
                bool ok=room.people.Length==2&&!host&&rules.map==2;
                Debug.Log("WildRun discovery, selection and join passed="+ok);
                browseTest=false;Application.Quit(ok?0:3);
            }
        }
    }
    float timeout;
    int samples;
    float sum,squared,slow;
    partial void StartProbe(){
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-wildCheck");
        if(Array.IndexOf(args,"-wildBrowse")>=0){
            browseTest=true;page="solo";rules.role="deer";rules.decoys=6;timeout=now+18;return;
        }
        lanTest=Array.IndexOf(args,"-wildLan")>=0;
        listenAsHunter=Array.IndexOf(args,"-wildJet")>=0;
        trailTest=listenAsHunter||Array.IndexOf(args,"-wildTrail")>=0;
        nibbleTest=Array.IndexOf(args,"-wildNibble")>=0;
        biteTest=nibbleTest||Array.IndexOf(args,"-wildBite")>=0;
        maulRun=Array.IndexOf(args,"-wildMaul")>=0;
        beaconRun=maulRun||Array.IndexOf(args,"-wildBeacon")>=0;
        if(lanTest||trailTest||biteTest||beaconRun||Array.IndexOf(args,"-wildRound")>=0){RunTest();return;}
        if(i<0)return;
        check=true;timeout=now+45;
        rules.role=i+1<args.Length&&args[i+1]=="seer"?"seer":"deer";
        rules.map=Array.IndexOf(args,"-snow")>=0?1:Array.IndexOf(args,"-autumn")>=0?2:0;
        rules.day=60;
        StartRoom("solo");
    }
    partial void Probe(){
        if(browseTest){CheckBrowser();return;}
        if(rehearsal){TestStep();return;}
        if(!check)return;
        if(now>timeout||page=="home"){Debug.LogError("Wildveil check failed "+notice);Application.Quit(2);check=false;return;}
        if(frame==null||frame.phase!="day")return;
        float dt=Time.unscaledDeltaTime;
        if(frame.time>59)return;
        samples++;sum+=dt;squared+=dt*dt;slow=Mathf.Max(slow,dt);
        if(sum<6)return;
        check=false;StartCoroutine(FinishCheck());
    }
    IEnumerator FinishCheck(){
        yield return new WaitForEndOfFrame();
        var screen=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        screen.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
        string file=Path.Combine(Application.persistentDataPath,"Wildveil-"+rules.map+"-"+rules.role+".png");
        File.WriteAllBytes(file,screen.EncodeToPNG());Destroy(screen);
        float avg=sum/samples,sd=Mathf.Sqrt(Mathf.Max(0,squared/samples-avg*avg));
        Debug.LogFormat("Wildveil check {0} map={1} fps={2:F1} frame_ms={3:F2} sd_ms={4:F2} slowest_ms={5:F2} image={6}",
            SystemInfo.graphicsDeviceName,rules.map,samples/sum,avg*1000,sd*1000,slow*1000,file);
        Application.Quit();
    }
}
}
