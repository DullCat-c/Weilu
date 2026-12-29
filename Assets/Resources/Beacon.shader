Shader "Wildveil/Beacon" {
SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent"}
Blend SrcAlpha One Cull Off ZWrite Off
Pass {CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct v2f {float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR;};
v2f vert(appdata_full a){v2f o;o.vertex=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord;o.color=a.color;return o;}
fixed4 frag(v2f v):SV_Target {float a=1-abs(v.uv.y*2-1);return fixed4(v.color.rgb,a*a*v.color.a);}
ENDCG
}
}
}
