using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using K=Home3DInteractable.Kind;

public class Home3DInteractionManager : MonoBehaviour
{
    public GameObject fire;
    public Light[] garden;
    public Renderer[] bulbs;
    public Material dark, honey;
    Home3DInteractable target;
    Home3DFirstPersonController player;
    Vector3 previous;
    Quaternion facing;
    string toast;
    float until;
    Font font;
    bool lit=true;
    public void Lights(bool on){lit=on;foreach(var l in garden)l.enabled=on;foreach(var r in bulbs)r.sharedMaterial=on?honey:dark;}
    Home3DEnvironmentController env;
    Home3DInteractable friend,seat;internal HomeCampFuel camp;internal HomeSkiff skiff;internal HomeCookRack grill;internal HomeCampCanvas tent;internal HomeSnowYard winter;internal HomeFlorist florist;internal HomeNaturalist naturalist;internal HomeRabbitGarden rabbits;internal HomeKitchenUse kitchen;internal HomeWoodHammock hammock;internal HomeSeedhouse seedhouse;internal HomeOrchardLoft loft;internal HomeSpringRill spring;internal HomeClayWorkshop wheelhouse;internal HomePetalPicnic picnic;internal HomeMillCraft windmill;internal HomeSummerNight nocturne;internal HomeOrchardProduce orchard;internal HomeTeaPavilion pavilion;
    bool follow; internal HomeLivingRoom living;
    readonly HomeEstateFollower estateFollower=new();
    internal HomeEstateFollower EstateFollower=>estateFollower;
    internal void EstateResetFollower()=>estateFollower.Reset();
    internal bool EstateFollowStep(float dt)=>friend&&estateFollower.Tick(friend.transform,transform,dt);
    Texture2D circle;
    float sat,oldFov;
    int record;Home3DParticipation actors;Home3DHarvest harvest;float omega,swing;bool latch;
    readonly System.Collections.Generic.Dictionary<string,int> lastLine=new();
    string Pick(params string[] options){
        int i=Random.Range(0,options.Length);
        if(lastLine.TryGetValue(options[0],out int old)&&i==old)i=(old+Random.Range(1,options.Length))%options.Length;
        lastLine[options[0]]=i;return options[i];
    }
    float spool,load,sideways;
    Transform paper;
    Vector3 rack,velocity;Quaternion rackAttitude;internal float KiteSpool=>spool;internal float KiteTension=>load;internal bool KiteFlying=>flying;internal Vector3 KitePosition=>paper?paper.position:rack;
    LineRenderer thread;
    internal void LaunchKite(Transform kite){
        if(camp&&camp.Ready&&camp.State.carried||living&&living.storage&&living.storage.Hand!=null||living&&living.field&&living.field.Data.carry){Say("先放下手里的东西，再握线轴");return;}paper=kite;rack=paper.position;rackAttitude=paper.rotation;
        previous=transform.position;facing=transform.rotation;player.seated=true;
        transform.position=rack+new Vector3(0,.22f,2.1f);
        transform.rotation=Quaternion.Euler(-16,180,0);player.SyncView();
        flying=true;velocity=Vector3.up*3;spool=3;sideways=0;
        if(!thread){
            thread=new GameObject("Kite line").AddComponent<LineRenderer>();
            thread.positionCount=13;thread.widthMultiplier=.014f;
            thread.sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            thread.sharedMaterial.color=new Color(.93f,.87f,.7f);
        }
        thread.enabled=true;
    }
    internal void Fly(float dt,float rudder,float reel,bool exit){
        if(exit){
            paper.SetPositionAndRotation(rack,rackAttitude);thread.enabled=false;
            transform.SetPositionAndRotation(previous,facing);player.seated=flying=false;player.SyncView();return;
        }
        spool=Mathf.Clamp(spool+dt*reel*5.8f,2.4f,30);
        sideways=Mathf.MoveTowards(sideways,rudder,dt*1.9f);
        float air=Shader.GetGlobalVector("_GardenClimate").y;
        var bearing=Shader.GetGlobalVector("_OrchardAir");var down=new Vector3(bearing.x,0,bearing.y);if(down.sqrMagnitude<.25f)down=Vector3.back;down.Normalize();var side=Vector3.Cross(Vector3.up,down);float gust=.98f+.14f*Mathf.Sin(Time.time*2.7f);
        Vector3 anchor=transform.position-transform.right*.26f-Vector3.up*.32f+Vector3.back*.45f;
        Vector3 delta=paper.position-anchor;
        var relative=(down*(4.3f+air*4.4f)*gust-velocity);var force=side*(6.3f*sideways+.5f*Mathf.Sin(Time.time)) +down*(3.9f+air*3.2f)+Vector3.up*(-5.3f+.34f*relative.sqrMagnitude/(1f+.033f*relative.sqrMagnitude)+3f*air-1.05f*sideways*sideways);
        load=Mathf.Max(0,(delta.magnitude-spool)*42+Vector3.Dot(velocity,delta.normalized)*5);
        velocity+=dt*(force-load*delta.normalized-velocity*1.19f);
        var step=velocity*dt;if(step.sqrMagnitude>.000001f&&Physics.SphereCast(paper.position,.16f,step.normalized,out var obstacle,step.magnitude,1<<9,QueryTriggerInteraction.Ignore)){paper.position=obstacle.point+obstacle.normal*.17f;velocity=Vector3.ProjectOnPlane(velocity,obstacle.normal)*.48f;}else paper.position+=step;
        paper.rotation=Quaternion.LookRotation(down)*Quaternion.Euler(-21+velocity.y*2,12*sideways,-29*sideways+Vector3.Dot(velocity,side)*2);
        for(int j=0;j<=12;j++){
            float f=j/12f;
            thread.SetPosition(j,Vector3.Lerp(anchor,paper.position,f)-Vector3.up*(.74f*f*(1-f)/(1+.2f*load)));
        }
    }
    Home3DTea tea;HomeDomesticUse domestic;Home3DPhotoMode photo;HomeLaundryUse laundry;
    internal string EstateDomesticActivate(Home3DInteractable target)=>domestic?domestic.Activate(target):"设备尚未准备好";
    internal string EstateLaundryActivate(Home3DInteractable item)=>laundry?laundry.Activate(item):"洗衣设施尚未准备好";
    bool flying;
    void Start(){
        env=GetComponent<Home3DEnvironmentController>();harvest=GetComponent<Home3DHarvest>();actors=gameObject.AddComponent<Home3DParticipation>();gameObject.AddComponent<Home3DSteps>();
        foreach(var a in FindObjectsByType<Home3DInteractable>())if(a.action==K.Friend)friend=a;
        var lakeService=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="Home3DEstate"?HomePavilionTeaParts.Capture():null;tea=gameObject.AddComponent<Home3DTea>();tea.Setup();
        circle=new Texture2D(96,96);
        for(int x=0;x<96;x++)for(int y=0;y<96;y++){
            float r=Vector2.Distance(new Vector2(x,y),Vector2.one*47.5f);
            circle.SetPixel(x,y,r>47?Color.clear:r>44?new Color(1,.83f,.58f):new Color(.2f,.13f,.16f,.91f));
        }
        circle.Apply();
        player=GetComponent<Home3DFirstPersonController>();
        domestic=GetComponent<HomeDomesticUse>();photo=GetComponent<Home3DPhotoMode>();laundry=GetComponent<HomeLaundryUse>();
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="Home3DEstate"){living=gameObject.AddComponent<HomeLivingRoom>();living.Setup();camp=gameObject.AddComponent<HomeCampFuel>();camp.Setup(this,living);skiff=gameObject.AddComponent<HomeSkiff>();skiff.Setup(living);grill=gameObject.AddComponent<HomeCookRack>();living.storage.grill=grill;grill.Setup(living,camp);tent=gameObject.AddComponent<HomeCampCanvas>();living.storage.tent=tent;tent.Setup(living);winter=gameObject.AddComponent<HomeSnowYard>();winter.Setup(living);florist=gameObject.AddComponent<HomeFlorist>();florist.Setup(living,this);naturalist=gameObject.AddComponent<HomeNaturalist>();naturalist.Setup(living,this,florist);rabbits=gameObject.AddComponent<HomeRabbitGarden>();rabbits.Setup(living,this);kitchen=gameObject.AddComponent<HomeKitchenUse>();living.storage.kitchen=kitchen;kitchen.Setup(living,this);hammock=gameObject.AddComponent<HomeWoodHammock>();hammock.Setup(living,this);seedhouse=gameObject.AddComponent<HomeSeedhouse>();seedhouse.Setup(living,this);loft=gameObject.AddComponent<HomeOrchardLoft>();loft.Setup(living,this);spring=gameObject.AddComponent<HomeSpringRill>();spring.Setup(living,this);wheelhouse=gameObject.AddComponent<HomeClayWorkshop>();wheelhouse.Setup(living,this);picnic=gameObject.AddComponent<HomePetalPicnic>();picnic.Setup(living,this);windmill=gameObject.AddComponent<HomeMillCraft>();windmill.Setup(living);nocturne=gameObject.AddComponent<HomeSummerNight>();nocturne.Setup(spring,GetComponent<Home3DEnvironmentController>());pavilion=gameObject.AddComponent<HomeTeaPavilion>();pavilion.Setup(living,lakeService);orchard=gameObject.AddComponent<HomeOrchardProduce>();orchard.Setup(living);living.storage.DrawItems();}
        font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},24);
    }
    float amplitude,frequency;Vector3 swingRest;internal bool SwingSteady=>living&&living.Get("swing.steady-horizon",1)>.5f;internal bool SetSwingSteady(bool next)=>living&&living.Put("swing.steady-horizon",next?1:0);internal float SwingTravel=>swing;internal void SwingStep(float dt,float push,bool brake){if(!seat||seat.action!=K.Swing)return;dt=Mathf.Clamp(dt,0,.04f);omega+=dt*(-4.22f*Mathf.Sin(swing)+Mathf.Clamp(push,-1,1)*.86f-omega*(brake?5:.17f));swing=Mathf.Clamp(swing+omega*dt,-.47f,.47f);if(Mathf.Abs(swing)>=.47f)omega*=.25f;seat.pivot.localRotation=Quaternion.Euler(swing*Mathf.Rad2Deg,0,0);var pos=seat.transform.position+Vector3.up*.91f;transform.position=SwingSteady?Vector3.Lerp(swingRest,pos,.21f):pos;}
    internal void Stand(){actors.Release(seat,0,transform);if(seat.action==K.Swing)seat.pivot.localRotation=Quaternion.identity;player.seated=false;transform.SetPositionAndRotation(previous,facing);player.SyncView();GetComponent<Camera>().fieldOfView=oldFov;}
    internal void Sit(Home3DInteractable target){
        if(!actors.Reserve(target,0,transform)){Say("这里已经有人了");return;}
        swing=0;omega=.19f;if(target.action==K.Swing)swingRest=target.transform.position+Vector3.up*.91f;
        Vector3 point=target.transform.position;
        oldFov=GetComponent<Camera>().fieldOfView;
        sat=Time.time;seat=target;
        previous=transform.position;facing=transform.rotation;player.seated=true;
        transform.position=point+Vector3.up*.62f;
        if(seat.action==K.Scope){transform.position=point+Vector3.up*.5f+Vector3.right*.57f;transform.rotation=Quaternion.Euler(-6,-90,0);GetComponent<Camera>().fieldOfView=23;}
        else if(seat.action==K.Chair){transform.position=point+Vector3.up*.69f;transform.rotation=seat.transform.rotation*Quaternion.Euler(11,0,0);}
        else if(seat.action==K.Seat)transform.LookAt(fire.transform.position+Vector3.up*.38f);
        else {
            transform.position=point+Vector3.up*(seat.action==K.Bed?.44f:seat.action==K.Sofa?.675f:.91f)+(seat.action==K.Bed?Vector3.forward*.54f:Vector3.zero);
            transform.rotation=Quaternion.Euler(seat.action==K.Bed?-33:seat.action==K.Pavilion?36:9,seat.action==K.Sofa?-90:seat.action==K.Pavilion?seat.transform.eulerAngles.y:180,0);
        }
        player.SyncView();
    }
    readonly Vector4[] nearbyLanterns=new Vector4[6];
    readonly Vector4[] nearbyLanternColors40=new Vector4[6];
    readonly float[] lampCost=new float[6];
    void PlantLighting(){
        for(int j=0;j<6;j++){nearbyLanterns[j]=Vector4.zero;nearbyLanternColors40[j]=Vector4.zero;lampCost[j]=260;}
        if(lit)foreach(var l in garden){
            if(!l||!l.isActiveAndEnabled)continue;
            var p=l.transform.position;
            float d=(p-transform.position).sqrMagnitude;
            if(d>=lampCost[5])continue;
            int k=5;
            while(k>0&&lampCost[k-1]>d){
                nearbyLanterns[k]=nearbyLanterns[k-1];nearbyLanternColors40[k]=nearbyLanternColors40[k-1];lampCost[k]=lampCost[k-1];k--;
            }
            lampCost[k]=d;
            nearbyLanterns[k]=new Vector4(p.x,p.y,p.z,Mathf.Min(l.intensity,5)*.25f);
            Color c=QualitySettings.activeColorSpace==ColorSpace.Linear?l.color.linear:l.color;nearbyLanternColors40[k]=new Vector4(c.r,c.g,c.b,1);
        }
        Shader.SetGlobalVectorArray("_BorderLamps",nearbyLanterns);
        Shader.SetGlobalVectorArray("_BorderLampColors40",nearbyLanternColors40);
    }
    public bool PreferencesSafe38=>player&&!player.menu&&!player.seated&&!flying&&!(photo&&photo.Active)&&!(domestic&&domestic.DeskActive)&&!(hammock&&hammock.Resting)&&!(naturalist&&(naturalist.Reading||naturalist.Held>=0))&&!(winter&&winter.Riding)&&!(tent&&tent.Resting)&&!(skiff&&skiff.Active)&&!(living&&living.field&&living.field.angling&&living.field.angling.Active)&&!(living&&living.sessions&&living.sessions.Active)&&!(pavilion&&pavilion.Tea&&pavilion.Tea.Active)&&!(tea&&tea.Active)&&!(kitchen&&kitchen.Cutting);
    void LateUpdate(){
        PlantLighting();if(HomePreferences38.MenuOpen)return;
        target=null;if(hammock&&hammock.Resting){hammock.Frame();return;}if(naturalist&&(naturalist.Reading||naturalist.Held>=0)){naturalist.Frame();return;}if(winter&&winter.Riding){winter.Frame();return;}if(tent&&tent.Resting){tent.Frame();return;}if(skiff&&skiff.Active){skiff.Frame();return;}
        if(living&&living.field&&living.field.angling&&living.field.angling.Active){living.field.angling.Frame();return;}
        if(living&&living.sessions&&living.sessions.Active){living.sessions.Frame(Mathf.Min(Time.deltaTime,.05f));return;}
        if(pavilion&&pavilion.Tea&&pavilion.Tea.Active){pavilion.Tea.InputFrame();return;}if(tea&&tea.Active){tea.InputFrame();return;}
        if(domestic&&domestic.DeskActive||photo&&photo.Active)return;
        if(follow&&!player.menu)EstateFollowStep(Time.deltaTime);
        friend.transform.rotation=Quaternion.Euler(0,transform.eulerAngles.y,0);
        if(player.menu){if(kitchen&&kitchen.Ready)kitchen.Interrupt();harvest.Cancel();
            if(Keyboard.current?.escapeKey.wasPressedThisFrame==true)player.menu=false;
            return;
        }
        if(Cursor.lockState!=CursorLockMode.Locked||!Application.isFocused){if(kitchen&&kitchen.Ready)kitchen.Interrupt();if(winter)winter.CancelRoll();harvest.Cancel();if(flying)Fly(0,0,0,true);return;}
        bool press=Keyboard.current?.eKey.wasPressedThisFrame==true ||
            (Mouse.current?.leftButton.wasPressedThisFrame==true && !player.justLocked);
        if(flying){var keys=Keyboard.current;Fly(Mathf.Min(Time.deltaTime,.04f),keys.dKey.ReadValue()-keys.aKey.ReadValue(),keys.wKey.ReadValue()-keys.sKey.ReadValue(),press);return;}
        if(player.seated){
            if(loft&&loft.Ready&&seat==loft.Seat&&Keyboard.current?.qKey.wasPressedThisFrame==true){living.sessions.Open(loft.Book);return;}if(seat.action==K.Sofa&&tea.Ready&&Keyboard.current?.qKey.wasPressedThisFrame==true){tea.Open();return;}
            if(seat.action==K.Sofa&&domestic&&Keyboard.current?.vKey.wasPressedThisFrame==true){Say(domestic.CycleTV());return;}
            if(seat.action==K.Swing){
                if(Keyboard.current?.cKey.wasPressedThisFrame==true)SetSwingSteady(!SwingSteady);SwingStep(Time.deltaTime,Keyboard.current.wKey.ReadValue()-Keyboard.current.sKey.ReadValue(),Keyboard.current.spaceKey.isPressed);
            }
            if(seat.action==K.Pavilion&&Keyboard.current?.spaceKey.wasPressedThisFrame==true)Feed(transform.position+transform.forward*2);
            if(press)Stand();
            return;
        }
        if(!Physics.Raycast(transform.position,transform.forward,out var hit,4.4f,(1<<9)|(1<<10)|(1<<8),QueryTriggerInteraction.Collide)){harvest.Cancel();if(living&&living.field)living.field.ReleaseIfWorking();return;}
        target=hit.collider.GetComponent<Home3DInteractable>();
        bool take=Keyboard.current?.rKey.isPressed==true;
        bool held=Keyboard.current?.eKey.isPressed==true||Mouse.current?.leftButton.isPressed==true||take;
        if(living&&living.field&&(!held||!seedhouse||!seedhouse.Owns(target)))living.field.EndExternal();if(!held)latch=false;if(target&&hammock&&target==hammock.Seat){if(press)hammock.Lie();return;}if(kitchen&&kitchen.Ready&&kitchen.Cutting&&Keyboard.current?.escapeKey.wasPressedThisFrame==true){kitchen.Interrupt();return;}if(target&&kitchen&&kitchen.Ready&&kitchen.Cloth.Carry&&(target.action is K.Field or K.Stock or K.Storage or K.Creel or K.Row or K.Fuel or K.Grill or K.SnowPlay or K.Kite or K.Cook or K.Wash or K.Botany or K.Nature or K.Animal or K.Fish or K.Pick)){if(press||take)Say("先把麻布放回厨房");return;}
        if(target&&target.action==K.Animal&&rabbits&&rabbits.Ready){if(press||Keyboard.current?.rKey.wasPressedThisFrame==true)Say(rabbits.Use(target,Keyboard.current?.rKey.wasPressedThisFrame==true));return;}
        if(target&&rabbits&&rabbits.Occupied&&(target.action is K.Field or K.Stock or K.Storage or K.Creel or K.Row or K.Fuel or K.Grill or K.SnowPlay or K.Kite or K.Cook or K.Wash or K.Botany or K.Nature or K.Kitchen)){if(press)Say("先放好草料或水碗");return;}
        if(target&&target.action==K.Nature&&naturalist&&naturalist.Ready){if(press||Keyboard.current?.rKey.wasPressedThisFrame==true)Say(naturalist.Observe(target,Keyboard.current?.rKey.wasPressedThisFrame==true));return;}
        if(target&&target.action==K.Botany&&florist&&florist.Ready){if(press)Say(florist.Use(target));return;}
        if(target&&florist&&florist.Carry&&(target.action is K.Field or K.Stock or K.Storage or K.Creel or K.Row or K.Fuel or K.Grill or K.SnowPlay or K.Kite or K.Cook or K.Wash or K.Kitchen)){if(press)Say("先把花束放好");return;}if(target&&target.action==K.Kitchen&&kitchen&&kitchen.Ready){var reply=kitchen.Operate(target,press,Keyboard.current?.rKey.wasPressedThisFrame==true,held&&!take);if(!string.IsNullOrEmpty(reply))Say(reply);return;}
        if(wheelhouse&&wheelhouse.Ready){if(!held||target!=wheelhouse.Wheel)wheelhouse.Release();if(target&&wheelhouse.Own(target)){var note=wheelhouse.Use(target,press,Keyboard.current?.rKey.wasPressedThisFrame==true,held&&!take,Time.deltaTime);if(!string.IsNullOrEmpty(note))Say(note);return;}if(wheelhouse.Held>=0&&target&&target.action!=K.Door&&target.action!=K.Window&&(!seedhouse||target!=seedhouse.Door)){if(press||take)Say("先将花器搁稳");return;}}if(picnic&&picnic.Ready){if(!held||!target||!picnic.Own(target))picnic.Release();if(target&&picnic.Own(target)){var note=picnic.Use(target,press,Keyboard.current?.rKey.wasPressedThisFrame==true,held&&!take,Time.deltaTime);if(!string.IsNullOrEmpty(note))Say(note);return;}}if(pavilion&&pavilion.Ready){if(pavilion.Held>=0&&Keyboard.current?.escapeKey.wasPressedThisFrame==true){pavilion.Cancel();return;}if(target==pavilion.Snack){if(press||Keyboard.current?.rKey.wasPressedThisFrame==true)Say(pavilion.Use(Keyboard.current?.rKey.wasPressedThisFrame==true));return;}if(pavilion.Held>=0&&target&&target.action!=K.Door&&target.action!=K.Window){if(press)Say("先把手里的梨酥放回碟中");return;}}if(orchard&&orchard.Ready){if(!held||!target||!orchard.Own(target))orchard.Release();if(orchard.Carry&&Keyboard.current?.escapeKey.wasPressedThisFrame==true){orchard.Cancel();return;}if(target&&orchard.Own(target)){var note=orchard.Use(target,press,Keyboard.current?.rKey.wasPressedThisFrame==true,held&&!take,Time.deltaTime);if(!string.IsNullOrEmpty(note))Say(note);return;}if(orchard.Carry&&target&&target.action!=K.Door&&target.action!=K.Window){if(press)Say("先把原果篮放稳");return;}}if(target&&windmill&&windmill.Ready&&(target==windmill.Brake||target==windmill.Guide)){if(press)Say(windmill.Use(target));return;}if(target&&spring&&spring.Ready&&target==spring.Pool){if(press)Say(spring.Observe());return;}if(target&&seedhouse&&seedhouse.Owns(target)){var note=seedhouse.Grow.Use(target,press,Keyboard.current?.rKey.wasPressedThisFrame==true,held&&!take,Time.deltaTime);if(!string.IsNullOrEmpty(note))Say(note);return;}if(target&&target.action==K.SnowPlay&&winter&&winter.Ready){if(press||Keyboard.current?.rKey.wasPressedThisFrame==true)Say(winter.Use(target,Keyboard.current?.rKey.wasPressedThisFrame==true));return;}
        if(target&&target.action==K.Grill&&grill&&grill.Ready){if(press||Keyboard.current?.rKey.wasPressedThisFrame==true)Say(grill.Use(target,Keyboard.current?.rKey.wasPressedThisFrame==true));return;}
        if(living&&living.storage&&target&&(target.action==K.Storage||target.action==K.Stock)){if(press||Keyboard.current?.rKey.wasPressedThisFrame==true)Say(living.storage.Use(target,Keyboard.current?.rKey.wasPressedThisFrame==true));return;}
        if(living&&living.storage&&target&&target.action==K.Creel&&press){Say(living.storage.FromBasket("pond.creel"));return;}
        if(living&&living.storage&&target&&target.action==K.Field&&target.name=="收获提篮"&&Keyboard.current?.rKey.wasPressedThisFrame==true){Say(living.storage.FromBasket("garden.trug"));return;}
        if(living&&living.field&&target&&target.action==K.Field){living.field.Operate(target,press,held,Time.deltaTime);if(press&&target.name=="收获提篮")Say(living.field.Status);return;}
        if(living&&living.field&&(!target||target.action!=K.Field))living.field.ReleaseIfWorking();
        if(living&&living.field&&target&&target.action==K.Fish&&Keyboard.current?.gKey.wasPressedThisFrame==true){if(!living.field.angling.Open())Say("先把水壶放回架上，再拿鱼竿");return;}
        if(target&&target.action==K.Pick){
            if(target.name=="Fruit bowl"&&Keyboard.current?.cKey.wasPressedThisFrame==true){harvest.Cancel();Say(harvest.Eat()?"尝了一颗红莓":"碗里没有红莓");return;}
            if(Vector3.Distance(transform.position,target.transform.position)>2.35f){harvest.Cancel();target=null;return;}
            var result=harvest.Tick(target,held&&!latch&&!player.justLocked,take,Time.deltaTime);
            if(result!=null){Say(result);latch=true;Chime();}
            return;
        }
        harvest.Cancel();
        if(target&&target.action==K.Cook&&Keyboard.current?.rKey.wasPressedThisFrame==true){Say(harvest.CancelKitchen());return;}
        if(living&&target&&target.action==K.Fixture&&Mouse.current!=null&&Mathf.Abs(Mouse.current.scroll.ReadValue().y)>.1f){Say(living.Toggle(target,Mouse.current.scroll.ReadValue().y));return;}
        if(!target||!press)return;
        Vector3 point=target.transform.position;
        switch(target.action){
            case K.Window: case K.Fixture: case K.Door:
                if(living)Say(living.Toggle(target,0,target.action==K.Fixture&&Keyboard.current?.shiftKey.isPressed==true));else if(target.action==K.Door)target.open=!target.open;break;
            case K.Lantern:env.Launch();break;
            case K.Room: case K.Curtain:
                if(living)Say(living.Toggle(target));else if(target.action==K.Room)env.Room(!env.room);else foreach(var v in FindObjectsByType<Home3DVoile>())v.closed=!v.closed;
                break;
            case K.Kite:
                LaunchKite(target.pivot);break;
            case K.Book: if(living)living.sessions.Open(target);break;
            case K.Scope: if(living)living.sessions.Open(target);else Sit(target);break;
            case K.Television: case K.Sound: case K.Desk: case K.Cook: Say(EstateDomesticActivate(target));break;
            case K.Wash:if(laundry)Say(EstateLaundryActivate(target));else StartCoroutine(Wash(point));break;
            case K.Chime:StartCoroutine(Wobble(target.pivot));Chime();break;
            case K.Swing: case K.Pavilion: case K.Sofa: case K.Bed:
            case K.Chair: case K.Seat:
                Sit(target);
                break;
            case K.Camp:if(tent&&tent.Ready)Say(tent.Use(target));break;
            case K.Row:if(skiff&&!skiff.Board())Say("先放下手里的东西");break;
            case K.Fuel:if(camp&&camp.Ready)Say(camp.StackUse());break;
            case K.Fire: if(camp&&camp.Ready)Say(camp.AddOrIgnite());else Say(ToggleHearth()?"火又旺起来了":"篝火熄灭了");break;
            case K.Lights:
                Lights(!lit);
                Say(lit?"灯亮了":"庭院灯已熄灭");break;
            case K.Tea:
                if(pavilion&&pavilion.Tea&&pavilion.Tea.Owns(target)){if(hit.distance>2.2f)Say("靠近湖亭茶桌再拿壶");else pavilion.Tea.Open();}else if(!tea.Owns(target))Say("茶壶和茶杯在客厅沙发前");
                else if(hit.distance>2.2f)Say("靠近茶几再拿取");
                else tea.Open();
                break;
            case K.Cat: Say(Pick("呼噜呼噜…","小石猫晒得暖乎乎的","耳朵尖上落了一片叶子"));StartCoroutine(Wobble(target.pivot));StartCoroutine(Spray(point+Vector3.up*.72f,true,false));break;
            case K.Water: Say(Pick("愿明天也有花开","水珠顺着叶脉滚了下来","叶子下面躲着一只小瓢虫"));StartCoroutine(Spray(point+Vector3.up*.55f,false,false));break;
            case K.Fish:
                Feed(hit.point);break;
            case K.Friend:Pet();player.menu=true;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;break;
        }
    }
    internal bool ToggleHearth(){
        if(camp&&camp.Ready){camp.AddOrIgnite();return camp.State.burning;}return PhysicalHearth(!fire.GetComponentInChildren<Light>().enabled);}
    internal bool PhysicalHearth(bool on){var flame=fire.GetComponentInChildren<Light>();flame.enabled=on;
        foreach(var fx in fire.GetComponentsInChildren<ParticleSystem>()){
            if(flame.enabled)fx.Play();else fx.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        foreach(var coal in fire.GetComponentsInChildren<MeshRenderer>())
            if(coal.sharedMaterial&&coal.sharedMaterial.name=="Ember")coal.enabled=flame.enabled;
        return flame.enabled;
    }
    internal void Feed(Vector3 p){
        Shader.SetGlobalVector("_Feed",new Vector4(p.x,p.z,Time.time,1));
        Say(Pick("小鱼来吃饭啦","那条花背的游得最快","鱼尾扫开了一圈水纹"));
    }
    void Chime(){
        var clip=AudioClip.Create("Glass",44100,1,22050,false);
        var data=new float[44100];
        for(int i=0;i<data.Length;i++){
            float t=i/22050f;
            for(int j=0;j<4;j++){
                float u=t-.094f*j;
                if(u>0)data[i]+=.11f*Mathf.Sin(u*(4060+j*1020))*Mathf.Exp(-4*u);
            }
        }
        clip.SetData(data,0);var chime=gameObject.AddComponent<AudioSource>();chime.clip=clip;chime.pitch=Random.Range(.81f,1.26f);chime.Play();Destroy(chime,3);Destroy(clip,3);
    }
    IEnumerator Wash(Vector3 point){
        Say("洗衣机转起来啦");
        for(int i=0;i<5;i++)yield return Spray(point,false,true);
        Say("洗好了，去晒晒太阳吧");Chime();
    }
    void Pet(){
        Say(Random.value<.5f?"再摸一下，就一下～":"嘿嘿，等你好久啦！");
        StartCoroutine(Wobble(friend.pivot));StartCoroutine(Spray(friend.transform.position+Vector3.up*.6f,true,false));
    }
    void Wheel(){
        var center=GetComponent<Camera>().WorldToScreenPoint(friend.transform.position);
        float x=Mathf.Clamp(center.x+180,145,Screen.width-145),y=Mathf.Clamp(Screen.height-center.y,145,Screen.height-145);
        string[] names={"对话","摸摸",follow?"等我":"跟过来","天气","放灯"};
        var style=new GUIStyle(GUI.skin.label){font=font,fontSize=17,alignment=TextAnchor.MiddleCenter};
        for(int i=0;i<5;i++){
            float a=i*1.256637f;
            var r=new Rect(x+Mathf.Sin(a)*93-37,y-Mathf.Cos(a)*93-37,74,74);
            bool hover=Vector2.Distance(r.center,Event.current.mousePosition)<37;
            GUI.color=hover?new Color(1,.77f,.53f):Color.white;GUI.DrawTexture(r,circle);GUI.color=Color.white;
            GUI.Label(r,names[i],style);
            if(!hover||Event.current.type!=EventType.MouseDown||Event.current.button!=0)continue;
            Event.current.Use();player.menu=false;Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
            if(i==0){Say("欢迎回家，今天有什么想告诉我的？");StartCoroutine(GetComponent<Home3DBreezeBridge>().Open(toast));}
            if(i==1)Pet();
            if(i==2){follow=!follow;estateFollower.Reset();Say(follow?"我们一起走～":"我就在这里等你");}
            if(i==3)env.Cycle();
            if(i==4)env.Launch();
        }
    }
    void Say(string s){toast=s;until=Time.time+2.3f;}
    IEnumerator Wobble(Transform cat){
        for(float t=0;t<1;t+=Time.deltaTime){
            cat.localRotation=Quaternion.Euler(0,0,5*Mathf.Sin(t*15)*(1-t));
            yield return null;
        }
        cat.localRotation=Quaternion.identity;
    }
    IEnumerator Spray(Vector3 p,bool hearts,bool steam){
        for(int i=0;i<12;i++){
            var g=new GameObject("Wish");
            g.transform.position=p+Random.insideUnitSphere*.16f;
            var label=g.AddComponent<TextMesh>();
            label.text=hearts?"♥":"●";label.font=font;label.fontSize=48;
            label.GetComponent<Renderer>().sharedMaterial=font.material;
            label.characterSize=hearts?.022f:.009f;
            label.color=hearts?new Color(1,.32f,.44f):steam?Color.white:Color.cyan;
            StartCoroutine(Float(g,hearts||steam));
            yield return new WaitForSeconds(.05f);
        }
    }
    IEnumerator Float(GameObject g,bool rise){
        Vector3 v=Random.insideUnitSphere*.48f+Vector3.up*.75f;
        for(float t=0;t<.85f;t+=Time.deltaTime){
            if(!rise)v.y-=3*Time.deltaTime;
            g.transform.position+=v*Time.deltaTime;g.transform.rotation=transform.rotation;
            g.transform.localScale=Vector3.one*(1-t);
            yield return null;
        }
        Destroy(g);
    }
    void OnGUI(){
        if(!player||HomePreferences38.MenuOpen)return;
        if(hammock&&hammock.Resting){hammock.Panel(font);return;}if(living&&living.field&&living.field.angling&&living.field.angling.Active){living.field.angling.Panel(font);return;}
        if(living&&living.sessions&&living.sessions.Active){living.sessions.Panel(font);return;}
        if(pavilion&&pavilion.Tea&&pavilion.Tea.Active){pavilion.Tea.Panel(font);return;}if(tea&&tea.Active){tea.Panel(font);return;}
        if(domestic&&domestic.DeskActive){domestic.Panel(font);return;}
        if(photo&&photo.Active){photo.Panel(font);return;}
        GUI.Box(new Rect(18,18,362,34),"");
        GUI.Label(new Rect(28,20,348,30),"风车谷   ·   "+env.Status+"   [T]",new GUIStyle(GUI.skin.label){font=font,fontSize=16});
        if(Time.timeSinceLevelLoad<16||Keyboard.current?.tabKey.isPressed==true)GUI.Label(new Rect(18,59,546,32),"东 · 莓园     西 · 望远镜     南 · 放风筝     北 · 风车     [Tab]",new GUIStyle(GUI.skin.box){font=font,fontSize=17});
        if(player.menu)Wheel();
        else if(Cursor.lockState!=CursorLockMode.Locked)return;
        float x=Screen.width*.5f,y=Screen.height*.5f;
        GUI.DrawTexture(new Rect(x-2,y-2,4,4),Texture2D.whiteTexture);
        string s=winter&&winter.Riding?"W 蹬地 · A/D 调向 · S 刹车 · E 起身":tent&&tent.Resting?"起身，走出帐篷":flying?$"结束  A/D 转向   W/S 收放线   {spool:F1} m · 拉力 {load:F0} N":player.seated?(seat.action==K.Pavilion?"起身    [空格] 喂鱼":seat.action==K.Swing?("起身   W/S 摆动   空格 刹车   C "+(SwingSteady?"平稳视角":"随座视角")):seat.action==K.Scope?"离开望远镜     鼠标环视":"起身     鼠标环视"):target?(target.Obstructed?"给这扇门窗让一点位置":target.open?(target.action==K.Window?"合上窗扇":"关上门"):target.prompt):"";
        if(player.seated&&loft&&loft.Ready&&seat==loft.Seat)s="起身   Q 翻树梢手札   鼠标环顾果园";if(player.seated&&seat.action==K.Sofa&&tea.Ready)s="起身    Q 泡茶    V 电视    鼠标环视";
        if(living&&living.field&&target&&target.action==K.Field)s=living.field.Label(target)+(target.name=="收获提篮"?"　R 拿出一份收获":"");
        if(target&&target.action==K.Grill&&grill&&grill.Item!=null)s=target.prompt+"  ·  "+grill.Status;
        if(skiff&&skiff.Active)s=skiff.Status;
        if(camp&&camp.Ready&&target&&target.action==K.Fire)s=camp.State.carried?"添这一段柴":camp.State.burning?"熄灭篝火":"点燃火塘";
        if(living&&living.storage&&target&&target.action==K.Storage)s=living.storage.CurrentLabel(target);
        if(living&&target&&target.action==K.Fish)s="投食    G 拿起手竿";
        if(target&&target.action==K.Pick)s=harvest.Label(target)+"  "+Mathf.RoundToInt(harvest.Progress*100)+"%";
        if(target&&target.action==K.Cook)s=new[]{"清洗两颗红莓 · 准备果酱","开始小火熬煮    R 退料","查看熬煮进度","盛出莓果酱"}[harvest.KitchenStage];
        if(Time.time<until)s=toast;
        else if(s!=""&&(!target||target.action!=K.Pick))s="[E]  "+s;
        if(s=="")return;
        var style=new GUIStyle(GUI.skin.label){font=font,fontSize=22,alignment=TextAnchor.MiddleCenter};
        var rect=new Rect(x-232,Screen.height*.83f,464,48);
        GUI.color=new Color(.14f,.08f,.04f,.73f);GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color=new Color(1,.91f,.74f);GUI.Label(rect,s,style);GUI.color=Color.white;
    }
}
