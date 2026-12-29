using UnityEngine;
using System.Collections.Generic;
using M=UnityEngine.Mathf;
namespace Wildveil {
public sealed class Animal {
    public readonly Transform root;
    public readonly string kind;
    public readonly int id;
    public Vector3 from,to;
    public float height,clock,look;
    public SkinnedMeshRenderer skin;
    readonly CharacterRig actor;
    bool low;
    float lean,oldHeading,deferred;
    Vector3 networkVelocity;
    float strideTime;
    readonly int map;
    public Animal(string species,int number,int zone,Transform world,Pose p){
        kind=species;id=number;map=zone;
        root=Art.Child(world,kind+id,Vector3.zero);
        actor=new CharacterRig(root,kind,id);
        if(kind=="deer")skin=actor.renderer;
        from=to=root.position=Grove.At(p.x,p.z,map);
        look=oldHeading=p.angle*M.Rad2Deg;root.localRotation=Quaternion.Euler(0,look,0);
        height=p.jump;
    }
    public void Fall(float dt){actor.Fall(dt);}
    public void Receive(Pose p){
        // Carry the measured direction through small variations in packet spacing.
        Vector3 previous=to;
        from=root.position;to=Grove.At(p.x,p.z,map);
        networkVelocity=Vector3.ClampMagnitude((to-previous)*15f,p.speed);
        if((from-to).sqrMagnitude>16){from=to;networkVelocity=Vector3.zero;}
        clock=0;
    }
    public void Animate(Pose p,Vector3 local,bool mine,float dt,float distance,float frameAge,float phaseAge){
        clock+=dt;
        Vector3 pos=mine?local:Vector3.Lerp(from,to,clock*15)+networkVelocity*M.Clamp(clock-1f/15,0,.045f);
        pos.y=Grove.H(pos.x,-pos.z,map);
        Vector3 diff=pos-root.position;root.position=pos;
        height=M.Lerp(height,p.jump,1-M.Exp(-dt*28));
        float heading=p.angle*M.Rad2Deg;
        float rate=1-M.Exp(-dt*15);
        look=M.LerpAngle(look,heading,rate);
        float change=M.DeltaAngle(oldHeading,look);
        oldHeading=look;
        lean=M.Lerp(lean,M.Clamp(-change/M.Max(.005f,dt)*.035f,-11,11),rate*.48f);
        root.localRotation=Quaternion.Euler(0,look,0);
        low=!mine&&distance>(low?10:13);
        strideTime+=M.Min(new Vector2(diff.x,diff.z).magnitude,dt*17);
        deferred+=dt;
        if(distance>25&&!mine&&deferred<.05f)return;
        float slope=M.Atan(Floor(0,.5f)-Floor(0,-.5f))*M.Rad2Deg;
        actor.Animate(deferred,strideTime,p.speed,height,p.eat,lean,slope,M.Max(0,p.swing-frameAge),phaseAge,low,map);
        deferred=strideTime=0;
    }
    float Floor(float x,float z){
        Vector3 q=root.TransformPoint(new Vector3(x,0,z));
        return Grove.H(q.x,-q.z,map)-q.y;
    }
}
}
