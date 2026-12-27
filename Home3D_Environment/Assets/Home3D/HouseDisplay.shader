Shader "Home/House display" {
 Properties{_Image("Actual display image",2D)="black"{} _On("Powered",Float)=0 _Brightness("Panel brightness",Float)=.9}
 SubShader{Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
 Pass { ZWrite On Cull Back
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_Image);SAMPLER(sampler_Image);float _On,_Brightness;
 struct V{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;};
 V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){V o;o.w=TransformObjectToWorld(p);o.n=TransformObjectToWorldNormal(n);o.pos=TransformWorldToHClip(o.w);o.uv=uv;return o;}
 half4 frag(V i):SV_Target{
   float3 n=normalize(i.n);float f=pow(1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.w))),5);
   float3 off=lerp(float3(.009,.013,.016),float3(.031,.041,.054),f);
   float3 content=SAMPLE_TEXTURE2D(_Image,sampler_Image,i.uv).rgb;
   float border=smoothstep(0,.015,min(min(i.uv.x,1-i.uv.x),min(i.uv.y,1-i.uv.y)));
   return half4(lerp(off,content*_Brightness*(.83+.17*border)+off*.38,saturate(_On)),1);
 }
 ENDHLSL
 }
 }
}