Shader "Hidden/Home/CloudCookie40"{
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline"}
  Cull Off ZWrite Off ZTest Always
  Pass{
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE3D(_VaporField);SAMPLER(sampler_VaporField);
   float4 _GardenSky,_OrchardAir,_SkyTravel31;
   float4 _CloudCookieCenter40,_CloudCookieX40,_CloudCookieY40,_CloudCookieDir40;
   #include "Assets/Home3D/CloudField40.hlsl"
   struct A{float4 p:POSITION;float2 uv:TEXCOORD0;};
   struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
   V vert(A i){V o;o.p=TransformObjectToHClip(i.p.xyz);o.uv=i.uv;return o;}
   half4 frag(V i):SV_Target{
    float2 q=i.uv-.5;
    float3 p=_CloudCookieCenter40.xyz+q.x*_CloudCookieX40.xyz+q.y*_CloudCookieY40.xyz;
    float3 sun=normalize(_CloudCookieDir40.xyz);
    float tau=HomeCloudColumn40(p,sun,16);
    float actual=exp(-tau);
    // The directional light represents the direct beam and a little unresolved
    // wide-angle sky flux. Overcast ambience is still handled separately.
    float storm=smoothstep(.38,.92,_GardenSky.z);
    float broad=exp(-tau*.125);
    float clear=.47+.53*actual;
    float overcast=.62+.23*broad+.15*actual;
    float transmission=lerp(clear,overcast,storm);
    return half4(transmission,transmission,transmission,1);
   }
   ENDHLSL
  }
 }
}
