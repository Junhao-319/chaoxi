using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static partial class Home3DShowcaseBuilder
{
    private const string Root = "Assets/Home3D";
    private const string MatDir = "Assets/Home3D/EstateMaterials";
    private const string ScenePath = "Assets/Scenes/Home3DEstate.unity";
    private const string ArtifactDir = "ResidenceReview";

    public static void BuildAndCapture()
    {
        try
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory(ArtifactDir);

            ScanLods();
            ConfigureTextures();
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Materials
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) throw new Exception("URP/Lit shader not found.");

            Material matSky = CreateSkyMaterial($"{Root}/HDRI/qwantani_dusk_2_puresky_2k.hdr");
            Material matBoulder = CreateLit(lit, "Boulder", $"{Root}/Models/boulder_01/textures/boulder_01_diff_2k.jpg", $"{Root}/Models/boulder_01/textures/boulder_01_nor_gl_2k.exr", 0.25f, false);
            Material matGrassTuft = CreateLit(lit, "GrassTuft", $"{Root}/Models/grass_bermuda_01/textures/grass_bermuda_01_diff_2k.jpg", $"{Root}/Models/grass_bermuda_01/textures/grass_bermuda_01_nor_gl_2k.exr", 0.28f, false, true, 0.35f);
            Material matFern = CreateLit(lit, "Fern", $"{Root}/Models/fern_02/textures/fern_02_rgba.png", $"{Root}/Models/fern_02/textures/fern_02_nor_gl_2k.exr", 0.32f, true, true, 0.32f);
            matFern.shader=Shader.Find("Home/FoliageSway");
            matFern.SetFloat("_Fern",1);
            matFern.enableInstancing=true;
            Material matShrub = CreateLit(lit, "Shrub", $"{Root}/Models/shrub_03/textures/shrub_03_rgba.png", $"{Root}/Models/shrub_03/textures/shrub_03_nor_gl_2k.exr", 0.30f, true, true, 0.24f);

            Material matIslandBark = CreateLit(lit, "IslandTreeBark", $"{Root}/Models/island_tree_02/textures/island_tree_02_diff_1k.jpg", $"{Root}/Models/island_tree_02/textures/island_tree_02_nor_gl_1k.exr", 0.18f, false);
            Material matIslandBranch = CreateLit(lit, "IslandTreeBranch", $"{Root}/Models/island_tree_02/textures/island_tree_02_branches_diff_1k.png", $"{Root}/Models/island_tree_02/textures/island_tree_02_branches_nor_gl_1k.png", 0.22f, false);
            Material matIslandLeaves = CreateLit(lit, "IslandTreeLeaves", $"{Root}/Models/island_tree_02/textures/island_tree_02_leaves_rgba.png", $"{Root}/Models/island_tree_02/textures/island_tree_02_leaves_nor_gl_1k.png", 0.36f, true, true, 0.24f);

            Material matFirBranch = CreateLit(lit, "FirBranch", $"{Root}/Models/fir_sapling/textures/fir_sapling_branches_diff_1k.png", $"{Root}/Models/fir_sapling/textures/fir_sapling_branches_nor_gl_1k.png", 0.20f, false);
            Material matFirTwig = CreateLit(lit, "FirTwig", $"{Root}/Models/fir_sapling/textures/fir_sapling_twigs_rgba.png", $"{Root}/Models/fir_sapling/textures/fir_sapling_twigs_nor_gl_1k.png", 0.34f, true, true, 0.32f);

            Material matWood = CreateLit(lit, "Wood", $"{Root}/PBR/wood_diff.jpg", $"{Root}/PBR/wood_nor.jpg", 0.28f, false);
            matWood.mainTextureScale = new Vector2(2f, 2f);
            Material matPlaster = CreateLit(lit, "Plaster", $"{Root}/PBR/plaster_diff.jpg", $"{Root}/PBR/plaster_nor.jpg", 0.16f, false);
            matPlaster.mainTextureScale = new Vector2(3f, 2f);
            Material matStone = CreateLit(lit, "Stone", $"{Root}/PBR/stone_diff.jpg", $"{Root}/PBR/stone_nor.jpg", 0.22f, false);
            matStone.mainTextureScale = new Vector2(2f, 2f);
            Material matRoof = CreateLit(lit, "Roof", $"{Root}/PBR/roof_diff.jpg", $"{Root}/PBR/roof_nor.jpg", 0.26f, false);
            matRoof.mainTextureScale = new Vector2(4f, 3f);

            Material matGlass = new Material(lit);
            matGlass.name = "WarmWindowGlass";
            matGlass.color = new Color(.14f,.22f,.24f);
            matGlass.SetFloat("_Metallic", .55f);
            matWood.color = new Color(.55f,.56f,.53f);
            matIslandLeaves.shader=Shader.Find("Home/FoliageSway");
            matIslandLeaves.SetFloat("_Fern",2);
            matIslandLeaves.enableInstancing=true;
            matRoof.color = new Color(.42f,.45f,.5f);
            foreach(var m in new[]{matWood,matRoof,matStone,matPlaster}) m.mainTextureScale=Vector2.one;
            matGlass.SetFloat("_Smoothness", 0.9f);
            AssetDatabase.CreateAsset(matGlass, $"{MatDir}/WarmWindowGlass.mat");

            // Sky & Lighting
            RenderSettings.skybox = matSky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.05f;
            RenderSettings.reflectionIntensity = 1.0f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.62f,.51f,.66f);
            RenderSettings.fogDensity = 0.017f;
            DynamicGI.UpdateEnvironment();

            var sunGO = new GameObject("Sun Light");
            var sun = sunGO.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, .70f,.48f);
            sun.intensity = 1.83f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.35f;
            sunGO.transform.rotation = Quaternion.Euler(15f, -43f, 0f);

            // Global Post-processing Volume
            var volGO = new GameObject("Global Volume");
            var vol = volGO.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override( .24f);
            bloom.scatter.Override(0.73f);
            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.15f);
            colorAdj.colorFilter.Override(new Color(1,.97f,1));
            colorAdj.contrast.Override(3f);
            colorAdj.saturation.Override(2f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(.065f);
            vig.smoothness.Override(0.42f);
            AssetDatabase.CreateAsset(profile, $"{MatDir}/Home3DVolume.asset");
            foreach(var effect in profile.components)AssetDatabase.AddObjectToAsset(effect,profile);
            EditorUtility.SetDirty(profile);
            vol.sharedProfile = profile;

            // Terrain (80x80m rolling meadow)
            Terrain terrain = CreateTerrain();

            // Load scanned FBX prefabs
            GameObject islandTree = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/island_tree_02/island_tree_02_1k.fbx");
            GameObject firSapling = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/fir_sapling/fir_sapling_1k.fbx");
            GameObject shrub = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/shrub_03/shrub_03_2k.fbx");
            GameObject fern = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/fern_02/fern_02_2k.fbx");
            GameObject grassTuft = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/grass_bermuda_01/grass_bermuda_01_2k.fbx");
            GameObject boulder = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/boulder_01/boulder_01_2k.fbx");

            // Build the walkable cottage and garden
            Garden(terrain,matWood,matStone,matPlaster,matRoof,matGlass,boulder,matBoulder);
            int scans=0;
            void Plant(GameObject model,float x,float z,float height,Action<GameObject> paint)
                { if(Mathf.Abs(x)<2.15f&&z<4||Trail(x,z)<1.68f||z>4.1f&&z<30.6f&&x> -23.8f&&x<13.8f)return; if(height>3&&(z>1&&z<33&&x> -27&&x<17||Mathf.Abs(x)<16&&z<0&&z> -32||Trail(x,z)<3.8f||Mathf.Abs(z-2)<5||Mathf.Abs(x-10)<5&&z>24))return; scans++; PlaceModel(model,terrain,new(x,0,z),R()*360,height,-.04f,paint); }
            void Tree(float x,float z,float h){
                Plant(islandTree,x,z,h,g=>ApplyIslandTreeMats(g,matIslandBark,matIslandBranch,matIslandLeaves));
                Bed(Ground(x,z),28,1.5f);
            }
            for(int j=0;j<28;j++)Plant(shrub,1+R()*15,8+R()*4,1+R()*1.35f,g=>SetAllMats(g,matShrub));
            Tree(16,14,8);Tree(-24,10,10);Tree(15,25,9);Tree(-20,-9,10);
            for(int i=0;i<640;i++){
                float a=i*2.4f,r=21+R()*57,x=Mathf.Cos(a)*r,z=Mathf.Sin(a)*r;
                if(z< -12&&Mathf.Abs(x)<16){Plant(shrub,x,z,1+R(),g=>SetAllMats(g,matShrub));continue;}
                if(i%19==0) Tree(x,z, (z>12 && Mathf.Abs(x)<19?4:7)+R()*(z>12 && Mathf.Abs(x)<19?3:8));
                else if(i%4==0) Plant(firSapling,x,z,3+R()*6,g=>ApplyFirMats(g,matFirBranch,matFirTwig));
                else Plant(shrub,x,z,1+R()*2,g=>SetAllMats(g,matShrub));
            }
            for(int i=0;i<170;i++){
                float x=R()*30-15,z=R()*19-5;
                if(i<65){x=6+5.72f*Mathf.Cos(i);z=1+8.4f*Mathf.Sin(i);}
                if(Pond(x,z)<1 || Bare(x,z)|| (z<4 && x<1 && x>-7))continue;
                if(i%3==0 && z>5)Plant(shrub,x,z,.7f+R(),g=>SetAllMats(g,matShrub));
                else Plant(fern,x,z,.35f+R()*.55f,g=>SetAllMats(g,matFern));
                Bed(Ground(x,z),12,.62f);
            }
            int before=scans;
            for(int i=0;i<476;i++){
                float x,z;
                if(i<200){
                    x=(i%2==0?1:-1)*(31+R()*5);z=R()*58-29;
                    if(i%4<2){z=(i%2==0?1:-1)*(27+R()*5);x=R()*66-33;if(Mathf.Abs(x)<2)x+=5;}
                }else if(i<282){
                    x=6+5.95f*Mathf.Cos(i);z=1+8.76f*Mathf.Sin(i);
                    if(Mathf.Abs(z-2)<1.1f||z<-4&&x>5&&x<9)continue;
                }else if(i<334){
                    x=i%2==0?-11.55f-R():1.5f+R();z=4.6f+R()*8;
                }else{
                    z=-17+R()*19;x=PathX(z)+(i%2==0?1:-1)*(1.45f+R()*.62f);
                    if(Bare(x,z)||Pond(x,z)<1.04f)continue;
                }
                if(z>5&&z<15&&x> -11&&x<1)continue;
                if(i>=404){x=R()*36-18;z=13+R()*3.7f;}
                if(i<200&&i%47==0&&z> -13)Tree(x,z,4+R()*4);
                else if(i<200&&i%5==0)Plant(firSapling,x,z,1.4f+R()*2,g=>ApplyFirMats(g,matFirBranch,matFirTwig));
                else if(i%3==0)Plant(shrub,x,z,.38f+R()*.57f,g=>SetAllMats(g,matShrub));
                else Plant(fern,x,z,.25f+R()*.42f,g=>SetAllMats(g,matFern));
                Bed(Ground(x,z),39,.93f,.72f);
            }
            Debug.Log($"Scans {before} + {scans-before} = {scans}");
            FinishBeds();
            BuildFirePit(terrain,new(-3,0,-2),boulder,matBoulder,matWood);
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var cam = camGO.AddComponent<Camera>();
            cam.fieldOfView = 46f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 200f;
            cam.allowHDR = true;
            var camData = camGO.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            // Warm up shaders before first capture so no white uncompiled materials appear
            camGO.AddComponent<Home3DVisibility>();
            camGO.AddComponent<Home3DFirstPersonController>();
            camGO.AddComponent<Home3DOverview>();
            Wire(camGO);
            camGO.AddComponent<AudioListener>();camGO.AddComponent<Home3DSelfCheck>();
            var env=camGO.AddComponent<Home3DEnvironmentController>();
            env.lamp=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/Lamp silk.mat");env.sun=sun;env.volume=vol;env.panes=glass;env.glow=light;
            env.particle=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/Chimney.mat");
            var mirror=camGO.AddComponent<HomePondReflection>();
            mirror.water=water;
            FitStudio();
            Valley();
            TileBorders(camGO.GetComponent<Home3DVisibility>());
            RetainCrowns();
            Shader.SetGlobalTexture("_DriftMap",Texture2D.blackTexture);env.BuildClimate();
            if(!Home3DEnvironmentController.Sheltered(new(-5,4,9))||!Home3DEnvironmentController.Sheltered(new(-5,4,3))||
                !Home3DEnvironmentController.Sheltered(new(6,4,2))||Home3DEnvironmentController.Sheltered(new(0,4,-7)))
                throw new Exception("Weather shelter mismatch");
            Debug.Log("PHASE1_SHELTERS_OK");
            cam.farClipPlane=410;
            void View(Vector3 eye,Vector3 target,float fov){
                cam.transform.position=eye+Vector3.up*2;
                cam.transform.LookAt(target+Vector3.up*2);
                cam.fieldOfView=fov;
            }
            View(new(-.54f,1.65f,-11.2f),new(-3,2.29f,6),67);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException(ScenePath);
            if(Array.Exists(Environment.GetCommandLineArgs(),s=>s=="-estateOnly")){
                Debug.Log("ESTATE_SAVED "+ScenePath);
                return;
            }
            var scenes=new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s=>s.path==ScenePath||s.path=="Assets/Scenes/Home3DShowcase.unity");
            scenes.Insert(0,new EditorBuildSettingsScene(ScenePath,true));
            EditorBuildSettings.scenes=scenes.ToArray();
            void Shot(string name,Vector3 eye,Vector3 target,float fov){
                if(name!="flora"&&name!="garden"&&name!="mill"&&name!="berries"&&name!="winter"){Vector3 Expand(Vector3 p)=>new(-5+(p.x+5)*1.2f,p.y-.21f,6+(p.z-6)*1.2f);eye=Expand(eye);target=Expand(target);} View(eye,target,fov);
                cam.aspect=16f/9;
                mirror.Draw();
                mirror.Draw();
                WarmupRender(cam,1920,1080);
                CaptureCamera(cam,1920,1080,Path.Combine(ArtifactDir,"home3d_"+name+".png"));
            }
            Shot("garden",new(4,9,-20),new(-3,2.4f,6),53);
            Shot("flora",new(1.2f,.72f,-12.68f),new(1.81f,.24f,-13.86f),52);
            Shot("mill",new(17,4,28),new(10,6,45),55);
            Shot("berries",new(33,2.9f,2),new(40,1,2),69);
            VerifyHouse();
            Home3DOverview.VerifyRoutes();
            env.panes.SetColor("_Glow",new Color(1.28f,.59f,.21f));
            door.pivot.localRotation=Quaternion.identity;
            Shot("living",new(-8.29f,2.53f,7.24f),new(-4.73f,1.65f,9.92f),75);
            Shot("laundry",new(1.05f,2.44f,9.71f),new(3.89f,1.78f,10.86f),79);
            Shot("bedroom",new(-8.19f,2.61f,13.07f),new(-11.83f,1.94f,16.6f),74);
            Shot("study",new(-3.36f,2.59f,13.16f),new(-3.3f,2.11f,17.93f),81);
            Shot("kitchen",new(.69f,2.55f,13.07f),new(2.39f,2,16.1f),76);
            Shot("bath",new(-10.44f,2.62f,11.57f),new(-12.91f,1.92f,8.32f),83);
            Shot("balcony",new(.31f,2.49f,6.63f),new(2.03f,1.96f,9.09f),81);
            Shot("sofa",new(-6.79f,2.21f,8.61f),new(-4.63f,1.45f,9.11f),61);env.Review(3,0,12.5f);Shot("winter",new(-1.52f,1.65f,1.87f),new(3.7f,3,4.36f),73);env.BuildClimate();
            Home3DOverview.Cutaway(true);
            cam.orthographic=true;cam.aspect=16f/9;cam.orthographicSize=9.37f;
            cam.transform.SetPositionAndRotation(new(-5,29,13.56f),Quaternion.Euler(90,0,0));
            WarmupRender(cam,1920,1080);
            CaptureCamera(cam,1920,1080,Path.Combine(ArtifactDir,"home3d_plan.png"));
            Home3DOverview.Cutaway(false);
            Debug.Log("HOME3D_SHOWCASE_OK");
            if(!Array.Exists(Environment.GetCommandLineArgs(),s=>s=="-shotsOnly"))BuildWindowsPlayer();
        }
        catch (Exception ex)
        {
            Debug.LogError("HOME3D_SHOWCASE_ERR: " + ex);
            EditorApplication.Exit(1);
        }
    }

    public static bool building;
    // Repair already generated scenery without regenerating room contents.
    public static void RepairWindowAndBuild(){
        var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        var terrain=Terrain.activeTerrain;
        var roots=scene.GetRootGameObjects();
        int moved=0;
        foreach(var tree in roots){
            if(!tree.name.StartsWith("fir_sapling"))continue;
            var parts=tree.GetComponentsInChildren<MeshRenderer>();
            if(parts.Length==0)continue;
            var b=parts[0].bounds;
            foreach(var part in parts)b.Encapsulate(part.bounds);
            if(b.max.x< -17.15f||b.min.x>7.15f||b.max.z<19.7f||b.min.z>22.3f)continue;
            var center=b.center;
            var p=new Vector3(center.x,0,22.55f+b.extents.z);
            var delta=new Vector3(0,terrain.SampleHeight(p)-.04f-b.min.y,p.z-center.z);
            int trunks=0;
            foreach(var root in roots){
                if(root.name!="Trunk")continue;
                var d=root.transform.position-center;
                if(d.x*d.x+d.z*d.z>.0025f)continue;
                root.transform.position+=delta; trunks++;
            }
            tree.transform.position+=delta;
            PrefabUtility.RecordPrefabInstancePropertyModifications(tree.transform);
            Debug.Log($"WINDOW_FIR {center} => {center+delta} trunks={trunks} clearance={b.min.z+delta.z-22.05f}");
            moved++;
        }
        Debug.Log("WINDOW_REPAIRS "+moved);
        if(moved>0&&!EditorSceneManager.SaveScene(scene))throw new IOException("Scene save failed");
        BuildWindowsPlayer();
    }

    // Standalone verification build of the existing estate scene. Do not regenerate
    // scene assets or fall back to the shared MeadowHouse release directory.
    public static void BuildWeatherImpactReview(){
        var args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args,"-weatherReviewOutput");
        if(i<0||i+1>=args.Length)throw new ArgumentException("Missing -weatherReviewOutput");
        string outDir=Path.GetFullPath(args[i+1]);
        if(Directory.Exists(outDir)||File.Exists(outDir))throw new IOException("Review output must be a new directory: "+outDir);
        Directory.CreateDirectory(outDir);
        var report=BuildPipeline.BuildPlayer(new[]{ScenePath},Path.Combine(outDir,"Home3D.exe"),BuildTarget.StandaloneWindows64,BuildOptions.None);
        Debug.Log($"WEATHER_REVIEW_BUILD={report.summary.result} errors={report.summary.totalErrors} warnings={report.summary.totalWarnings} scene={ScenePath}");
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception(report.summary.result.ToString());
    }

    public static void BuildWindowsPlayer(){
        building=true;
        try{
        EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        var output="Builds/MeadowHouse";
        Directory.CreateDirectory(output);

        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
        var report=BuildPipeline.BuildPlayer(new[]{ScenePath},output+"/Home3D.exe",BuildTarget.StandaloneWindows64,Array.Exists(Environment.GetCommandLineArgs(),s=>s=="-incrementalHome")?BuildOptions.None:BuildOptions.CleanBuildCache);
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception(report.summary.result.ToString());
        Debug.Log("HOME_PLAYER_OK "+report.summary.totalSize);
        }finally{building=false;}
    }
    private static void ConfigureTextures()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;
            bool changed = false;
            string low = p.ToLowerInvariant();
            if (low.EndsWith(".hdr"))
            {
                if (ti.textureShape != TextureImporterShape.Texture2D) { ti.textureShape = TextureImporterShape.Texture2D; changed = true; }
                if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; changed = true; }
            }
            else if (low.Contains("_nor"))
            {
                if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; changed = true; }
                if (ti.sRGBTexture) { ti.sRGBTexture = false; changed = true; }
            }
            else if (low.Contains("_rgba") || low.Contains("_alpha"))
            {
                if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; changed = true; }
                if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; changed = true; }
            }
            if (ti.anisoLevel < 8) { ti.anisoLevel = 8; changed = true; }
            if (changed) ti.SaveAndReimport();
        }
    }

    private static Material CreateSkyMaterial(string hdrPath)
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(hdrPath);
        Shader s = Shader.Find("Home/ApricotSky");
        var mat = new Material(s);
        mat.name = "Home3DSky";
        mat.SetTexture("_MainTex", tex);
        mat.SetFloat("_Exposure", 0.56f);
        mat.SetFloat("_Rotation", 138f);
        AssetDatabase.CreateAsset(mat, $"{MatDir}/Home3DSky.mat");
        return mat;
    }

    private static Material CreateLit(Shader lit, string name, string diffPath, string norPath, float smoothness, bool alphaTransparent, bool doubleSided = false, float cutoff = 0.35f)
    {
        var mat = new Material(lit);
        mat.name = name;
        var diff = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
        var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(norPath);
        if (diff != null) mat.SetTexture("_BaseMap", diff);
        if (nor != null)
        {
            mat.SetTexture("_BumpMap", nor);
            mat.SetFloat("_BumpScale", 1.0f);
            mat.EnableKeyword("_NORMALMAP");
        }
        mat.SetFloat("_Smoothness", smoothness);
        if (alphaTransparent)
        {
            mat.SetFloat("_SpecularHighlights",0);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            mat.SetFloat("_EnvironmentReflections",0);
            mat.SetFloat("_Smoothness",.08f);
            mat.SetFloat("_BumpScale",.38f);
            if(alphaTransparent){
                if(name=="IslandTreeLeaves")mat.color=new Color(.66f,.81f,.43f);
                mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap",diff);
                mat.SetColor("_EmissionColor",new Color(.09f,.16f,.035f));
            }
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", cutoff);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)RenderQueue.AlphaTest;
        }
        if (doubleSided || name.Contains("Branch") || name.Contains("Bark"))
        {
            mat.SetFloat("_Cull", 0f);
            mat.doubleSidedGI = true;
        }
        AssetDatabase.CreateAsset(mat, $"{MatDir}/{name}.mat");
        return mat;
    }

    private static Terrain CreateTerrain()
    {
        var td = new TerrainData();
        td.heightmapResolution = 1025;
        td.size = new Vector3(160f, 5f, 160f);
        int res = td.heightmapResolution;
        float[,] h = new float[res, res];
        for (int z = 0; z < res; z++)
        {
            for (int x = 0; x < res; x++)
            {
                float wx = (x / (float)(res - 1) - 0.5f) * 160f;
                float wz = (z / (float)(res - 1) - 0.5f) * 160f;
                float dist = new Vector2(wx, wz - 3f).magnitude;
                float flat = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((dist - 7f) / 14f));
                float n = Mathf.PerlinNoise(wx * 0.06f + 12f, wz * 0.06f + 33f) * 0.35f
                        + Mathf.PerlinNoise(wx * 0.14f + 4f, wz * 0.14f + 9f) * 0.08f;
                float gentle = Mathf.PerlinNoise(wx * 0.12f, wz * 0.12f) * 0.04f;
                // Taper the eastern hillside into the bridge landing and boardwalk.
                float margin = Mathf.Max(Mathf.Abs(wx-11.5f)-1.4f, Mathf.Abs(wz+1)-3.95f);
                flat *= Mathf.SmoothStep(0,1,margin/2.3f);
                // Keep the porch, entrance arch, swing and all seating above the meadow.
                flat *= Mathf.SmoothStep(0,1,Mathf.Max(Mathf.Abs(wx)-15,Mathf.Abs(wz)-15)/5);
                flat *= Mathf.SmoothStep(0,1,(Mathf.Abs(wx)-3)/3);
                flat*=Mathf.SmoothStep(0,1,Mathf.Max(Mathf.Abs(wx+5)-18.3f,Mathf.Abs(wz-17.34f)-12.5f)/1.9f);
                flat*=Mathf.SmoothStep(0,1,(Mathf.Max(Mathf.Abs(wx)-18,Mathf.Abs(wz)-22))/5);
                float rise=Mathf.Exp(-((wx+41)*(wx+41)+wz*wz)/134f);
                h[z, x] = (2+rise*1.45f+gentle+n*flat*5-1.45f*Mathf.SmoothStep(0,1,(1-Pond(wx,wz))*2.6f))/5;
            }
        }
        td.SetHeights(0, 0, h);

        var layerGrass = new TerrainLayer();
        layerGrass.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/PBR/meadow.png");
        layerGrass.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/PBR/grass_nor.jpg");
        layerGrass.tileSize = new Vector2(3.6f, 3.6f);
        layerGrass.smoothness = 0.12f;
        layerGrass.specular = new Color(0.12f, 0.14f, 0.10f);
        AssetDatabase.CreateAsset(layerGrass, $"{MatDir}/TerrainGrass.terrainlayer");

        var layerStone = new TerrainLayer();
        layerStone.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/PBR/stone_diff.jpg");
        layerStone.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/PBR/stone_nor.jpg");
        layerStone.tileSize = new Vector2(3.5f, 3.5f);
        layerStone.smoothness = 0.2f;
        AssetDatabase.CreateAsset(layerStone, $"{MatDir}/TerrainStone.terrainlayer");

        AssetDatabase.CreateAsset(td, $"{MatDir}/Home3DTerrainData.asset");
        // Tileable gravel with irregular water-worn pebbles and sandy seams.
        var gravel=new Texture2D(512,512,TextureFormat.RGBA32,true);
        var rng=new System.Random(73);
        var sites=new Vector3[26,26];
        for(int a=0;a<26;a++)for(int b=0;b<26;b++)
            sites[a,b]=new Vector3(.1f+.8f*(float)rng.NextDouble(),.1f+.8f*(float)rng.NextDouble(),(float)rng.NextDouble());
        for(int y=0;y<512;y++)for(int x=0;x<512;x++){
            float u=x*26f/512,v=y*26f/512;
            float first=10,second=10,shade=0;
            for(int a=(int)u-1;a<=(int)u+1;a++)for(int b=(int)v-1;b<=(int)v+1;b++){
                var site=sites[(a+26)%26,(b+26)%26];
                float dx=u-a-site.x,dy=v-b-site.y,d=dx*dx+dy*dy;
                if(d<first){second=first;first=d;shade=site.z;}
                else second=Mathf.Min(second,d);
            }
            float edge=Mathf.Sqrt(second)-Mathf.Sqrt(first);
            var color=Color.Lerp(new Color(.16f,.26f,.24f),new Color(.53f,.49f,.37f),shade);
            gravel.SetPixel(x,y,color*(.63f+.35f*Mathf.SmoothStep(0,1,edge*4)+.12f*(float)rng.NextDouble()));
        }
        gravel.Apply();
        AssetDatabase.CreateAsset(gravel,MatDir+"/Gravel.asset");
        var bed=new TerrainLayer{diffuseTexture=gravel,tileSize=new Vector2(2.9f,2.9f),smoothness=.08f};
        AssetDatabase.CreateAsset(bed,MatDir+"/PondBed.terrainlayer");
        td.terrainLayers = new[] { layerGrass, layerStone, bed };
        int aw = td.alphamapWidth, ah = td.alphamapHeight;
        float[,,] alpha = new float[ah, aw, 3];
        for (int z = 0; z < ah; z++)
        {
            for (int x = 0; x < aw; x++)
            {
                float wx = (x / (float)(aw - 1) - 0.5f) * 160f;
                float wz = (z / (float)(ah - 1) - 0.5f) * 160f;
                float dFire = Vector2.Distance(new Vector2(wx, wz), new Vector2(-3,-2));
                float s = Pond(wx,wz)<1.04f?1:Mathf.Clamp01(1f - (dFire - 0.9f) / 1.5f) * 0.72f;
                s=Mathf.Max(s,.87f*Mathf.SmoothStep(0,1,(1.24f+.31f*Mathf.PerlinNoise(wx,wz)-Trail(wx,wz))/.69f));
                alpha[z, x, 0] = 1f - s;
                alpha[z, x, Pond(wx,wz)<1.04f?2:1] = s;
            }
        }
        td.SetAlphamaps(0, 0, alpha);


        var go = Terrain.CreateTerrainGameObject(td);
        go.name = "Meadow Terrain";
        go.transform.position = new Vector3(-80f, 0f, -80f);
        var terrain=go.GetComponent<Terrain>();
        Meadow(terrain);
        return terrain;
    }

    static void Meadow(Terrain terrain){
        var td=terrain.terrainData;
        var mesh=new Mesh();
        var v=new List<Vector3>(); var idx=new List<int>(); var colors=new List<Color>();
        var rand=new System.Random(431);
        float R()=>(float)rand.NextDouble();
        var roots=new List<Vector4>();
        for(int i=0;i<30;i++){
            float a=R()*6.28f;
            var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var p=new Vector3(R()-.5f,-.014f,R()-.5f)*.42f;
            var w=Vector3.Cross(dir,Vector3.up)*.008f;
            var h=Vector3.up*(.065f+R()*.15f);
            var c=Color.Lerp(new Color(.25f,.4f,.14f),new Color(.57f,.66f,.29f),R());
            float lean=.05f+.14f*R();
            for(int k=0;k<=3;k++){
                float t=k/3f;
                var mid=p+h*(1.48f*t-.64f*t*t)+dir*lean*t*t;
                var side=w*(1.25f-.99f*t*t);
                int j=v.Count;
                v.Add(mid-side);v.Add(mid+side);
                for(int l=0;l<2;l++){
                    colors.Add(c*(.58f+.54f*t));
                    roots.Add(new Vector4(p.x,p.y,p.z,h.y*.86f));
                }
                if(k>0)idx.AddRange(new[]{j-2,j,j-1,j-1,j,j+1});
            }
        }
        
        mesh.SetVertices(v);mesh.SetUVs(1,roots);mesh.SetTriangles(idx,0);mesh.SetColors(colors);
        mesh.SetNormals(v.ConvertAll(_=>Vector3.up));
        AssetDatabase.CreateAsset(mesh,MatDir+"/Tuft.asset");
        var g=new GameObject("Wild grasses");
        g.AddComponent<MeshFilter>().sharedMesh=mesh;
        var mat=new Material(Shader.Find("Home/FoliageSway")){enableInstancing=true};
        AssetDatabase.CreateAsset(mat,MatDir+"/Blade.mat");
        g.AddComponent<MeshRenderer>().sharedMaterial=mat;
        var prefab=PrefabUtility.SaveAsPrefabAsset(g,MatDir+"/Grass.prefab");
        UnityEngine.Object.DestroyImmediate(g);
        td.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
        td.SetDetailResolution(800,16);
        td.detailPrototypes=new[]{new DetailPrototype{prototype=prefab,usePrototypeMesh=true,useInstancing=true,renderMode=DetailRenderMode.VertexLit,minWidth=.8f,maxWidth=1.22f,minHeight=.55f,maxHeight=1.25f}};
        var map=new int[800,800];
        int count=0;
        for(int i=0;i<800;i++)for(int j=0;j<800;j++){
            float x=(j-399.5f)/5,z=(i-399.5f)/5;
            if(Trail(x,z)<1||Bare(x,z)||Pond(x,z)<1)continue;
            if(R()<Mathf.Lerp(.94f,.22f,Mathf.InverseLerp(14,40,new Vector2(x,z).magnitude))){
                map[i,j]=1;count++;
            }
        }
        Debug.Log($"Grass {count} tufts, {count*30} blades");
        td.SetDetailLayer(0,0,0,map);
        terrain.detailObjectDistance=17;
        terrain.detailObjectDensity=1;terrain.Flush();
    }

    private static void PlaceModel(GameObject prefab, Terrain terrain, Vector3 pos, float yaw, float scale, float sinkOffset, Action<GameObject> matFn)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        bool bush=prefab.name.Contains("shrub");
        var parts=go.GetComponentsInChildren<MeshRenderer>();
        if(bush)foreach(var r in parts)if(r!=parts[(int)yaw%parts.Length])r.gameObject.SetActive(false);
        go.transform.rotation=Quaternion.Euler(0,yaw,0)*go.transform.rotation;
        var bounds=go.GetComponentInChildren<Renderer>().bounds;
        foreach(var r in go.GetComponentsInChildren<Renderer>())bounds.Encapsulate(r.bounds);
        go.transform.localScale*=scale/bounds.size.y;
        float y = terrain.SampleHeight(pos);
        go.transform.position = new Vector3(pos.x, y, pos.z);
        matFn?.Invoke(go);

        // Ground using renderer bounds
        var rends = go.GetComponentsInChildren<Renderer>();
        if (rends.Length > 0)
        {
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            go.transform.position+=new Vector3(pos.x-b.center.x,0,pos.z-b.center.z);
            go.transform.position += new Vector3(0f, (y - b.min.y) + sinkOffset, 0f);
            b.center=new Vector3(pos.x,y+sinkOffset+b.extents.y,pos.z);
            var footprint=new Bounds(new Vector3(-5,7,17.34f),new Vector3(37,14,26));
            if(footprint.Intersects(b)){
                var offset=new Vector3(Mathf.Sign(pos.x+5)*(18.82f+b.extents.x)-pos.x-5,0,0);
                if(pos.z>28)offset=Vector3.forward*(30.7f+b.extents.z-pos.z);
                else if(pos.z<5)offset=Vector3.back*(pos.z-4.0f+b.extents.z);
                pos+=offset;float floor=terrain.SampleHeight(pos);offset.y=floor-y;y=floor;go.transform.position+=offset;
            }
            if(scale>2.5f&&!bush){var trunk=new GameObject("Trunk"){layer=9};trunk.transform.position=new Vector3(pos.x,y+1,pos.z);trunk.AddComponent<BoxCollider>().size=new Vector3(.41f,2.5f,.41f);}
        }
    }

    private static void SetAllMats(GameObject go, Material mat)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var arr = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < arr.Length; i++) arr[i] = mat;
            r.sharedMaterials = arr;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
        }
    }

    private static void ApplyIslandTreeMats(GameObject go, Material bark, Material branch, Material leaves)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] != null ? mats[i].name.ToLowerInvariant() : r.name.ToLowerInvariant();
                if (n.Contains("leaf") || n.Contains("leaves") || n.Contains("foliage")) mats[i] = leaves;
                else if (n.Contains("branch")) mats[i] = branch;
                else mats[i] = bark;
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
        }
    }

    private static void ApplyFirMats(GameObject go, Material branch, Material twig)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] != null ? mats[i].name.ToLowerInvariant() : r.name.ToLowerInvariant();
                if (n.Contains("twig") || n.Contains("needle") || n.Contains("leaf")) mats[i] = twig;
                else mats[i] = branch;
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
        }
    }

    private static void BuildFirePit(Terrain terrain, Vector3 pos, GameObject boulderPrefab, Material matBoulder, Material wood)
    {
        var root = new GameObject("FirePit");
        float y = terrain.SampleHeight(pos);
        root.transform.position = new Vector3(pos.x, y, pos.z);

        // Ring of real scanned mini boulders instead of sphere primitives
        int count = 10;
        var rng = new System.Random(42);
        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.PI * 2f / count;
            if (boulderPrefab != null)
            {
                var r = (GameObject)PrefabUtility.InstantiatePrefab(boulderPrefab);
                r.transform.SetParent(root.transform, false);
                r.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.65f, -0.05f, Mathf.Sin(a) * 0.65f);
                r.transform.localRotation = Quaternion.Euler((float)(rng.NextDouble() * 20 - 10), (float)(rng.NextDouble() * 360), (float)(rng.NextDouble() * 20 - 10));
                r.transform.localScale = Vector3.one * (0.20f + (float)rng.NextDouble() * 0.08f);
                SetAllMats(r, matBoulder);
            }
        }

        var charred=new Material(wood){color=new Color(.14f,.13f,.12f)};
        AssetDatabase.CreateAsset(charred,MatDir+"/Coal.mat");
        var ember=new Material(charred);
        ember.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;ember.EnableKeyword("_EMISSION");ember.SetColor("_EmissionColor",new Color(2,.055f,.002f));
        AssetDatabase.CreateAsset(ember,MatDir+"/Ember.mat");
        for(int i=0;i<86;i++){
            var coal=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            coal.transform.SetParent(root.transform,false);
            coal.transform.localPosition=Quaternion.Euler(0,i*137,0)*new Vector3(.043f*Mathf.Sqrt(i),.055f,0);
            coal.transform.localScale=new(.13f,.085f,.11f);
            coal.GetComponent<Renderer>().sharedMaterial=i%3==0?charred:ember;
        }
        void Flame(string name,Color tint,float rate,float life,float width,float height,float radius,float speed){
            var g=new GameObject(name);
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=Vector3.up*(name=="Smoke"?.64f:.18f);
            g.transform.localRotation=Quaternion.Euler(-90,0,0);
            var ps=g.AddComponent<ParticleSystem>();
            ps.Stop();ps.useAutoRandomSeed=false;ps.randomSeed=(uint)rate;
            var main=ps.main;main.startLifetime=new ParticleSystem.MinMaxCurve(life*.53f,life);
            main.startSpeed=speed;main.startSize3D=true;main.startSizeX=width;main.startSizeY=height;
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=radius;shape.angle=13;
            var emission=ps.emission;emission.rateOverTime=rate;
            var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,name=="Smoke"?.2f:1,1,name=="Smoke"?1:0));
            var noise=ps.noise;noise.enabled=true;noise.strength=.21f;noise.frequency=3;
            var m=new Material(Shader.Find("Home/Flame"));
            m.SetColor("_Tint",tint);
            AssetDatabase.CreateAsset(m,MatDir+"/"+name+".mat");
            g.GetComponent<ParticleSystemRenderer>().sharedMaterial=m;
            ps.Simulate(1.5f);ps.Pause();
        }
        Flame("Smoke",new(.19f,.18f,.17f,.024f),18,2,.84f,.88f,.12f,.73f);
        Flame("Amber",new(3,.19f,.008f,.32f),94,.93f,.46f,.62f,.22f,1);
        Flame("Core",new(12,6,2.5f,.79f),72,.65f,.32f,.43f,.185f,1.06f);
        Flame("Sparks",new(9,2,.13f,1),56,1.3f,.039f,.071f,.25f,1.45f);
        
        for (int i = 0; i < 4; i++)
        {
            var log = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            log.transform.SetParent(root.transform, false);
            log.transform.localPosition = new Vector3(0f, 0.13f + i * 0.02f, 0f);
            log.transform.localRotation = Quaternion.Euler(82f, i * 47f, 0f);
            log.transform.localScale = new Vector3(0.085f, 0.36f, 0.085f);
            log.GetComponent<Renderer>().sharedMaterial = charred;
        }

        // Warm glowing point light
        var lightGO = new GameObject("FireLight");
        lightGO.transform.SetParent(root.transform, false);
        lightGO.transform.localPosition = new Vector3(0f, 0.68f, 0f);
        var l = lightGO.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1.0f, 0.56f, 0.20f);
        l.intensity = 5f;
        l.range = 7.5f;
    }

    private static void WarmupRender(Camera cam, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        for (int i = 0; i < 3; i++) cam.Render();
        cam.targetTexture = prev;
        UnityEngine.Object.DestroyImmediate(rt);
    }

    private static void CaptureCamera(Camera cam, int w, int h, string outPath)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prevTarget = cam.targetTexture;
        var prevActive = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
    }
}






