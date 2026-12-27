Shader "Home/Highland" {
 Properties { _StandMask("Tree shade",2D)="black"{} _Spray("Leaves",2D)="white"{}  _Kind("Terrain type",Float)=0 }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float _Kind;
 CBUFFER_END
 TEXTURE2D(_StandMask);SAMPLER(sampler_StandMask);
 TEXTURE2D(_Spray);SAMPLER(sampler_Spray);
 float4 _GardenClimate,_GardenSky,_RainAir;
 float _Phenology;
 struct V{float4 clip:SV_POSITION;float3 w:TEXCOORD0;float3 normal:TEXCOORD1;half3 dye:COLOR;float2 st:TEXCOORD2;};
 V vert(float3 p:POSITION,float3 n:NORMAL,half4 color:COLOR,float2 st:TEXCOORD0){
    V o;o.w=TransformObjectToWorld(p);o.clip=TransformWorldToHClip(o.w);o.normal=TransformObjectToWorldNormal(n);o.dye=color.rgb;o.st=st;return o;
 }
 float hashV(float2 p){float3 a=frac(p.xyx*.1031);a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
 float fb(float2 p){
    float2 f=frac(p),q=floor(p);f=f*f*(3-2*f);
    return lerp(lerp(hashV(q),hashV(q+float2(1,0)),f.x),lerp(hashV(q+float2(0,1)),hashV(q+1),f.x),f.y);
 }
 half4 frag(V i):SV_Target{
    float3 n=SafeNormalize(i.normal);
    float2 p=i.w.xz;
    float day=_GardenSky.x,cloud=_GardenSky.z,gold=_GardenSky.y;
    float autumn=saturate(1-abs(_Phenology-2));
    float3 pigment=0;
    float fine=fb(p*2.28+i.w.y*.7);
    float mottled=fb(p*.34);
    float patch=fb(p*.055);
    float distanceToEye=distance(_WorldSpaceCameraPos,i.w);
    if(_Kind>4.5){
        bool leaf=i.dye.g>i.dye.r*1.12;
        float grain=fb(float2(p.x*5.4+i.w.y*.76,p.y*5.9-i.w.y*.34));
        float twig=fb(float2(i.w.y*4.6+p.x*.65,p.y*2.8));
        if(_Kind>5.5){
            if(leaf){
                float winter=saturate(1-abs(_Phenology-3));
                // The new birches retain their silver actual branches while
                // their separately modeled leaf blades disappear through winter.
                clip(.68+.24*grain+.07*fine-1.04*winter);
                pigment=i.dye*(.65+.24*grain+.13*fine);
                pigment=lerp(pigment,pigment.g*float3(1.55,.74,.15),autumn*(.38+.58*patch));
            }else{
                float scars=step(.78,twig)*smoothstep(.20,.65,grain);
                pigment=i.dye*lerp(.74+.23*fine,.32,scars*.75);
            }
        }else{
            pigment=i.dye*(.58+.30*grain+.14*fine)*(leaf?lerp(.79,1.13,patch):1);
            if(leaf)n=normalize(n+float3(.28*(grain-.5),.17*(fine-.4),.26*(twig-.5)));
        }
    }else if(_Kind>3.5){
        float2 local=(i.st-float2(.285,.5))*float2(3.53,2.03);
        float crinkle=fb(i.st*float2(18,27)+i.w.xz*.88);
        float micro=fb(i.st*float2(37,48)+i.w.zx);
        float winter=saturate(1-abs(_Phenology-3));
        float fringe=1-dot(local,local)+.92*(crinkle-.5)+.84*(micro-.56);
        half4 twig=SAMPLE_TEXTURE2D(_Spray,sampler_Spray,i.st);
        clip(fringe*.59+.54*twig.a-.365-winter*.57);
        pigment=i.dye*(.324+.57*crinkle+.28*micro+.338*fine);
        n=normalize(n+float3(.66*(micro-.5),.36*(crinkle-.4),.58*(fine-.5)));
        pigment=lerp(pigment,pigment.g*float3(1.72,.637,.168),autumn*(.24+.714*patch));
    }else if(_Kind>2.5){
        float phase=hashV(floor(i.w.xz*.27));
        float on=1-smoothstep(.025+.21*phase,.304+.37*phase,day);
        float sleep=1-smoothstep(21+phase*2.62,24,_GardenSky.w+24*(1-step(6,_GardenSky.w)))*step(.36,phase);
        float3 lighted=lerp(float3(.051,.086,.109),float3(3.16,1.553,.411),on*sleep*(.54+.45*phase));
        return half4(lerp(lighted,lerp(float3(.41,.54,.62)*day,_RainAir.rgb,_RainAir.w),saturate(distanceToEye*.00173)),1);
    }else if(_Kind<.5){
       n=n.y<0?-n:n;
       float2 lane=mul(float2x2(.841,.54,-.54,.841),p)+float2(2,4)*patch;
       float2 st=lane/float2(37,22);
       float choice=hashV(floor(st));
       float border=min(abs(frac(st.x)-.5),abs(frac(st.y)-.5));
       float2 side=min(frac(st),1-frac(st));
       float hedgerow=1-smoothstep(.006,.024,min(side.x,side.y));
       pigment=lerp(float3(.071,.118,.049),float3(.267,.204,.102),choice*choice);
       pigment*=.68+.31*patch+.22*mottled+.1*fine+.023*cos(lane.x*3.5+mottled*5);
       
       pigment*=1-hedgerow*.48; pigment*=.86+.22*fb(p*.097+patch)+.13*fb(p*.56);
       pigment*=.74+.16*fb(p*.178);
    }else if(_Kind<1.5){
       float2 uv=float2(p.x+.426*p.y,i.w.y+.281*p.y)*1.32;
       half4 leaves=SAMPLE_TEXTURE2D(_Spray,sampler_Spray,uv);
       float grazing=abs(dot(n,GetWorldSpaceNormalizeViewDir(i.w)));
       float leafClump=fb(float2(p.x*3.7+i.w.y*.83,p.y*3.4-i.w.y*.65));
       if(i.dye.g>i.dye.r)clip(.58*grazing+leaves.a*.24+.29*fine+.21*leafClump-.435);
       pigment=i.dye*(.38+.28*fine+.16*mottled+.24*leaves.a+.29*leaves.g)*lerp(float3(.83,.92,.78),float3(1.06,1.02,.91),patch);
       n=normalize(n+float3(.44*(fine-.5),.34*leaves.g,.348*(mottled-.5)));
       pigment=lerp(pigment,pigment.g*float3(1.44,.685,.179),autumn*(.14+.79*patch));
    }else{
       n=n.y<0?-n:n;
       pigment=lerp(float3(.065,.101,.11),float3(.217,.209,.171),smoothstep(.13,.83,1-n.y+.24*mottled));
       float2 rock=p+float2(.32,-.16)*i.w.y;
       float strata=fb(float2(rock.x*.096+rock.y*.057,i.w.y*.79+patch*2.4));
       float ravine=abs(fb(rock*.157+patch*.68)-.5)*2;
       float scree=smoothstep(.18,.84,n.y+.22*(strata-.5));
       pigment=lerp(pigment,float3(.08,.129,.082),scree*.68);
       pigment*=(.51+.39*patch+.26*fine+.23*strata)*(.65+.49*ravine);
       float fissure=abs(fb(rock*.29+strata*.19)-.5);
       float seam=smoothstep(.08,.23,fissure);
       float exposure=smoothstep(.08,.83,1-n.y+.19*(strata-.5));
       pigment*=lerp(1,.76+.31*seam+.18*strata,exposure);
       pigment=lerp(pigment,pigment*float3(.72,.86,1.07),.48*(1-ravine));
       n=normalize(n+float3(strata-.5,ravine-.48,mottled-.5)*(.47-.26*scree));
    }
    float snow=smoothstep(.02,.67,_GardenClimate.w)*smoothstep(.08,.86,n.y+.42*fine-.25);
    pigment=lerp(pigment,float3(.79,.825,.87),snow);
    Light light=GetMainLight();
    float veil=fb(.019*p+float2(.024,.007)*_Time.y);
    float direct=saturate(.17+.83*dot(n,light.direction))*(.59+.23*veil);
    float3 color=pigment*(SampleSH(n)*.84+light.color*direct);
    if((_Kind>.5&&_Kind<1.5)||_Kind>3.5){
        float back=pow(saturate(dot(-light.direction,GetWorldSpaceNormalizeViewDir(i.w))),4);
        color+=light.color*pigment*float3(.34,.261,.093)*back*saturate(.58+.42*n.y)*(1-snow);
    }
    if(_Kind>1.5 && _Kind<2.5){
        float faceWet=saturate(.36+.56*n.y+.18*mottled);
        float ravineShadow=lerp(.62,1,smoothstep(.16,.68,fb(p*.055+fine*.06)));
        float3 cliff=lerp(float3(.43,.538,.593),float3(.727,.761,.724),faceWet);
        color*=lerp(cliff*ravineShadow,float3(.88,.92,.99),snow);
    }
    float contact=SAMPLE_TEXTURE2D(_StandMask,sampler_StandMask,(p+224)/448).r;
    float shade=SAMPLE_TEXTURE2D(_StandMask,sampler_StandMask,(p+224+light.direction.xz*4)/448).r;
    if(_Kind<.5)color*=1-.41*contact-.445*shade;
    float3 mist=lerp(float3(.024,.036,.066),lerp(float3(.581,.7,.81),float3(.73,.428,.289),gold),day);
    mist=lerp(mist,lerp(float3(.029,.038,.051),float3(.55,.59,.63),day),cloud*.76);
    float extinction=.00355+.004*cloud+.0038*_GardenClimate.z;
    float air=1-exp(-max(0,distanceToEye-34)*extinction);
    float valleys=exp2(-.064*max(0,i.w.y-4));
    float haze=gold*(1-.72*cloud)*smoothstep(24,130,distanceToEye);
    mist=lerp(mist,lerp(float3(.041,.049,.114),float3(.344,.359,.589),day),haze*(1-.54*valleys));
    air+=haze*(1-air)*(.08+.36*valleys);
    float crest=smoothstep(190,313,distanceToEye);
    float depthLayer=smoothstep(24,121,distanceToEye);
    float glen=depthLayer*exp2(-.042*max(0,i.w.y-5))*(.26+.74*veil);
    air+=(1-air)*(.117*crest+.19*glen*(.41+.59*gold));
    mist=lerp(mist,lerp(float3(.032,.051,.094),float3(.351,.46,.646),day),(.43*crest+.29*depthLayer)*(1-cloud));
    if(_Kind>1.5 && _Kind<2.5){
        float flank=smoothstep(181,280,distanceToEye);
        mist=lerp(mist,lerp(float3(.019,.036,.066),float3(.214,.327,.454),day),(.39-.17*flank)*(1-cloud));
        air*=.87+.13*flank;
    }
    float rainBand=smoothstep(0,.94,_RainAir.w);
    float cloudBase=exp2(-max(0,i.w.y-8)*.043);
    float woodland=(_Kind>.5&&_Kind<1.5)||_Kind>3.5?1:0;
    float3 underCloud=_RainAir.rgb*(.53+.31*cloudBase+.23*veil-.12*woodland);
    mist=lerp(mist,underCloud,rainBand);
    float sheets=fb(p*.032+float2(.008,.003)*_Time.y);
    air=lerp(air,1-exp2(-max(0,distanceToEye-34)*(.009+.012*sheets)),rainBand);
    color*=1-rainBand*(.18+.12*woodland);
    return half4(lerp(color,mist,air),1);
 }
 ENDHLSL
 }
 }
}
