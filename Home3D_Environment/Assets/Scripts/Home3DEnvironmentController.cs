using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;

public class Home3DEnvironmentController:MonoBehaviour {
    public Light sun;
    public Volume volume;
    public Material panes,glow,particle,lamp;
    Home3DInteractionManager manager;
    ParticleSystem weather,flakes;
    bool rainIdle,snowIdle;
    Home3DSnowpack pack;
    public float Rainfall=>rain;
    public float SnowDepth=>cover*.19f;
    public float Warmth=>temperature;
    public float Sunlight=>daylight;
    public float Moisture=>wet;
    public float ShelteredMoisture=>shadeWet;
    float shadeWet;
    public event System.Action<int> ForecastChanged;
    public void Forecast(int type){sky=Mathf.Clamp(type,0,WeatherNames.Length-1);ForecastChanged?.Invoke(sky);}
    public float rate=1;
    float rainTarget,snowTarget,seasonBlend,climateTemperature,cloudVelocity,rainVelocity,snowVelocity;
    float nextWeather;bool automatic,bugs;
    Home3DInteractable frontDoor;
    int mode,phase,sky;
    AudioSource pondAudio,roofAudio,bird;
    AudioLowPassFilter pondFilter;
    float birdDue;
    AudioReverbFilter roomTail;
    AudioLowPassFilter outsideFilter;
    float resonance;
    MeshRenderer film,rainSurface;



    // Shared wind and water storage keep drips audible briefly after rainfall.
    float eaveWater,dripDue,chirpDue,windBearing,gutterDebt;
    int gutterJoint;
    AudioSource cricket,drip;
    ParticleSystem eaves;
    readonly Transform[] insects=new Transform[4],wingL=new Transform[4],wingR=new Transform[4];
    Material wingDye;
    Mesh wing;
    AudioSource FieldVoice(bool waterDrop){
        var a=new GameObject(waterDrop?"Water on stone":"Evening crickets").AddComponent<AudioSource>();
        a.spatialBlend=1;a.minDistance=2;a.maxDistance=waterDrop?13:25;
        a.rolloffMode=AudioRolloffMode.Linear;a.playOnAwake=false;
        int hz=22050;var samples=new float[waterDrop?4700:25120];
        for(int i=0;i<samples.Length;i++){
            float t=i/(float)hz;
            if(waterDrop){
                samples[i]=.152f*Mathf.Sin(6.283f*(895*t+4810*t*t))*Mathf.Exp(-34*t)+.093f*((float)breeze.NextDouble()-.5f)*Mathf.Exp(-109*t);
            }else{
                float f=Mathf.Repeat(t,.372f);
                float amp=Mathf.Pow(Mathf.Max(0,Mathf.Sin(f*89)),4)*Mathf.Clamp01((.232f-f)*28);
                samples[i]=.058f*amp*(Mathf.Sin(t*23680+1.03f*Mathf.Sin(43*t))+.31f*Mathf.Sin(t*24760));
            }
            samples[i]*=Mathf.Clamp01(Mathf.Min(i,samples.Length-1)/160f);
        }
        a.clip=AudioClip.Create(a.name,samples.Length,1,hz,false);a.clip.SetData(samples,0);return a;
    }
    void OrchardStart(){
        cricket=FieldVoice(false);drip=FieldVoice(true);
        drip.transform.position=new Vector3(-6.9f,2.38f,-.76f);
        eaves=Cloud(new Vector3(-5,5.574f,-.718f),new Color(.764f,.864f,.921f,.41f));
        eaves.transform.rotation=Quaternion.Euler(90,0,0);
        var main=eaves.main;main.maxParticles=104;main.startLifetime=.818f;main.startSpeed=.36f;main.gravityModifier=.94f;
        main.startSize=new ParticleSystem.MinMaxCurve(.009f,.021f);main.simulationSpace=ParticleSystemSimulationSpace.World;
        var shape=eaves.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(11.9f,.077f,.051f);
        var emission=eaves.emission;emission.rateOverTime=0;
        var renderer=eaves.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.velocityScale=.009f;renderer.sharedMaterial.shader=Resources.Load<Shader>("Precipitation");eaves.Play();
        wingDye=new Material(lamp);wingDye.DisableKeyword("_EMISSION");wingDye.SetColor("_EmissionColor",Color.black);
        wingDye.color=new Color(.984f,.569f,.106f);wingDye.SetFloat("_Cull",0);
        wing=new Mesh();wing.vertices=new[]{Vector3.zero,new Vector3(.038f,.004f,.042f),new Vector3(.054f,.007f,.036f),new Vector3(.046f,.005f,.005f),new Vector3(.029f,.002f,-.025f),new Vector3(.016f,0,-.023f)};
        wing.triangles=new[]{0,1,2,0,2,3,0,3,4,0,4,5};wing.RecalculateNormals();
        for(int i=0;i<insects.Length;i++){
            var body=insects[i]=new GameObject("Meadow butterfly").transform;
            for(int k=0;k<2;k++){
                var w=new GameObject("Wing");w.transform.SetParent(body,false);
                w.AddComponent<MeshFilter>().sharedMesh=wing;
                var r=w.AddComponent<MeshRenderer>();r.sharedMaterial=wingDye;r.shadowCastingMode=ShadowCastingMode.Off;
                if(k==0){wingL[i]=w.transform;w.transform.localScale=new Vector3(-1,1,1);}else wingR[i]=w.transform;
            }
        }
    }
    void OrchardUpdate(float occlusion){
        float summer=Mathf.Clamp01(1-Mathf.Abs(1-seasonBlend));
        float dt=Time.deltaTime*rate;
        eaveWater=Mathf.MoveTowards(eaveWater,rain,dt*(rain>eaveWater?.47f:.024f));
        var em=eaves.emission;em.rateOverTime=14*eaveWater*eaveWater+1.3f*eaveWater;
        // The board seams collect runoff. A broad, sparse fringe remains, but
        // individual joints release small pairs instead of a uniform waterfall.
        gutterDebt+=Time.deltaTime*eaveWater*eaveWater*(7.8f+3.2f*Mathf.Sin(Time.time*1.35f));
        if(gutterDebt>=1){
            gutterDebt-=1;gutterJoint=(gutterJoint+3)%7;
            var at=eaves.transform.position+new Vector3(-5.16f+gutterJoint*1.68f+.027f*Mathf.Sin(Time.time*6),0,-.03f);
            var run=new ParticleSystem.EmitParams{position=at,velocity=new Vector3(.035f,-.76f,-.037f),startSize=.027f,startLifetime=.81f};
            eaves.Emit(run,1);
            if((gutterJoint&1)==0){run.position=at+new Vector3(.015f,.038f,-.007f);run.startSize=.016f;eaves.Emit(run,1);}
        }
        cricket.mute=drip.mute=audioLoop.mute;
        if(eaveWater>.055f&&Time.time>dripDue){
            dripDue=Time.time+Mathf.Lerp(2.65f,.287f,eaveWater)*(.52f+(float)breeze.NextDouble());
            drip.pitch=.72f+.59f*(float)breeze.NextDouble();drip.volume=(.266f-.175f*occlusion)*Mathf.Sqrt(eaveWater);drip.Play();
        }
        if(summer>.32f&&daylight<.59f&&rain<.22f&&Time.time>chirpDue){
            chirpDue=Time.time+6+14*(float)breeze.NextDouble();
            cricket.transform.position=new Vector3(-11+19*(float)breeze.NextDouble(),2.53f,-4.51f);
            cricket.volume=.17f*(1-occlusion*.79f)*summer;cricket.pitch=.88f+.23f*(float)breeze.NextDouble();cricket.Play();
        }
        for(int i=0;i<4;i++){
            float t=Time.time*.776f+i*27.32f;
            var center=i==0?new Vector3(-7.3f,3.47f,-2.75f):i==1?new Vector3(-3.22f,3.312f,-6.57f):i==2?new Vector3(4.9f,3,-7.18f):new Vector3(-13.5f,3.44f,4.19f);
            var body=insects[i];
            body.position=center+new Vector3(1.253f*Mathf.Sin(t),.229f*Mathf.Sin(t*3.63f)+.081f*Mathf.Sin(t*8.6f),.644f*Mathf.Sin(1.94f*t));
            body.rotation=Quaternion.Euler(0,Mathf.Atan2(Mathf.Cos(t),Mathf.Cos(t*1.94f))*Mathf.Rad2Deg,8*Mathf.Sin(t*3));
            float size=Mathf.SmoothStep(0,1,(daylight-.63f)*3)*summer*Mathf.Clamp01(1-4*rain)*Mathf.Clamp01(2*Mathf.Sin(t*.182f)+.47f);
            if(body.gameObject.activeSelf!=(size>.03f))body.gameObject.SetActive(size>.03f);
            body.localScale=Vector3.one*size*Mathf.SmoothStep(0,1,(body.position-transform.position).sqrMagnitude*2-.46f);
            float flap=22+53*Mathf.Sin(t*36.8f+Mathf.Sin(t*6));
            wingL[i].localRotation=Quaternion.Euler(0,0,-flap);wingR[i].localRotation=Quaternion.Euler(0,0,flap);
        }
    }

