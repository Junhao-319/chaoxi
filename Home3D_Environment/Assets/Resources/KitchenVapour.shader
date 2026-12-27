Shader "Home/KitchenVapour" {
 SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"} Pass {
 Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 vertex:POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};struct V {float4 vertex:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};
 V vert(A a){V o;o.vertex=TransformObjectToHClip(a.vertex.xyz);o.color=a.color;o.uv=a.uv;return o;}
 half4 frag(V i):SV_Target{float2 p=(i.uv-.5)*2;p.y*=.87;p.x+=.09*sin(5*p.y);return half4(i.color.rgb,i.color.a*pow(saturate(1-dot(p,p)),2));}
 ENDHLSL
 } }
}
