Shader "Wildveil/Footing" {
 Properties{_Map("Map",Float)=0}
 SubShader{
  Tags{"Queue"="Transparent-10" "RenderType"="Transparent"}
  Pass{
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Offset -1,-1
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   float _Map;
   struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   V vert(appdata_base input){
    UNITY_SETUP_INSTANCE_ID(input);
    float3 p=mul(unity_ObjectToWorld,input.vertex).xyz;
    float x=p.x,z=-p.z;
    p.y=(1+.28*_Map)*(sin(x*.13)*cos(z*.11)*1.12+sin(z*.21+x*.09)*.39+sin(.27*x-.15*z)*.18)+.036;
    V o;o.pos=UnityWorldToClipPos(p);o.uv=input.texcoord.xy;return o;
   }
   fixed4 frag(V i):SV_Target{
    half a=saturate(1-dot(i.uv,i.uv));
    return fixed4(.055,.035,.033,.49*a*a);
   }
   ENDCG
  }
 }
}
