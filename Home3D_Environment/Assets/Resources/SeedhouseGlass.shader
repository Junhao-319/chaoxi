Shader "Home/SeedhouseGlass" {
 Properties {_Tint("Green glass",Color)=(0.57,0.76,0.70,1)}
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"} Pass {
 Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct A{float4 p:POSITION;half3 n:NORMAL;float2 uv:TEXCOORD0;};struct O{float4 p:SV_POSITION;float3 w:TEXCOORD0;half3 n:TEXCOORD1;float2 uv:TEXCOORD2;};half4 _Tint;
 O vert(A a){O o;o.w=TransformObjectToWorld(a.p.xyz);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(a.n);o.uv=a.uv;return o;}
 half4 frag(O i):SV_Target{half3 v=normalize(GetWorldSpaceViewDir(i.w));half3 n=normalize(i.n);if(dot(v,n)<0)n=-n;float fres=pow(1-saturate(dot(v,n)),3);half3 reflected=reflect(-v,n);half3 sky=max(.07,SampleSH(reflected));half3 probe=GlossyEnvironmentReflection(reflected,i.w,.13,1,true);Light sun=GetMainLight();float flash=pow(saturate(dot(reflected,sun.direction)),85);float wave=.01*sin(19*i.uv.x+12*i.uv.y);return half4(_Tint.rgb*(.18+.52*sky)+.81*probe+flash*sun.color*.62+wave,.20+.42*fres+flash*.18);}
 ENDHLSL
 } }
}
