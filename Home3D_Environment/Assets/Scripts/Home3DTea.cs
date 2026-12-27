using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed class Home3DTea : Home3DTableSession {
    [Serializable] public class Batch {
        public int schema=1;
        public float pot=420,temperature=74,steep=40,leaves=4;
        public float[] ml={0,0},heat={21,21},strength={0,0};
        public long stamp=DateTime.UtcNow.Ticks;
        public static bool Valid(Batch b){
            if(b.schema!=1||b.ml?.Length!=2||b.heat?.Length!=2||b.strength?.Length!=2||
                !(b.pot>=0&&b.pot<=420&&b.temperature>=0&&b.temperature<=100&&b.steep>=0&&b.steep<=90&&b.leaves>=0&&b.leaves<=4&&b.stamp>0))return false;
            for(int i=0;i<2;i++)if(!(b.ml[i]>=0&&b.ml[i]<=135&&b.heat[i]>=0&&b.heat[i]<=100&&b.strength[i]>=0&&b.strength[i]<=1))return false;
            return true;
        }
        public void Cool(float seconds){
            temperature=21+(temperature-21)*Exp(-seconds/460);
            if(leaves>0&&pot>0)steep=Min(90,steep+seconds*Clamp01((temperature-20)/40));
            for(int i=0;i<2;i++)heat[i]=21+(heat[i]-21)*Exp(-seconds/95);
        }
        public float Transfer(int i,float amount){
            float n=Min(amount,Min(pot,135-ml[i]));
            if(n<=0)return 0;
            float mix=n/(ml[i]+n);
            heat[i]=Lerp(heat[i],temperature,mix);
            strength[i]=Lerp(strength[i],Clamp01(steep/32),mix);
            pot=Max(0,pot-n);ml[i]=Min(135,ml[i]+n);
            return n;
        }
    }
    Batch state;
    Home3DStateFile<Batch> file;
    readonly Transform[] cup=new Transform[2],surface=new Transform[2];
    readonly Vector3[] rest={new(-.11885f,0,.0908f),new(-.33935f,0,.0908f)};
    readonly Vector3 dock=new(.3221f,0,.0894f);
    Transform frame,pot,lid,stream;
    Material amber,pale;
    AudioSource sound;
    Home3DInteractable station;
    int selected;
    float raise,tilt,sip,zoom,saveIn,brew;
    bool dirty,failed;
    HomePavilionTeaParts second;Transform Part(string n)=>second!=null?second.Part(n):GameObject.Find(n).transform;public bool Protected=>file!=null&&file.Locked;public bool Ready=>station;
    public Batch Current=>state;
    public Home3DInteractable Station=>station;
    public bool Owns(Home3DInteractable item)=>station&&station==item;
    Transform Pivot(string name,Vector3 p){
        var part=Part("tea_set_01_"+name);
        var axis=new GameObject(name+" axis").transform;
        axis.SetParent(frame,false);axis.localPosition=p;
        part.SetParent(axis,true);return axis;
    }
    Transform Liquid(string name,Transform parent,Material mat){
        var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name=name;g.GetComponent<Collider>().enabled=false;
        var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=mat;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        g.transform.SetParent(parent,false);g.SetActive(false);return g.transform;
    }
    public void Setup(HomePavilionTeaParts parts=null){second=parts;
        var set=parts!=null?parts.set:GameObject.Find("PH tea_set_01");if(!set)return;
        if(parts!=null)station=parts.station;else foreach(var a in FindObjectsByType<Home3DInteractable>())if(a.action==Home3DInteractable.Kind.Tea&&Vector3.Distance(a.transform.position,set.transform.position)<.35f)station=a;
        if(!station)return;
        station.prompt="泡茶 · 拿起茶壶";
        foreach(var a in FindObjectsByType<Home3DInteractable>())
            if(parts==null&&a!=station&&a.action==Home3DInteractable.Kind.Tea)a.prompt="查看茶具位置";
        if(parts==null)foreach(var box in set.transform.parent.GetComponentsInChildren<BoxCollider>()){
            if(box.gameObject.layer!=9||box.isTrigger||box.bounds.size.y<.8f)continue;
            float excess=box.bounds.max.y-set.transform.position.y;
            if(excess<=0||excess>.4f)continue;
            var shrink=Vector3.up*(excess/box.transform.lossyScale.y);
            box.center-=shrink*.5f;box.size-=shrink;
        }
        frame=new GameObject("Tea service").transform;
        frame.SetPositionAndRotation(set.transform.position,set.transform.rotation);
        var template=set.GetComponentInChildren<MeshRenderer>().sharedMaterial;
        amber=new Material(template.shader);amber.color=new Color(.244f,.098f,.032f);
        amber.SetFloat("_Smoothness",.94f);
        pale=new Material(amber);pale.color=new Color(.52f,.385f,.21f);
        pot=Pivot("teapot_01",dock);
        lid=Part("tea_set_01_teapot_01_lid");lid.SetParent(pot,true);
        for(int i=0;i<2;i++){
            cup[i]=Pivot("cup_small_0"+(i+1),rest[i]);
            surface[i]=Liquid("Infusion",cup[i],amber);
        }
        stream=Liquid("Pour",frame,amber);
        Prepare();
        var args=Environment.GetCommandLineArgs();
        bool extra=Array.IndexOf(args,"--estate-audit")>=0||Array.IndexOf(args,"--estate-follow-audit")>=0||Array.IndexOf(args,"--domestic-audit")>=0||Array.IndexOf(args,"--living-audit")>=0;bool test=extra||Array.IndexOf(args,"--walk-audit")>=0||Array.IndexOf(args,"--home3d-self-check")>=0;
        string path=test?Path.Combine(Application.temporaryCachePath,extra?"tea-estate-check-"+Guid.NewGuid().ToString("N")+".json":"tea-survey-v1.json"):Path.Combine(Application.persistentDataPath,"valley-tea-v1.json");
        if(parts==null&&test&&Array.IndexOf(args,"--tea-proof-only")>=0){var review=HomeDomesticUse.AuditDirectory();if(review==null)throw new IOException("Tea verification requires its own named recording directory");path=Path.Combine(review,"valley-indoor-tea-v1.json");}if(parts!=null){var isolated=HomeDomesticUse.AuditDirectory();path=Path.Combine(isolated??(test?Application.temporaryCachePath:Application.persistentDataPath),test&&isolated==null?"pavilion-tea-"+Guid.NewGuid().ToString("N")+".json":"valley-pavilion-tea-v1.json");}file=new Home3DStateFile<Batch>(path,Batch.Valid);
        state=file.Read();
        if(file.Locked)station.prompt="茶桌存档不兼容 · 已保护原文件";
        if(((parts!=null||!test)&&!File.Exists(path))||(test&&Array.IndexOf(args,"--tea-reset")>=0))state=new Batch{pot=0,steep=0,leaves=0,temperature=21};
        state.Cool((float)Math.Max(0,(DateTime.UtcNow.Ticks-state.stamp)/1e7));
        sound=gameObject.AddComponent<AudioSource>();
        var samples=new float[22050];var rng=new System.Random(218);
        for(int k=0;k<110;k++){
            int start=rng.Next(20700);float f=rng.Next(320,1350);
            for(int j=0;j<1250;j++)samples[start+j]+=.092f*Sin(j*(f+j*.31f)*.000285f)*Exp(-j*.004f);
        }
        sound.clip=AudioClip.Create("Trickle",samples.Length,1,22050,false);
        sound.clip.SetData(samples,0);sound.loop=true;sound.playOnAwake=false;
        Draw(0);
    }
    void Update(){
        if(!station)return;
        state.Cool(Time.unscaledDeltaTime);
        if(dirty&&(saveIn-=Time.unscaledDeltaTime)<=0)Save();
    }
    void Changed(){if(!dirty)saveIn=1.8f;dirty=true;}
    void Save(){
        if(!dirty)return;
        state.stamp=DateTime.UtcNow.Ticks;
        failed=!file.Write(state);dirty=failed;saveIn=8;
    }
    void OnApplicationQuit(){if(station)Save();}
    public void Open(){
        if(!station||Active||file.Locked)return;
        var point=frame.TransformPoint(.06f,.57f,-.62f);
        var facing=Quaternion.LookRotation(frame.TransformPoint(.06f,.113f,0)-point);
        Begin(new Pose(point,facing),zoom=50);
    }
    protected override void Operate(Keyboard k,Mouse m,float dt){
        zoom=Clamp(zoom-Sign(m.scroll.ReadValue().y)*2*Min(1,Abs(m.scroll.ReadValue().y)),39,59);
        eye.fieldOfView=zoom;
        Tick(dt,m.leftButton.isPressed,m.rightButton.isPressed,k.qKey.wasPressedThisFrame,k.rKey.isPressed,k.lKey.isPressed);
    }
    public void Tick(float dt,bool pour,bool drink,bool change,bool refill,bool addLeaves=false){
        if(!Active)return;
        if(change&&raise==0&&sip==0&&brew==0&&dose==0)selected=1-selected;
        int i=selected;
        Infuse(dt,refill,addLeaves);
        bool free=brew==0&&dose==0;
        bool pouring=free&&pour&&sip==0&&state.pot>.001f&&state.ml[i]<134.999f;
        bool drinking=free&&drink&&!pour&&raise==0&&state.ml[i]>0;
        tilt=MoveTowards(tilt,pouring&&raise==1?1:0,dt*1.9f);
        raise=MoveTowards(raise,pouring||tilt>0?1:0,dt*1.65f);
        sip=MoveTowards(sip,drinking?1:0,dt*1.7f);
        float flow=0;float beforePour=state.pot;
        if(pouring&&tilt>.39f){
            flow=SmoothStep(0,1,(tilt-.39f)/.61f);
            if(state.Transfer(i,flow*dt*56)>0)Changed();
        }
        if(drinking&&sip>.85f){
            state.ml[i]=Max(0,state.ml[i]-dt*31);Changed();
        }
        if(pouring&&beforePour>=.001f&&state.pot<.001f&&state.leaves>0){state.leaves=0;state.steep=0;Changed();}
        Draw(flow);
        flow=Max(flow,waterRate);
        if(flow>0||drinking&&sip>.85f){
            sound.pitch=flow>0?.76f+flow*.4f:.58f;sound.volume=flow>0?.26f*flow:.075f;
            if(!sound.isPlaying)sound.Play();
        }else sound.Stop();
    }
    Transform kettle,canister,leafPile,potWater;
    Vector3 capHome,jarHome;
    float dose,waterRate;
    readonly Vector3 boilDock=new(.526f,0,0);
    void Prepare(){
        kettle=Part("PH vintage_electric_kettle");
        kettle.SetParent(frame,true);
        canister=Part("tea_set_01_sugar_cup_01_lid");
        canister.SetParent(frame,true);jarHome=canister.localPosition;
        capHome=lid.localPosition;
        potWater=Liquid("Infusion level",pot,amber);
        var verts=new System.Collections.Generic.List<Vector3>();
        var tri=new System.Collections.Generic.List<int>();
        var rng=new System.Random(463);
        float Next()=>(float)rng.NextDouble();
        for(int j=0;j<84;j++){
            float a=Next()*PI*2,r=Sqrt(Next())*.027f;
            var p=new Vector3(Cos(a)*r,.004f*Next(),Sin(a)*r);
            var q=Quaternion.Euler(Next()*33,360*Next(),Next()*27);
            float len=.005f+Next()*.006f;
            int b=verts.Count;
            for(int k=0;k<=6;k++){
                float t=k/6f;
                float w=.0017f*Sin(PI*t);
                var mid=p+q*new Vector3(t*len,.002f*Sin(PI*t),.002f*Sin(5*t));
                verts.Add(mid-q*Vector3.forward*w);
                verts.Add(mid+q*Vector3.forward*w+Vector3.up*.0008f);
                if(k>0){
                    int i=b+2*k;
                    tri.AddRange(new[]{i-2,i-1,i,i,i-1,i+1,i,i-1,i-2,i+1,i-1,i});
                }
            }
        }
        leafPile=new GameObject("Rolled leaves").transform;leafPile.SetParent(frame,false);
        var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();
        leafPile.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var leaves=new Material(amber){color=new Color(.085f,.102f,.016f)};
        leaves.SetFloat("_Smoothness",.17f);
        leafPile.gameObject.AddComponent<MeshRenderer>().sharedMaterial=leaves;
    }
    void Infuse(float dt,bool refill,bool addLeaves){
        bool available=raise==0&&sip==0;
        bool filling=available&&refill&&dose==0&&state.pot<419.999f;
        bool adding=available&&addLeaves&&brew==0&&state.leaves<4;
        brew=MoveTowards(brew,filling?1:0,dt*1.1f);
        dose=MoveTowards(dose,adding?1:0,dt*.81f);
        if(dose==1&&adding){
            state.leaves=4;state.steep=0;Changed();
        }
        waterRate=filling?Clamp01((brew-.8f)*5):0;
        if(waterRate>0){
            float n=Min(420-state.pot,dt*waterRate*131);
            state.temperature=Lerp(state.temperature,82,n/(state.pot+n));
            state.steep*=state.pot/(state.pot+n);
            state.pot=Min(420,state.pot+n);
            Changed();
        }
    }
    void DrawBrew(){
        float open=SmoothStep(0,1,Clamp01(Max(brew,dose)*3));
        lid.localPosition=capHome+new Vector3(0,-.094f,-.219f)*open+Vector3.up*(.106f*Sin(open*PI));
        float jar=SmoothStep(0,1,Clamp01(dose*3));
        canister.localPosition=jarHome+new Vector3(0,-.054f,-.22f)*jar+Vector3.up*(.081f*Sin(PI*jar));
        float t=SmoothStep(0,1,Clamp01((dose-.25f)/.75f));
        leafPile.gameObject.SetActive(dose>0&&state.leaves<4);
        leafPile.localPosition=Vector3.Lerp(new Vector3(.102f,.048f,.09f),dock+Vector3.up*.079f,t)+Vector3.up*(.139f*Sin(PI*t));
        var nozzle=new Vector3(.116f,.142f,0);
        var turn=Quaternion.Euler(0,180,-55*SmoothStep(0,1,Clamp01((brew-.58f)/.42f)));
        var tip=dock+Vector3.up*.167f;
        var travel=SmoothStep(0,1,Clamp01(brew/.78f));
        kettle.localRotation=Quaternion.Slerp(Quaternion.identity,turn,travel);
        kettle.localPosition=Vector3.Lerp(boilDock,tip-turn*nozzle,travel)+Vector3.up*(.099f*Sin(PI*travel));
        potWater.gameObject.SetActive(open>0&&state.pot>0);
        potWater.localPosition=Vector3.up*Lerp(.022f,.09f,state.pot/420);
        potWater.localScale=new Vector3(.105f,.0005f,.105f);
        potWater.GetComponent<MeshRenderer>().sharedMaterial=state.steep>12?amber:pale;
        if(waterRate>0){
            var end=dock+potWater.localPosition;
            stream.gameObject.SetActive(true);
            stream.localPosition=(tip+end)*.5f;
            stream.localScale=new Vector3(.008f*waterRate,(tip.y-end.y)*.5f,.008f*waterRate);
        }
    }
    void Draw(float flow){
        var goal=rest[selected]+Vector3.up*.16f;
        var rot=Quaternion.Euler(tilt*57,-90,0);
        var nozzle=new Vector3(0,.102f,.123f);
        var travel=SmoothStep(0,1,raise);
        pot.localRotation=Quaternion.Slerp(Quaternion.identity,rot,travel);
        pot.localPosition=Vector3.Lerp(dock,goal-rot*nozzle,travel)+Vector3.up*(.121f*Sin(PI*raise));
        for(int i=0;i<2;i++){
            float u=selected==i?SmoothStep(0,1,sip):0;
            cup[i].localPosition=Vector3.Lerp(rest[i],new Vector3(.05f,.39f,-.434f),u)+Vector3.up*(.065f*Sin(u*PI));
            cup[i].localRotation=Quaternion.Euler(-28*Clamp01((u-.78f)/.22f),0,0);
            float v=Pow(state.ml[i]/135,.69f);
            surface[i].gameObject.SetActive(v>0);
            surface[i].localPosition=Vector3.up*Lerp(.012f,.054f,v);
            float w=Lerp(.042f,.086f,Sqrt(v));
            surface[i].localScale=new Vector3(w,.00055f,w);
            surface[i].GetComponent<MeshRenderer>().sharedMaterial=state.strength[i]>.42f?amber:pale;
        }
        stream.GetComponent<MeshRenderer>().sharedMaterial=state.steep<12||waterRate>0?pale:amber;
        stream.gameObject.SetActive(flow>0);
        if(flow>0){
            var tip=pot.localPosition+pot.localRotation*nozzle;
            var end=rest[selected]+surface[selected].localPosition;
            stream.localPosition=(tip+end)*.5f;
            stream.localScale=new Vector3(.006f*flow,(tip.y-end.y)*.5f,.006f*flow);
        }
        DrawBrew();
    }
    protected override void ReturnItems(){
        sound.Stop();raise=tilt=sip=brew=dose=waterRate=0;Draw(0);Save();
    }
    public void Panel(Font font){
        if(!Active)return;
        int i=selected;
        string info=$"茶叶 {state.leaves:F0} g   浸泡 {state.steep:F0} s    茶壶  {state.pot:F0} ml   {state.temperature:F0} °C     ·     {(i==0?"右杯":"左杯")}  {state.ml[i]:F0} / 135 ml   {state.heat[i]:F0} °C";
        string help=failed?"保存失败，正在重试":state.leaves==0?"按住 L 加茶叶    按住 R 注水    右键饮用    Q 换杯    E 放回":"按住 R 续水    左键倾倒    右键饮用    Q 换杯    滚轮缩放    E 放回";
        GUI.Box(new Rect(Screen.width/2-340,Screen.height-104,680,79),info+"\n"+help,
          new GUIStyle(GUI.skin.box){font=font,fontSize=18,alignment=TextAnchor.MiddleCenter});
    }
}
