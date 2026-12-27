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
 float4 _OrchardAir,_RainAir,_SkyTravel31; float _ValleyFog;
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

 // Stratified cloud volume: a broad horizontally coherent water-content field
 // provides coverage, a vertical envelope sets cloud base and billowing tops,
 // and 3-D noise erodes the edge. There is no painted sky plate.
 float density(float3 p,float z,float cover,float regional){
    float macro=vapor(float3(p.x*.63+.131,.423,p.z*.63+.721));
    float moisture=.78*macro+.22*regional;
    float cell=vapor(p*1.46+float3(.12,.09,.43));
    float edge=vapor(p*5.31+cell*.118);
    float storm=smoothstep(.42,.96,cover);
    float tower=lerp(.58,.975,smoothstep(.37,.66,moisture));
    float cap=lerp(tower,.82+.12*regional,storm);
    float profile=smoothstep(.006,.155,z)*(1-smoothstep(cap*.69,cap,z));
    float shape=moisture+.34*(cell-.46)+.127*(edge-.46);
    float threshold=lerp(.567,.365,cover);
    float bulk=saturate((shape-threshold-.087*(1-profile))*6.14)*profile;
    return max(bulk,storm*.15*profile*smoothstep(.30,.56,regional));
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
    float3 horizon=lerp(float3(.626,.754,.887),float3(1.10,.556,.285),dusk*(.23+.73*mu));
    float3 zenith=lerp(float3(.067,.208,.462),float3(.034,.062,.163),dusk*.91);
    float3 sky=lerp(zenith,horizon,exp(-y*4.59));
    float3 gold=lerp(float3(1,.942,.833),float3(1,.399,.123),dusk);
    // The anti-solar rose belt sits between the earth shadow and the indigo sky.
    float belt=exp2(-180*(y-.162)*(y-.162))*dusk*(1-storm);
    sky+=belt*float3(.19,.059,.105)*(1-.71*mu);
    sky+=float3(.135,.046,.083)*dusk*exp2(-35*(y-.31)*(y-.31))*(.24+.76*mu);
    sky+=gold*(.206*pow(mu,6)+.86*pow(mu,58)+3.75*pow(mu,895));
    float3 deck=lerp(float3(.30,.352,.412),float3(.15,.192,.249),y);deck*=.91+.66*snow-.23*rain;sky=lerp(sky,deck,storm*.94);
    sky*=.027+.973*energy;
    sky+=gold*(1-storm)*46*(1-smoothstep(.004,.0058,length(d-sun)))*smoothstep(-.014,.012,sun.y);
    float pixel=length(fwidth(d))*.674;
    if(darkness>.001){
        float3 night=float3(.0042,.0069,.0128)+exp(-y*5.5)*float3(.019,.032,.053);
        night+=galaxy(d,hour,pixel)*smoothstep(.017,.34,y)*(1-storm);
        float disk=1-smoothstep(.0091,.0105,length(d+sun));
        // A procedural spherical albedo with broad maria, crater variations and limb shading; no painted moon plate.
        night+=float3(.59,.761,1)*(.025*pow(mm,14)+.083*pow(mm,358));
        [branch] if(disk>.001){
        float3 moon=-sun;float3 refAxis=abs(moon.y)>.95?float3(1,0,0):float3(0,1,0);float3 east=normalize(cross(refAxis,moon));float3 north=cross(moon,east);
        float2 lunar=float2(dot(d,east),dot(d,north))/.010;
        float face=sqrt(saturate(1-dot(lunar,lunar)));
        float3 body=float3(lunar,face);
        float maria=vapor(body*.72+float3(.17,.59,.28));
        float craters=vapor(body*6.7+float3(.33,.11,.82));
        float lunarAlbedo=lerp(.45,.86,smoothstep(.30,.65,maria))*(.86+.14*craters)*(.78+.22*face);
        night+=disk*float3(.96,.93,.855)*lunarAlbedo*1.13; }
        sky=lerp(sky,night,darkness);
    }

    // An elevated slab gives consistent perspective. The small world-origin
    // term gives actual parallax while walking; the integrated wind is shared
    // with the ground cloud-shadow cookie.
    float3 wind=float3(_SkyTravel31.x,0,_SkyTravel31.y);
    float3 origin=float3(_WorldSpaceCameraPos.x*.00031,0,_WorldSpaceCameraPos.z*.00031);
    float3 ice=d/max(.17,y+.105)*float3(.31,.19,.66)+wind*.48+origin*.36;
    float ca=vapor(ice+vapor(ice*2.52)*.093);
    float cb=vapor(ice*3.17+float3(.48,.13,.27));
    float cirrus=smoothstep(.52,.77,ca+.12*(cb-.5));
    float3 scatter=lerp(float3(.010,.015,.031),gold*(.71+.25*mu),energy);
    sky=lerp(sky,scatter,cirrus*(.061+.12*cover)*smoothstep(.018,.23,y)*(1-.84*darkness));
    if(y>.002){
        int steps=(int)max(8.,_CloudSteps);
        float3 source=darkness>.5?-sun:sun;
        float view=rcp(max(.15,y+.087));
        float3 base=float3(d.x*view*.31,.245,d.z*view*.31)+wind+origin+float3(.13,.0,.47);
        base.xz+=float2(.09*rain,.075*snow);
        float3 delta=float3(d.x*view*(.151+.076*storm),.27+.072*storm,d.z*view*(.151+.076*storm));
        float regional=vapor(float3(base.x*.29+.407,.619,base.z*.29+.183));
        float3 ambient=lerp(float3(.005,.009,.020),lerp(float3(.337,.414,.534),float3(.205,.172,.23),dusk),energy);
        ambient*=1-.38*storm+.31*snow-.22*rain;
        float3 beam=lerp(float3(.022,.038,.072),gold*(1.13-.60*storm),energy);
        float forward=pow(saturate(dot(d,source)),12);
        float trans=1;float3 sum=0;
        // Screen-stable stratified jitter without high-frequency blue-noise stripes.
        float jitter=frac(52.982*frac(dot(i.pos.xy,float2(.06711056,.00583715))));
        [loop] for(int j=0;j<steps;j++){
            float z=(j+.44+.12*jitter)/steps;
            float3 p=base+delta*z;
            float mass=density(p,z,cover,regional);
            if(mass<.0015)continue;
            float3 ahead=p+source*.076;
            float canopy=vapor(float3(ahead.x*.63+.131,.423,ahead.z*.63+.721));
            float litEdge=vapor(ahead*1.46+float3(.12,.09,.43));
            float shade=saturate((.71*canopy+.29*litEdge-.529+.28*cover)*5.12);
            float deepShade=saturate((vapor((p+source*.142)*1.46+float3(.12,.09,.43))-.45+.18*cover)*4);
            float penetration=exp(-(shade*2.05+.79*deepShade)*(1-z)-mass*.97);
            float silver=exp2(-mass*4.7)*saturate(1-shade)*(.12+1.14*forward);
            float3 lit=ambient*(.54+.67*z+.26*(1-mass))+beam*penetration*(.69+.68*z+.96*forward);
            lit+=beam*silver*(.4+.73*dusk);
            lit+=float3(.066,.028,.068)*dusk*energy*(1-storm)*(1-penetration);
            float absorb=1-exp(-mass*(7.4+8.2*cover)*min(3.45,view)/steps);
            sum+=trans*absorb*lit;trans*=1-absorb;
            if(trans<.013)break;
        }
        sky=lerp(sky,sum+sky*trans,smoothstep(.008,.105,y));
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
