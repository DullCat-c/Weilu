Shader "Wildveil/Glimmer" {
 Properties{_Color("Colour",Color)=(1,1,1,1)}
 SubShader{Tags{"Queue"="Transparent" "RenderType"="Transparent"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 Pass{
 CGPROGRAM
 #pragma multi_compile_instancing
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _Color;
 struct V{float4 pos:SV_POSITION;float4 col:COLOR;};
 V vert(appdata_full v){V o;UNITY_SETUP_INSTANCE_ID(v);o.pos=UnityObjectToClipPos(v.vertex);o.col=v.color;return o;}
 fixed4 frag(V i):SV_Target{return _Color*i.col;}
 ENDCG
 }}
}
