Shader "Home/Flame" {
Properties { [HDR] _Tint("Tint",Color)=(1,1,1,1) _Campfire("Fire tongue only",Float)=0 }
SubShader { Tags {"Queue"="Transparent" "RenderPipeline"="UniversalPipeline"}
Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float4 _Tint;float _Campfire;
struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;};
V vert(float3 p:POSITION,float2 uv:TEXCOORD0){V o;o.world=TransformObjectToWorld(p);o.p=TransformWorldToHClip(o.world);o.uv=uv;return o;}
half4 frag(V i):SV_Target{
 float2 q=i.uv*2-1;
 if(_Campfire<.5){q.x*=1+.32*q.y;return half4(_Tint.rgb,_Tint.a*pow(saturate(1-dot(q,q)),2));}
 // Integrate slender rising tongues instead of an overlapping collection of orange fog circles.
 float h=saturate(i.uv.y);float tm=_Time.y*8.9+dot(i.world.xz,float2(12.3,8.7));
 float swaying=(.11*sin(tm+h*7.4)+.065*sin(tm*1.59-h*13.2))*h;
 float taper=lerp(.80,.044,pow(h,.80));
 float width=taper*(.82+.15*sin(h*11+tm));
 float r=abs(q.x+swaying)/max(width,.008);
 float body=(1-smoothstep(.49,.97,r))*smoothstep(0,.13,h)*(1-smoothstep(.73,.98,h));
 float edge=saturate(1-r);
 float2 fold=float2(sin(h*19+tm-r*6),sin(h*30-tm*1.4+r*4));
 body*=.67+.33*saturate(.5+.35*fold.x+.15*fold.y);
 float heat=pow(edge,1.5)*(1-.58*h);
 float core=smoothstep(.30,.59,_Tint.g/max(.01,_Tint.r));
 float3 edgeHue=lerp(float3(1.39,.095,.006),float3(1.92,.235,.019),core);
 float3 hot=lerp(float3(2.53,.54,.027),float3(3.86,1.37,.13),core);
 float3 hue=lerp(edgeHue,hot,saturate(heat*1.04));
 return half4(hue*(.69+.31*heat),_Tint.a*body*(.60+.35*heat));
}
ENDHLSL
} } }