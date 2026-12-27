Shader "Home/Koi" {
SubShader { Tags {"RenderPipeline"="UniversalPipeline"}
Pass { Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V {float4 p:SV_POSITION;half3 c:COLOR;};
V vert(float3 p:POSITION,half4 c:COLOR,float3 n:NORMAL){
 float phase=_Time.y*6.8+TransformObjectToWorld(float3(0,0,0)).x*4;
 float t=saturate((.18-p.z)*1.82);
 p.x+=sin(phase-t*6.4)*(.004+.094*t*t);
 p.y+=smoothstep(.077,.127,abs(p.x))*sin(phase+.4)*.026;
 V o;o.p=TransformObjectToHClip(p);
 o.c=c.rgb*c.rgb*(.6+.64*abs(n.y))+.026;
 return o;
}
half4 frag(V i):SV_Target{return half4(i.c,1);}
ENDHLSL
} } }
