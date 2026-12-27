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
 #include "Assets/Home3D/CloudField40.hlsl"
 TEXTURE3D(_CloudTauNear42);SAMPLER(sampler_CloudTauNear42);
 TEXTURE3D(_CloudTauFar42);SAMPLER(sampler_CloudTauFar42);
 float _CloudCacheValid42,_CloudCacheUse42;
 float4 _CloudCacheExtent42,_CloudCacheAdvect42;
 float HomeLightTau42(float3 world,float3 source){
    float tau=0;bool sampled=false;
    [branch]if(_CloudCacheValid42>.5&&_CloudCacheUse42>.5){
      float2 horizontal=world.xz+_CloudCacheAdvect42.xy-_CloudCacheExtent42.xy;
      float height=saturate((world.y-_CloudVolume40.x)/_CloudVolume40.y);
      float2 f=horizontal/_CloudCacheExtent42.w+.5;
      if(min(min(f.x,f.y),min(1-f.x,1-f.y))>.004){
       float2 near=horizontal/_CloudCacheExtent42.z+.5;
       float edge=min(min(near.x,near.y),min(1-near.x,1-near.y));
       float nearWeight=smoothstep(.012,.068,edge);
       if(nearWeight>.999){tau=SAMPLE_TEXTURE3D_LOD(_CloudTauNear42,sampler_CloudTauNear42,float3(near,height),0).r;}
       else{
        tau=SAMPLE_TEXTURE3D_LOD(_CloudTauFar42,sampler_CloudTauFar42,float3(f,height),0).r;
        if(nearWeight>.001){float detail=SAMPLE_TEXTURE3D_LOD(_CloudTauNear42,sampler_CloudTauNear42,float3(near,height),0).r;tau=lerp(tau,detail,nearWeight);}
       }
       sampled=true;
      }
    }
    [branch]if(!sampled)tau=HomeCloudColumn40(world+source*3.5,source,4);
    return tau;
 }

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
    // The actual world-space ray intersects the same slab used by the
    // directional cookie. Light attenuation integrates along a second ray
    // towards the solar/moon source through the stratified 3-D density.
    float cloudFirst,cloudLast;
    if(y>.006&&HomeCloudSlab40(_WorldSpaceCameraPos,d,cloudFirst,cloudLast)){
        int steps=(int)max(8.,_CloudSteps);
        float stepM=(cloudLast-cloudFirst)/steps;
        float3 source=darkness>.5?-sun:sun;
        float cosAngle=dot(d,source);
        float phase=clamp(.38+.31*HomeHG40(cosAngle,.57)+.105*HomeHG40(cosAngle,.84),.39,3.1);
        float forward=pow(saturate(cosAngle),15);
        float3 ambient=lerp(float3(.008,.016,.033),lerp(float3(.285,.370,.515),float3(.195,.159,.253),dusk),energy);
        ambient*=lerp(1,.65,storm)*(1+.23*snow-.14*rain);
        float3 beam=lerp(float3(.034,.064,.117),gold*(1.12-.54*storm),energy);
        float trans=1;float3 sum=0;
        float lightTau=0;int lastLight=-100;
        float jitter=frac(52.982*frac(dot(i.pos.xy,float2(.06711056,.00583715))));
        [loop] for(int j=0;j<steps;j++){
            float travel=cloudFirst+(j+.46+.18*(jitter-.5))*stepM;
            float3 p=_WorldSpaceCameraPos+d*travel;
            float z=saturate((p.y-_CloudVolume40.x)/_CloudVolume40.y);
            float density=HomeCloudDensity40(p,1);
            if(density<.0015)continue;
            // A shadow sample is shared with its adjacent view step; the
            // light ray still crosses actual cloud density at four positions.
            if(j-lastLight>1){float next=HomeLightTau42(p,source);lightTau=lastLight<0?next:lerp(lightTau,next,.79);lastLight=j;}
            float direct=exp(-lightTau);
            float indirect=exp(-lightTau*.235)*(.25+.13*storm);
            float silver=exp(-density*4.5)*exp(-lightTau*.53)*(.10+.78*forward);
            float3 light=ambient*(.57+.63*z+.15*(1-density));
            light+=beam*(direct*(.49+.74*phase)+indirect*(.49+.24*z)+silver*(.47+.62*dusk));
            light+=dusk*energy*float3(.051,.024,.063)*(1-storm)*(1-direct)*.55;
            float absorption=1-exp(-density*_CloudVolume40.w*stepM);
            sum+=trans*absorption*light;trans*=1-absorption;
            if(trans<.009)break;
        }
        sky=lerp(sky,sum+sky*trans,smoothstep(.012,.083,y));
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
