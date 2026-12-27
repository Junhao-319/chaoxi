Shader "Hidden/Home/RoomProbeFilter41"{
 SubShader{Tags{"RenderPipeline"="UniversalPipeline"} Cull Off ZWrite Off ZTest Always
  Pass{HLSLPROGRAM
  #pragma target 4.5
  #pragma vertex vert
  #pragma fragment frag
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  TEXTURECUBE(_RawRoom41);SAMPLER(sampler_RawRoom41);
  float3 _RoomFaceRight41,_RoomFaceUp41,_RoomFaceForward41;
  float _RoomRough41;
  struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
  V vert(float3 p:POSITION,float2 uv:TEXCOORD0){V o;o.p=TransformObjectToHClip(p);o.uv=uv;return o;}
  half4 frag(V i):SV_Target{
    float2 q=i.uv*2-1;float3 N=normalize(_RoomFaceForward41+q.x*_RoomFaceRight41+q.y*_RoomFaceUp41);
    float3 t=normalize(cross(abs(N.y)>.99?float3(1,0,0):float3(0,1,0),N)),b=cross(N,t);
    float alpha=max(.003,_RoomRough41*_RoomRough41),a2=alpha*alpha;
    float3 radiance=0;float weight=0;
    const uint K=32;
    [loop]for(uint k=0;k<K;k++){
      float u=(k+.5)/K,v=reversebits(k)*2.3283064365386963e-10;
      float phi=2*PI*u,cosH=sqrt((1-v)/max(.00001,1+(a2-1)*v)),sinH=sqrt(saturate(1-cosH*cosH));
      float3 H=normalize(t*(sinH*cos(phi))+b*(sinH*sin(phi))+N*cosH);
      float3 L=2*dot(N,H)*H-N;
      float nl=saturate(dot(N,L));if(nl<.001)continue;
      float den=cosH*cosH*(a2-1)+1;float D=a2/max(.000001,PI*den*den);
      float pdf=max(.000001,D*cosH/(4*max(.001,dot(N,H))));
      float sampleArea=1/(K*pdf);float texelArea=4*PI/(6*128*128);
      float lod=clamp(.5*log2(sampleArea/texelArea),0,7);
      radiance+=SAMPLE_TEXTURECUBE_LOD(_RawRoom41,sampler_RawRoom41,L,lod).rgb*nl;weight+=nl;
    }
    return half4(radiance/max(.001,weight),1);
  }
  ENDHLSL}
 }
}
