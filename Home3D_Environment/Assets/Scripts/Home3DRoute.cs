using UnityEngine;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine.Profiling;
public sealed class Home3DRoute:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Check(){
        if(System.Environment.GetCommandLineArgs().Contains("--walk-audit")&&Camera.main) Camera.main.gameObject.AddComponent<Home3DRoute>();
    }
    HomePerfProbe33 probe33;public bool ProfileEnabled33=>probe33!=null;
    public void MarkVisibility33(long ticks)=>probe33?.MarkVisibility(ticks);
    public void MarkEnvironment33(long ticks,bool late)=>probe33?.MarkEnvironment(ticks,late);
    IEnumerator Start(){
        Application.runInBackground=true;
        var args=System.Environment.GetCommandLineArgs();
        bool film=args.Contains("--record");
        string dir=Path.Combine(Path.GetDirectoryName(Application.dataPath),"..","..","Recordings",args.Last(x=>x.StartsWith("take-")));
        Directory.CreateDirectory(dir);
        yield return null;
        var env=GetComponent<Home3DEnvironmentController>();
        var cam=GetComponent<Camera>();GetComponent<Home3DFirstPersonController>().enabled=false;
        var door=FindObjectsByType<Home3DInteractable>().First(x=>x.action==Home3DInteractable.Kind.Door);
        door.open=true;env.ReviewReference(1,0,12.5f);
        QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        yield return new WaitForSecondsRealtime(2);
        cam.enabled=false;var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24);cam.targetTexture=rt;
        var frames=new System.Collections.Generic.List<float>(16384);
        var sections=new System.Collections.Generic.List<int>(16384);
        var reflections=new System.Collections.Generic.List<bool>(16384);
        var pond=GetComponent<HomePondReflection>();
        var end=new WaitForEndOfFrame();
        var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        Vector3[] eyes={new(-.45f,3.65f,-11),new(-1.8f,3.65f,1.4f),new(-5,4.43f,4),new(-5,4.43f,8),new(-7.6f,4.43f,10),new(-9.5f,4.43f,14.7f),new(-2.6f,4.43f,14.7f),new(2.6f,4.43f,15),new(1.3f,4.43f,7.85f),new(-1.9f,3.67f,2),new(5.95f,4.8f,2),new(12,3.85f,2),new(33,5.35f,2),new(38,5.1f,2),new(12,5.5f,34),new(-1,3.7f,-9)};
        Vector3[] aim={new(-4,4,6),new(-4,4,6),new(-5,4,7),new(-5,3.58f,10),new(-5,3.58f,10),new(-14,4,18),new(-5,4,19),new(5,4,18),new(4,4,7),new(6,4,2),new(8,2,0),new(4,3,1),new(40,4,2),new(39,4,5),new(10,8,45),new(-5,4,6)};
        int n=0;long peak=0;
        if(args.Contains("--visual")){
            env.rate=0;
            var poses=new (string label,Vector3 at,Vector3 look,float lens,int season,int weather,float time)[]{
                ("stars",new(7,3.74f,-17),new(-5,47,4),83,1,0,22f),
                ("drift",new(7,3.74f,-17),new(-5,47,4),83,1,0,1f),
                ("blue",new(7,3.74f,-17),new(-5,19,4),83,1,0,14.5f),
                ("drizzle",new(7,3.74f,-17),new(-5,19,4),83,1,1,14.5f),
                ("flurry",new(7,3.74f,-17),new(-5,19,4),83,3,2,14.5f),
                ("clouds",new(7,3.74f,-17),new(-5,19,4),83,1,3,14.5f),
                ("cloudbank",new(7,3.74f,-17),new(-5,19,4),83,1,4,14.5f),
                ("mist",new(7,3.74f,-17),new(-5,19,4),83,1,5,14.5f),
                ("downpour",new(7,3.74f,-17),new(-5,19,4),83,1,6,14.5f),
                ("blizzard",new(7,3.74f,-17),new(-5,19,4),83,3,7,14.5f),
                ("sleet",new(7,3.74f,-17),new(-5,19,4),83,3,8,14.5f),
                ("rainfall",new(7,3.74f,-17),new(-5,19,4),83,1,9,14.5f),
                ("storm",new(7,3.74f,-17),new(-5,19,4),83,1,10,14.5f),
                ("fridge-detail",new(8.95f,3.72f,18.80f),new(10.57f,3.56f,19.61f),62,1,0,12.5f),
                ("desktop-detail",new(-4.64f,3.96f,22.08f),new(-4.59f,3.48f,22.65f),42,1,0,12.5f),
                ("notebook-detail",new(-4.01f,3.95f,22.23f),new(-3.98f,3.45f,22.796f),40,1,0,12.5f),
                ("library-detail",new(-1.60f,4.18f,26.95f),new(-1.44f,4.13f,27.79f),44,1,0,12.5f),
                ("dining-detail",new(6.32f,3.99f,22.91f),new(6.42f,3.46f,23.39f),44,1,0,12.5f),
                ("pantry-detail",new(10.20f,3.90f,21.98f),new(11.33f,3.65f,22.07f),44,1,0,12.5f),
                ("shade-detail-day",new(-6.03f,4.35f,12.94f),new(-5.012f,4.30f,13.466f),38,1,0,12.5f),
                ("shade-detail-night",new(-6.03f,4.35f,12.94f),new(-5.012f,4.30f,13.466f),38,1,0,22),
                ("front-door-closed",new(-5,4.22f,3.39f),new(-5,4.16f,6.08f),62,1,0,12.5f),
                ("front-door-open",new(-5,4.22f,3.39f),new(-5,4.16f,6.08f),62,1,0,12.5f),

                ("glaze",new(-15.43f,4.02f,10.12f),new(-14.41f,3.58f,10.68f),54,1,0,12.5f),
                ("drum",new(9.14f,3.45f,13.12f),new(10.79f,3.04f,13.5f),47,1,0,12.5f),
                ("garden35",new(6.32f,4.84f,-18.21f),new(-5.25f,5.37f,3.2f),32.27f,0,0,12.5f),
                ("tea85",new(-8.94f,3.76f,-4.03f),new(-10.435f,3.025f,-1.68f),13.59f,0,0,9.1f),
                ("light35",new(-8.57f,4.16f,9.37f),new(-4.36f,3.38f,11.62f),32.27f,2,0,12.5f),
                ("water35",new(5.62f,3.13f,-7.59f),new(6.6f,1.88f,-1.6f),32.27f,1,0,15.4f),
                ("bridge-entry",new(-1.21f,4.09f,2.02f),new(3.52f,3.41f,2.05f),65,0,0,15.7f),
                ("mill-gate",new(4.1f,4.48f,34.46f),new(10,8.12f,49.3f),62,1,0,16.9f),
                ("swing-seat",new(-10.15f,3.63f,-6.68f),new(-12.12f,3.23f,-4.05f),66,0,0,9.8f),
                ("teagarden",new(-7.97f,3.73f,-2.79f),new(-10.54f,2.86f,-1.59f),68,0,0,9.1f),
                ("fish-seats",new(4.42f,4.53f,2.02f),new(6.12f,3.52f,3.27f),75,0,0,15.6f),
                ("landing",new(-5.14f,3.36f,-3.71f),new(-5,2.52f,.32f),71,0,0,14.38f),
                ("watering",new(-6.56f,3.65f,3.97f),new(-7.83f,2.82f,2.13f),60,1,0,14.3f),
                ("fire-seats",new(-3.7f,5.8f,-5.42f),new(-4.57f,2.27f,-1.27f),67,1,0,16.44f),
                ("deck-grain",new(-7.08f,3.63f,2.39f),new(-8.14f,2.61f,3.79f),58,2,0,14.76f),
                ("slate",new(-11,9.31f,-3.94f),new(-7.45f,6.98f,3.52f),62,1,0,14.24f),
                ("bridge",new(.34f,3.28f,1.88f),new(5.94f,2.78f,1.75f),64,0,0,15.8f),
                ("lane",new(-.35f,3.02f,-12.44f),new(-.57f,2.01f,-9.79f),67,1,0,13.46f),
                ("stone-step",new(-2.13f,3.12f,-3.66f),new(-3.34f,2.36f,-.12f),58,0,0,15.44f),
                ("wet-bridge",new(.34f,3.28f,1.88f),new(5.94f,2.78f,1.75f),64,0,6,15.8f),
                ("winter-room",new(-7.74f,4.11f,9.84f),new(-4.47f,3.29f,11.88f),63,3,7,12.5f),
                ("winter-lamp",new(-7.74f,4.11f,9.84f),new(-4.47f,3.29f,11.88f),63,3,7,21.5f),
                ("mist-garden",new(7,3.74f,-17),new(-2,10,5),78,0,5,7.24f),
                ("cloud-garden",new(7,3.74f,-17),new(-2,10,5),78,1,3,12.5f),
                ("big-sky",new(7,3.74f,-17),new(-9,18,3),75,1,0,12.5f),
                ("big-dusk",new(7,3.74f,-17),new(-9,18,3),75,1,0,17.54f),
                ("big-storm",new(7,3.74f,-17),new(-9,18,3),75,1,6,12.5f),
                ("big-moon",new(-2,4.1f,-12),new(7,20,-29),71,1,0,22),
                ("fibre",new(-5.68f,3.57f,11.16f),new(-4.34f,3.31f,11.95f),55,1,0,15.84f),
                ("woodwork",new(-1.87f,3.91f,24.91f),new(-2.56f,3.39f,26.16f),54,1,0,11.3f),
                ("amber-path",new(-1.46f,3.12f,-9.7f),new(-6.7f,5.49f,3.67f),56,0,0,16.87f),
                ("orchard-glow",new(-14.05f,3.16f,-9.3f),new(-22.7f,4.21f,-4.8f),56,2,0,6.97f),
                ("golden-room",new(-7.74f,4.11f,9.84f),new(-4.47f,3.29f,11.88f),63,2,0,16.65f),
                ("after-hours",new(-2.87f,4.02f,10.2f),new(1.24f,3.97f,14.84f),61,2,0,18.13f),
                ("window-light",new(-6.12f,4.24f,8.12f),new(-10.44f,3.94f,11.51f),62,2,0,15.65f),
                ("overcast",new(-7.74f,4.11f,9.84f),new(-4.47f,3.29f,11.88f),63,1,6,12.5f),
                ("overview",new(-5,38,17.34f),new(-5,2,17.34f),65,1,0,12.5f),
                ("overview-night",new(-5,38,17.34f),new(-5,2,17.34f),65,1,0,22),
                ("morning",new(-1.25f,3.72f,-7.11f),new(-28.4f,5.8f,-23.1f),65,0,0,6.73f),
                ("july",new(-1.25f,3.72f,-7.11f),new(-28.4f,5.8f,-23.1f),65,1,0,12.6f),
                ("orchard-snow",new(-1.25f,3.72f,-7.11f),new(-28.4f,5.8f,-23.1f),65,3,7,12.6f),
                ("village-dusk",new(-8.61f,12.53f,37.33f),new(-22.61f,16.13f,101),54,2,0,18.33f),
                ("fallen",new(-1.25f,2.85f,-6.193f),new(-2.26f,2.21f,-9.82f),56,2,0,15.46f),
                ("lawn",new(-5.158f,2.375f,-8.789f),new(-6.987f,2.396f,-3.49f),59,1,0,9.2f),
                ("canopy",new(-13.85f,3.68f,-11.72f),new(-21.67f,6.74f,-7.73f),64,1,0,15.6f),
                ("copse",new(-1.25f,3.72f,-7.11f),new(-28.4f,5.8f,-23.1f),65,2,0,16.1f),
                ("valley",new(-8.61f,12.53f,37.33f),new(-22.61f,16.13f,101),54,1,0,10.31f),
                ("shore",new(5.62f,3.13f,-7.59f),new(6.66f,1.67f,-2.396f),54,1,0,15.4f),
                ("rain-bank",new(5.62f,3.13f,-7.59f),new(6.66f,1.67f,-2.396f),54,1,6,15.4f),
                ("border",new(-4.78f,3.32f,-5.147f),new(-7.68f,2.854f,-2.622f),53,0,0,9.7f),
                ("blossom",new(-2.102f,2.983f,-7.46f),new(-3.17f,2.776f,-6.687f),49,1,0,15.3f),
                ("arbour",new(-12.52f,3.59f,1.93f),new(-13.77f,3.212f,4.35f),60,1,0,10.5f),
                ("flowers-rain",new(-4.78f,3.32f,-5.147f),new(-7.68f,2.854f,-2.622f),53,1,6,14),
                ("garden-evening",new(-2.04f,3.67f,-10.88f),new(-5.29f,3.49f,1.15f),66,1,0,18.37f),
                ("portal",new(-2.29f,4.22f,12.93f),new(-1.54f,4.22f,17.34f),68,1,0,12.5f),
                ("threshold",new(-5,4.22f,1.18f),new(-5,4.11f,6.1f),67,1,0,12.5f),
                ("parlor",new(-2.81f,4.22f,10.13f),new(.47f,3.88f,15.4f),68,1,0,12.5f),
                ("sleeping",new(-12.78f,4.22f,24.7f),new(-16.7f,3.54f,18.3f),68,1,0,12.5f),
                ("lounge",new(-7.74f,4.11f,9.84f),new(-4.47f,3.29f,11.88f),63,1,0,12.5f),
                ("lounge-dusk",new(-7.74f,4.11f,9.84f),new(-4.47f,3.29f,11.88f),63,1,0,17.5f),
                ("lounge-night",new(-7.74f,4.11f,9.84f),new(-4.47f,3.29f,11.88f),63,1,0,22),
                ("media",new(-7.9f,4.16f,11),new(-12.75f,3.47f,11.45f),59,1,0,12.5f),
                ("bed",new(-15.8f,4.2f,24.05f),new(-18.03f,3.25f,26.56f),58,1,0,12.5f),
                ("bed-night",new(-15.8f,4.2f,24.05f),new(-18.03f,3.25f,26.56f),58,1,0,22),
                ("island",new(6.12f,4.14f,21.76f),new(9.4f,3.51f,20.23f),62,1,0,12.5f),
                ("kitchen-night",new(4.46f,4.21f,18.31f),new(8.12f,3.84f,23.71f),76,1,0,22),
                ("kitchen",new(4.46f,4.21f,18.31f),new(8.12f,3.84f,23.71f),76,1,0,12.5f),
                ("desk-night",new(-2.1f,4.32f,19.32f),new(-3.1f,3.61f,23.91f),73,1,0,22),
                ("reading",new(-2.3f,4.2f,24.59f),new(-3.7f,3.44f,27.8f),66,1,0,12.5f),
                ("desk",new(-2.1f,4.32f,19.32f),new(-3.1f,3.61f,23.91f),73,1,0,12.5f),
                ("bath",new(-16.3f,4.17f,12.94f),new(-14.44f,3.7f,10.55f),68,1,0,12.5f),
                ("balcony",new(5.53f,4.12f,10.05f),new(8.74f,3.51f,7.3f),66,1,0,12.5f),
                ("laundry",new(5.48f,4.11f,13.39f),new(10.08f,3.31f,15.32f),65,1,0,12.5f),
                ("entry",new(-5,4.15f,6.92f),new(-2.11f,3.48f,10.4f),68,1,0,12.5f),
                ("spring",new(-3.53f,3.29f,-6.4f),new(-9.85f,2.8f,3.8f),62,0,0,12.5f),
                ("autumn",new(-3.53f,3.29f,-6.4f),new(-9.85f,2.8f,3.8f),62,2,3,16.9f),
                ("pond",new(6.1f,4.07f,.49f),new(6.5f,1.86f,-3.8f),61,1,6,12.5f),
                ("sky",new(7,3.74f,-17),new(-2,10,5),78,1,0,12.5f),
                ("sunset",new(7,3.74f,-17),new(-13,7,3),78,1,0,17.5f),
                ("snow",new(-1.1f,3.65f,-14),new(-.95f,2.15f,-16),69,3,7,12.5f),
                ("snow-garden",new(-1.1f,3.65f,-14),new(-3,4,6),69,3,7,12.5f),
                ("rain-window-dusk",new(-1.1f,3.65f,-14),new(-3,4,6),69,1,6,17.85f),
                ("snow-window-dusk",new(-1.1f,3.65f,-14),new(-3,4,6),69,3,7,17.85f),
                ("snow-lantern",new(-.35f,2.93f,-11.6f),new(-3.3f,2.63f,-4.5f),55,3,7,19.1f)
            };
            if(args.Contains("--decor-rooms"))poses=poses.Concat(new (string label,Vector3 at,Vector3 look,float lens,int season,int weather,float time)[]{
                ("parlor-night",new(-2.81f,4.22f,10.13f),new(.47f,3.88f,15.4f),68,1,0,22),
                ("sleeping-night",new(-12.78f,4.22f,24.7f),new(-16.7f,3.54f,18.3f),68,1,0,22),
                ("reading-night",new(-2.3f,4.2f,24.59f),new(-3.7f,3.44f,27.8f),66,1,0,22),
                ("bath-night",new(-16.3f,4.17f,12.94f),new(-14.44f,3.7f,10.55f),68,1,0,22),
                ("balcony-night",new(5.53f,4.12f,10.05f),new(8.74f,3.51f,7.3f),66,1,0,22),
                ("laundry-night",new(5.48f,4.11f,13.39f),new(10.08f,3.31f,15.32f),65,1,0,22),
                ("entry-night",new(-5,4.15f,6.92f),new(-2.11f,3.48f,10.4f),68,1,0,22),
                ("decor-window-seat",new(-12.82f,4.04f,25.36f),new(-14.49f,3.16f,27.91f),59,1,0,12.5f),
                ("decor-divider",new(-3.1f,4.10f,8.72f),new(-1.70f,3.15f,11.04f),61,1,0,12.5f),
                ("decor-sofa-detail",new(-6.23f,3.67f,10.92f),new(-4.36f,3.25f,11.88f),56,1,0,12.5f),
                ("decor-dining-detail",new(4.94f,3.87f,22.32f),new(6.58f,3.32f,23.66f),57,1,0,12.5f),
                ("decor-bath-detail",new(-15.61f,3.84f,12.74f),new(-14.35f,3.53f,11.89f),52,1,0,12.5f),
                ("decor-laundry-detail",new(8.23f,3.87f,14.30f),new(10.14f,3.53f,16.37f),56,1,0,12.5f),
                ("decor-gallery-media",new(-10.35f,4.85f,11.02f),new(-13.31f,5.49f,11.45f),62,1,0,12.5f),
                ("decor-bedroom-gallery",new(-15.70f,4.65f,20.65f),new(-15.56f,4.90f,17.55f),63,1,0,12.5f),
                ("decor-study-gallery",new(-5.9f,4.70f,20.55f),new(-7.65f,4.48f,19.41f),58,1,0,12.5f),
                ("decor-table-frame",new(-2.70f,3.92f,10.82f),new(-1.70f,3.65f,11.62f),49,1,0,12.5f),
                ("decor-kitchen-wall",new(8.40f,4.52f,19.52f),new(8.94f,4.42f,17.54f),57,1,0,12.5f)
            }).ToArray();
            if(args.Contains("--life-rooms"))poses=poses.Concat(new (string label,Vector3 at,Vector3 look,float lens,int season,int weather,float time)[]{
                ("life-living-wide",new(-10.70f,4.16f,9.17f),new(-8.15f,3.32f,11.886f),68,1,0,12.5f),
                ("life-living-evening",new(-10.70f,4.16f,9.17f),new(-8.15f,3.32f,11.886f),68,1,0,22),
                ("life-media-wide",new(-6.70f,4.33f,10.17f),new(-12.40f,3.81f,11.60f),68,1,0,12.5f),
                ("life-reading-nook",new(-3.20f,4.10f,10.20f),new(-4.70f,3.31f,12.8f),65,1,0,12.5f),
                ("life-dining",new(4.80f,4.13f,21.65f),new(6.583f,3.43f,23.658f),64,1,0,12.5f),
                ("life-dining-night",new(4.80f,4.13f,21.65f),new(6.583f,3.43f,23.658f),64,1,0,22),
                ("life-preparation",new(9.18f,3.98f,25.75f),new(11.10f,3.55f,26.55f),58,1,0,12.5f),
                ("life-washer-wide",new(6.18f,4.16f,13.51f),new(11.10f,3.38f,14.31f),67,1,0,12.5f),
                ("life-washer-night",new(6.18f,4.16f,13.51f),new(11.10f,3.38f,14.31f),67,1,0,22),
                ("life-washer-detail",new(8.55f,3.87f,13.12f),new(11.10f,3.40f,13.80f),62,1,0,12.5f),
                ("life-laundry-rail",new(6.85f,3.93f,14.91f),new(4.01f,3.67f,14.44f),60,1,0,12.5f),
                ("life-bed-end",new(-15.70f,4.27f,24.25f),new(-18.10f,3.31f,27.06f),66,1,0,12.5f),
                ("life-bed-night",new(-15.70f,4.27f,24.25f),new(-18.10f,3.31f,27.06f),66,1,0,22),
                ("life-bedside-clearance",new(-16.68f,4.06f,26.84f),new(-18.15f,3.60f,28.25f),61,1,0,12.5f),
                ("life-entry-detail",new(-6.70f,3.78f,7.82f),new(-8.185f,3.06f,6.52f),58,1,0,12.5f),
                ("life-study",new(-3.50f,4.14f,20.17f),new(-5.10f,3.40f,22.88f),64,1,0,12.5f)
            }).ToArray();
            if(args.Contains("--entry-rooms"))poses=poses.Concat(new (string label,Vector3 at,Vector3 look,float lens,int season,int weather,float time)[]{
                ("j-entry-standing",new(-5.82f,4.19f,8.10f),new(-8.10f,3.62f,6.53f),65,1,0,12.5f),
                ("j-entry-night",new(-5.82f,4.19f,8.10f),new(-8.10f,3.62f,6.53f),65,1,0,22),
                ("j-console",new(-2.47f,4.16f,8.52f),new(-1.51f,3.47f,6.83f),61,1,0,12.5f),
                ("j-entry-return",new(-8.64f,4.15f,7.88f),new(-4.38f,3.77f,7.08f),68,1,0,12.5f),
                ("j-entry-return-night",new(-8.64f,4.15f,7.88f),new(-4.38f,3.77f,7.08f),68,1,0,22)
            }).ToArray();
            if(args.Contains("--light-rooms"))poses=poses.Concat(new (string label,Vector3 at,Vector3 look,float lens,int season,int weather,float time)[]{
                ("l-entry-mirror-front",new(-7.16f,4.12f,8.37f),new(-7.27f,4.02f,6.31f),45,1,0,12.5f),
                ("l-entry-mirror-oblique",new(-8.12f,4.18f,8.37f),new(-7.27f,4.02f,6.31f),46,1,0,12.5f),
                ("l-entry-mirror-night",new(-7.16f,4.12f,8.37f),new(-7.27f,4.02f,6.31f),45,1,0,22f),
                ("l-campfire-night",new(-2.13f,3.12f,-3.66f),new(-3.34f,2.36f,-.12f),58,0,0,22f)
            }).ToArray();
            if(args.Contains("--nature-rooms"))poses=poses.Concat(new (string label,Vector3 at,Vector3 look,float lens,int season,int weather,float time)[]{
                ("m-forest-floor",new(-17.95f,3.12f,-10.8f),new(-20.70f,2.39f,-11.4f),57,1,0,15.6f),
                ("m-forest-moss",new(-23.87f,3.60f,-10.13f),new(-25.33f,2.96f,-9.69f),51,1,0,15.6f),
                ("m-bank-gravel",new(5.62f,2.49f,-8.6f),new(5.95f,1.98f,-7.5f),49,1,0,15.4f),
                ("m-entry-centered",new(-7.48f,4.12f,8.35f),new(-7.43f,3.98f,6.29f),45,1,0,12.5f),
                ("m-entry-centered-night",new(-7.48f,4.12f,8.35f),new(-7.43f,3.98f,6.29f),45,1,0,22f)
            }).ToArray();

              if(args.Contains("--sky-matrix31")){
                  var rooms=new (string label,Vector3 at,Vector3 look,float lens)[]{
                    ("living",new(-10.70f,4.16f,9.17f),new(-8.15f,3.32f,11.886f),68),
                    ("entry",new(-5.82f,4.19f,8.10f),new(-8.10f,3.62f,6.53f),65),
                    ("bed",new(-15.70f,4.27f,24.25f),new(-18.10f,3.31f,27.06f),66),
                    ("study",new(-3.50f,4.14f,20.17f),new(-5.10f,3.40f,22.88f),64),
                    ("dining",new(4.80f,4.13f,21.65f),new(6.583f,3.43f,23.658f),64),
                    ("laundry",new(6.18f,4.16f,13.51f),new(11.10f,3.38f,14.31f),67),
                    ("bath",new(-16.3f,4.17f,12.94f),new(-14.44f,3.7f,10.55f),68),
                    ("terrace",new(5.53f,4.12f,10.05f),new(8.74f,3.51f,7.3f),66)
                  };
                  var views=new (string label,Vector3 at,Vector3 look,float lens)[]{
                    ("sky",new(7,3.74f,-17),new(-9,18,3),75),
                    ("shore",new(5.62f,3.13f,-7.59f),new(6.66f,1.67f,-2.396f),54),
                    ("valley",new(-8.61f,12.53f,37.33f),new(-22.61f,16.13f,101),54),
                    ("canopy",new(-13.85f,3.68f,-11.72f),new(-21.67f,6.74f,-7.73f),64),
                    ("flower",new(-2.102f,2.983f,-7.46f),new(-3.17f,2.776f,-6.687f),49)
                  };
                  var houseStates=new (string label,int season,int weather,float time)[]{
                    ("day",1,0,12.5f),("night",1,0,22),("rain",1,6,14.5f),("snow",3,7,14.5f)
                  };
                  var skyStates=new (string label,int season,int weather,float time)[]{
                    ("sunrise",0,0,6.45f),("morning",0,3,8.4f),("day",1,0,12.5f),("sunset",2,0,17.54f),
                    ("bluehour",2,0,18.6f),("moon",1,0,22),("overcast",2,4,13.5f),("storm",1,6,14.5f),("fog",0,5,7.8f),("snow",3,7,14.5f)
                  };
                  var list=new System.Collections.Generic.List<(string label,Vector3 at,Vector3 look,float lens,int season,int weather,float time)>();
                  foreach(var r in rooms)foreach(var k in houseStates)list.Add(("r31-"+r.label+"-"+k.label,r.at,r.look,r.lens,k.season,k.weather,k.time));
                  foreach(var r in views)foreach(var k in skyStates)list.Add(("r31-"+r.label+"-"+k.label,r.at,r.look,r.lens,k.season,k.weather,k.time));
                  poses=list.ToArray();
              }

            foreach(var v in poses){
                if(args.Contains("--wetrooms")&&v.label is not ("bath" or "balcony" or "laundry" or "kitchen" or "kitchen-night" or "island" or "pond" or "entry"))continue;
                if(v.label=="front-door-closed"){door.open=false;door.pivot.localRotation=Quaternion.identity;} else if(v.label=="front-door-open"){door.open=true;door.pivot.localRotation=Quaternion.Euler(0,-97f,0);}
                bool plan=v.label.StartsWith("overview");
                var view=GetComponent<Home3DOverview>();
                if(plan)view.SetOverview(true);
                else {transform.position=v.at;transform.LookAt(v.look);cam.fieldOfView=v.lens;}
                env.ReviewReference(v.season,v.weather,v.time);env.SettleRoom(v.time>17);env.SettlePrecipitation();
                if(v.weather==7)GetComponent<Home3DSnowpack>().Step(.3f,1,0,-3,1,1);
                if(args.Contains("--probe-room-settled")){float until=Time.unscaledTime+3.5f;while(!env.ReflectionReady41()&&Time.unscaledTime<until)yield return end;Debug.Log("PHOTO41_SETTLED "+v.label+" actualRoomReady="+env.ReflectionReady41());}
                for(int j=0;j<18;j++){if(j>14)cam.Render();yield return end;}
                RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);RenderTexture.active=null;
                File.WriteAllBytes(Path.Combine(dir,v.label+".jpg"),tex.EncodeToJPG(96));
                if(plan){view.SetOverview(false);GetComponent<Home3DFirstPersonController>().enabled=false;}
                Debug.Log($"STUDIO_VIEW {v.label} {env.Status}");
            }
            cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Application.Quit();yield break;
        }
        if(args.Contains("--tea")){
            Time.captureFramerate=20;
            var tea=GetComponent<Home3DTea>();
            var control=GetComponent<Home3DInteractionManager>();
            control.enabled=false;
            var s=tea.Current;
            var back=transform.position;var rotation=transform.rotation;
            Debug.Log($"TEA_INITIAL pot={s.pot} right={s.ml[0]} left={s.ml[1]}");
            if(args.Contains("--tea-reset")){
                tea.Open();
                for(int frame=0;frame<410;frame++){
                    int i=frame-190;
                    tea.Tick(.05f,i>=15&&i<72||i>=151&&i<207,i>=96&&i<129,i==149,frame>=42&&frame<166,frame>=4&&frame<31);
                    if(i==84||frame==87){tea.Close();tea.Open();}
                    if(film){
                        cam.Render();yield return end;RenderTexture.active=rt;
                        tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);RenderTexture.active=null;
                        File.WriteAllBytes(Path.Combine(dir,frame.ToString("D5")+".jpg"),tex.EncodeToJPG(93));
                    }
                }
                tea.Close();
            }
            bool ok=s.pot<300&&s.ml[0]>0&&s.ml[1]>0&&s.pot+s.ml[0]+s.ml[1]<419&&
                transform.position==back&&Quaternion.Angle(rotation,transform.rotation)<.05f&&!tea.Active;
            Debug.Log($"TEA_CHECK={ok} pot={s.pot} right={s.ml[0]} left={s.ml[1]}");
            cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Application.Quit(ok?0:1);yield break;
        }
        if(args.Contains("--storm")||args.Contains("--fruit")){
            Time.captureFramerate=20;
            bool fruit=args.Contains("--fruit");
            var life=GetComponent<Home3DHarvest>();
            var all=FindObjectsByType<Home3DInteractable>();
            var sprig=all.First(x=>x.name=="Raspberry-00-00");var bowl=all.First(x=>x.name=="Fruit bowl");
            env.rate=fruit?1:8;
            for(int i=0;i<(fruit?200:740);i++){
                if(fruit){
                    var a=i<100?sprig:bowl;
                    transform.position=a.transform.position+new Vector3(.03f,.62f,i<100?.89f:-.83f);
                    transform.LookAt(a.transform.position);cam.fieldOfView=39;
                    if(i==0)GetComponent<Home3DInteractionManager>().enabled=false;
                    if(i>=20&&i<27||i>=51&&i<66||i>=120&&i<135)life.Tick(a,true,false,.05f);
                    else if(i==27||i==66||i==135)life.Cancel();
                }else{
                    if(i==0)env.Forecast(4);
                    if(i==27)env.Forecast(1);
                    if(i==65)env.Forecast(6);
                    if(i==102)env.Forecast(8);
                    if(i==135)env.Forecast(2);
                    if(i==178)env.Forecast(7);
                    if(i==405)env.Forecast(0);
                    transform.position=new Vector3(-.46f+Mathf.Sin(i*.008f)*.24f,3.66f,-16+i*.011f);
                    transform.LookAt(Vector3.Lerp(new Vector3(-3,3.8f,6),transform.position+new Vector3(.14f,-1.55f,-1.01f),Mathf.SmoothStep(0,1,(i-249)/100f)*Mathf.SmoothStep(0,1,(610-i)/100f)));
                    if(i%50==0)Debug.Log($"TEST_STORM {i} {env.Status} {env.SnowDepth:F3} rain={env.Rainfall:F2}");
                }
                cam.Render();yield return end;RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);RenderTexture.active=null;
                File.WriteAllBytes(Path.Combine(dir,i.ToString("D5")+".jpg"),tex.EncodeToJPG(87));
            }
            if(fruit)Debug.Log("TEST_FRUIT bowl="+life.Count("bowl"));
            Application.Quit();yield break;
        }
        if(args.Contains("--profile33")&&!film)probe33=new HomePerfProbe33(cam);
        for(int j=0;j<eyes.Length;j++){
            if(j==9)env.ReviewReference(0,6,12.5f);
            if(j==12)env.ReviewReference(2,3,17.5f);
            if(j==14)env.ReviewReference(3,7,22);
            float t=0;
            do{
                float f=Mathf.SmoothStep(0,1,t);int next=j<4||j==9||j==10?j+1:j;
                transform.position=Vector3.Lerp(eyes[j],eyes[next],f)+(next==j?Vector3.right*.32f*f:Vector3.zero);
                transform.LookAt(Vector3.Lerp(aim[j],aim[next],f));
                probe33?.Capture();long begin33=probe33!=null?System.Diagnostics.Stopwatch.GetTimestamp():0;
                cam.Render();if(begin33!=0)probe33.MarkCamera(System.Diagnostics.Stopwatch.GetTimestamp()-begin33);yield return end;
                if(film){
                    RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                    RenderTexture.active=null;File.WriteAllBytes(Path.Combine(dir,(n++).ToString("D5")+".jpg"),tex.EncodeToJPG(89));
                }else {frames.Add(Time.unscaledDeltaTime*1000);sections.Add(j);reflections.Add(pond&&pond.lastDraw==Time.frameCount-1);probe33?.Sample(j,Time.unscaledDeltaTime*1000);}
                peak=System.Math.Max(peak,Profiler.GetTotalAllocatedMemoryLong());
                t+=film?1f/30:Time.unscaledDeltaTime/2.5f;
            }while(t<1);
        }
        if(!film){
            probe33?.Write(dir);probe33?.Dispose();probe33=null;
            using(var writer=new StreamWriter(Path.Combine(dir,"route.csv"))){
                writer.WriteLine("frame,section,ms,pondPrior");
                for(int i=0;i<frames.Count;i++)writer.WriteLine(System.FormattableString.Invariant($"{i},{sections[i]},{frames[i]:F4},{reflections[i]}"));
            }
            frames.Sort();File.WriteAllLines(Path.Combine(dir,"frametimes.txt"),frames.Select(x=>x.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)));
            Debug.Log($"ROUTE {Screen.width}x{Screen.height} n={frames.Count} mean={1000/frames.Average():F2} low1={1000/frames.Skip(frames.Count*99/100).Average():F2} p99ms={frames[frames.Count*99/100]} allocatedPeakMiB={peak/1048576}");
        }
        cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Application.Quit();
    }
}





