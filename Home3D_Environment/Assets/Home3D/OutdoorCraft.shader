Shader "Home/OutdoorCraft" {
 Properties {
  [MainTexture] _BaseMap("Surface",2D)="white"{}
  _Normal("Relief",2D)="bump"{}
  _Arm("Occlusion roughness metal",2D)="white"{}
  _Tone("Tone",Vector)=(1,1,1,1)
  _Kind("Surface group",Float)=0
  _Bump("Relief strength",Float)=1
  _Cull("Cull",Float)=2
  _Cutoff("Cutoff",Float)=0
  _BaseColor("Base",Color)=(1,1,1,1)
 }
 SubShader {
 Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass {
 Tags{"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fragment _ _LIGHT_COOKIES
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
 #pragma multi_compile_fog
 #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
 TEXTURE2D(_Normal); SAMPLER(sampler_Normal);
 TEXTURE2D(_Arm); SAMPLER(sampler_Arm);
 float4 _GardenClimate,_CloudWindow,_SurfaceReservoirs;
 CBUFFER_START(UnityPerMaterial)
 float4 _Tone;
 float _Kind,_Bump;
 CBUFFER_END
 struct V{float4 clip:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 t:TEXCOORD2;float2 uv:TEXCOORD3;half fog:TEXCOORD4;half3 extra:TEXCOORD5;};
 V vert(float3 p:POSITION,float3 n:NORMAL,float4 t:TANGENT,float2 uv:TEXCOORD0){
    V o;o.p=TransformObjectToWorld(p);o.clip=TransformWorldToHClip(o.p);
    o.n=TransformObjectToWorldNormal(n);o.t=float4(TransformObjectToWorldDir(t.xyz),t.w*GetOddNegativeScale());
    o.uv=uv;o.fog=ComputeFogFactor(o.clip.z);o.extra=VertexLighting(o.p,o.n);return o;
 }
 half4 frag(V i):SV_Target{
    float3 p=i.p;
    half3 face=normalize(i.n);
    half3 view=GetWorldSpaceNormalizeViewDir(p);
    float2 uv=i.uv;
    if(_Kind==5)uv=p.xz*.415+float2(.031*sin(p.z*1.38),.023*cos(p.x*1.67));
    half3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb;
    half3 map=SAMPLE_TEXTURE2D(_Arm,sampler_Arm,uv).rgb;
    half3 relief=UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal,sampler_Normal,uv),_Bump);
    half3 tangent=SafeNormalize(i.t.xyz);
    half3 n=SafeNormalize(tangent*relief.x+cross(face,tangent)*i.t.w*relief.y+face*relief.z);
    half up=saturate(face.y);
    if(_Kind==5)n=SafeNormalize(face+half3(relief.x,0,relief.y)*.84);
    half stain=.51+.27*sin(p.x*2.38+p.z*1.65+p.y*.72)+.22*sin(p.z*3.97-p.x*.734+p.y*3.91);
    half foot=1-smoothstep(1.96,2.43+stain*.35,p.y);
    half skyAccess=saturate(.13+.60*up+.27*map.r);
    half retained=lerp(_SurfaceReservoirs.y,_SurfaceReservoirs.x,skyAccess);
    half wet=saturate(retained*(.21+.67*up+.20*stain)+.42*foot);
    half gray=dot(base,half3(.26,.64,.1));
    if(_Kind==1)base=lerp(base,gray.xxx,.67);
    if(_Kind==2)base=lerp(half3(.646,.577,.446),gray.xxx,.53)+.085*(base-gray);
    if(_Kind==3)base=lerp(half3(.65,.61,.528),gray.xxx,.54)+.18*(base-gray);
    if(_Kind==4)base=lerp(base,gray.xxx,.83);
    if(_Kind==7){
        // On individual slates the bevel, not a second atlas seam, supplies the edge occlusion.
        float row=frac((p.z+.627)/.359f);
        float lip=1-smoothstep(.75,.96,row);
        half grain=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.xz*.185).g;
        half blueGray=.143+.077*saturate(gray*2.3)+.049*grain;
        base=blueGray*lerp(.68,1,lip)*half3(.94,.956,.944);
        map.r=lerp(.88,1,map.r);
        map.g=lerp(.71,.87,map.g);
        n=SafeNormalize(lerp(face,n,.47));
    }
    if(_Kind==5)base=lerp(base,gray.xxx,.29);
    if(_Kind==6)base=lerp(half3(.214,.094,.041),half3(.038,.098,.088),smoothstep(.115,.38,gray))*(.69+gray);
    base*=_Tone.rgb*(.912+.152*stain);
    base*=lerp(half3(1,1,1),half3(.62,.69,.48),foot*(.53+.47*stain));
    if(_Kind==3){
        half grain=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv*4.7).g;
        half damp=(1-smoothstep(2.57,3.32+.31*stain,p.y))*(.49+.51*grain);
        base*=lerp(half3(1,1,1),half3(.585,.534,.44),damp);
        base*=.92+.16*grain;
        base*=.78+.22*smoothstep(0,.54,abs(p.y-7.74));
    }
    // Fade secondary relief before it becomes subpixel. Preserve the source tangent frame.
    float range2=dot(p-_WorldSpaceCameraPos,p-_WorldSpaceCameraPos);
    half proximity=1-smoothstep(8,114,range2);
    if(proximity>.001){
        float2 microUV=uv*(_Kind==1?float2(3.27,5.41):float2(4.61,4.61))+float2(.317,.753);
        half3 pores=UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal,sampler_Normal,microUV),.31);
        half3 grain=SAMPLE_TEXTURE2D(_Arm,sampler_Arm,microUV).rgb;
        half amount=proximity*(1-.61*wet)*(_Kind==7?.46:1);
        half3 secondary=_Kind==5?half3(pores.x,0,pores.y):tangent*pores.x+cross(face,tangent)*i.t.w*pores.y;
        n=SafeNormalize(n+amount*(secondary-n*dot(secondary,n)));
        map.g=lerp(map.g,grain.g,amount*.21);
        base*=1-amount*.21*(1-grain.r);
        wet=saturate(wet*(1+.57*(grain.g-map.g)));
    }
    base*=1-.31*wet;
    half smooth=saturate((1-map.g)*.76+.052+wet*(.29+.18*map.r));
    // The lower porch receives a warm return from the deck. Cool sky dominates the eaves.
    half porch=(1-smoothstep(5.9,7.2,abs(p.x+5)))*(1-smoothstep(2.95,3.75,abs(p.z-3.22)));
    half bounce=porch*exp2(-1.21*abs(p.y-2.56))*saturate(.76-face.y);
    half ao=lerp(.17,1,map.r);
    InputData d=(InputData)0;
    d.positionWS=p;d.normalWS=n;d.viewDirectionWS=view;d.shadowCoord=TransformWorldToShadowCoord(p);
    d.bakedGI=max(0,SampleSH(n))*lerp(.63,1,saturate(.54+face.y*.46));
    d.bakedGI+=bounce*SampleSH(half3(0,1,0))*half3(.74,.43,.21)*(1-.55*wet);
    d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
    d.vertexLighting=i.extra;d.shadowMask=1;
    SurfaceData surf=(SurfaceData)0;
    if(_Kind==6){surf.metallic=.72;smooth=.37+.19*map.r+.13*wet;}
    // Broken snow caps on open rail tops and roof courses. Keep the sheltered porch dry.
    if(_GardenClimate.w>.025 && up>.28){
        half edge=saturate(.43*stain+.29*map.r+.28*gray);
        half exposed=1-porch*(1-smoothstep(5.5,6.25,p.y));
        half cap=smoothstep(.31,.77,_GardenClimate.w*(.46+.53*edge)+.13*relief.y)*smoothstep(.32,.84,up)*exposed;
        base=lerp(base,half3(.717,.779,.842)*(.91+.12*gray),cap);
        smooth=lerp(smooth,.29,cap);surf.metallic*=1-cap;
        d.normalWS=SafeNormalize(lerp(n,face,.63*cap));
    }
    surf.alpha=1;surf.albedo=base;surf.normalTS=relief;surf.smoothness=smooth;surf.occlusion=ao;
    // Existing ARM and tangent detail decide where a film gathers; creases
    // stay rough and the vertical sides do not reflect like horizontal boards.
    half storm=_CloudWindow.w;
    half coat=0,opening=0;
    [branch] if(storm>.001){
        half pores=saturate(.46*stain+.34*map.r+.20*(1-map.g));
        coat=storm*saturate(.12+.70*up+.18*stain)*smoothstep(.22,.83,pores);
        opening=saturate(.31+.69*dot(face,_CloudWindow.xyz));
        half shelter=porch*(1-smoothstep(4.75,6.25,p.y));
        // The pavilion covers the centre span; the approaches take real rain.
        half span=(1-smoothstep(.82,1.22,abs(p.z-2)))*smoothstep(-.15,.48,p.x)*(1-smoothstep(11.55,12.22,p.x));
        half canopy=(1-smoothstep(1.49,2.48,abs(p.x-6)))*(1-smoothstep(1.39,2.52,abs(p.z-2)));
        half planks=span*up;
        coat=lerp(coat,storm*(.33+.61*smoothstep(.24,.68,pores))*(.74+.26*stain),planks);
        coat*=1-.80*max(shelter,canopy);
        surf.albedo*=1-coat*(_Kind==6?.07:.46);
        surf.smoothness=lerp(surf.smoothness,clamp(.66+.16*pores-.14*map.g,.49,.82),coat);
        d.normalWS=SafeNormalize(lerp(d.normalWS,face,.24*coat));
        d.bakedGI*=1+storm*(.22*opening-.12-.21*shelter);
        if(_Kind==6){surf.metallic=lerp(surf.metallic,.42,storm);surf.smoothness=lerp(surf.smoothness,.43,storm*.74);surf.albedo+=half3(.030,.027,.022)*storm*map.r;}
    }
    half4 c=UniversalFragmentPBR(d,surf);
    [branch] if(storm>.001&&range2<200){
        half3 R=reflect(-view,d.normalWS);
        half broad=pow(saturate(dot(R,_CloudWindow.xyz)),lerp(3.1,8.7,map.g));
        half grazing=pow(1-saturate(dot(d.normalWS,view)),3);
        c.rgb+=half3(.96,.959,.913)*coat*(.019+.108*grazing)*(.31+.69*broad)*(.28+.72*map.r);
        // Reuse URP's existing filtered environment probe, without rendering
        // another camera. Thinner films show the normal of the grain.
        [branch] if(coat>.19&&up>.51&&range2<94){
            half3 wetN=SafeNormalize(lerp(d.normalWS,face,.68*coat));
            half3 rw=reflect(-view,wetN);
            half rough=lerp(.43,.15,coat);
            half3 probe=GlossyEnvironmentReflection(rw,p,rough,1,d.normalizedScreenSpaceUV,true);
            half F=.029+.48*pow(1-saturate(dot(wetN,view)),3.2);
            half bank=pow(saturate(.42+.58*dot(rw,_CloudWindow.xyz)),2.7);
            half3 skyWindow=SampleSH(half3(0,1,0))*(.30+.81*bank);
            half3 filmLight=max(probe*.72,skyWindow);
            c.rgb=lerp(c.rgb,filmLight,coat*F*lerp(.68,1.31,map.r));
        }
    }
    c.rgb=MixFog(c.rgb,i.fog);return c;
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
