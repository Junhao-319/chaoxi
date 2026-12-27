Shader "Home/ApricotSky" {
Properties {
    _MainTex("Legacy source",2D)="grey"{}
    _Noon("Cumulus",2D)="grey"{}
    _RainPlate("Overcast",2D)="grey"{}
    _Evening("Afterglow",2D)="grey"{}
    _Exposure("Exposure",Float)=.85
    _Rotation("Rotation",Float)=0
}
SubShader {
 Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE3D(_VaporField); SAMPLER(sampler_VaporField);
 float4 _GardenSky;
 float3 _GardenSun;
 float _Exposure,_CloudSteps;
 struct V{float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
 V vert(float3 p:POSITION){V o;o.pos=TransformObjectToHClip(p);o.dir=p;return o;}
 float rnd(float2 p){float3 a=frac(p.xyx*float3(.1031,.103,.0973));a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
 float vapor(float3 p){return SAMPLE_TEXTURE3D_LOD(_VaporField,sampler_VaporField,p,0).r;}
 float4 _OrchardAir,_RainAir; float _ValleyFog;
 float3 lights(float3 ray,float freq,float chance,float seed,float pixel){
    // Sparse point sources on a stereographic sky. Integrate tiny discs over the pixel footprint.
    float2 p=ray.xz/max(.12,1+ray.y)*freq+seed;
    float2 cell=floor(p);
    float k=rnd(cell),lum=saturate(1-k/chance);
    float2 off=frac(p)-.19-.62*float2(rnd(cell+19),rnd(cell-7));
    float r2=dot(off,off);
    float w=min(.19,pixel*freq/max(.12,1+ray.y)*.53);
    float size=.0014+.0028*lum*lum;
    float psf=exp(-r2/(size+w*w))*size/(size+w*w);
    float temp=rnd(cell+13);
    float flicker=.88+.12*sin(_Time.y*(1.1+temp*3.7)+temp*171);
    return lerp(float3(.46,.7,1),float3(1,.797,.55),smoothstep(.55,.97,temp))*lum*lum*flicker*(psf+.026*exp(-r2*28));
 }
 float3 galaxy(float3 d,float hour,float pixel){
    float a=(hour-22)*.261799+_Time.y*.00011;
    float3 axis=normalize(float3(0,.57,.82));
    float3 q=d*cos(a)+cross(axis,d)*sin(a)+axis*dot(axis,d)*(1-cos(a));
    float c=dot(q,normalize(float3(.84,.21,-.49)));
    float ash=vapor(q*.88+.19),filament=vapor(q*3.61+ash*.138);
    float lanes=c+(ash-.43)*.223+(filament-.44)*.052;
    float shroud=exp(-abs(lanes)*5.9);
    float split=exp(-abs(lanes+.014)*35)*smoothstep(.31,.69,filament);
    float dust=shroud*(1-.92*split)*(.18+1.97*ash)*(.43+1.54*filament);
    float3 tint=lerp(float3(.008,.023,.048),float3(.046,.043,.053),smoothstep(.45,.74,ash));
    // Rotate only the star chart projection. Keep its singularity beneath the horizon.
    float2 zw=float2(q.y*.57+q.z*.82,q.y*.82-q.z*.57);
    float3 starDir=float3(q.x,zw.x,zw.y);
    return tint*dust+lights(starDir,52,.093,3,pixel)*2.94
        +lights(starDir,158,.172,41,pixel)*(.43+.87*dust)
        +lights(starDir,412,.52,11,pixel)*(.18+2.44*dust) +lights(starDir,736,.73,71,pixel)*(.116+2.81*dust);
 }
 float density(float3 p,float z,float cover){
    float shape=vapor(p);
    float edge=vapor(p*3.87+float3(.17,.23,_Time.y*.00033));
    float fine=vapor(p*11.73+edge*.093);
    float profile=smoothstep(0,.145,z)*(1-smoothstep(.41,1,z));
    return saturate((shape+.274*(edge-.45)+.106*(fine-.45)-.619+.405*cover-.142*(1-profile))*5.7)*profile;
 }
 half4 frag(V i):SV_Target{
    float3 d=unity_OrthoParams.w>.5?normalize(-UNITY_MATRIX_V[2].xyz):normalize(i.dir);
    float cover=_GardenSky.z,hour=_GardenSky.w;
    float3 sun=normalize(_GardenSun)*((hour<6||hour>18)?-1:1);
    float y=max(d.y,0),mu=saturate(dot(d,sun)),mm=saturate(dot(d,-sun));
    float dusk=1-smoothstep(.015,.43,abs(sun.y));
    float energy=smoothstep(-.197,.148,sun.y);
    float darkness=1-smoothstep(-.235,-.033,sun.y);
    float storm=smoothstep(.36,.96,cover);
    float snow=_OrchardAir.w,rain=_OrchardAir.z;
    float3 horizon=lerp(float3(.601,.725,.855),float3(1.34,.506,.218),dusk*(.32+.68*mu));
    float3 zenith=lerp(float3(.054,.184,.426),float3(.058,.062,.201),dusk);
    float3 sky=lerp(zenith,horizon,exp(-y*4.59));
    float3 gold=lerp(float3(1,.942,.833),float3(1,.399,.123),dusk);
    // The anti-solar rose belt sits between the earth shadow and the indigo sky.
    float belt=exp2(-180*(y-.162)*(y-.162))*dusk*(1-storm);
    sky+=belt*float3(.343,.067,.123)*(1-.71*mu);
    sky+=float3(.224,.058,.109)*dusk*exp2(-35*(y-.31)*(y-.31))*(.24+.76*mu);
    sky+=gold*(.206*pow(mu,6)+.86*pow(mu,58)+4.62*pow(mu,895));
    sky=lerp(sky,float3(.267,.323,.378)*(.9+.45*snow-.34*rain),storm*.93);
    sky*=.027+.973*energy;
    sky+=gold*(1-storm)*46*(1-smoothstep(.004,.0058,length(d-sun)))*smoothstep(-.014,.012,sun.y);
    float pixel=length(fwidth(d))*.674;
    if(darkness>.001){
        float3 night=float3(.0028,.0048,.0075)+exp(-y*6.1)*float3(.018,.028,.043);
        night+=galaxy(d,hour,pixel)*smoothstep(.017,.34,y)*(1-storm);
        float disk=1-smoothstep(.008,.0096,length(d+sun));
        // A procedural spherical albedo with broad maria, crater variations and limb shading; no painted moon plate.
        night+=float3(.59,.761,1)*(.021*pow(mm,14)+.076*pow(mm,358));
        [branch] if(disk>.001){
        float3 moon=-sun;float3 refAxis=abs(moon.y)>.95?float3(1,0,0):float3(0,1,0);float3 east=normalize(cross(refAxis,moon));float3 north=cross(moon,east);
        float2 lunar=float2(dot(d,east),dot(d,north))/.009;
        float face=sqrt(saturate(1-dot(lunar,lunar)));
        float3 body=float3(lunar,face);
        float maria=vapor(body*.72+float3(.17,.59,.28));
        float craters=vapor(body*6.7+float3(.33,.11,.82));
        float lunarAlbedo=lerp(.45,.86,smoothstep(.30,.65,maria))*(.86+.14*craters)*(.78+.22*face);
        night+=disk*float3(.96,.93,.855)*lunarAlbedo*1.13; }
        sky=lerp(sky,night,darkness);
    }
    // Wind shear between the thin ice layer and the lower cloud deck.
    float t=_Time.y;
    float3 wind=float3(.00137,0,.00057)*t;
    float3 ice=d/max(.14,y+.063)*float3(.235,.276,.85)+wind*.53;
    float cirrus=smoothstep(.48,.73,vapor(ice+vapor(ice*2.8)*.082)+.13*(vapor(ice*6)-.4));
    float3 scatter=lerp(float3(.008,.013,.026),gold*(.63+.36*mu),energy);
    sky=lerp(sky,scatter,cirrus*(.095+.27*cover)*smoothstep(.01,.24,y)*(1-.81*darkness));
    if(y>.002){
        int steps=(int)max(8.,_CloudSteps);
        float3 source=darkness>.5?-sun:sun;
        float view=rsqrt(y*y+.021);
        float3 base=d*view*(.39-.112*rain+.048*snow)+wind+float3(.14,.32,.61)+float3(.09*rain,.17*snow,.14*_ValleyFog);
        float3 delta=d*view*(.149+.095*rain+.044*cover);
        float3 ambient=lerp(float3(.004,.007,.014),lerp(float3(.294,.384,.527),float3(.206,.145,.207),dusk),energy);
        ambient*=1-.54*storm+.39*snow-.26*rain;
        float3 beam=lerp(float3(.019,.029,.056),gold*(1.13-.64*storm),energy);
        float forward=pow(saturate(dot(d,source)),12);
        float trans=1;float3 sum=0;
        float jitter=frac(52.982*frac(dot(i.pos.xy,float2(.06711056,.00583715))));
        [loop] for(int j=0;j<steps;j++){
            float z=(j+.37+.26*jitter)/steps;
            float3 p=base+delta*z;
            float mass=density(p,z,cover); mass=max(mass,.125*storm*smoothstep(.52,.91,z));
            if(mass<.002)continue;
            float shade=saturate((.59*vapor(p+source*.047)+.41*vapor(p+source*.099)-.574+.39*cover)*5.6);
            float deepShade=saturate((vapor(p+source*.157)-.54+.32*cover)*4);
            float penetration=exp(-(shade*2.23+.91*deepShade)*(1-z)-mass*.93);
            float silver=exp2(-mass*4.6)*saturate(1-shade)*(.13+1.36*forward);
            float3 lit=ambient*(.61+.66*z+.28*(1-mass))+beam*penetration*(.73+.54*z+1.28*forward);
            lit+=beam*silver*(.4+.92*dusk); lit+=float3(.096,.035,.104)*dusk*energy*(1-storm)*(1-penetration);
            float absorb=1-exp(-mass*(7+8*cover)*min(3.,view)/steps);
            sum+=trans*absorb*lit;
            trans*=1-absorb;
            if(trans<.012)break;
        }
        sky=lerp(sky,sum+sky*trans,smoothstep(.006,.116,y));
    }
    float3 air=lerp(float3(.023,.035,.059),lerp(horizon,float3(.428,.494,.558),storm),energy);
    air=lerp(air,_RainAir.rgb*1.21,_RainAir.w);
    sky=lerp(sky,air,exp(-y*(13-7*cover))*.83); sky=lerp(sky,air,_ValleyFog*(.59+.36*exp(-y*3)));
    return half4(sky*lerp(.88,1.09,_Exposure),1);
 }
 ENDHLSL
 }
}
}
