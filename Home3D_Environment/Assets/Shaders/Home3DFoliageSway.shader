Shader "Home/FoliageSway" {
Properties {
 _BaseMap("Albedo",2D)="white"{}
 [Normal] _BumpMap("Leaf veins",2D)="bump"{}
 _LaneMask("Path footprint",2D)="black"{}
 _Fern("Scanned fern",Float)=0
}
SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest"}
 Cull Off
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
 TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_LaneMask); SAMPLER(sampler_LaneMask);
 CBUFFER_START(UnityPerMaterial)
 float _Fern;
 CBUFFER_END
 float4 _PicnicRug; float4 _RillBounds; TEXTURE2D(_RillFootprint);SAMPLER(sampler_RillFootprint);float4 _OrchardAir;float4 _GardenClimate,_CloudWindow,_PitchedCanvas,_RabbitFloor,_SeedhouseFloor;float _Phenology; TEXTURE2D(_DriftMap);SAMPLER(sampler_DriftMap);
 float4 _BorderLamps[6];float4 _Home3DPlayerPos,_Home3DRelease;
 struct A {float3 p:POSITION; float3 n:NORMAL; half4 c:COLOR; float4 tangent:TANGENT; float2 uv:TEXCOORD0; float4 root:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; float2 uv:TEXCOORD2;half lamp:TEXCOORD3; half3 tangentWS:TEXCOORD4; half2 bladeUV:TEXCOORD5;};
 V vert(A a){
  UNITY_SETUP_INSTANCE_ID(a);
  V o;
  float3 w=TransformObjectToWorld(a.p);
  float3 base=TransformObjectToWorld(_Fern>0?float3(0,0,0):a.root.xyz);
  if(_Fern<0 && _Fern>-.8 && ((abs(base.x)<2 && base.z> -31 && base.z<2) || (abs(base.z-2)<1.5 && abs(base.x)<16))){
    float2 st=(base.xz+float2(18,32))/36;
    float under=SAMPLE_TEXTURE2D_LOD(_LaneMask,sampler_LaneMask,st,1).r;
    w=lerp(w,base-float3(0,.04,0),smoothstep(.04,.55,under));
  }
  float h=max(0,w.y-base.y);
  float k=saturate(h/(_Fern>1?max(1.2,abs(h)*.5+3.8):_Fern>0?.55:max(.03,a.root.w)));
  float t=_Time.y;
  float phase=dot(base.xz,float2(1.26,.71))-t*2.1;
  float gust=.52+.36*sin(phase*.47)+.12*sin(phase*1.8+t);
  float2 wind=float2(.14+.21*sin(phase),.12*cos(phase*.81+t*.36))*gust;
  wind+=.026*sin(w.zx*6+t*5+k*2);
  wind*=max(.29,_GardenClimate.y); if(_Fern<0&&_Fern>-.8){float swell=sin(dot(base.xz,float2(2.39,.78))-1.92*t);wind*=(_Fern<-.35?1.21:.85)*(.89+.28*swell);}
  wind=wind.x*_OrchardAir.xy+wind.y*float2(-_OrchardAir.y,_OrchardAir.x);
  float2 d=base.xz-_Home3DPlayerPos.xz;
  float r=_Home3DPlayerPos.w>0?_Home3DPlayerPos.w:1.3;
  float press=max(step(.001,_Home3DPlayerPos.w),_Home3DRelease.w)*(1-smoothstep(.12,1,length(d)/max(.001,r)))*(1-smoothstep(.32,.95,abs(base.y-_Home3DPlayerPos.y)));
  float angle=press*(.54+.94*k);
  if(_Fern>1){wind*=.029+.038*k;wind+=.0031*sin(w.zx*4.1+t*3.1);angle=0;} if(_Fern<-.8){wind*=.246+.213*k;angle*=.086;}
  w.xz+=h*(wind*(.28+.72*k)+sin(angle)*d*rsqrt(dot(d,d)+.0003));
  w.y-=h*(1-cos(angle)+.45*dot(wind,wind)*k);
  if(_Fern<-.8){w.y-=h*.165*_GardenClimate.w*k;} if(_Fern>-.8 && _Fern<1.5 && _GardenClimate.w>.005){float pack=SAMPLE_TEXTURE2D_LOD(_DriftMap,sampler_DriftMap,w.xz/160+.5,0).r;w.y-=h*smoothstep(.035,.58,pack)*.98;}if(_PitchedCanvas.w>.001 && _Fern<1.5){float2 inside=float2(1.29,1.51)-abs(w.xz-_PitchedCanvas.xz);float cover=smoothstep(-.047,.046,min(inside.x,inside.y))*_PitchedCanvas.w;w.y=lerp(w.y,min(w.y,_PitchedCanvas.y-.018),cover);}if(_RabbitFloor.w>.5 && _Fern<1.5 && all(abs(w.xz-_RabbitFloor.xz)<float2(.478,.330))){w.y=min(w.y,_RabbitFloor.y-.014);}if(_SeedhouseFloor.w>.5 && _Fern<1.5 && w.y<_SeedhouseFloor.y+.74 && all(abs(w.xz-_SeedhouseFloor.xz)<float2(1.785,2.145))){w.y=min(w.y,_SeedhouseFloor.y-.021);}if(_RillBounds.z>.001 && _Fern<1.5){float2 st=(w.xz-_RillBounds.xy)*_RillBounds.zw;if(all(st>0)&&all(st<1)){float2 cut=SAMPLE_TEXTURE2D_LOD(_RillFootprint,sampler_RillFootprint,st,0).rg;float dirt=cut.y*5;if(w.y<dirt+.81)w.y=lerp(w.y,min(w.y,dirt-.028),cut.x);}}if(_PicnicRug.w>.002 && _Fern<1.5 && w.y<_PicnicRug.y+.74){float2 d=w.xz-_PicnicRug.xz;if(abs(d.x)<1.019 && d.y<.818 && d.y>.82-1.64*_PicnicRug.w)w.y=min(w.y,_PicnicRug.y-.073);}o.w=w;o.p=TransformWorldToHClip(w);o.n=TransformObjectToWorldNormal(a.n);
  o.bladeUV=a.root.xy;
  if(_Fern>2.5 && a.root.w>.5 && a.uv.x>=0){
     float tip=a.root.y*a.root.y;
     float pulse=sin(t*(3.1+2.1*a.c.r)+phase*.42+a.c.b*17);
     float deflect=tip*(.002+.009*gust)*pulse*clamp(_GardenClimate.y,.14,1.4);
     o.w+=o.n*deflect;
     o.w.y-=tip*.006*_OrchardAir.z;
     o.p=TransformWorldToHClip(o.w);
  }
  o.lamp=0; o.tangentWS=TransformObjectToWorldDir(a.tangent.xyz,false);
  if(_Fern<-.8){
    [unroll] for(int t0=0;t0<6;t0++){
        float3 delta=_BorderLamps[t0].xyz-w;
        float d2=dot(delta,delta);
        o.lamp+=_BorderLamps[t0].w*saturate(1-d2*.06)*(.29+.55*abs(dot(o.n,delta)*rsqrt(d2+.001)))/(d2+.68);
    }
  }
  o.c=half4(_Fern>2.5?a.c.rgb:a.c.rgb*a.c.rgb,k);o.uv=a.uv;return o;
 }
 void WinterStem(V i){if(_Fern<-.8 && i.uv.x<3.5){float dormant=saturate(1-min(abs(_Phenology-3),abs(_Phenology+1)));clip(.92-dormant-.26*saturate(i.uv.x*.38)-.087*sin(i.w.y*16));}}
 half4 frag(V i):SV_Target{ WinterStem(i);
  half3 c=i.c.rgb;
  if(_Fern>1.5){float leafSeason=min(abs(_Phenology-3),abs(_Phenology+1));float loss=(_Fern>2.5 && i.c.g<.99)?i.c.g:frac(sin(dot(floor(i.w.xz*2.53),float2(33,7)))*2344);clip(leafSeason-.714+loss*.723);}
  bool twig=_Fern>2.5 && i.uv.x<0; if(_Fern>0 && !twig){
   half4 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
   clip(tex.a-(_Fern>1?(.24+.1*saturate(1-min(abs(_Phenology-3),abs(_Phenology+1)))):.32));c=tex.rgb;
   if(_Fern>1){clip(.84-min(tex.r,min(tex.g,tex.b)));float leafLight=.83+.13*sin(i.w.x*.96+i.w.y*1.44)+.084*sin(i.w.z*3.84);c*=lerp(float3(.49,.76,.614),float3(.84,.957,.594),saturate(.5+.28*sin(i.w.x*2.331+i.w.z*1.76)+.22*sin(i.w.y*3.41)))*leafLight;}
  }
  Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
  l.color*=SampleMainLightCookie(i.w);
  half3 n=SafeNormalize(i.n);
  half back=pow(saturate(dot(-l.direction,GetWorldSpaceNormalizeViewDir(i.w))),3);
  float3 climate=_GardenClimate.xyz;
  float leaf=saturate((c.g-c.r)*9);
  float variation=.5+.32*sin(i.w.x*.77+i.w.z*.39)+.18*sin(i.w.y*1.4-i.w.x*.315);
  float spring=saturate(1-min(_Phenology,4-_Phenology));
  c*=lerp(1,float3(1.14,1.08,.91),leaf*spring);
  float autumn=saturate(1-abs(_Phenology-2));if(autumn>0)c=lerp(c,c.g*lerp(float3(1.52,.364,.079),float3(1.776,1.185,.248),variation),autumn*leaf*(.23+.76*smoothstep(.17,.76,variation)));
  c*=lerp(float3(1,1,1),(_Fern>2?float3(.57,.72,.89):float3(.87,.71,.64)),saturate(1-min(abs(_Phenology-3),abs(_Phenology+1))));
  c*=1-.18*climate.z;
  float frost=saturate((_GardenClimate.w-.025)*1.32);
  float pockets=.54+.26*sin(i.w.x*12+i.w.z*3)+.18*sin(i.w.z*18-i.w.y*4);
  float dust=smoothstep(.1,.92,frost+.35*pockets-.26)*smoothstep(-.08,.73,n.y+.17*pockets);
  float snowTop=saturate(.26+.55*n.y+.19*pockets);
  c=lerp(c,lerp(float3(.572,.65,.753),float3(.848,.858,.835),snowTop),dust);
  if(_Fern<0&&_Fern>-.8){
    float2 q=i.w.xz;
    float variation=.52+.29*sin(q.x*1.64+.6*sin(q.y*1.32))+.19*sin(q.y*2.6+q.x*.76);
    half3 eye=GetWorldSpaceNormalizeViewDir(i.w);
    float3 blade=SafeNormalize(n*float3(.57,.21,.57)+float3(0,.745,0));
    half bead=pow(saturate(dot(blade,SafeNormalize(l.direction+eye))),42);
    float rootShade=lerp(.68,1.02,smoothstep(0,.78,i.uv.y));
    float meadow=saturate(.57+.28*sin(q.x*.82+sin(q.y*1.53))+.15*sin(q.y*2.73));
    c*=lerp(float3(.82,.949,.927),float3(1.16,1.028,.861),meadow)*rootShade;
    float shaft=1-smoothstep(.012,.11+fwidth(i.uv.x),abs(i.uv.x-.5));
    float sunward=saturate(dot(blade,l.direction));
    float transmitted=pow(saturate(dot(-eye,l.direction)),4)*i.c.a;
    half3 sun=l.color*l.shadowAttenuation*(.111+.379*sunward+transmitted*half3(.981,.712,.216));
    c*=lerp(float3(.74,.846,.789),float3(1.06,1,.831),variation);
    return half4(c*(.53+.52*i.c.a)*(1+.146*shaft)*(SampleSH(blade)*.93+sun+.035)+bead*l.color*l.shadowAttenuation*(.001+.014*climate.z)*i.c.a,1);
  }
  if(_Fern<-.8){
   float2 st=i.uv;
   float petal=step(1.5,st.x)*(1-step(3.5,st.x));
   float blade=1-step(1.5,st.x);
   float across=abs(st.x-2*petal-.5)*2;
   float aa=max(.004,fwidth(across));
   float rib=1-smoothstep(.013,.036+aa,across);
   float vein=abs(frac(6.15*st.y-.82*across-.17*across*across)-.5);
   float capillary=(1-smoothstep(.014,.056+aa,vein))*(1-across)*saturate(1-6*aa);
   float grain=sin(st.y*117+sin(across*51)*.62)*sin(across*224)*saturate(1-aa*24);
   c*=1+(.58*rib+.39*capillary+.041*grain)*blade;
   c*=1+petal*(.047*cos(across*22+4*st.y)+.03*grain);
   c=lerp(c,c*float3(1.065,.873,.781),petal*(1-st.y));
   c=lerp(c,c.g*float3(1.14,.88,.414),petal*autumn*.53);
   float3 eye=GetWorldSpaceNormalizeViewDir(i.w);
   half wet=_GardenClimate.z;
   half3 N=dot(n,eye)<0?-n:n;
   half ndl=dot(N,l.direction);
   half3 trans=lerp(half3(.49,.63,.194),half3(.93,.795,.712),petal);
   half3 sun=l.color*l.shadowAttenuation;
   half3 sky=max(SampleSH(N),.014)*(.84+.11*N.y);
   float veinSet=sin(across*42+st.y*2.31+sin(st.y*14)*.57);
   float margin=smoothstep(.57,.99,across);
   float silk=petal*saturate(1-aa*14);
   c*=1+silk*(.043*veinSet+.095*margin);
   c*=lerp(1,float3(.955,.913,.891),wet*petal);
   half3 diffuse=sun*(.095+.603*saturate(ndl)+trans*saturate(-ndl)*(.447+.266*back));
   half shine=pow(saturate(dot(N,SafeNormalize(l.direction+eye))),lerp(26,76,wet));
   float edgeLight=petal*margin*back*(1-.6*wet);
   diffuse+=sun*half3(.32,.189,.096)*edgeLight;
   float dew=0;
   if(wet>.04 && st.x<3.5 && dot(i.w-_WorldSpaceCameraPos,i.w-_WorldSpaceCameraPos)<32){
       float2 coord=st*float2(3.4,4.2)+float2(4.18,1.73);
       float2 cell=floor(coord);
       float random=frac(sin(dot(cell,float2(31.15,12.39)))*1463.1);
       float2 v=frac(coord)-.5+.21*float2(sin(random*58),cos(random*17));
       float size=.069+.118*random;
       float dist=length(v);
       float aaD=max(.017,fwidth(dist));
       float drop=(1-smoothstep(size-aaD,size+aaD,dist))*smoothstep(.2,.79,random)*saturate(1-aaD*2.3);
       c*=1-.23*drop*wet;
       float2 offset=v/size-float2(.26,.32);
       dew=drop*(.56*exp2(-dot(offset,offset)*6)+.14*smoothstep(.54,1,dist/size))*wet;
   }
   [branch] if(_CloudWindow.w>.003){
      half skybead=pow(saturate(dot(reflect(-eye,N),_CloudWindow.xyz)),9)*(.12+.88*margin);
      dew+=_CloudWindow.w*skybead*.117*(1-.49*petal);
   }
   half occlusion=.532+.468*smoothstep(0,.89,i.c.a);
   return half4(dew*(sky*1.41+sun*.45)+(c*(sky+diffuse+i.lamp*half3(1,.469,.183))+sun*shine*(.008+.058*wet)*(1-.43*petal))*occlusion,1);
  }
  if(_Fern>1.5){
    half3 eye=GetWorldSpaceNormalizeViewDir(i.w);
    half3 radiance=l.color*l.shadowAttenuation;
    if(twig)return half4(half3(.099,.058,.028)*(.062+SampleSH(n)+radiance*.21),1);
    if(_Fern>2.5 && i.c.g<.99){
        half3 t=SafeNormalize(i.tangentWS-n*dot(n,i.tangentWS));
        half3 veins=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv),.61);
        n=SafeNormalize(n*veins.z+t*veins.x+cross(n,t)*veins.y);
        float x=i.bladeUV.x*2-1;
        float fold=.24+.16*i.c.b;
        n=SafeNormalize(n-t*x*fold);
        float pixel=max(.001,fwidth(x));
        float rib=(1-smoothstep(.012,.035+pixel,abs(x)))*(1-smoothstep(.07,.38,pixel));
        float rim=smoothstep(.69,1,abs(x))*(1-saturate(pixel));
        c*=lerp(half3(.81,.929,.922),half3(1.12,1.064,.95),i.c.r);
        c*=1+(.23*rib+.117*rim)*(1-dust);
        c*=lerp(.78,1.04,smoothstep(0,.81,i.bladeUV.y));
    }
    half3 N=dot(n,eye)<0?-n:n;
    half ndl=dot(N,l.direction);
    half lightWrap=saturate((ndl+.22)/1.22);
    half transmission=(.176+.429*back)*saturate(.38-ndl*.62)*(.73+.36*i.c.a)*(1-.83*dust);
    half3 key=radiance*(.065+.53*lightWrap+half3(.98,.91,.47)*transmission);
    half3 ambient=max(.012,SampleSH(SafeNormalize(n*.42+half3(0,.89,0))))*(.86+.26*i.c.a);
    half wet=climate.z;
    half glint=pow(saturate(dot(N,SafeNormalize(l.direction+eye))),lerp(24,49,wet))*(.67+.33*i.c.b);
    half dampEdge=0;
    [branch] if(_CloudWindow.w>.003)dampEdge=_CloudWindow.w*pow(saturate(dot(reflect(-eye,N),_CloudWindow.xyz)),8)*(.23+.77*i.c.b);
    return half4(c*(1-.075*_CloudWindow.w)*(.7+.3*i.c.a)*(ambient+key+.024)+radiance*glint*(.004+.019*wet)+dampEdge*half3(.035,.037,.032),1);
  }
  half3 direct=l.color*l.shadowAttenuation*(.16+.385*abs(dot(n,l.direction))+(.45+.54*saturate(-dot(n,l.direction)))*back*max(.46,i.c.a)*half3(1,.833,.38));
  return half4(c*(.61+.39*i.c.a)*(.064+max(.008,SampleSH(half3(0,1,0)))*.974+direct),1);
 }
 half4 depth(V i):SV_Target{ WinterStem(i);
  if(_Fern>1.5){float leafSeason=min(abs(_Phenology-3),abs(_Phenology+1));float loss=(_Fern>2.5 && i.c.g<.99)?i.c.g:frac(sin(dot(floor(i.w.xz*2.53),float2(33,7)))*2344);clip(leafSeason-.714+loss*.723);}
  if(_Fern>0 && !(_Fern>2.5 && i.uv.x<0)){
    half4 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
    clip(tex.a-(_Fern>1?(.24+.1*saturate(1-min(abs(_Phenology-3),abs(_Phenology+1)))):.32));
    if(_Fern>1)clip(.84-min(tex.r,min(tex.g,tex.b)));
  }
  return 0;
 }
 ENDHLSL
 Pass {
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _LIGHT_COOKIES
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 ENDHLSL
 }
 Pass {
 Tags {"LightMode"="ShadowCaster"}
 ColorMask 0
 Offset 1,1
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment depth
 #pragma multi_compile_instancing
 ENDHLSL
 }
 Pass {
 Tags {"LightMode"="DepthOnly"}
 ColorMask 0
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment depth
 #pragma multi_compile_instancing
 ENDHLSL
 }
}
}
