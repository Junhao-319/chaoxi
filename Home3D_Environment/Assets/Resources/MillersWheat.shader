Shader "Home/MillersWheat" {Properties{_Stage("Season cycle",Float)=1}
 SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}Pass{Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float _Stage;
 CBUFFER_END
 float4 _OrchardAir,_GardenClimate;struct v{float4 pos:POSITION;float3 n:NORMAL;float4 cd:COLOR;float4 root:TEXCOORD1;};struct o{float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 w:TEXCOORD1;float4 cd:TEXCOORD2;half fog:TEXCOORD3;};o vert(v a){o b;float3 w=TransformObjectToWorld(a.pos.xyz);float3 r=TransformObjectToWorld(a.root.xyz);float h=saturate(a.root.w);float year=_Stage;float spring=(1-smoothstep(.28,.95,year))*.46;float mown=smoothstep(1.70,2.45,year);float scale=1-.54*spring-.86*mown;w.y=r.y+(w.y-r.y)*scale;float2 dir=normalize(_OrchardAir.xy+float2(.01,.01));float phase=dot(r.xz,float2(.93,.65))-_Time.y*1.92;float wave=.54*sin(phase)+.28*sin(phase*.62+1.5*_Time.y)+.18*sin(dot(r.xz,float2(2.13,.32))-_Time.y*2.64);w.xz+=dir*wave*(.041+.075*saturate(_GardenClimate.y))*h*h*scale;b.w=w;b.p=TransformWorldToHClip(w);b.n=TransformObjectToWorldNormal(a.n);b.cd=a.cd;b.fog=ComputeFogFactor(b.p.z);return b;}
 half4 frag(o i, bool front:SV_IsFrontFace):SV_Target{float head=i.cd.r,seed=i.cd.g;half3 green=lerp(half3(.11,.20,.050),half3(.26,.33,.079),seed);half3 gold=lerp(half3(.39,.26,.10),half3(.65,.46,.19),seed);half3 c=lerp(green,gold,smoothstep(.76,1.55,_Stage));c=lerp(c,c*1.18h+half3(.030,.020,.004)*seed,head*.65);c*=.78+.36*i.cd.b;float3 n=normalize(i.n)*(front?1:-1);Light l=GetMainLight(TransformWorldToShadowCoord(i.w));half d=saturate(dot(n,l.direction));half through=saturate(dot(-n,l.direction));half3 rgb=c*(max(SampleSH(n),half3(.055,.065,.062))+.94*l.color*l.shadowAttenuation*(.23+.65*d+.20*through));return half4(MixFog(rgb,i.fog),1);}
 ENDHLSL
 }}}