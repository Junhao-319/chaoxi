using UnityEngine;
using System.Collections;
using System.Linq;

public class Home3DSelfCheck : MonoBehaviour {
    bool WalkTrails(){
        const int n=201;
        int Index(int x,int z)=>(z*2+100)*n+x*2+100;
        var queue=new System.Collections.Generic.Queue<int>();
        var cells=new int[n*n];
        int start=Index(0,-11);
        queue.Enqueue(start);cells[start]=1;
        while(queue.Count>0){
            int cell=queue.Dequeue();
            foreach(int delta in new[]{1,-1,n,-n}){
                int next=cell+delta;
                if(next<0||next>=cells.Length||cells[next]!=0||Mathf.Abs(next%n-cell%n)>1)continue;
                var at=new Vector3((next%n-100)*.5f,4.4f,(next/n-100)*.5f);
                float floor=Terrain.activeTerrain.SampleHeight(at);
                if(Physics.Raycast(at,Vector3.down,out var hit,5,1<<8))floor=Mathf.Max(floor,hit.point.y);
                at.y=floor+1.06f;
                if(floor<1.78f||Physics.CheckSphere(at,.28f,1<<9,QueryTriggerInteraction.Ignore)){cells[next]=-1;continue;}
                cells[next]=cells[cell]+1;queue.Enqueue(next);
            }
        }
        var steps=new[]{Index(-5,4),Index(-39,2),Index(39,2),Index(0,-38),Index(10,41)}.Select(i=>cells[i]).ToArray();
        Debug.Log("MEADOW_PATHS porch west east south north "+string.Join(",",steps));
        return steps.All(i=>i>1);
    }
    IEnumerator Start(){
        if(!System.Environment.GetCommandLineArgs().Contains("--home3d-self-check"))yield break;
        Application.runInBackground=true;
        yield return null;
        var env=GetComponent<Home3DEnvironmentController>();
        // Stored goods become reachable only after opening their actual enclosure.
        var cabinet=GetComponent<Home3DInteractionManager>()?.living?.storage;
        HomeStorage.Unit demo=null;bool cabinetWasOpen=false;var bodyStart=transform.position;
        if(cabinet&&cabinet.Ready){demo=cabinet.Units.FirstOrDefault(x=>x.id=="cold.low");if(demo!=null){cabinetWasOpen=demo.open;var entryDoor=FindObjectsByType<Home3DInteractable>().FirstOrDefault(x=>x.action==Home3DInteractable.Kind.Door);
           if(entryDoor){entryDoor.open=true;for(int k=0;k<14;k++)entryDoor.StepLeaf(.08f,Vector3.one*1000);Physics.SyncTransforms();}var access=new HomeEstateGrid(transform.position);if(access.Ray(demo.handle,out var approach,out _)>=0){if(!demo.open)cabinet.Use(demo.handle);transform.position=new Vector3(8.57f,4.16f,19.19f);float stop=Time.realtimeSinceStartup+3;while(demo.angle<.97f&&Time.realtimeSinceStartup<stop)yield return null;cabinet.DrawItems();}}}
        transform.position=bodyStart;Physics.SyncTransforms();var targets=FindObjectsByType<Home3DInteractable>();
        var fish=FindObjectsByType<Home3DKoiFish>();
        Physics.SyncTransforms();
        var reachable=new System.Collections.Generic.HashSet<Home3DInteractable.Kind>();
        foreach(var a in targets){
            var center=a.GetComponent<BoxCollider>().bounds.center;
            for(int i=0;i<12;i++){
                var eye=center+Quaternion.Euler(0,i*30,0)*Vector3.forward*2.35f;
                float h=Terrain.activeTerrain.SampleHeight(eye);
                if(Physics.Raycast(new Vector3(eye.x,4.4f,eye.z),Vector3.down,out var floor,5,1<<8))h=Mathf.Max(h,floor.point.y);
                eye.y=h+1.63f;
                if(h<1.78f||Physics.CheckSphere(eye-Vector3.up*.57f,.21f,1<<9))continue;
                if(Physics.Raycast(eye,(center-eye).normalized,out var hit,4.4f,(1<<8)|(1<<9)|(1<<10),QueryTriggerInteraction.Collide)&&hit.collider.gameObject==a.gameObject){
                    reachable.Add(a.action);break;
                }
            }
        }
        if(cabinet&&demo!=null&&demo.angle>.95f){var grid=new HomeEstateGrid(transform.position);var milk=cabinet.StockOf("milk.01");var lemon=cabinet.StockOf("lemon.01");bool a=milk&&grid.Ray(milk,out _,out _)>=0;bool b=lemon&&grid.Ray(lemon,out _,out _)>=0;Debug.Log("HOME_DIRECT_STOCK milk="+a+" lemon="+b);if(a&&b)reachable.Add(Home3DInteractable.Kind.Stock);else reachable.Remove(Home3DInteractable.Kind.Stock);if(!cabinetWasOpen)cabinet.Use(demo.handle);}
        foreach(Home3DInteractable.Kind k in System.Enum.GetValues(typeof(Home3DInteractable.Kind)))if(!reachable.Contains(k))Debug.LogWarning("HOME_NO_RAY "+k);
        Debug.Log("HOME_REACHABLE_KINDS "+reachable.Count);
        var positions=fish.Select(f=>f.transform.position).ToArray();
        var door=targets.First(t=>t.action==Home3DInteractable.Kind.Door);
        door.open=true;

        Debug.Log($"HOME_RUNTIME {env.Status} targets={targets.Length} koi={fish.Length}");
        env.Room(true);
        yield return new WaitForEndOfFrame();
        var cam=GetComponent<Camera>();
        var rt=RenderTexture.GetTemporary(1280,720,24);
        var prev=RenderTexture.active;
        cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
        var shot=new Texture2D(1280,720,TextureFormat.RGB24,false);
        shot.ReadPixels(new Rect(0,0,1280,720),0,0);shot.Apply();
        cam.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);
        var proofPath=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath),"residence_player_view_"+System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff")+".png");if(!System.IO.File.Exists(proofPath))System.IO.File.WriteAllBytes(proofPath,shot.EncodeToPNG());
        Destroy(shot);
        yield return null;
        env.Cycle();
        yield return new WaitForSeconds(.7f);
        env.Cycle();env.Room(false);
        yield return new WaitForSeconds(.7f);
        env.Cycle();env.Launch();
        yield return new WaitForSeconds(.5f);
        Physics.SyncTransforms();
        Home3DOverview.VerifyRoutes();
        var overview=GetComponent<Home3DOverview>();
        bool viewOk=true;
        if(overview){
            var saved=transform.position;var look=transform.rotation;
            overview.SetOverview(true);yield return new WaitForEndOfFrame();
            viewOk=cam.orthographic&&!GetComponent<Home3DFirstPersonController>().enabled;
            overview.SetOverview(false);
            viewOk=viewOk&&!cam.orthographic&&transform.position==saved&&Quaternion.Angle(transform.rotation,look)<.1f&&GetComponent<Home3DInteractionManager>().enabled;
            Debug.Log("RESIDENCE_OVERVIEW="+viewOk);
        }
        bool paths=WalkTrails();
        var interaction=GetComponent<Home3DInteractionManager>();
        var player=GetComponent<Home3DFirstPersonController>();
        int seats=0;
        foreach(var a in targets){
            if(a.action is not (Home3DInteractable.Kind.Bed or Home3DInteractable.Kind.Sofa or Home3DInteractable.Kind.Swing or Home3DInteractable.Kind.Seat or Home3DInteractable.Kind.Pavilion or Home3DInteractable.Kind.Chair or Home3DInteractable.Kind.Scope))continue;
            var before=transform.position;var direction=transform.rotation;float field=cam.fieldOfView;
            interaction.Sit(a);
            var anchor=transform.position;var gaze=transform.rotation;
            player.Look(new Vector2(37,14));
            bool moved=Quaternion.Angle(gaze,transform.rotation)>30&&transform.position==anchor&&player.seated;
            interaction.Stand();player.Look(Vector2.zero);
            viewOk&=moved&&!player.seated&&before==transform.position&&Quaternion.Angle(direction,transform.rotation)<.2f&&Mathf.Abs(cam.fieldOfView-field)<.01f;
            seats++;
        }
        Debug.Log("MEADOW_LOOK "+seats+" restore="+viewOk);
        bool life=GetComponent<Home3DHarvest>().Verify();Debug.Log("LIFE_HARVEST="+life);
        bool ok=life&&paths&&viewOk&&reachable.Count==System.Enum.GetValues(typeof(Home3DInteractable.Kind)).Length&&fish.Length==12&&fish.Select((f,i)=>f.transform.position!=positions[i]).All(m=>m)&&door.pivot.localEulerAngles.y>200&&targets.Select(t=>t.action).Distinct().Count()==System.Enum.GetValues(typeof(Home3DInteractable.Kind)).Length;
        Debug.Log($"HOME_RUNTIME_CHECK={ok} frames={Time.frameCount}");
        if(System.Environment.GetCommandLineArgs().Contains("--phase1-benchmark")){
            for(int s=0;s<4;s++){
                env.ReviewReference(s,new[]{0,6,3,7}[s],s==2?17.5f:12.5f);
                yield return new WaitForSecondsRealtime(.35f);
                Debug.Log("PHASE1_STATE "+env.Status);
            }
            env.ReviewReference(1,0,12.5f);
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            var target=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32);
            cam.enabled=false;cam.targetTexture=target;
            var cpu=new Texture2D(1,1,TextureFormat.RGB24,false);
            void Drain(){
                var old=RenderTexture.active;RenderTexture.active=target;
                cpu.ReadPixels(new Rect(960,540,1,1),0,0,false);RenderTexture.active=old;
            }
            GetComponent<Home3DFirstPersonController>().enabled=false;
            Vector3[] eyes={new(0,3.65f,-7),new(-4.72f,4.96f,7.95f),new(7.4f,6.7f,-8.1f),new(2,17.4f,-31)};
            Vector3[] focus={new(-3,4,6),new(-5,4.26f,11),new(6,3.5f,-.1f),new(-1.3f,3.1f,-4)};
            for(int j=0;j<4;j++){
                transform.position=eyes[j];transform.LookAt(focus[j]);
                cam.fieldOfView=new[]{65,82,66,56}[j];
                env.ReviewReference(new[]{1,2,0,3}[j],new[]{0,3,6,7}[j],j==1?17.5f:12.5f);
                for(int f=0;f<12;f++){cam.Render();yield return null;}
                Drain();
                var ms=new float[90];var watch=System.Diagnostics.Stopwatch.StartNew();
                for(int i=0;i<ms.Length;i++){
                    double begin=watch.Elapsed.TotalMilliseconds;
                    transform.rotation=Quaternion.Euler(0,.05f,0)*transform.rotation;
                    cam.Render();yield return null;
                    if(i==ms.Length-1)Drain();
                    ms[i]=(float)(watch.Elapsed.TotalMilliseconds-begin);
                }
                System.Array.Sort(ms);
                Debug.Log($"PHASE1_BENCH {target.width}x{target.height} {SystemInfo.graphicsDeviceName} view={j} {env.Status} meanFPS={1000/ms.Average():F1} p50={ms[45]:F1}ms p95={ms[85]:F1}ms");
                if(j==3||j==0||j==1){
                    var old=RenderTexture.active;RenderTexture.active=target;
                    var winter=new Texture2D(1920,1080,TextureFormat.RGB24,false);
                    winter.ReadPixels(new Rect(0,0,1920,1080),0,0);winter.Apply();RenderTexture.active=old;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath),"..","..","ResidenceReview",j==3?"home3d_snow.png":j==1?"home3d_room.png":"home3d_summer.png"),winter.EncodeToPNG());
                    Destroy(winter);
                }
            }
            cam.targetTexture=null;RenderTexture.ReleaseTemporary(target);Destroy(cpu);
        }
        if(System.Environment.GetCommandLineArgs().Contains("--impact-check")){
            player.enabled=false;env.ReviewReference(1,6,13);env.rate=0;
            // The old rain floor at 1.86m was above the 1.83m pond. Send labelled
            // real particles through both surfaces, alongside naturally emitted rain.
            Vector3 water=default,land=default;bool haveWater=false,haveLand=false;
            transform.position=new Vector3(7,3.21f,-3.9f);transform.LookAt(new Vector3(6,1.83f,-2.2f));
            yield return null;
            for(int i=0;i<8&&!haveWater;i++)haveWater=env.ProbeAt(new Vector3(5+i*.34f,0,-2.85f),true,out water);
            for(int i=0;i<9&&!haveLand;i++)haveLand=env.ProbeAt(new Vector3(9+i*.38f,0,-5.9f),false,out land);
            float stop=Time.realtimeSinceStartup+3;
            while(Time.realtimeSinceStartup<stop&&(env.ProbeWaterFrame<0||env.ProbeLandFrame<0))yield return null;
            bool sync=haveWater&&env.ProbeWaterFrame>=0&&env.ProbeWaterInField&&Vector3.Distance(water,env.ProbeWaterPosition)<.24f;
            bool splash=haveLand&&env.ProbeLandFrame>=0&&env.ProbeLandEjected&&Vector3.Distance(land,env.ProbeLandPosition)<.24f;
            Debug.Log($"IMPACT_PROBES water={sync} land={splash} waterFrame={env.ProbeWaterFrame} landFrame={env.ProbeLandFrame} waterError={Vector3.Distance(water,env.ProbeWaterPosition):F4} landError={Vector3.Distance(land,env.ProbeLandPosition):F4}");
            ok&=sync&&splash;
            if(System.Environment.GetCommandLineArgs().Contains("--impact-photos")&&sync&&splash){
                // Document the ordinary renderer at a fixed capture cadence. These
                // frames are not benchmark data. Never draw markers on the particle.
                string root=System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath),"..","..","ContactFrames"));
                if(System.IO.Directory.Exists(root))throw new System.IO.IOException("Refusing to overwrite contact frames: "+root);
                System.IO.Directory.CreateDirectory(root);
                var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
                var frameRT=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
                var oldTarget=cam.targetTexture;var oldCadence=Time.captureFramerate;
                var end=new WaitForEndOfFrame();cam.targetTexture=frameRT;cam.fieldOfView=35;
                Time.captureFramerate=60;
                var frameLog=new System.Collections.Generic.List<string>{"surface,captureFrame,gameFrame,impactFrame,impactX,impactY,impactZ"};
                foreach(bool liquid in new[]{true,false}){
                    var mark=liquid?water:land;
                    if(!liquid){
                        // This open path is the existing snow-detail review camera;
                        // the bank's ground target is partly obscured by a railing.
                        transform.position=new Vector3(-1.1f,3.3f,-15.8f);
                        if(!env.ProbeAt(new Vector3(-1.02f,0,-15.4f),false,out mark)){ok=false;continue;}
                    }
                    string label=liquid?"water":"land";
                    transform.position=mark+new Vector3(.42f,liquid?.73f:.63f,-1.16f);
                    transform.LookAt(mark+new Vector3(.02f,.084f,0));
                    for(int j=0;j<8;j++)yield return end;
                    if(!env.ProbeAt(mark,liquid,out _)){ok=false;continue;}
                    for(int j=0;j<22;j++){
                        yield return end;
                        cam.Render();var active=RenderTexture.active;RenderTexture.active=frameRT;
                        image.ReadPixels(new Rect(0,0,1280,720),0,0,false);
                        RenderTexture.active=active;
                        string name=label+"-"+j.ToString("D2")+".jpg";
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(root,name),image.EncodeToJPG(96));
                        int hitFrame=liquid?env.ProbeWaterFrame:env.ProbeLandFrame;
                        var point=liquid?env.ProbeWaterPosition:env.ProbeLandPosition;
                        frameLog.Add(System.FormattableString.Invariant($"{label},{j},{Time.frameCount},{hitFrame},{point.x:F4},{point.y:F4},{point.z:F4}"));
                    }
                }
                Time.captureFramerate=oldCadence;cam.targetTexture=oldTarget;
                RenderTexture.ReleaseTemporary(frameRT);Destroy(image);
                System.IO.File.WriteAllLines(System.IO.Path.Combine(root,"timing.csv"),frameLog);
                Debug.Log("CONTACT_CAPTURE "+(frameLog.Count-1)+" actual frames at 60 steps/second");
            }
        }
        if(System.Environment.GetCommandLineArgs().Contains("--surface-memory")){
            var pack=GetComponent<Home3DSnowpack>();
            var sample=new Vector3(-1.02f,0,-15.4f);
            int oldStep=Time.captureFramerate;Time.captureFramerate=60;env.rate=12;player.enabled=false;
            foreach(var tr in new[]{(6,0,"rain-clear"),(7,0,"snow-clear"),(7,6,"snow-rain")}){
                env.ReviewReference(tr.Item1==7?3:1,tr.Item1,12.5f);
                pack.Step(.25f,0,env.Rainfall,env.Warmth,env.Sunlight,env.SnowDepth/.19f);
                float open0=env.Moisture,shade0=env.ShelteredMoisture,snow0=env.SnowDepth,local0=pack.DepthAt(sample);
                env.Forecast(tr.Item2);
                bool same=Mathf.Abs(open0-env.Moisture)+Mathf.Abs(snow0-env.SnowDepth)+Mathf.Abs(shade0-env.ShelteredMoisture)<.00001f;
                for(int j=0;j<5;j++)yield return null; // one climate second
                float earlyWet=env.Moisture,earlySnow=env.SnowDepth,earlyLocal=pack.DepthAt(sample);
                for(int j=5;j<360;j++)yield return null; // 72 climate seconds
                var uploaded=Shader.GetGlobalVector("_SurfaceReservoirs");
                bool bound=Mathf.Abs(uploaded.x-env.Moisture)<.0001f&&Mathf.Abs(uploaded.y-env.ShelteredMoisture)<.0001f;
                bool gradual=tr.Item1==6?earlyWet>.9f&&env.Moisture<earlyWet-.035f&&env.ShelteredMoisture>env.Moisture+.025f:
                    earlySnow>snow0*.94f&&earlyLocal>=local0-.012f&&env.SnowDepth<earlySnow-.002f&&env.Moisture>.008f;
                bool pass=same&&gradual&&bound;ok&=pass;
                Debug.Log(System.FormattableString.Invariant($"SURFACE_MEMORY {tr.Item3} pass={pass} instant={same} gpuInputs={bound} wet[t0,1,72]={open0:F3},{earlyWet:F3},{env.Moisture:F3} shade72={env.ShelteredMoisture:F3} snowMeters[t0,1,72]={snow0:F4},{earlySnow:F4},{env.SnowDepth:F4} terrainMeters[t0,1,72]={local0:F4},{earlyLocal:F4},{pack.DepthAt(sample):F4}"));
            }
            Time.captureFramerate=oldStep;
        }
        if(System.Environment.GetCommandLineArgs().Contains("--hearth-check")){
            var hearth=FindAnyObjectByType<HomeHearthEmber>();env.ReviewReference(1,0,22);env.rate=0;
            int old=Time.captureFramerate;Time.captureFramerate=60;
            bool pass=hearth&&hearth.lamp&&hearth.lamp.enabled;
            if(pass){
                float initial=hearth.Heat;bool off=!interaction.ToggleHearth();
                for(int i=0;i<120;i++)yield return null;
                float cooling=hearth.Heat;
                bool retained=hearth.GetComponentsInChildren<MeshRenderer>().Count(r=>r.enabled&&r.name=="Sphere")==86;
                bool restart=interaction.ToggleHearth();
                for(int i=0;i<90;i++)yield return null;
                pass=off&&retained&&cooling<initial-.10f&&cooling>.1f&&restart&&hearth.Heat>cooling+.1f;
                Debug.Log($"HEARTH_RUNTIME pass={pass} heat={initial:F4},{cooling:F4},{hearth.Heat:F4} coalsRetained={retained} lampReignited={restart}");
            }
            Time.captureFramerate=old;ok&=pass;
        }
        Application.Quit(ok?0:1);
    }
}




