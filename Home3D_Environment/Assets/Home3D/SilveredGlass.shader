Shader "Home/Silvered glass" {
 Properties { _Vanity("Local reflection",2D)="black"{} _Captured("Ready",Float)=0 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_Vanity);SAMPLER(sampler_Vanity);
 float4x4 _MirrorCapture;float _Captured;
 struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;};
 V vert(float3 p:POSITION){V o;o.world=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.world);return o;}
 half4 frag(V i):SV_Target{
    float4 capture=mul(_MirrorCapture,float4(i.world,1));
    float2 uv=capture.xy/max(.001,capture.w)*.5+.5;
    #if UNITY_UV_STARTS_AT_TOP
      uv.y=1-uv.y;
    #endif
    float2 guard=min(uv,1-uv);
    float visible=smoothstep(0,.035,min(guard.x,guard.y))*_Captured;
    float3 actual=SAMPLE_TEXTURE2D(_Vanity,sampler_Vanity,clamp(uv,.001,.999)).rgb;
    float peak=max(actual.r,max(actual.g,actual.b));
    actual*=.78/(1+.28*max(0,peak-1));
    return half4(lerp(float3(.027,.030,.032),actual*float3(.89,.92,.91)+.003,visible),1);
 }
 ENDHLSL
 }
 }
}