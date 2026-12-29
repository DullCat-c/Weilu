Shader "Wildveil/Twilight" {
Properties { _MainTex ("Input", 2D) = "white" {} _Bloom ("Bloom",2D)="black"{} }
SubShader { Cull Off ZWrite Off ZTest Always
CGINCLUDE
#include "UnityCG.cginc"
sampler2D _MainTex,_Bloom;
float4 _State,_Axis,_Sun;
float _Wound;
float hash(float2 v){float3 t=frac(v.xyx*float3(.101,.121,.099));t+=dot(t,t.zyx+39.11);return frac((t.x+t.z)*t.y);}
fixed4 isolate(v2f_img i):SV_Target{
    half3 c=tex2D(_MainTex,i.uv).rgb;
    return half4(c*smoothstep(.52,.98,max(c.r,max(c.g,c.b))),1);
}
half4 blur(v2f_img i):SV_Target {
    float2 q=_Axis.xy*1.3846,s=_Axis.xy*3.2308;
    return tex2D(_MainTex,i.uv)*.227+
        (tex2D(_MainTex,i.uv+q)+tex2D(_MainTex,i.uv-q))*.3162+
        (tex2D(_MainTex,i.uv+s)+tex2D(_MainTex,i.uv-s))*.0703;
}
half4 grade(v2f_img i):SV_Target{
    float2 p=i.uv-.5;float d=dot(p,p);
    float night=_State.x,shock=_State.y;
    float2 uv=i.uv+p*d*shock*.055*sin(_Time.y*9);
    half3 color=tex2D(_MainTex,uv).rgb;
    float2 delta=p*d*(shock*.054+_State.z*.021);
    if(shock+_State.z>.001){
        color.r=tex2D(_MainTex,uv+delta).r;
        color.b=tex2D(_MainTex,uv-delta).b;
    }
    half3 glow=tex2D(_Bloom,i.uv).rgb;
    half l=dot(color,half3(.24,.675,.085));
    color=lerp(l.xxx,color,lerp(.82,.69,night));
    color*=lerp(half3(1.035,1,.951),half3(.954,1.066,1.09),night);
    if(_Sun.z>.03&&night<.96){
        float2 dir=(_Sun.xy-i.uv)*.016;
        float shafts=0;
        [unroll] for(int j=1;j<=10;j++)shafts+=tex2D(_Bloom,saturate(i.uv+dir*j)).g;
        color+=half3(1,.839,.65)*shafts*.021*_Sun.z*(1-night);
    }
    color=color*(1.12-.126*color)+half3(-.023,-.012,.003);
    color+=lerp(half3(1,.863,.62),half3(1,.7,.49),night)*glow*(.31+.41*night);
    color+=half3(.032,.016,.006)*smoothstep(.28,.74,l);
    color*=1-d*(.25+night*.24);
    float edge=smoothstep(.045,.47,d);
    color=lerp(color,half3(.19,.008,.016),edge*(shock*.86+night*(.14+.22*_State.w)));
    color+=half3(.154,.016,.011)*shock*shock;
    color+=night*half3(.012,.024,.03);
    color*=1-.12*night*edge;
    float grain=hash(floor(i.uv*_ScreenParams.xy)+floor(_Time.y*18));
    color+=(grain-.5)*(.011+night*.02);
    if(_Wound>.001){
        float droplet=0;
        [unroll] for(int k=0;k<3;k++){
            float2 grid=(uv+float2(k,.031*_Time.y))*float2(16,9)*(1+k*1.71);
            float2 cell=floor(grid);
            float2 local=frac(grid)-.5+.48*(float2(hash(cell),hash(cell+12))-.5);
            local.x*=1.43;
            droplet+=step(.55,hash(cell+9))*(1-smoothstep(.035,.17,length(local)));
        }
        float blood=saturate((.55+grain*.1)*edge+droplet*smoothstep(.013,.13,d));
        color=lerp(color,half3(.245,.002,.011),blood*_Wound);
    }
    return half4(color,1);
}
ENDCG
Pass {CGPROGRAM
#pragma vertex vert_img
#pragma fragment isolate
ENDCG
}
Pass {CGPROGRAM
#pragma vertex vert_img
#pragma fragment blur
ENDCG
}
Pass {CGPROGRAM
#pragma vertex vert_img
#pragma fragment grade
ENDCG
}
}
}
