Shader "Weilu/Pelage" {
 Properties {
    _Tint("Colour",Color)=(1,1,1,1)
    _Pelt("Guard hair",2D)="white"{}
    _Rawhide("Leather",2D)="white"{}
    _Grain("Grain",2D)="white"{}
    _Scour("Surface variation",2D)="white"{}
    _Prey("Stag",Float)=0
 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma surface surf BlinnPhong vertex:vert finalcolor:finish nofog addshadow fullforwardshadows noforwardadd nolightmap
 #include "UnityCG.cginc"
 sampler2D _Pelt,_Rawhide,_Grain,_Scour;
 float4 _Tint,_Veil;
 float _Prey,_Evening,_Follow;
 float3 _Firelight;
 struct Input { float4 rest;float4 color:COLOR;float3 viewDir;float3 worldPos;float4 screenPos; };
 void vert(inout appdata_full v,out Input o){
    UNITY_INITIALIZE_OUTPUT(Input,o);
    o.rest=float4(v.texcoord1.x,v.texcoord.y,v.texcoord.x,v.texcoord1.y);
    o.color=v.color;
 }
 void finish(Input i,SurfaceOutput o,inout fixed4 c){
    half dist=length(i.worldPos-_WorldSpaceCameraPos);
    half veil=1-exp2(-max(0,dist-3)*lerp(.020,.029,_Evening));
    c.rgb=lerp(c.rgb/(1+.63*max(0,max(max(c.r,c.g),c.b)-.74)),_Veil.rgb,veil);
 }
 void surf(Input i,inout SurfaceOutput o){
    float3 rel=i.worldPos-_WorldSpaceCameraPos;
    float d=length(rel);
    float noise=frac(dot(floor(i.screenPos.xy/i.screenPos.w*_ScreenParams.xy),float2(.75487766,.56984029)));
    if(_Prey>=0)clip(smoothstep(.28,1.04,d)-noise);
    if(_Prey>.5&&_Follow>2&&d<_Follow-1.45)
        clip(smoothstep(.99,1.53,length(cross(rel,UNITY_MATRIX_V[2].xyz)))-noise);
    float3 p=i.rest.xyz;
    float m=i.rest.w;
    half3 c=i.color.rgb*_Tint.rgb;
    half rim=1-saturate(abs(dot(normalize(i.viewDir),o.Normal)));
    float2 uv=float2(p.z+p.x*.86,p.y+p.z*.24-p.x*.15);
    float2 grain=tex2D(_Grain,uv*3).rg-.5;
    float grit=tex2D(_Rawhide,uv*2.84).r;
    float wet=0;
    if(m>.5&&m<1.5){
       float2 flow=float2(p.z+p.x*.79,p.y-.3*p.z+.09*sin(p.z*4));
       float3 hair=tex2D(_Pelt,flow*2.34+grain*.007).rgb;
       float3 detail=tex2D(_Pelt,flow*float2(1.13,1.51)+.53).rgb;
       c*=clamp(.34+hair.g*1.56+detail.r*.47,.46,1.87);
       c*=lerp(float3(1,.976,.941),float3(.79,.81,.82),saturate(p.y-1));
       o.Emission+=rim*rim*(1-_Evening)*half3(.148,.095,.052);
    }else if(m>1.5&&m<2.5){
       c*=.49+1.3*grit;wet=.48;
    }else if(m>2.5&&m<3.5){
       c*=.45+1.28*grit;
       wet=.9;
       if(_Prey<0){
           float3 sinew=tex2D(_Scour,uv*float2(1.8,4.87)+grain*.015).rgb;
           float fiber=smoothstep(.19,.57,sinew.r);
           c*=lerp(half3(.52,.31,.29),half3(1.81,1.09,1.04),fiber);
           wet=lerp(.5,1.23,fiber);
       }
       c.r+=.042*saturate(.2+grain.x*2);
    }else if(m>3.5&&m<4.5){
       float dye=tex2D(_Rawhide,uv*1.07).g;
       c*=.52+grit*.48+dye*.89;
       float canvas=tex2D(_Scour,uv*1.29).r;
       c*=clamp(.43+1.98*canvas,.61,1.48);
       c*=.915+.085*sin(uv.x*1180)*sin(uv.y*1350);
    }else{
       c*=.57+grit*.89;
       wet=.22;
       if(_Prey<0 && m>4.5){
           // Evaluate on the unposed skull so blood, fissures and the nasal suture follow the head.
           float2 front=float2(p.x+.071*p.z,p.y-.39*p.z);
           float2 u=lerp(uv,front,smoothstep(.14,.23,p.z));
           float erosion=tex2D(_Scour,u*2.57+grain*.009).r;
           float pores=tex2D(_Scour,u*8.3).r;
           float pits=1-smoothstep(.10,.33,erosion*.65+pores*.35);
           float ridge=abs(p.x+.003*sin(207*p.y)+.008*sin(45*p.z)+.004*(erosion-.32));
           float seam=(1-smoothstep(.0008,.0038,ridge))*smoothstep(.28,.34,p.z);
           float2 socket=float2((abs(p.x)-.123)*11,(p.y-1.88)*10);
           float grime=(1-smoothstep(.78,1.72,length(socket)))*smoothstep(.21,.32,p.z);
           float drip=tex2D(_Scour,float2(u.x*10.1,u.y*1.56)+grain*.009).r;
           float bloody=saturate(1.85*(.31-drip)+pits*.41+grime*.77+.17*sin(u.x*47+u.y*6));
           float stain=smoothstep(.44,.8,bloody);
           c=lerp(c*half3(1.13,1.06,.9),half3(.39,.041,.022),stain);
           c*=clamp(.31+erosion*1.6+pores*.76,.35,1.52)*(1-.77*seam)*(1-.62*grime);
           wet=.21+.78*stain;
           o.Emission+=c*half3(.078,.036,.023);
       }
    }
    o.Albedo=c;
    o.Specular=.24+.31*wet;o.Gloss=.037+.37*wet;
    o.Emission+=c*(.066+.08*_Evening)+rim*rim*lerp(half3(.034,.042,.044),half3(.052,.068,.08),_Evening)*(_Prey<0?.58:1);
    o.Emission+=half3(1,.55,.27)*c*saturate(1-length(i.worldPos-_Firelight)/11)*_Evening;
    o.Alpha=1;
 }
 ENDCG
 }
 Fallback "Diffuse"
}
