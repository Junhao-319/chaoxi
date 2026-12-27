Shader "Home/RunningSpring" {
 Properties{_Tint("Shallow water",Color)=(.27,.46,.44,.48) _Fall("Turbulence",Range(0,1))=0}
 SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent"} Pass {Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _Tint;float _Fall;float4 _StepWave;
 CBUFFER_END
 struct v{float4 pos:POSITION;float2 uv:TEXCOORD0;};struct w{float4 h:SV_POSITION;float3 p:TEXCOORD0;float2 uv:TEXCOORD1;half fog:TEXCOORD2;};
 w vert(v a){w o;float3 p=TransformObjectToWorld(a.pos.xyz);float t=_Time.y;p.y+=.004*sin(p.x*6.8+p.z*3.4+t*2.2)*sin(a.uv.y*3.14159);o.p=p;o.h=TransformWorldToHClip(p);o.fog=ComputeFogFactor(o.h.z);o.uv=a.uv;return o;}
 half4 frag(w i):SV_Target{float t=_Time.y;float along=-i.p.x-.22*i.p.z,across=i.uv.y*2-1;float phase=along*6.3-t*(2.7+_Fall*1.7);float sin1=sin(phase+1.29*sin(i.p.z*3.1+.32*t)+across*1.28);float sin2=sin(along*11.0+across*4.7+1.1*sin(along*2.1-i.p.z*4)-t*4.7);float r=distance(i.p.xz,_StepWave.xz),dt=t-_StepWave.w;float ripple=dt>=0&&dt<2?saturate(1-dt*.5)*exp(-abs(r-dt*.61)*12)*sin(r*54-dt*30):0;
 float3 n=normalize(float3(.066*sin1+.05*sin2+ripple*.14,1,.078*sin(phase*.67+across*11)+.032*sin2));float3 V=SafeNormalize(GetCameraPositionWS()-i.p);float3 R=reflect(-V,n);half3 env=GlossyEnvironmentReflection(R,i.p,.15,1,true);Light l=GetMainLight(TransformWorldToShadowCoord(i.p));half daylight=saturate(Luminance(l.color)*.72h);half3 openSky=max(SampleSH(normalize(float3(R.x,max(.28,R.y),R.z))),half3(.11,.20,.24)*daylight);env=max(env,openSky*(.70h+.26h*saturate(R.y)));float glint=pow(saturate(dot(n,normalize(V+l.direction))),72);float fres=pow(1-saturate(dot(n,V)),3);float lace=smoothstep(.24,.72,sin1*.55+sin2*.27+.28*sin(across*16+along*3.3-t*2.4));float seam=smoothstep(.12,.48,i.uv.x)*(1.-smoothstep(.70,1.,i.uv.x));float foam=saturate(.045*lace+_Fall*lace*(.22+.51*seam));half3 water=lerp(_Tint.rgb*(.59+.39*saturate(l.direction.y)),env,.27+.61*fres)+l.color*l.shadowAttenuation*glint*.42;water=lerp(water,half3(.80,.86,.79),foam);return half4(MixFog(water*(.76+.24*l.shadowAttenuation),i.fog),saturate(_Tint.a+.29*fres+.36*foam+.045*ripple)*smoothstep(1,.90,abs(across)));}
 ENDHLSL
 } } }