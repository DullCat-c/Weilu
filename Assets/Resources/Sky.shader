Shader "Wildveil/Sky"{
 Properties{_Dusk("Night",Range(0,1))=0 _Horizon("Haze",Color)=(1,.86,.7,1)}
 SubShader{Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
 Cull Off ZWrite Off Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Dusk;float4 _Horizon;
 struct SkyV{float4 p:SV_POSITION;float3 d:TEXCOORD0;};
 SkyV vert(float4 p:POSITION){SkyV v;v.p=UnityObjectToClipPos(p);v.d=p.xyz;return v;}
 float4 frag(SkyV i):SV_Target{
  float3 v=normalize(i.d);
  float up=smoothstep(-.03,.7,v.y);
  float s=saturate(dot(v,normalize(float3(-.67,.59,.8))));
  float3 sky=lerp(_Horizon.rgb,lerp(float3(.29,.62,.84),float3(.023,.06,.145),_Dusk),up);
  float2 grid=floor(v.xz*250/max(.22,v.y));
  sky+=_Dusk*up*step(.996,frac(sin(dot(grid,float2(12.989,78.233)))*43758.54))*.78;
  sky+=lerp(float3(1,.72,.4),float3(.5,.85,1),_Dusk)*(.27*pow(s,12)+.55*pow(s,181)+1.45*smoothstep(.998,.9986,s));
  return float4(sky,1);
 }
 ENDCG
 }}
}
