Shader "Wildveil/Canopy" {
Properties{
 _MainTex("Albedo",2D)="white"{}
 _Mask("Alpha",2D)="white"{}
 _Humus("Floor",2D)="white"{}
 _Bump("Fine normal",2D)="white"{}
 _Scan("Scan",2D)="white"{}
 _ScanNormal("Fine relief",2D)="white"{}
 _Photo("Scanned material",Float)=0
 _Masked("Mask",Float)=0
 _Tint("Tint",Color)=(1,1,1,1)
 _Surface("Surface",Float)=0
 _Cut("Foliage",Float)=0
 _Glow("Radiance",Float)=0
 _Wind("Breeze",Float)=0
 _Soft("Actor",Float)=0
 _Occluder("Camera obstruction",Float)=0
}
SubShader {
 Tags{"RenderType"="Opaque" "Queue"="Geometry"}
 Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma surface surf Lambert vertex:vert finalcolor:atmosphere nofog addshadow fullforwardshadows noforwardadd nolightmap
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 sampler2D _MainTex,_Mask,_Humus,_Bump;
 sampler2D _Scan,_ScanNormal;
 half _Photo,_Masked;
 float3 _Firelight;
 fixed4 _Tint;
 half _Cut,_Glow,_Wind,_Soft,_Occluder;
 float _Follow,_Surface,_Evening;
 float4 _Veil;
 float hash(float2 p){
    float3 v=frac(float3(p.xyx)*float3(.1031,.11369,.13787));
    v+=dot(v,v.yzx+19.19);
    return frac((v.x+v.y)*v.z);
 }
 float valueNoise(float2 p){
    float2 grid=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(hash(grid),hash(grid+float2(1,0)),f.x),
                lerp(hash(grid+float2(0,1)),hash(grid+1),f.x),f.y);
 }
 struct Input{float2 uv_MainTex;float4 color:COLOR;float3 worldPos;float3 viewDir;float4 screenPos;};
 void vert(inout appdata_full v){
   float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
   if(_Surface>4.5)v.vertex.x+=.017*sin(w.x*2+w.z+_Time.y*1.8)*v.color.g;
   v.vertex.x+=_Wind*v.texcoord.y*v.texcoord.y*(sin(dot(w.xz,float2(.72,-.41))+_Time.y*1.6)+.4*sin(_Time.y*2.74-w.z));
 }
 void atmosphere(Input IN,SurfaceOutput o,inout fixed4 col){
    float3 rel=IN.worldPos-_WorldSpaceCameraPos;
    float d=length(rel);
    float depth=max(0,d-3);
    float layer=saturate(.94-IN.worldPos.y*.055);
    float bank=sin(IN.worldPos.x*.198+_Time.y*.101)*sin(IN.worldPos.z*.153+_Time.y*.071);
    float density=lerp(.023,.034,_Evening);
    float haze=1-exp2(-depth*density*(.72+.39*layer+(.36+.28*bank)*saturate(.8-IN.worldPos.y*.53)));
    float sun=pow(saturate(dot(rel/max(.01,d),normalize(float3(-.67,.59,.8)))),7);
    half3 mist=_Veil.rgb+float3(.35,.215,.095)*sun*(1-_Evening);
    half3 dark=lerp(half3(.027,.053,.064),half3(.011,.018,.034),_Evening);
    float lum=dot(col.rgb,half3(.26,.62,.12));
    col.rgb=lerp(lum.xxx,col.rgb,.92)+dark*saturate(1-lum*1.7);
    if(_Soft>.5){
        half peak=max(max(col.r,col.g),col.b);
        col.rgb/=1+.58*max(0,peak-.77);
    }
    float top=max(col.r,max(col.g,col.b));
    col.rgb=col.rgb/(1+.51*max(0,top-.75));
    col.rgb=lerp(col.rgb,mist,haze);
 }
 void surf(Input IN,inout SurfaceOutput o){
   fixed4 tex=tex2D(_MainTex,IN.uv_MainTex);
   if(_Masked>.5)tex.a=tex2D(_Mask,IN.uv_MainTex).r;
   clip(tex.a-_Cut);
   float3 rel=IN.worldPos-_WorldSpaceCameraPos;
   float d=length(rel);
   float2 pixel=floor(IN.screenPos.xy/IN.screenPos.w*_ScreenParams.xy);
   half noise=frac(dot(pixel,float2(.75487766,.56984029)));
   if(_Soft>.5)clip(smoothstep(.32,1.08,d)-noise);
   if(_Occluder>.5 && _Follow>0 && d<_Follow-.24){
    float axis=length(cross(rel,UNITY_MATRIX_V[2].xyz));
    clip(smoothstep(.74,1.67,axis)-noise);
   }
   half3 c=tex.rgb*IN.color.rgb*_Tint.rgb;
   half rim=1-saturate(dot(normalize(IN.viewDir),o.Normal));
   if(_Surface>0.5&&_Surface<3.5){
     float2 uv=IN.worldPos.xz+IN.worldPos.y*float2(.57,-.42);
     float grain=valueNoise(uv*14);
     float wash=valueNoise(uv*1.8);
     c*=.76+.26*grain+.20*wash;
     if(_Surface<1.5){
       float hue=valueNoise(uv*.32);
       half3 duff=tex2D(_Humus,IN.worldPos.xz*.365).rgb;
       half3 bump=tex2D(_Bump,IN.worldPos.xz*.365).xyz*2-1;
       float bank=smoothstep(.27,.74,valueNoise(uv*.19));
       c*=lerp(.81+.57*duff,.44+duff*1.68,bank)*(.97+.18*(bump.x-bump.y));
       c=lerp(c,duff*half3(.85,.86,.66),.31*bank*(1-smoothstep(.45,.78,c.b)));
       c*=lerp(half3(.72,.87,.88),half3(1.2,1.04,.81),hue);
     }else if(_Surface>2.5){
       c*=lerp(half3(.64,.77,.85),half3(1.25,1.13,.95),wash);
     }
   }
   if(_Cut>.1){
     c*=lerp(half3(.68,.84,.86),half3(1.34,1.12,.78),saturate(.45+.44*sin(IN.worldPos.x*.54+IN.worldPos.z*.87)));
   }
   if(_Photo>.5){
       float3 wp=IN.worldPos;
       float2 coord=IN.uv_MainTex*float2(2.1,.73);
       if(_Photo>1.5)coord=wp.xz*float2(.52,.48)+wp.y*float2(.379,-.34);
       if(_Photo>2.5&&_Photo<3.5){
          float3 local=mul(unity_WorldToObject,float4(wp,1)).xyz;
          coord=(local.xy+local.z*float2(.73,-.56))*4.3;
       }
       if(_Photo>3.5)coord=wp.xz*.248;
       half3 photo=tex2D(_Scan,coord).rgb;
       half3 n=tex2D(_ScanNormal,coord).xyz*2-1;
       float relief=clamp(.95+.59*(n.y-n.x),.49,1.45);
       if(_Photo<1.5){
          c=lerp(c,photo*(.65+IN.color.rgb*.76),.82)*relief;
          float base=1-smoothstep(.04,.71,coord.y);
          c*=lerp(float3(1,1,1),float3(.63,.76,.54),base);
       }else if(_Photo<2.5){
          half rock=smoothstep(-.067,.002,IN.color.g-IN.color.r);
          c=lerp(c*(.79+photo*1.07),photo*float3(.85,.93,.81),rock*.9)*relief;
       }else if(_Photo<3.5){
          c*=clamp(.45+photo.r*1.18+.58*(relief-1),.3,1.36);
          c=lerp(c,dot(c,float3(.26,.62,.12)).xxx,.25);
       }else{
          float trail=saturate((IN.color.r-IN.color.g)*7+.21);
          float snow=smoothstep(.55,.9,IN.color.b);
          float patch=smoothstep(.26,.83,valueNoise(wp.xz*.34));
          float3 leaf=photo*float3(.72,.87,.67);
          float3 path=tex2D(_Humus,coord*1.42).rgb*float3(.91,.771,.605);
          float3 floor=lerp(leaf,path,trail);
          c=lerp(c,lerp(c*(.48+floor*1.28),floor,.34+.46*patch)*relief,1-.89*snow);
       }
   }
   o.Albedo=c;
   o.Emission=c*(_Glow+_Cut*.22+_Soft*.15*rim*rim);
   o.Emission+=_Soft*rim*rim*lerp(half3(.21,.133,.071),half3(.065,.145,.195),_Evening);
   if(_Surface>3.5)o.Emission+=c*(.16+.25*_Evening);
   if(_Surface>4.5)o.Emission+=c*.052;
   float3 away=IN.worldPos-_Firelight;
   o.Emission+=half3(.94,.44,.1)*saturate(1-length(away)/12)*_Evening*(.2+c)*(.63+.07*sin(_Time.y*5));
   o.Alpha=1;
 }
 ENDCG
}
Fallback "Diffuse"
}
