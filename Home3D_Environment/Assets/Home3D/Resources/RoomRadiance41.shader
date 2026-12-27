Shader "Home/RoomRadiance41"{
 Properties{
  [MainTexture]_BaseMap("Albedo",2D)="white"{}
  [MainColor]_BaseColor("Color",Color)=(1,1,1,1)
  _Cutoff("Cutoff",Float)=.5
  _Smoothness("Smoothness",Range(0,1))=.3
  _SmoothnessTextureChannel("Smoothness channel",Float)=0
  _Metallic("Metal",Range(0,1))=0
  _MetallicGlossMap("Metallic",2D)="white"{}
  _SpecColor("Specular",Color)=(.2,.2,.2)
  _SpecGlossMap("Specular",2D)="white"{}
  _BumpMap("Normal",2D)="bump"{}
  _BumpScale("Normal scale",Float)=1
  _OcclusionMap("Occlusion",2D)="white"{}
  _OcclusionStrength("Occlusion strength",Range(0,1))=1
  _EmissionColor("Emission",Color)=(0,0,0,0)
  _EmissionMap("Emission",2D)="white"{}
  _DetailMask("Detail mask",2D)="white"{}
  _DetailAlbedoMap("Detail albedo",2D)="linearGrey"{}
  _DetailAlbedoMapScale("Detail scale",Float)=1
  _DetailNormalMap("Detail normal",2D)="bump"{}
  _DetailNormalMapScale("Detail normal scale",Float)=1
  _SpecularHighlights("Specular highlights",Float)=1
  _EnvironmentReflections("Environment reflections",Float)=1
  _ScreenSpaceReflections("Screen reflections",Float)=1
  _WorkflowMode("Workflow",Float)=1
  _Surface("Surface",Float)=0
  _Blend("Blend",Float)=0
  _Cull("Cull",Float)=2
  _SrcBlend("Src Blend",Float)=1
  _DstBlend("Dst Blend",Float)=0
  _ZWrite("Z Write",Float)=1
  _ReceiveShadows("Receive Shadows",Float)=1
  _AlphaClip("Alpha Clip",Float)=0
  _AlphaToMask("Alpha mask",Float)=0
  _ParallaxMap("Parallax",2D)="black"{}
  _Parallax("Parallax scale",Float)=.005
  _ClearCoatMask("Clear Coat",Float)=0
  _ClearCoatSmoothness("Clear Coat Smoothness",Float)=0
 }
 SubShader{
  Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" "IgnoreProjector"="True"}
  Pass{
   Name "ForwardLit" Tags{"LightMode"="UniversalForward"}
   ZWrite On Cull [_Cull]
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex LitPassVertex
   #pragma fragment RoomFrag41
   #pragma shader_feature_local _NORMALMAP
   #pragma shader_feature_local _ _DETAIL_MULX2 _DETAIL_SCALED
   #pragma shader_feature_local _RECEIVE_SHADOWS_OFF
   #pragma shader_feature_local_fragment _EMISSION
   #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
   #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
   #pragma shader_feature_local_fragment _OCCLUSIONMAP
   #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
   #pragma shader_feature_local_fragment _ENVIRONMENTREFLECTIONS_OFF
   #pragma shader_feature_local_fragment _SPECULAR_SETUP
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _LIGHT_FALLOFF_QUADRATIC
   #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
   #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
   #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
   #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
   #pragma multi_compile_fragment _ _LIGHT_COOKIES
   #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
   #pragma multi_compile _ _EXPOSURE
   #pragma multi_compile_fragment _ _FOG_ANALYTIC _FOG_VOLUMETRIC
   #pragma multi_compile _ _LIGHT_LAYERS
   #pragma multi_compile _ LIGHTMAP_ON
   #pragma multi_compile _ LOD_FADE_CROSSFADE
   #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
   TEXTURECUBE(_RoomCube41_0);TEXTURECUBE(_RoomCube41_1);TEXTURECUBE(_RoomCube41_2);TEXTURECUBE(_RoomCube41_3);
   TEXTURECUBE(_RoomCube41_4);TEXTURECUBE(_RoomCube41_5);TEXTURECUBE(_RoomCube41_6);TEXTURECUBE(_RoomCube41_7);
   float _RoomReflectionUse41;
   float _RoomReady41[8];
   float4 _RoomCenter41[8],_RoomBoxMin41[8],_RoomBoxMax41[8];
   int Room41(float3 p){
    if(p.x< -22||p.x>12.15||p.z<5.85||p.z>28.65||p.y<2.59||p.y>6.65)return -1;
    if(p.z>=17.34)return p.x< -7.835?1:p.x<3.505?2:3;
    if(p.x< -13.505)return 0;
    if(p.x>3.505)return p.z>11.67?4:5;
    return p.z<9.1?6:7;
   }
   float3 BoxDirection41(float3 w,float3 dir,int room){
    float3 lo=_RoomBoxMin41[room].xyz,hi=_RoomBoxMax41[room].xyz;
    w=clamp(w,lo+.001,hi-.001);
    float3 s=lerp(-1,1,step(0,dir));float3 inv=s/max(abs(dir),.0001);
    float3 hit=(lerp(lo,hi,step(0,dir))-w)*inv;
    float dist=max(.001,min(hit.x,min(hit.y,hit.z)));
    return w+dir*dist-_RoomCenter41[room].xyz;
   }
   half3 SampleRoom41(int i,float3 d,float mip){
    half3 radiance=0;
    [branch]if(i==0)radiance=SAMPLE_TEXTURECUBE_LOD(_RoomCube41_0,sampler_TrilinearClamp,d,mip).rgb;
    else if(i==1)radiance=SAMPLE_TEXTURECUBE_LOD(_RoomCube41_1,sampler_TrilinearClamp,d,mip).rgb;
    else if(i==2)radiance=SAMPLE_TEXTURECUBE_LOD(_RoomCube41_2,sampler_TrilinearClamp,d,mip).rgb;
    else if(i==3)radiance=SAMPLE_TEXTURECUBE_LOD(_RoomCube41_3,sampler_TrilinearClamp,d,mip).rgb;
    else if(i==4)radiance=SAMPLE_TEXTURECUBE_LOD(_RoomCube41_4,sampler_TrilinearClamp,d,mip).rgb;
    else if(i==5)radiance=SAMPLE_TEXTURECUBE_LOD(_RoomCube41_5,sampler_TrilinearClamp,d,mip).rgb;
    else if(i==6)radiance=SAMPLE_TEXTURECUBE_LOD(_RoomCube41_6,sampler_TrilinearClamp,d,mip).rgb;
    else if(i==7)radiance=SAMPLE_TEXTURECUBE_LOD(_RoomCube41_7,sampler_TrilinearClamp,d,mip).rgb;
    return radiance;
   }
   void RoomFrag41(Varyings input,out half4 outColor:SV_Target0){
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    SurfaceData surf;InitializeStandardLitSurfaceData(input.uv,surf);
    LODFadeCrossFade(input.positionCS);
    InputData data;InitializeInputData(input,surf.normalTS,data);
    InitializeBakedGIData(input,data);
    int room=Room41(data.positionWS);
    bool actual=false;if(room>=0&&_RoomReflectionUse41>.5&&UseEnvironmentReflections())actual=_RoomReady41[room]>.5;
    // Keep the engine's direct, shadow, cookie, normal-map, indirect diffuse,
    // ambient occlusion and fog response. Replace only its unavailable local
    // specular term with the actual filtered radiance from this real room.
    URP_LIGHT_ACCUM4 c=UniversalFragmentPBR(data,surf,IsSpecularSetup(),UseSpecularHighlights(),UseAlphaPremultiply(),UseClearCoat()||UseClearCoatMap(),ReceiveShadows(),IsSurfaceTypeTransparent(),UseEnvironmentReflections()&&!actual);
    [branch]if(actual){
      BRDFData brdf=InitializeBRDFData(surf,IsSpecularSetup(),UseAlphaPremultiply());
      half nv=saturate(dot(data.normalWS,data.viewDirectionWS));
      half fr=Pow4(1-nv);
      float3 r=reflect(-data.viewDirectionWS,data.normalWS);
      float3 d=BoxDirection41(data.positionWS,r,room);
      float pr=brdf.perceptualRoughness;float mip=pr*(1.7-.7*pr)*7;
      half3 radiance=SampleRoom41(room,d,mip);
      half3 old=GlossyEnvironmentReflection(r,data.positionWS,pr,1,data.normalizedScreenSpaceUV,false);
      AmbientOcclusionFactor ao=CreateAmbientOcclusionFactor(data,surf,IsSurfaceTypeTransparent());
      c.rgb=max(0,c.rgb+(radiance-old)*EnvironmentBRDFSpecular(brdf,fr)*ao.indirectAmbientOcclusion);
    }
    c.rgb=ClampExposed(data.preExposureMultiplier*BlendDistanceFog(c.rgb,input.positionCS));
    c.a=OutputAlpha(c.a,IsSurfaceTypeTransparent());outColor=c;
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