    readonly System.Random breeze=new System.Random(372);
    AudioSource Ambience(string label,Vector3 at,int kind){
        var source=new GameObject(label).AddComponent<AudioSource>();
        source.transform.position=at;source.spatialBlend=1;source.minDistance=2;source.maxDistance=24;
        source.rolloffMode=AudioRolloffMode.Linear;source.loop=kind!=2;
        int rate=22050;
        var data=new float[kind==2?rate:rate*17];float low=0,fine=0;
        for(int i=0;i<data.Length;i++){
            float t=(float)i/rate,n=(float)breeze.NextDouble()-.5f;
            low+=.062f*(n-low);fine+=.32f*(n-fine);
            float chirp=Mathf.Repeat(t,.27f);
            data[i]=kind==2?Mathf.Sin(6.283f*(1710*chirp+2100*chirp*chirp)+5*Mathf.Sin(t*41))*Mathf.Pow(Mathf.Max(0,Mathf.Sin(chirp*19)),3)*.086f:
                kind==1?(fine-low)*(.36f+.09f*Mathf.Sin(t*1.48f)):low*(.31f+.07f*Mathf.Sin(t*3.7f))+.05f*fine;
            data[i]*=Mathf.Clamp01(Mathf.Min(i,data.Length-i)/256f);
        }
        source.clip=AudioClip.Create(label,data.Length,1,rate,false);source.clip.SetData(data,0);
        source.volume=0;if(source.loop)source.Play();return source;
    }
    void Atmosphere(){
        if(film)film.enabled=cover>.008f;
        if(rainSurface)rainSurface.enabled=Mathf.Max(wet,shadeWet)>.005f;

        pondAudio.mute=roofAudio.mute=bird.mute=audioLoop.mute;
        pondAudio.volume=.37f-.24f*inside;roofAudio.volume=.57f*rain+.045f*wet;
        float door=frontDoor&&frontDoor.open&&Mathf.Abs(transform.position.x+5)<1.65f?Mathf.Clamp01(1-Mathf.Abs(transform.position.z-6)/3):0;
        float opening=manager&&manager.living?manager.living.WindowLeak(transform.position):0;float occlusion=inside*(1-.52f*Mathf.Max(door,opening));
        OrchardUpdate(occlusion);
        pondFilter.cutoffFrequency=Mathf.Lerp(14500,1450,occlusion);
        outsideFilter.cutoffFrequency=Mathf.Lerp(16500,2100,occlusion);
        var listener=transform.position;
        bool tiled=listener.x< -13.5f&&listener.z<17.34f||listener.x>3.5f;
        resonance=Mathf.MoveTowards(resonance,inside*(tiled?.94f:.39f),Time.deltaTime*.82f);
        roomTail.decayTime=.26f+.64f*resonance;
        roomTail.room=Mathf.Lerp(-7500,-1750,resonance);
        if(Time.time>birdDue&&daylight>.6f&&rain<.2f&&season!=3){
            birdDue=Time.time+17+Random.value*34;bird.volume=inside>.5f?.045f:.15f;
            bird.pitch=.82f+Random.value*.27f;bird.Play();
        }
    }
    AudioSource audioLoop;
    public bool room=true;
    readonly System.Collections.Generic.List<(Light light,float power)> fixtures=new();float warmth;
    static readonly string[] WeatherNames={"晴","小雨","小雪","多云","阴","雾","大雨","大雪","雨夹雪","中雨","雷雨"};
    static readonly string[] Seasons={"春","夏","秋","冬"};
    int season;
    float humidity,temperature,windSpeed,atmosphere;
    float hour,cloud,rain,snow,wet,cover,daylight,inside,probeDue;
    Vector2 skyTravel31; int skyTravelFrame31=-1; bool filmClock31; float filmHour31;
    public void SetFilmClock31(float clock){if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--sky-cycle-film")<0)throw new System.InvalidOperationException("Audit-only clock");filmClock31=true;filmHour31=Mathf.Repeat(clock,24);}
    Transform hours,minutes;
    Material village;
    ReflectionProbe hearth;
    HomeRoomReflection41 roomReflect41;
    ParticleSystem.Particle[] drops=new ParticleSystem.Particle[6000];
    public string Status=>Seasons[season]+" "+(mode==0?"自动":phase==2?"白天":phase==3?"晚霞":"夜间")+" "+WeatherNames[sky]+" · "+profiles[quality];
    public void BuildClimate(){mode=3;season=1;hour=17.5f;phase=3;Apply();}
    bool balanced;int quality;static readonly string[] profiles={"流畅","均衡","电影","摄影"};
    public int UserQuality38=>quality;
    public bool UserAmbientMute38=>audioLoop&&audioLoop.mute;
    public void SetUserQuality38(int choice){quality=Mathf.Clamp(choice,0,3);SetDetail(quality<=1);}
    public void SetUserAmbientMute38(bool value){if(audioLoop)audioLoop.mute=value;}
    void SetDetail(bool value){
        balanced=value;
        QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
        GetComponent<Camera>().GetUniversalAdditionalCameraData().antialiasingQuality=AntialiasingQuality.High;
        var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if(pipeline){
            pipeline.shadowDistance=new[]{22,34,48,62}[quality];
            pipeline.mainLightShadowmapResolution=quality>=1?4096:2048;
            pipeline.shadowCascadeCount=quality==0?2:4;pipeline.renderScale=new[]{.83f,1f,1f,1.15f}[quality];
        }
        Terrain.activeTerrain.detailObjectDistance=new[]{9,16,20,24}[quality];
        Terrain.activeTerrain.detailObjectDensity=new[]{.64f,.94f,1f,1f}[quality];
        GetComponent<HomePondReflection>().interval=new[]{12,7,5,3}[quality];
        Shader.SetGlobalFloat("_CloudSteps",quality==0?10:quality==1?22:quality==2?29:38);
        Debug.Log("QUALITY "+profiles[quality]);
    }
    readonly System.Collections.Generic.List<Light> bounce=new();
    readonly System.Collections.Generic.List<MeshRenderer> shades=new();
    readonly System.Collections.Generic.List<ParticleSystem> fireflies=new();
    Texture3D vapor;
    Texture2D cloudMacro43,cloudRegion43;
    readonly bool requestField43=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--cloud-prune43-off")<0;
    bool field43;
    HomeCloudTransport42 transport42;
    static Texture2D CloudSlice43(byte[] vox,float y,string label){
        const int n=96;float texel=y*n-.5f;int lower=Mathf.FloorToInt(texel);float w=texel-lower;int upper=(lower+1)%n;lower=(lower+n)%n;
        var data=new float[n*n];
        for(int z=0;z<n;z++)for(int x=0;x<n;x++)data[x+z*n]=Mathf.LerpUnclamped(vox[x+lower*n+z*n*n]/255f,vox[x+upper*n+z*n*n]/255f,w);
        var t=new Texture2D(n,n,TextureFormat.RFloat,false,true){name=label,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};t.SetPixelData(data,0);t.Apply(false,true);return t;
    }

    MeshRenderer airScreen;
    Material airMat;
    void LightingRig(){
        GetComponent<Camera>().GetUniversalAdditionalCameraData().requiresDepthTexture=true;
        var plane=new GameObject("Sun through cedar"){layer=13};
        plane.transform.SetParent(transform,false);plane.transform.localPosition=Vector3.forward*.62f;
        plane.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        airMat=new Material(Resources.Load<Shader>("CedarAir"));
        airScreen=plane.AddComponent<MeshRenderer>();airScreen.sharedMaterial=airMat;
        airScreen.shadowCastingMode=ShadowCastingMode.Off;airScreen.allowOcclusionWhenDynamic=false;
        vapor=new Texture3D(96,96,96,TextureFormat.R8,true){wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
        var rawVapor=Resources.Load<TextAsset>("ValleyVapor").bytes;
        vapor.SetPixelData(rawVapor,0);
        vapor.Apply(true,true);
        Shader.SetGlobalTexture("_VaporField",vapor);
        field43=requestField43&&SystemInfo.SupportsTextureFormat(TextureFormat.RFloat);
        if(field43){cloudMacro43=CloudSlice43(rawVapor,.423f,"Actual fixed-Y macro sample of vapor");cloudRegion43=CloudSlice43(rawVapor,.619f,"Actual fixed-Y regional sample of vapor");Shader.SetGlobalTexture("_CloudMacroSlice43",cloudMacro43);Shader.SetGlobalTexture("_CloudRegionSlice43",cloudRegion43);}
        Shader.SetGlobalFloat("_CloudBoundPrune43",field43?1:0);transport42=new HomeCloudTransport42(vapor,cloudMacro43,cloudRegion43,field43);Debug.Log("CLOUD43 exact field slices and analytical early exit="+field43);
        sun.shadows=LightShadows.Soft;sun.shadowStrength=.884f;
        sun.shadowBias=.034f;sun.shadowNormalBias=.145f;
        lamp=new Material(lamp);
        lamp.EnableKeyword("_EMISSION");
        lamp.SetColor("_EmissionColor",Color.black);
        var profile=volume.profile;
        if(profile.TryGet<Bloom>(out var bloom)){
            bloom.threshold.Override(.97f);bloom.intensity.Override(.41f);bloom.scatter.Override(.772f);
        }
        if(profile.TryGet<ColorAdjustments>(out var grade)){
            grade.colorFilter.Override(Color.white);grade.contrast.Override(12f);grade.saturation.Override(-7.5f);
        }
        if(!profile.TryGet<SplitToning>(out var split))split=profile.Add<SplitToning>();
        split.shadows.Override(new Color(.476f,.494f,.528f));
        split.highlights.Override(new Color(.557f,.507f,.466f));
        split.balance.Override(-12);
        if(profile.TryGet<Vignette>(out var vignette)){
            vignette.intensity.Override(.201f);
            vignette.smoothness.Override(.588f);
        }
        foreach(var f in fixtures){
            var l=f.light;
            if(l.type==LightType.Point){
                l.color=new Color(1,.795f,.599f);
                l.range=Mathf.Clamp(l.range,3.3f,5.5f);
            }
            if(l.transform.root.name!="Overhead fixtures")continue;
            l.type=LightType.Spot;l.spotAngle=145;l.innerSpotAngle=89;
            l.transform.rotation=Quaternion.LookRotation(Vector3.down,Vector3.forward);
            l.transform.position+=Vector3.down*.11f;
            l.shadows=LightShadows.Soft;l.shadowStrength=.63f;
            l.shadowBias=.018f;l.shadowNormalBias=.12f;l.range=7.58f;
            l.useColorTemperature=false;l.color=new Color(1,.847f,.685f);
        }
        DaylightPorts();
    }
    // Window bounce is tied to actual apertures rather than the old unscaled floor plan.
    void DaylightPorts(){
        foreach(var l in bounce)l.enabled=false;
        bounce.Clear();
        void Port(float x,float z,Vector3 inward,float y=4.98f){
            var go=new GameObject("Diffuse skylight");
            go.transform.position=new Vector3(x,y,z);
            go.transform.rotation=Quaternion.LookRotation(inward+Vector3.down*.345f);
            var l=go.AddComponent<Light>();
            l.type=LightType.Spot;l.spotAngle=102;l.innerSpotAngle=46;
            l.range=9.41f;l.shadowStrength=.84f;l.shadowBias=.018f;l.shadowNormalBias=.115f;
            l.shadows=LightShadows.Soft;l.enabled=false;
            bounce.Add(l);
        }
        Port(-10.82f,6.55f,Vector3.forward);Port(.82f,6.55f,Vector3.forward);
        Port(-17.53f,6.49f,Vector3.forward);Port(-21.48f,12.35f,Vector3.right);
        Port(-21.48f,22.90f,Vector3.right);
        Port(-14.80f,28.07f,Vector3.back);Port(-5.84f,28.07f,Vector3.back);
        Port(7.56f,28.08f,Vector3.back);Port(11.53f,23.69f,Vector3.left);Port(11.53f,14.53f,Vector3.left);
        Port(7.44f,6.45f,Vector3.forward,4.68f);
    }
    void WindowLight(){
        var eye=transform.position;if(eye.y>24)eye.y=4.42f;
        float near=float.MaxValue;
        Light first=null;
        foreach(var l in bounce){
            var delta=eye-l.transform.position;
            float d=delta.sqrMagnitude;
            if(Vector3.Dot(delta,l.transform.forward)<-1.5f)d+=25;
            if(d<near){near=d;first=l;}
            
        }
        foreach(var l in bounce){
            var inward=Vector3.ProjectOnPlane(l.transform.forward,Vector3.up).normalized;
            float facing=Mathf.Max(0,Vector3.Dot(inward,sun.transform.forward));
            // Diffuse sky enters the room more steeply than the low sun.
            l.transform.rotation=Quaternion.LookRotation(inward-Vector3.up*Mathf.Lerp(.36f,.66f,cloud));
            float distance=(l.transform.position-eye).sqrMagnitude;
            float fade=transform.position.y>24?1:1-Mathf.SmoothStep(0,1,(distance-100)/135);
            float skyFill=(12.4f+31.6f*facing*facing*(1-cloud))*(1-.18f*cloud+.20f*cover-.08f*rain);
            float moon=(.69f+.45f*cover)*(1-.57f*cloud);
            l.intensity=Mathf.Lerp(moon,skyFill,daylight)*fade;
            l.color=Color.Lerp(new Color(.75f,.851f,.98f),sun.color,(.12f+.70f*facing)*(1-.61f*cloud));
            l.enabled=l.intensity>.015f;
            bool shadowed=distance<100&&(!balanced||l==first&&distance<83);
            l.shadows=shadowed?LightShadows.Soft:LightShadows.None;
        }
    }

    RenderTexture cloudShadow;
    Material cloudCookie40;
    float nextCloud40=-1;Vector3 previousCloudSun40;Vector4 previousCloudState40;
    readonly bool cookieAdvect43=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--cookie-advection43-off")<0;
    Vector2 cookieTravel43,cookieBase43;int cookieActualRenders43,cookieAdvectedFrames43;
    UniversalAdditionalLightData sunlight;
    void BuildCloudShadow(){
        if(!sun||sun.cookie)return;
        var shader=Resources.Load<Shader>("CloudCookie40");
        if(!shader){Debug.LogError("CLOUD40 no actual cookie shader");return;}
        cloudCookie40=new Material(shader){name="World cloud light transmittance"};
        cloudShadow=new RenderTexture(256,256,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){name="Actual world cloud light column",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        cloudShadow.Create();var prior=RenderTexture.active;try{Graphics.Blit(Texture2D.whiteTexture,cloudShadow);}finally{RenderTexture.active=prior;}
        sunlight=sun.GetUniversalAdditionalLightData();sunlight.lightCookieSize=new Vector2(520,360);
        sun.cookie=cloudShadow;
        Debug.Log("CLOUD40 actual directional shadow RT 256x256 world 520x360m");
    }
    void UpdateCloudCookie40(){
        if(!cloudShadow||!cloudCookie40||!sunlight||!vapor)return;
        var dir=-sun.transform.forward;
        var state=new Vector4(cloud,rain,snow,daylight);
        var travel=skyTravel31+new Vector2(.09f*rain,.075f*snow);
        if(cookieAdvect43&&cookieActualRenders43>0){
            // The actual density is translated exactly in horizontal world space.
            // A world point samples the prior cloud column at world+shift, so
            // subtract its projected local-light X/Y offset. No lower-resolution
            // or skipped dynamic weather: refresh whenever the field changes.
            Vector2 delta=(travel-cookieTravel43)/.00034f;
            Vector3 worldShift=new Vector3(delta.x,0,delta.y);
            Vector2 projected=new Vector2(Vector3.Dot(worldShift,sun.transform.right),Vector3.Dot(worldShift,sun.transform.up));
            if(projected.sqrMagnitude<1764f&&Vector3.Angle(dir,previousCloudSun40)<.16f&&Mathf.Abs(state.x-previousCloudState40.x)<.0025f&&Mathf.Abs(state.z-previousCloudState40.z)<.005f){
                sunlight.lightCookieOffset=cookieBase43-projected;cookieAdvectedFrames43++;return;
            }
        }
        if(Time.unscaledTime<nextCloud40&&Vector3.Angle(dir,previousCloudSun40)<.56f&&(state-previousCloudState40).sqrMagnitude<.00065f)return;
        nextCloud40=Time.unscaledTime+.38f;previousCloudSun40=dir;previousCloudState40=state;
        // URP projects onto the directional light's local X/Y plane. The
        // cookie is generated on the inverse of that real projection, so a
        // world point and its sun ray cross the identical moving cloud field.
        Vector3 local=sun.transform.InverseTransformPoint(new Vector3(-5,7,10));
        sunlight.lightCookieOffset=new Vector2(local.x,local.y);cookieBase43=sunlight.lightCookieOffset;cookieTravel43=travel;cookieActualRenders43++;
        Vector3 center=sun.transform.TransformPoint(new Vector3(local.x,local.y,0));
        cloudCookie40.SetVector("_CloudCookieCenter40",center);
        cloudCookie40.SetVector("_CloudCookieX40",sun.transform.TransformVector(Vector3.right*sunlight.lightCookieSize.x));
        cloudCookie40.SetVector("_CloudCookieY40",sun.transform.TransformVector(Vector3.up*sunlight.lightCookieSize.y));
        cloudCookie40.SetVector("_CloudCookieDir40",dir);
        var prior=RenderTexture.active;try{Graphics.Blit(Texture2D.whiteTexture,cloudShadow,cloudCookie40,0);}finally{RenderTexture.active=prior;}
    }

    void OnDestroy(){Debug.Log($"COOKIE43_RESULT actualMapRenders={cookieActualRenders43} advectedFrames={cookieAdvectedFrames43} advectionEnabled={cookieAdvect43}");if(transport42!=null)transport42.Dispose();if(cloudMacro43)Destroy(cloudMacro43);if(cloudRegion43)Destroy(cloudRegion43);if(roomReflect41!=null)roomReflect41.Dispose();if(impactField)Destroy(impactField);foreach(var ps in new[]{weather,flakes,beads})if(ps){Destroy(ps.GetComponent<ParticleSystemRenderer>().sharedMaterial);Destroy(ps.gameObject);}foreach(var ink in signMaterials)if(ink)Destroy(ink);if(cloudShadow){if(sun&&sun.cookie==cloudShadow)sun.cookie=null;cloudShadow.Release();Destroy(cloudShadow);}if(cloudCookie40)Destroy(cloudCookie40);if(airMat)Destroy(airMat);if(vapor){Destroy(vapor);if(lamp)Destroy(lamp);}if(wing)Destroy(wing);if(wingDye)Destroy(wingDye);foreach(var i in insects)if(i)Destroy(i.gameObject);if(cricket){Destroy(cricket.clip);Destroy(cricket.gameObject);}if(drip){Destroy(drip.clip);Destroy(drip.gameObject);}if(eaves){Destroy(eaves.GetComponent<Renderer>().sharedMaterial);Destroy(eaves.gameObject);}}
    readonly System.Collections.Generic.List<Material> signMaterials=new();
    void PlaceSigns(){
        var shader=Resources.Load<Shader>("HomeLettering");
        if(!shader)return;
        foreach(var label in FindObjectsByType<TextMesh>()){
            if(label.name!="Trail"&&label.name!="Address")continue;
            var renderer=label.GetComponent<MeshRenderer>();
            var atlas=label.font?label.font.material.mainTexture:renderer.sharedMaterial.mainTexture;
            if(!atlas)continue;
            var ink=new Material(shader){mainTexture=atlas};
            signMaterials.Add(ink);
            renderer.sharedMaterial=ink;
        }
        Debug.Log("HOME_SIGNS "+signMaterials.Count);
    }

    HomeClimateArchive31 climateArchive31;float climateSaveAt31;
    public bool ClimateArchiveLocked31=>climateArchive31!=null&&climateArchive31.Locked;
    public HomeClimateArchive31.State ClimateSnapshot31(){
        if(!pack)throw new System.InvalidOperationException("Climate pack not ready");
        var data=new HomeClimateArchive31.State{present=true,forecast=sky,season=season,mode=mode,automatic=automatic,
         hour=hour,seasonBlend=seasonBlend,cloud=cloud,rain=rain,snow=snow,wet=wet,shadeWet=shadeWet,cover=cover,eave=eaveWater,
         temperature=climateTemperature,air=atmosphere,windX=skyTravel31.x,windZ=skyTravel31.y,cloudVelocity=cloudVelocity,
         rainVelocity=rainVelocity,snowVelocity=snowVelocity,weatherDelay=Mathf.Clamp(nextWeather-Time.time,0,320)};
        pack.CaptureClimate31(data);return data;
    }
    bool SaveClimate31(){
        if(climateArchive31==null||climateArchive31.Locked||!pack)return false;
        return climateArchive31.Save(ClimateSnapshot31());
    }
    public bool AuditSaveClimate31(){
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--climate-state31")<0)throw new System.InvalidOperationException("Climate audit only");
        return SaveClimate31();
    }
    public HomeClimateArchive31.State AuditLoadedClimate31(){
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--climate-state31")<0)throw new System.InvalidOperationException("Climate audit only");
        return climateArchive31?.Data;
    }
    void RestoreClimate31(HomeClimateArchive31.State data){
        if(!HomeClimateArchive31.State.Valid(data))return;
        sky=data.forecast;season=data.season;mode=data.mode;automatic=data.automatic;nextWeather=Time.time+data.weatherDelay;
        hour=data.hour;seasonBlend=data.seasonBlend;cloud=data.cloud;rain=data.rain;snow=data.snow;wet=data.wet;shadeWet=data.shadeWet;
        cover=data.cover;eaveWater=data.eave;climateTemperature=temperature=data.temperature;atmosphere=data.air;
        skyTravel31=new Vector2(data.windX,data.windZ);cloudVelocity=data.cloudVelocity;rainVelocity=data.rainVelocity;snowVelocity=data.snowVelocity;
        pack.RestoreClimate31(data);
        phase=hour>=7&&hour<17?2:hour>=5.4f&&hour<19.2f?3:4;
        if(manager)manager.Lights(phase!=2);Room(phase!=2);
    }
    void OpenClimate31(){
        climateArchive31=HomeClimateArchive31.Open();
        if(climateArchive31==null)return;
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--climate-reload31")>=0)rate=0;
        if(climateArchive31.Data.present){RestoreClimate31(climateArchive31.Data);Debug.Log("CLIMATE_RESTORED31 snow="+SnowDepth.ToString("F4")+" wet="+wet.ToString("F4"));}
        climateSaveAt31=Time.unscaledTime+45;
    }
    void OnApplicationPause(bool paused){if(paused)SaveClimate31();}
    void OnApplicationQuit(){SaveClimate31();}

    void Start(){
        PlaceSigns();
        BuildCloudShadow();
        gameObject.AddComponent<HomeSunDust>();
        foreach(var ps in FindObjectsByType<ParticleSystem>())if(ps.name.StartsWith("Fireflies"))fireflies.Add(ps);
        foreach(var l in FindObjectsByType<Light>())if(l.name=="Window bounce")bounce.Add(l);else if(l.name=="Candlelight")fixtures.Add((l,l.intensity));
        manager=GetComponent<Home3DInteractionManager>();
        foreach(var a in FindObjectsByType<Home3DInteractable>())if(a.action==Home3DInteractable.Kind.Door){frontDoor=a;break;}
        RenderSettings.skybox=new Material(RenderSettings.skybox);
        panes=new Material(panes);
        foreach(var r in FindObjectsByType<MeshRenderer>()){
            if(r.sharedMaterial==lamp||r.name=="Lamp silk")shades.Add(r);
            if(r.sharedMaterial&&r.sharedMaterial.name=="WarmWindowGlass"){r.sharedMaterial=panes;r.shadowCastingMode=ShadowCastingMode.Off;}
            if(r.sharedMaterial&&r.sharedMaterial.name=="Weather film")film=r;
            if(r.sharedMaterial&&r.sharedMaterial.name=="Rain sheen")rainSurface=r;

            if(r.sharedMaterial&&r.sharedMaterial.name=="Village windows")village=r.material;
        }
        gameObject.AddComponent<AudioSource>();audioLoop=gameObject.AddComponent<AudioSource>();audioLoop.loop=true;
        LightingRig();
        quality=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--balanced")>=0?1:2;SetDetail(quality<=1);
        hours=GameObject.Find("Hour hand")?.transform;minutes=GameObject.Find("Minute hand")?.transform;
        hearth=FindFirstObjectByType<ReflectionProbe>();roomReflect41=new HomeRoomReflection41(hearth,GetComponent<Camera>(),airScreen);
        season=System.DateTime.Now.Month%12/3;season=(season+3)%4;
        hour=(float)System.DateTime.Now.TimeOfDay.TotalHours;
        pondAudio=Ambience("Pond spring",new Vector3(4,2,1),0);pondFilter=pondAudio.gameObject.AddComponent<AudioLowPassFilter>();
        roofAudio=Ambience("Rain on cedar",new Vector3(-5,7,4),1);
        roomTail=roofAudio.gameObject.AddComponent<AudioReverbFilter>();
        roomTail.reverbPreset=AudioReverbPreset.User;roomTail.dryLevel=0;roomTail.room=-7500;
        bird=Ambience("Finch",new Vector3(-12,6,5),2);
        outsideFilter=bird.gameObject.AddComponent<AudioLowPassFilter>();
        seasonBlend=season;pack=gameObject.AddComponent<Home3DSnowpack>();Rain();OrchardStart();OpenClimate31();
        var fabric=lamp.GetTexture("_BaseMap");
        lamp.shader=Resources.Load<Shader>("HomeLinen");
        lamp.SetTexture("_BaseMap",fabric);
        foreach(var r in shades)if(r)r.sharedMaterial=lamp;
        Debug.Log("LINEN count="+shades.Count+" shader="+lamp.shader.name);
        SetTime();if(climateArchive31!=null&&climateArchive31.Data.present)SetPrecipitation(true);Sound();
    }
    Home3DRoute route33;bool profile33Requested=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--profile33")>=0;
    long Begin33(){if(!profile33Requested)return 0;if(!route33)route33=GetComponent<Home3DRoute>();return route33&&route33.ProfileEnabled33?System.Diagnostics.Stopwatch.GetTimestamp():0;}
    void End33(long begin,bool late){if(begin!=0)route33.MarkEnvironment33(System.Diagnostics.Stopwatch.GetTimestamp()-begin,late);}
    void Update(){
        long begin33=Begin33();var k=Keyboard.current;
        if(k!=null&&!HomePreferences38.MenuOpen){
            for(int i=0;i<4;i++)if(k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame)mode=i==0?0:i+1;
            if(k.tKey.wasPressedThisFrame)Cycle();
            if(k.nKey.wasPressedThisFrame){automatic=!automatic;nextWeather=Time.time;}
            if(k.f9Key.wasPressedThisFrame){SetUserQuality38((quality+1)%4);HomePreferences38.Instance?.PersistHotkeys();}
            if(k.yKey.wasPressedThisFrame)season=(season+1)%4;
            if(k.mKey.wasPressedThisFrame){audioLoop.mute=!audioLoop.mute;HomePreferences38.Instance?.PersistHotkeys();}
            if(k.fKey.wasPressedThisFrame)Launch();
            if(k.gKey.wasPressedThisFrame)StartCoroutine(Fireworks());
        }
        SetTime();
        if(automatic&&Time.time>=nextWeather){
            nextWeather=Time.time+Random.Range(105f,320f);
            int[] choices=cloud<.46f?new[]{3,4,5}:season==3?new[]{2,7,8,3,0}:new[]{0,1,9,6,10,3};
            Forecast(choices[Random.Range(0,choices.Length)]);
        }
        SetPrecipitation(false);
        pack.Step(Time.deltaTime*rate,snow,rain,temperature,daylight,cover);
        if(climateArchive31!=null&&Time.unscaledTime>=climateSaveAt31){climateSaveAt31=Time.unscaledTime+45;SaveClimate31();}
        End33(begin33,false);
    }
    public static bool Sheltered(Vector3 p){
        if(HomeCampCanvas.Covered(p)||HomeRabbitGarden.Covers(p)||HomeSeedhouse.Covers(p)||HomeOrchardLoft.Covers(p))return true;
        var outside=p;
        p.x=(p.x+5)/1.5f-5;p.z=(p.z-6)/1.5f+6;
        if(p.y>3.46f)p.y-=.565f*Mathf.Clamp01((p.y-3.46f)/2.045f);
        if(p.y>5.32f)p.y=5.32f+(p.y-5.32f)/2.3f;
        float x=Mathf.Abs(p.x+5)/1.2f;
        if(x<7.06f&&p.z>4.68f&&p.z<22.44f&&p.y<9.56f-.505f*x)return true;
        if(x<10.18f&&p.z>4.95f&&p.z<22.17f&&p.y<5.85f-.164f*(x-7.68f))return true;
        if(x<3.6f&&p.z>1.58f&&p.z<6.15f&&p.y<5.78f+.206f*(p.z-4.26f))return true;
        p=outside;var a=Mathf.Abs(p.x-6);var b=Mathf.Abs(p.z-2);
        return Mathf.Max(a,b)<2.53f&&a+b<3.58f&&p.y<5.98f;
    }
    // A cell stores the most recent physical contact. Four neighbouring cells suffice
    // in the water shader: the largest wave radius is < half the .72 m cell width.
    const int ImpactSize=32;
    const float ImpactCell=.72f;
    readonly Vector4[] imprints=new Vector4[ImpactSize*ImpactSize];
    Texture2D impactField;
    Bounds pondBounds;
    float pondLevel=1.83f,lastWave=-999f;
    bool hasPond;
    ParticleSystem beads;
    bool imprintsChanged;
    int burstBudget;
    const uint WaterProbe=0xfeba1151, LandProbe=0xfeba1152;
    public int ProbeWaterFrame{get;private set;}=-1;
    public int ProbeLandFrame{get;private set;}=-1;
    public Vector3 ProbeWaterPosition{get;private set;}
    public Vector3 ProbeLandPosition{get;private set;}
    public bool ProbeWaterInField{get;private set;}
    public bool ProbeLandEjected{get;private set;}
    struct Cap {public int x,z;public bool set,solid;public Vector3 pt,normal;}
    readonly Cap[] caps=new Cap[64*64];
    static int CellIndex(Vector3 p)=>((Mathf.FloorToInt(p.x/ImpactCell)&31)+32*(Mathf.FloorToInt(p.z/ImpactCell)&31));
    void StartContacts(){
        var mirror=GetComponent<HomePondReflection>();
        if(mirror&&mirror.water){hasPond=true;pondBounds=mirror.water.bounds;pondLevel=mirror.water.transform.position.y;}
        impactField=new Texture2D(ImpactSize,ImpactSize,TextureFormat.RGBAFloat,false,true){name="Live pond contacts",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Point};
        impactField.SetPixelData(imprints,0);impactField.Apply(false,false);
        Shader.SetGlobalTexture("_DropContacts",impactField);
        beads=Cloud(Vector3.zero,Color.white);beads.name="Rain rebounds";
        var main=beads.main;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=520;
        main.gravityModifier=1;main.startSpeed=0;
        var em=beads.emission;em.enabled=false;
        var sh=beads.shape;sh.enabled=false;
        var r=beads.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
        r.sharedMaterial.shader=Resources.Load<Shader>("Precipitation");r.sharedMaterial.SetFloat("_Ice",-1);
        beads.Play();
    }
    // Cache static walkable planes, not drops. Terrain/accumulation is still sampled
    // per contact; the bridge or a stone can be the first surface above pond level.
    float ContactSurface(Vector3 p,float y,out bool waterHit,out Vector3 n){
        n=Vector3.up;waterHit=false;
        if(hasPond){var b=pondBounds;float py=pondLevel;
            if(p.x>b.min.x&&p.x<b.max.x&&p.z>b.min.z&&p.z<b.max.z&&py>y+.006f){y=py;waterHit=true;}}
        const float cell=.28f;
        int x=Mathf.FloorToInt(p.x/cell),z=Mathf.FloorToInt(p.z/cell),id=(x&63)+64*(z&63);
        ref var c=ref caps[id];
        if(!c.set||c.x!=x||c.z!=z){
            c=new Cap{x=x,z=z,set=true};
            var top=new Vector3((x+.5f)*cell,y+4,(z+.5f)*cell);
            if(Physics.Raycast(top,Vector3.down,out var hit,4.65f,(1<<8)|(1<<9),QueryTriggerInteraction.Ignore)&&!(hit.collider is TerrainCollider)&&hit.normal.y>.32f){
                c.solid=true;c.pt=hit.point;c.normal=hit.normal;
            }
        }
        if(c.solid){
            float h=c.pt.y-((p.x-c.pt.x)*c.normal.x+(p.z-c.pt.z)*c.normal.z)/c.normal.y;
            if(h>y+.005f){y=h;n=c.normal;waterHit=false;}
        }
        return y;
    }
    void Contact(Vector3 p,Vector3 normal,bool waterHit,float clock,uint seed,float speed){
        bool probe=seed==WaterProbe||seed==LandProbe;
        if(waterHit){
            int k=CellIndex(p);imprints[k]=new Vector4(p.x,p.z,clock,Mathf.Clamp(.31f+.043f*speed,.35f,1));
            imprintsChanged=true;lastWave=clock;
            if(seed==WaterProbe){ProbeWaterFrame=Time.frameCount;ProbeWaterPosition=p;
                ProbeWaterInField=imprints[k].x==p.x&&imprints[k].y==p.z&&imprints[k].z==clock;}
        }
        if(!probe&&((seed&15)!=0||burstBudget<=0))return;
        burstBudget--;
        int count=waterHit?2:3+(int)(seed&1);
        for(int j=0;j<count;j++){
            float a=(seed&1023)*.006136f+2.39996f*j;
            var lateral=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            lateral=Vector3.ProjectOnPlane(lateral,normal).normalized;
            float v=(waterHit?.42f:.75f)+.14f*j;
            var ep=new ParticleSystem.EmitParams{position=p+normal*.012f,velocity=normal*v+lateral*(.22f+.116f*j),
                startLifetime=v*.17f,startSize=.013f+.0045f*j,startColor=new Color(.86f,.93f,1,.6f+.08f*j)};
            beads.Emit(ep,1);
        }
        if(!waterHit&&seed==LandProbe){ProbeLandFrame=Time.frameCount;ProbeLandPosition=p;ProbeLandEjected=count>=3&&beads.particleCount>0;}
    }
    public bool ProbeAt(Vector3 xz,bool expectedWater,out Vector3 target){
        float h=ContactSurface(xz,pack.GroundY(xz),out var isWater,out _);target=new Vector3(xz.x,h,xz.z);
        if(isWater!=expectedWater||Sheltered(target+Vector3.up*.1f))return false;
        var ep=new ParticleSystem.EmitParams{position=target+Vector3.up*.55f,velocity=Vector3.down*10f,
            startLifetime=1.2f,startSize=.035f,randomSeed=expectedWater?WaterProbe:LandProbe};
        weather.Emit(ep,1);return true;
    }
    void LateUpdate(){
        long begin33=Begin33();burstBudget=14;Cull(weather);Cull(flakes);
        if(!impactField){End33(begin33,true);return;}
        if(imprintsChanged||Time.time-lastWave<.66f)Shader.SetGlobalFloat("_DropClock",Time.time);
        if(imprintsChanged){impactField.SetPixelData(imprints,0);impactField.Apply(false,false);imprintsChanged=false;}
        End33(begin33,true);
    }
    void Cull(ParticleSystem weather){
        if(!weather||weather.particleCount==0)return;
        int count=weather.GetParticles(drops);
        // Engine object checks, clock and transforms are identical for the entire batch.
        bool bed=pack,physical=weather==this.weather&&bed&&impactField;
        Vector3 eye=transform.position;float now=Time.time,dt=Time.deltaTime;
        for(int i=0;i<count;i++){
            var p=drops[i].position;
            if(Sheltered(p)){drops[i].remainingLifetime=-1;continue;}
            float dx=p.x-eye.x,dz=p.z-eye.z;
            if(!physical||dx*dx+dz*dz>88f){
                if(p.y<1.86f||(bed&&pack.HitsGround(p)))drops[i].remainingLifetime=-1;
                continue;
            }
            float terrainY=pack.GroundY(p);
            if(p.y>Mathf.Max(terrainY,pondLevel)+3.9f)continue;
            float h=ContactSurface(p,terrainY,out var isWater,out var normal);
            if(p.y>h)continue;
            drops[i].remainingLifetime=-1;
            var v=drops[i].totalVelocity;
            if(v.y>=-.01f)continue;
            // Back-project the falling particle to the contact within this rendered
            // frame. Pre-warmed/teleported particles already below a surface cannot fire.
            float along=Vector3.Dot(v,normal);
            if(along>=-.01f)continue;
            float back=(p.y-h)*normal.y/along;
            if(back<-.0001f||back>dt+.003f)continue;
            var hit=p-v*Mathf.Max(0,back);
            Contact(hit,normal,isWater,now-Mathf.Max(0,back),drops[i].randomSeed,-v.y);
        }
        weather.SetParticles(drops,count);
    }
    static readonly float[] SkyCover={.08f,.68f,.633f,.416f,.86f,.81f,.918f,.789f,.83f,.785f,.985f};
    bool IsSnow=>sky==2||sky==7;

    bool auditClock36;float auditHour36;
    public void AuditSeasonClock36(int requestedSeason,float requestedHour){
        var a=System.Environment.GetCommandLineArgs();
        if(System.Array.IndexOf(a,"--season-cycle-film")<0&&System.Array.IndexOf(a,"--endurance33")<0)throw new System.InvalidOperationException("Audit-only season/time control");
        season=Mathf.Clamp(requestedSeason,0,3);auditClock36=true;auditHour36=Mathf.Repeat(requestedHour,24);
    }

    void SetTime(){
        var now=System.DateTime.Now;
        float target=auditClock36?auditHour36:mode==0?(float)now.TimeOfDay.TotalHours:mode==2?12.5f:mode==3?17.5f:22;
        float dt=Time.deltaTime*rate;
        hour=filmClock31?filmHour31:Mathf.Repeat(Mathf.MoveTowardsAngle(hour*15,target*15,dt*48)/15,24);
        int value=hour>=7&&hour<17?2:hour>=5.4f&&hour<19.2f?3:4;
        if(value!=phase){phase=value;manager.Lights(phase!=2);Room(phase!=2);}bool activeBugs=phase!=2&&season==1&&rain<.28f;if(activeBugs!=bugs){bugs=activeBugs;foreach(var ps in fireflies)if(ps){if(!activeBugs)ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);else ps.Play();}}
        float r=sky==1?.27f:sky==9?.59f:sky==8?.37f:sky==6||sky==10?1:0;
        if(dt>0)cloud=Mathf.SmoothDamp(cloud,SkyCover[sky],ref cloudVelocity,4.3f,.13f,dt);
        float precursor=Mathf.SmoothStep(0,1,(cloud-.31f)/.41f);
        rainTarget=r*precursor;
        snowTarget=(sky==7?1:sky==2?.24f:sky==8?.36f:0)*precursor;
        if(dt>0)rain=Mathf.SmoothDamp(rain,rainTarget,ref rainVelocity,3.2f,.17f,dt);
        if(dt>0)snow=Mathf.SmoothDamp(snow,snowTarget,ref snowVelocity,4.6f,.13f,dt);
        seasonBlend=Mathf.Repeat(Mathf.MoveTowardsAngle(seasonBlend*90,season*90,dt*5.6f)/90,4);
        float melt=Mathf.Max(0,temperature+.15f)*(.00012f+.00019f*daylight)+.003f*rain;
        float previous=cover;
        float cap=sky==2?.23f:sky==8?.10f:1;
        cover=Mathf.Clamp01(cover+Mathf.Min(Mathf.Max(0,cap-cover),dt*snow*snow*.013f)-dt*melt);
        float meltWater=Mathf.Max(0,previous-cover);
        float evaporation=.00092f+daylight*(1-cloud*.74f)*.0058f+windSpeed*.0008f;
        wet=Mathf.Clamp01(wet+dt*rain*.067f+meltWater*2-dt*evaporation*(.14f+.86f*wet));
        // Independent reservoirs: the sheltered surface catches less rain but
        // retains film in pores long after exposed edges have turned matte.
        shadeWet=Mathf.Clamp01(shadeWet+dt*rain*.032f+meltWater*1.53f-dt*evaporation*.31f*(.14f+.86f*shadeWet));
        inside=Mathf.MoveTowards(inside,Sheltered(transform.position)?1:0,dt*.8f);
        audioLoop.volume=(1-.72f*inside)*(.17f+.43f*windSpeed+.21f*rain);
        if(hours)hours.localRotation=Quaternion.Euler(0,0,-hour*30);
        if(minutes)minutes.localRotation=Quaternion.Euler(0,0,-hour*360);
        Apply();
        Atmosphere();
        if(roomReflect41!=null){bool forceProbe=probeDue<=0;roomReflect41.Tick(transform.position,new Vector4(daylight,cloud,warmth,.6f*rain+.4f*snow),forceProbe);if(forceProbe)probeDue=Time.time+24;}
    }
    public bool ReflectionReady41()=>roomReflect41==null||roomReflect41.ReadyFor(transform.position,new Vector4(daylight,cloud,warmth,.6f*rain+.4f*snow));
    public void Room(bool on){
        room=on;
        panes.SetColor("_Glow",on?new Color(1.28f,.59f,.21f):new Color(.09f,.14f,.2f));
        foreach(var f in fixtures)if(on)f.light.enabled=true;
        
        probeDue=0;
    }
    public void SettleRoom(bool on){
        inside=Sheltered(transform.position)?1:0;
        warmth=on?1:0;
        Room(on);
        Apply();
    }
    // Normal state changes never discard water or snow already on the ground.
    public void Review(int seasonIndex,int weatherIndex,float clock)=>ReviewState(seasonIndex,weatherIndex,clock,false);
    // Only reference-photo/test fixtures start from a prescribed ground state.
    public void ReviewReference(int seasonIndex,int weatherIndex,float clock)=>ReviewState(seasonIndex,weatherIndex,clock,true);
    void ReviewState(int seasonIndex,int weatherIndex,float clock,bool seedSurface){
        if(weather)weather.Clear();if(flakes)flakes.Clear();if(beads)beads.Clear();if(impactField){System.Array.Clear(imprints,0,imprints.Length);imprintsChanged=true;}
        seasonBlend=season=seasonIndex;sky=weatherIndex;hour=clock;mode=clock>19||clock<5.4f?4:clock>16||clock<7?3:2;
        phase=mode;if(manager)manager.Lights(phase!=2);cloud=SkyCover[sky];rain=sky==6||sky==10?1:sky==1?.27f:sky==9?.59f:sky==8?.37f:0;snow=sky==7?1:sky==2?.24f:sky==8?.36f:0;climateTemperature=IsSnow?-3:13+13*Mathf.Sin(seasonBlend*Mathf.PI*.5f);
        if(seedSurface){wet=shadeWet=rain;cover=snow;eaveWater=rain;}
        Apply();Rain();
    }
    public void Preview(){hour=22;phase=4;sky=1;rain=.78f;wet=.8f;cloud=.8f;Apply();Rain();if(weather){weather.Simulate(1.25f);LateUpdate();weather.Pause();}}
    void Apply(){
        float angle=(hour-6)*Mathf.PI/12;
        float altitude=Mathf.Sin(angle);
        daylight=Mathf.SmoothStep(0,1,(altitude+.18f)/.48f);
        float gold=Mathf.Exp(-Mathf.Pow(altitude*2.14f,2));
        if(airScreen){
            float air=daylight*Mathf.Clamp01(altitude*10)*(1-cloud*.64f)*(1+.38f*inside*altitude)+(.18f*rain+.12f*snow)*daylight;
            airScreen.enabled=quality>0&&air>.012f&&transform.position.y<22;
            Shader.SetGlobalVector("_AirLight",new Vector4(air*Mathf.Lerp(.018f,.032f,gold),inside,quality==1?35:48,quality==1?24:quality==2?32:44));
        }
        float wind=.38f+cloud*.59f+.13f*Mathf.Sin(Time.time*.49f)+.14f*Mathf.PerlinNoise(Time.time*.2f,9.8f);
        windSpeed=wind;
        windBearing=.38f+.44f*Mathf.Sin(Time.time*.037f)+.24f*Mathf.Sin(Time.time*.079f);
        Shader.SetGlobalVector("_OrchardAir",new Vector4(Mathf.Cos(windBearing),Mathf.Sin(windBearing),rain,snow));
        if(Application.isPlaying&&skyTravelFrame31!=Time.frameCount&&(rate!=0||climateArchive31==null)){skyTravelFrame31=Time.frameCount;skyTravel31+=new Vector2(Mathf.Cos(windBearing),Mathf.Sin(windBearing))*Time.deltaTime*Mathf.Lerp(.00072f,.00186f,cloud); }
        Shader.SetGlobalVector("_SkyTravel31",new Vector4(skyTravel31.x,skyTravel31.y,0,0));
        float annual=Mathf.Sin(seasonBlend*Mathf.PI*.5f);
        temperature=13+13*annual+daylight*5-3*cloud;
        climateTemperature=Mathf.MoveTowards(climateTemperature,Mathf.Lerp(temperature,-3,Mathf.Clamp01(snow*4)),Time.deltaTime*rate*1.8f);temperature=climateTemperature;
        humidity=Mathf.Clamp01(.38f+cloud*.37f+wet*.25f);
        Shader.SetGlobalVector("_GardenAir",new Vector4(temperature,humidity,windSpeed,inside));
        Shader.SetGlobalFloat("_HomePhase",phase);
        Shader.SetGlobalFloat("_Phenology",Application.isPlaying?seasonBlend:season);Shader.SetGlobalFloat("_Rain",rain);
        Shader.SetGlobalVector("_GardenClimate",new Vector4(season,wind,wet,cover));
        Shader.SetGlobalVector("_SurfaceReservoirs",new Vector4(wet,shadeWet,cover,0));
        Shader.SetGlobalVector("_GardenSky",new Vector4(daylight,gold,cloud,hour));
        float stormVolume=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.96f,cloud));
        Shader.SetGlobalVector("_CloudVolume40",new Vector4(Mathf.Lerp(940f,610f,stormVolume)*(1-.085f*snow),Mathf.Lerp(520f,680f,stormVolume),.00034f,Mathf.Lerp(.0107f,.0159f,stormVolume)));
        float noon=Mathf.SmoothStep(0,1,(altitude-.52f)/.48f);
        float elevation=(altitude+.105f*Mathf.Sin(altitude*Mathf.PI))*(39f+12f*annual)-noon*(8.2f+5.3f*annual);
        // A continuous arc keeps the light, shadows and sky disc aligned across midnight.
        float delta=hour-12;
        float turn=Mathf.SmoothStep(0,1,(Mathf.Abs(delta)-4.46f)/1.19f)*(1-Mathf.SmoothStep(0,1,(Mathf.Abs(delta)-6)/5));
        float azimuth=15f*delta-19f+3*Mathf.Sin(delta*Mathf.PI/12)+61*turn*Mathf.Sign(delta);
        // Ease through the southern windows without changing the low sun at either horizon.
        float meridian=Mathf.Clamp01((delta+.8f)/4.7f);
        float approach=Mathf.SmoothStep(0,1,(delta+5.2f)/4.4f);
        azimuth+=40*approach*(1-meridian*meridian*(3-2*meridian));
        sun.transform.rotation=Quaternion.Euler(Mathf.Abs(elevation),azimuth+(altitude<0?180:0),0);
        Shader.SetGlobalVector("_GardenSun",-sun.transform.forward);
        // A cloud opening is a large source, not a second sun. Only liquid
        // weather changes the wood/water response; snow gets its own light balance.
        float showerKey=daylight*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.39f,.9f,cloud))*Mathf.Sqrt(rain)*(1-.74f*snow);
        float snowKey=daylight*Mathf.Clamp01(snow*1.28f)*(1-.67f*rain);
        var softDir=(-sun.transform.forward+Vector3.up*.31f).normalized;
        Shader.SetGlobalVector("_CloudWindow",new Vector4(softDir.x,softDir.y,softDir.z,showerKey));
        sun.color=Color.Lerp(new Color(.69f,.76f,.91f),Color.Lerp(new Color(1,.938f,.845f),new Color(1,.704f,.448f),gold),daylight);
        sun.shadowStrength=Mathf.Lerp(.949f,.424f,cloud*cloud)*(1-.19f*showerKey-.095f*snowKey);
        UpdateCloudCookie40();
        if(transport42!=null){var actual=-sun.transform.forward;var signed=actual*(hour<6||hour>18?-1:1);float darkness=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.235f,-.033f,signed.y));var source=darkness>.5f?-signed:signed;
            transport42.Tick(transform.position,new Vector4(daylight,gold,cloud,hour),new Vector4(Mathf.Cos(windBearing),Mathf.Sin(windBearing),rain,snow),new Vector4(skyTravel31.x,skyTravel31.y,0,0),Shader.GetGlobalVector("_CloudVolume40"),source);}
        sun.color=Color.Lerp(sun.color,new Color(.897f,.93f,.973f),cloud*cloud*.79f);
        sun.intensity=Mathf.Lerp(.58f,5.68f+1.62f*gold+.47f*noon,daylight)*(1-.805f*cloud*cloud)*(1-.18f*cloud)*(1-Mathf.Exp(-altitude*altitude*340));
        sun.color=Color.Lerp(sun.color,new Color(.973f,.965f,.948f),.68f*showerKey+.35f*snowKey);
        sun.intensity*=1+.26f*showerKey+.19f*snowKey;
        if(village)village.SetColor("_EmissionColor",new Color(3.2f,1.42f,.52f)*(1-daylight));
        RenderSettings.skybox.SetFloat("_Exposure",Mathf.Lerp(.12f,.85f,daylight));
        float dawn=Mathf.Exp(-Mathf.Pow((hour-6.58f)/1.14f,2))*(.003f+.006f*Mathf.Clamp01(1-Mathf.Min(seasonBlend,4-seasonBlend)));
        float targetFog=sky==5?.026f:dawn+.011f*snow+.0028f*rain;
        atmosphere=rate==0?(climateArchive31!=null?atmosphere:targetFog):Mathf.MoveTowards(atmosphere,targetFog,Time.deltaTime*.004f);
        Shader.SetGlobalFloat("_ValleyFog",Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.012f,.026f,atmosphere)));
        RenderSettings.fogDensity=(.0058f+.0085f*cloud+.0042f*rain+atmosphere+.005f*gold)*(1-.68f*inside)*(1-.25f*showerKey-.12f*snowKey);
        // Share the cloud base radiance with the ridge, forest and URP fog.
        float shower=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.935f,cloud))*Mathf.Sqrt(Mathf.Clamp01(rain))*(1-.87f*snow);
        var rainAir=Color.Lerp(new Color(.012f,.021f,.038f),new Color(.142f,.163f,.187f),daylight);
        rainAir=Color.Lerp(rainAir,new Color(.148f,.124f,.141f),gold*daylight*.61f);
        rainAir=Color.Lerp(rainAir,new Color(.159f,.171f,.177f),.62f*showerKey);
        Shader.SetGlobalVector("_RainAir",new Vector4(rainAir.r,rainAir.g,rainAir.b,shower));
        var fairFog=Color.Lerp(new Color(.135f,.18f,.31f),Color.Lerp(new Color(.609f,.729f,.84f),new Color(.895f,.591f,.396f),gold),daylight);
        // Snow scatters the available sky light: keep dusk warm at the horizon
        // without making a moonless snowfall glow white or bleaching a storm.
        float veil=Mathf.Clamp01(snow*(.21f+.36f*cloud))*(1-.45f*inside);
        var snowAir=Color.Lerp(new Color(.109f,.15f,.229f),Color.Lerp(new Color(.71f,.767f,.829f),new Color(.817f,.702f,.652f),gold*.59f),daylight);
        RenderSettings.fogColor=Color.Lerp(Color.Lerp(fairFog,rainAir.gamma,shower),snowAir,veil);
        RenderSettings.ambientMode=AmbientMode.Trilight;
        var ambient=Color.Lerp(new Color(.224f,.291f,.425f),Color.Lerp(new Color(.451f,.552f,.695f),new Color(.548f,.605f,.674f),cloud),daylight);
        warmth=Mathf.MoveTowards(warmth,room?1:0,Time.deltaTime*.86f);
        float nearbyLamp=0,nearbyWeight=0;
        foreach(var f in fixtures){
            float dist=transform.position.y>24?95:(f.light.transform.position-transform.position).sqrMagnitude;
            float fade=balanced?1-Mathf.SmoothStep(0,1,(dist-123f)/167f):1;
            float device=manager&&manager.living?manager.living.Brightness(f.light,warmth):warmth;
            float bounceWeight=1-Mathf.SmoothStep(0,1,(dist-4)/48);nearbyLamp+=Mathf.Clamp01(device)*bounceWeight;nearbyWeight+=bounceWeight;
            f.light.intensity=f.power*Mathf.SmoothStep(0,1,device)*fade*(f.light.type==LightType.Spot?.71f:1.117f);
            f.light.enabled=device>.001f&&fade>0;
            if(f.light.type==LightType.Spot&&f.light.transform.root.name=="Overhead fixtures")
                f.light.shadows=balanced&&dist>80?LightShadows.None:LightShadows.Soft;
        }
        
        WindowLight();
        Shader.SetGlobalVector("_InteriorFlux",new Vector4(daylight*(1-.23f*cloud+.25f*cover),warmth,Mathf.Clamp01(.19f+gold*.81f)*(1-.75f*cloud),cover));
        float lampGlow=inside*Mathf.Clamp01(nearbyLamp/Mathf.Max(1,nearbyWeight));var indirect=new Color(1,.90f,.78f)*(.118f*lampGlow+.081f*daylight);
        RenderSettings.ambientSkyColor=ambient*(1+.077f*gold+.086f*veil*daylight+.09f*showerKey+.05f*snowKey);
        RenderSettings.ambientEquatorColor=ambient*(.806f-.107f*showerKey-.064f*snowKey)+indirect*(.91f+.34f*noon);
        RenderSettings.ambientGroundColor=ambient*Color.Lerp(new Color(.49f,.454f,.412f),new Color(.81f,.896f,.974f),cover)*(1-.12f*showerKey-.057f*snowKey)+indirect;
        float honey=gold*daylight*(1-cloud)*(1-.72f*inside);
        if(volume.profile.TryGet<Bloom>(out var halo)){
            halo.intensity.Override(.396f+.203f*honey+.083f*(1-daylight));
            halo.threshold.Override(.991f-.135f*honey);
        }
        if(volume.profile.TryGet<SplitToning>(out var tint)){
            tint.shadows.Override(Color.Lerp(new Color(.477f,.498f,.529f),new Color(.451f,.483f,.561f),honey));
            tint.highlights.Override(Color.Lerp(new Color(.544f,.509f,.476f),new Color(.581f,.508f,.456f),honey));
        }
        if(volume.profile.TryGet<ColorAdjustments>(out var color))color.postExposure.Override(.11f-.59f*daylight+inside*(Mathf.Lerp(1.15f,.97f+.105f*cloud,daylight)+.035f*lampGlow)+gold*.24f+cloud*.34f-.115f*rain-.155f*cover);
    }
    public void Cycle(){automatic=false;Forecast((sky+1)%WeatherNames.Length);}

    ParticleSystem Cloud(Vector3 at,Color color){
        var go=new GameObject("Sky particles");go.transform.position=at;
        var fx=go.AddComponent<ParticleSystem>();fx.Stop();
        var renderer=go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=new Material(particle);renderer.sharedMaterial.SetColor("_Tint",color);
        return fx;
    }
    void SetPrecipitation(bool settle){
        float gust=.82f+.23f*Mathf.Sin(Time.time*.53f)+.11f*Mathf.Sin(Time.time*1.17f);
        var breeze=new Vector3(Mathf.Cos(windBearing),0,Mathf.Sin(windBearing))*windSpeed*gust;
        void Configure(ParticleSystem ps,bool ice,float amount){
            if(!ps)return;
            bool inactive=amount<.0001f;
            if(!settle&&inactive&&(ice?snowIdle:rainIdle))return;
            if(ice)snowIdle=inactive;else rainIdle=inactive;
            var drift=breeze*(ice?.59f:.68f+1.58f*rain);
            ps.transform.position=transform.position+Vector3.up*8-drift*(ice?3.9f:.72f);
            float band=ice?1:.94f+.086f*Mathf.Sin(Time.time*1.13f+transform.position.x*.18f)+.043f*Mathf.Sin(Time.time*.47f-transform.position.z*.26f);
            var em=ps.emission;em.rateOverTime=amount*(ice?733:3940)*band;
            var speed=ps.velocityOverLifetime;
            speed.x=drift.x;speed.z=drift.z;
            if(settle&&amount>.001f){
                ps.Simulate(ice?7.7f:1.32f,false,true,false);
                Cull(ps);ps.Play(false);
                Debug.Log("SKY_DROPS "+(ice?"snow ":"rain ")+ps.particleCount);
            }
        }
        Configure(weather,false,rain);Configure(flakes,true,snow);
    }
    public void SettlePrecipitation()=>SetPrecipitation(true);
    void Rain(){
        if(!Application.isPlaying||weather)return;
        var shader=Resources.Load<Shader>("Precipitation");
        ParticleSystem Create(bool icy){
            var fx=Cloud(transform.position+Vector3.up*8,Color.white);
            var renderer=fx.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial.shader=shader;renderer.sharedMaterial.SetFloat("_Ice",icy?1:0);
            renderer.maxParticleSize=icy?.027f:.083f;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var m=fx.main;m.simulationSpace=ParticleSystemSimulationSpace.World;m.maxParticles=5700;m.startLifetime=icy?10:1.68f;
            m.startColor=new ParticleSystem.MinMaxGradient(new Color(.47f,.68f,.83f,icy?.44f:.16f),new Color(1,1,1,icy?.92f:.48f));
            m.startSize=icy?new ParticleSystem.MinMaxCurve(.014f,.054f):new ParticleSystem.MinMaxCurve(.009f,.024f);
            m.startSpeed=icy?new ParticleSystem.MinMaxCurve(.92f,2.07f):new ParticleSystem.MinMaxCurve(8.1f,13.7f);
            var sh=fx.shape;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=new Vector3(22,22,.42f);
            fx.transform.rotation=Quaternion.Euler(90,0,0);
            var e=fx.emission;e.rateOverTime=0;
            var speed=fx.velocityOverLifetime;speed.enabled=true;speed.space=ParticleSystemSimulationSpace.World;
            if(icy){
                var noise=fx.noise;noise.enabled=true;noise.strength=.31f;noise.frequency=.56f;noise.scrollSpeed=.22f;
                noise.quality=ParticleSystemNoiseQuality.Medium;
                m.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);
                var spin=fx.rotationOverLifetime;spin.enabled=true;spin.z=new ParticleSystem.MinMaxCurve(-2.14f,2.53f);
            }else{
                renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.velocityScale=.014f;renderer.lengthScale=1.15f;
            }
            fx.Play();return fx;
        }
        weather=Create(false);flakes=Create(true);StartContacts();
    }
    public void Launch(){StartCoroutine(Fly());}
    IEnumerator Fly(){
        var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Destroy(g.GetComponent<Collider>());
        g.transform.localScale=new Vector3(.51f,.36f,.51f);
        g.GetComponent<Renderer>().sharedMaterial=glow;
        foreach(int sign in new[]{-1,1}){
            var rim=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Destroy(rim.GetComponent<Collider>());
            rim.transform.SetParent(g.transform,false);
            rim.transform.localPosition=Vector3.up*.99f*sign;
            rim.transform.localScale=new Vector3(1.04f,.052f,1.04f);
            rim.GetComponent<Renderer>().sharedMaterial=manager.dark;
        }
        var l=g.AddComponent<Light>();l.range=4;l.intensity=3;l.color=new Color(1,.4f,.12f);
        var origin=transform.position+Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized*2;
        for(float t=0;t<28;t+=Time.deltaTime){
            g.transform.position=origin+new Vector3(.5f*Mathf.Sin(t),t*.94f,t*.3f);yield return null;
        }
        Destroy(g);
    }
    IEnumerator Fireworks(){
        for(int i=0;i<3;i++){
            var fx=Cloud(transform.position+Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized*14+Vector3.up*(7+i)+Random.insideUnitSphere*3,i==1?new Color(6,1,2):new Color(7,3,.48f));
            var m=fx.main;m.startSpeed=new ParticleSystem.MinMaxCurve(1,4);m.startLifetime=1.8f;m.gravityModifier=.25f;m.startSize=.14f;
            var shape=fx.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.1f;
            var e=fx.emission;e.enabled=false;
            fx.Play();fx.Emit(160);Destroy(fx.GetComponent<Renderer>().sharedMaterial,2);Destroy(fx.gameObject,2);
            yield return new WaitForSeconds(.62f);
        }
    }
    void Sound(){
        int rate=22050;var data=new float[rate*23];float low=0;
        for(int i=0;i<data.Length;i++){
            float t=(float)i/rate,n=Random.value-.5f;low+=.038f*(n-low);
            data[i]=low*(.154f+.042f*Mathf.Sin(2.094395f*t));
        }
        if(audioLoop.clip)Destroy(audioLoop.clip);
        audioLoop.clip=AudioClip.Create("Wind",data.Length,1,rate,false);
        audioLoop.clip.SetData(data,0);audioLoop.Play();
    }
}
