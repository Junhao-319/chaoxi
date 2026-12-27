#ifndef HOME_CLOUD_FIELD40_INCLUDED
#define HOME_CLOUD_FIELD40_INCLUDED
// One spatial cloud density field for the view ray, directional-light column
// and the real world-space cookie. Inputs are world metres, not screen UVs.
float4 _CloudVolume40; // base altitude, slab thickness, horizontal frequency, extinction/m
float _CloudBoundPrune43;
TEXTURE2D(_CloudMacroSlice43);SAMPLER(sampler_CloudMacroSlice43);
TEXTURE2D(_CloudRegionSlice43);SAMPLER(sampler_CloudRegionSlice43);
float HomeCloudVapor40(float3 p){return SAMPLE_TEXTURE3D_LOD(_VaporField,sampler_VaporField,p,0).r;}
float HomeCloudDensity40(float3 world,float precise){
 float h=(world.y-_CloudVolume40.x)/_CloudVolume40.y;
 if(h<=0||h>=1)return 0;
 float cover=_GardenSky.z,storm=smoothstep(.42,.96,cover);
 float3 p=float3(world.x*_CloudVolume40.z,.245+h*.31,world.z*_CloudVolume40.z)+float3(_SkyTravel31.x+.13,0,_SkyTravel31.y+.47);
 p.xz+=float2(.09*_OrchardAir.z,.075*_OrchardAir.w);
 float2 macroUV=p.xz*.63+float2(.131,.721);
 float2 regionUV=p.xz*.29+float2(.407,.183);
 float macro,region;
 // Exact bilinear slices of the same R8 3-D source at the two constant
 // vertical coordinates. The 3-D detail, vertical envelope and erosion
 // continue to sample the original full volume at their actual positions.
 [branch]if(_CloudBoundPrune43>.5){macro=SAMPLE_TEXTURE2D_LOD(_CloudMacroSlice43,sampler_CloudMacroSlice43,macroUV,0).r;region=SAMPLE_TEXTURE2D_LOD(_CloudRegionSlice43,sampler_CloudRegionSlice43,regionUV,0).r;}
 else{macro=HomeCloudVapor40(float3(macroUV.x,.423,macroUV.y));region=HomeCloudVapor40(float3(regionUV.x,.619,regionUV.y));}
 float humidity=.78*macro+.22*region;
 float detail=HomeCloudVapor40(p*1.62+float3(.12,.09,.43));
 float tower=lerp(.56,.98,smoothstep(.32,.70,humidity));
 float ceiling=lerp(tower,.82+.12*region,storm);
 // Distinct low cloud base, dense body, and locally rounded billowing tops.
 float lower=storm*.112*smoothstep(.34,.72,region*.72+detail*.28);
 float base=smoothstep(.006+lower,lerp(.16,.105,storm)+lower,h);
 float cap=1-smoothstep(ceiling*lerp(.62,.78,storm),ceiling,h);
 float envelope=base*cap;
 float threshold=lerp(.574,.360,cover);
 float fallback=storm*.135*envelope*smoothstep(.29,.56,region);
 // The grain sample is bounded [0,1]. Neither a certainly empty voxel nor
 // a certainly saturated voxel can change its edge, including the exact
 // precise-detail branch. Keep a conservative margin around float rounding.
 float partial=humidity+.34*(detail-.46)-.093*(1-envelope);
 [branch]if(_CloudBoundPrune43>.5){
   if(partial+.143*.54<threshold-.000015)return fallback;
   if(partial-.143*.46>threshold+1/8.4+.000015)return max(envelope,fallback);
 }
 float grain=HomeCloudVapor40(p*5.31+detail*.118);
 float shape=humidity+.34*(detail-.46)+.143*(grain-.46)-.093*(1-envelope);
 float edge=saturate((shape-threshold)*8.4);
 if(precise>.5 && edge>.008 && edge<.97){
   float smaller=HomeCloudVapor40(p*12.45+float3(detail*.17,.17,grain*.19));
   shape-=.036*(1-smaller)*saturate(1-edge)*(.62+.38*(1-storm));
   edge=saturate((shape-threshold)*8.4);
 }
 return max(edge*envelope,storm*.135*envelope*smoothstep(.29,.56,region));
}
bool HomeCloudSlab40(float3 from,float3 direction,out float first,out float last){
 first=0;last=0;
 // A near-horizontal view or beam is limited by the shared atmospheric horizon.
 if(abs(direction.y)<.006)return false;
 float a=(_CloudVolume40.x-from.y)/direction.y;
 float b=(_CloudVolume40.x+_CloudVolume40.y-from.y)/direction.y;
 first=max(0,min(a,b));last=min(14000,max(a,b));
 return last>first+.05;
}
float HomeCloudColumn40(float3 from,float3 direction,int samples){
 float a,b;
 if(!HomeCloudSlab40(from,direction,a,b))return 0;
 float stepM=(b-a)/max(1,samples);
 float sum=0;
 [loop]for(int k=0;k<samples;k++){
   float3 at=from+direction*(a+(k+.5)*stepM);
   sum+=HomeCloudDensity40(at,0)*stepM*_CloudVolume40.w;
   if(sum>13)break;
 }
 return sum;
}
float HomeHG40(float mu,float g){
 return (1-g*g)*rsqrt(max(.018,1+g*g-2*g*mu))/max(.018,1+g*g-2*g*mu);
}
#endif
