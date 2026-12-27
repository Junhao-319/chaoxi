Shader "Home/ReflectedLight" {
 Properties { _Field("Room visibility",3D)=""{} }
 SubShader { Tags {"Queue"="Transparent-60" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
 Pass {
 Blend DstColor Zero
 ZWrite Off
 ZTest LEqual
 Offset -1,-1
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE3D(_Field);SAMPLER(sampler_Field);
 float4 _InteriorFlux;
 struct V { float4 clip:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; };
 V vert(float3 p:POSITION,float3 n:NORMAL){
    V o;o.world=TransformObjectToWorld(p);o.clip=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(n);return o;
 }
 half4 frag(V i):SV_Target{
    float3 p=i.world;
    float3 n=normalize(i.normal);
    float3 q=p+.085*n;
    float3 uv=(q-float3(-22.2,2.5,5.8))/float3(34.4,5.6,23.2);
    float3 d=min(uv,1-uv)*float3(34.4,5.6,23.2);
    float inside=smoothstep(.12,.28,min(d.x,d.z))*smoothstep(-.05,.17,d.y);
    half4 field=SAMPLE_TEXTURE3D(_Field,sampler_Field,uv);
    float ceiling=(p.x< -13.51||p.x>3.505)?5.931:7.62;
    float coving=exp(-abs(ceiling-p.y)*4.3)*(1-abs(n.y));
    float edge=field.r*(1-n.x*n.x)+field.g*(1-n.z*n.z);
    float indirect=field.b*_InteriorFlux.x;
    float lambert=field.a*_InteriorFlux.y;
    float floorBounce=exp(-abs(p.y-3.1)*1.3);
    float3 multiplier=float3(.754,.764,.782)+float3(.185,.082,.022)*floorBounce;
    multiplier+=indirect*lerp(float3(1.76,1.949,2.27),float3(2.68,1.51,.66),_InteriorFlux.z);
    multiplier+=indirect*_InteriorFlux.w*float3(.27,.36,.48)*floorBounce;
    multiplier+=lambert*float3(2.96,1.948,1.06);
    // Keep a cool sky fill in the window recesses and warm return close to the oak.
    float skyShare=saturate(indirect*1.83)*(1-.58*_InteriorFlux.z);
    multiplier+=float3(.031,.072,.125)*skyShare*(1-saturate(n.y));
    multiplier+=float3(.193,.085,.021)*lambert*floorBounce;
    multiplier*=max(.23,1-.834*edge-.493*coving);
    return half4(lerp(float3(1,1,1),multiplier,inside),1);
 }
 ENDHLSL
 }
 }
}
