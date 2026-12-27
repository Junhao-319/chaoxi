Shader "Home/Precipitation" {
 Properties { _Ice("Snow",Float)=0 }
 SubShader { Tags {"Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
 Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 float _Ice;float4 _GardenSky,_OrchardAir;
 struct V{float4 pos:SV_POSITION;float2 st:TEXCOORD0;float3 world:TEXCOORD1;float2 depth:TEXCOORD2;half4 color:COLOR;};
 V vert(float3 p:POSITION,float2 st:TEXCOORD0,half4 color:COLOR){
    V o;o.world=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.world);
    o.depth=float2(-TransformWorldToView(o.world).z,distance(_WorldSpaceCameraPos,o.world));o.st=st;o.color=color;return o;
 }
 half4 frag(V i):SV_Target{
    float2 q=i.st*2-1;
    float2 pixel=fwidth(q);
    float raw=SampleSceneDepth(i.pos.xy/_ScaledScreenParams.xy);
    float z=unity_OrthoParams.w>.5?LinearDepthToEyeDepth(raw):LinearEyeDepth(raw,_ZBufferParams);
    float fade=saturate((z-i.depth.x)*7)*smoothstep(.42,1.84,i.depth.y)*(1-smoothstep(8,17,i.depth.y));
    float focus=1-smoothstep(.7,3.4,i.depth.y);
    float opacity;
    if(_Ice<-.5){
       float r=length(q);opacity=(1-smoothstep(.39,.82,r))*(.46+.51*exp2(-dot(q-float2(-.17,.19),q-float2(-.17,.19))*18));
    }else if(_Ice>.5){
       // Uneven lobes and a soft focus skirt, with the fine contours filtered at distance.
       float angle=atan2(q.y,q.x+.00001);
       float radius=length(q);
       float arms=.5+.5*cos(6*angle+i.color.r*3.4);
       float lobes=.12*arms*arms+.037*cos(3*angle+i.color.g*5)+.026*cos(12*angle);
       float tumbling=.9+.1*cos(i.world.x*3.8+i.world.z*2.2+_Time.y*1.6);
       radius*=tumbling;
       float edge=.536+lobes*(1-saturate(max(pixel.x,pixel.y)*1.5));
       float width=.14+.18*focus+.14*saturate(pixel.x);
       opacity=.81*(1-smoothstep(edge-width,edge+width,radius))+.16*exp2(-4*radius*radius);
    }else{
       // Stretched particles can have either UV axis along their velocity.
       float2 uv=pixel.x>pixel.y?q:q.yx;
       float ends=1-smoothstep(.32,1,abs(uv.y));
       float streak=exp2(-uv.x*uv.x*lerp(15,6,focus));
       float bead=exp2(-dot(float2(uv.x,5*(uv.y-.42)),float2(uv.x,5*(uv.y-.42)))*5);
       opacity=ends*(.69*streak+.28*bead)*(1-.46*focus);
    }
    clip(opacity*fade-.003);
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    float back=pow(saturate(dot(sun.direction,-GetWorldSpaceNormalizeViewDir(i.world))),7);
    half3 sky=max(.015,SampleSH(half3(0,1,0)));
    half3 light=sky*.66+sun.color*sun.shadowAttenuation*(.066+.19*back);
    half3 tint=lerp(half3(.068,.104,.169),half3(.41,.497,.604),_GardenSky.x);
    half glint=_Ice<-.5?.24*back*sun.shadowAttenuation:.0;
    return half4(tint+light+saturate(_Ice)*.097*_GardenSky.x+glint,opacity*fade*i.color.a);
 }
 ENDHLSL
 }
 }
}
