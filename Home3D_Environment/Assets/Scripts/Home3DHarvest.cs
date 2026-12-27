using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine.InputSystem;

// Fruit identity is the bed, stem and harvest generation. The same object moves between owners.
public sealed class Home3DHarvest:MonoBehaviour {
    [Serializable] public class Fruit {
        public string id;
        public int generation;
        public string owner="vine";
        public long picked;
    }
    [Serializable] class Ledger {
        public int version=1;public int kitchenStage,meals;public long simmerUntil;
        public List<Fruit> entries=new();
    }
    readonly Dictionary<string,Home3DInteractable> scene=new();
    Ledger ledger=new();
    string path;
    Home3DInteractable focus;
    Camera cam;
    float progress;
    public event Action<string,string> Transferred;
    public float Progress=>progress;
    public int Count(string owner)=>ledger.entries.Count(x=>x.owner==owner);
    bool audit,readOnly;
    public bool Eat()=>Move(ledger.entries.LastOrDefault(e=>e.owner=="bowl"),"eaten");
    public string Label(Home3DInteractable a){
        if(readOnly)return "存档版本或内容异常，已保护";
        if(a.name=="Fruit bowl")return $"E 入碗 {Count("bowl")}/8    R 取回   C 吃";
        return $"按住 E 摘下这串红莓   随身篮 {Count("bag")}/12";
    }
    void Start(){
        cam=GetComponent<Camera>();var args=System.Environment.GetCommandLineArgs();audit=args.Any(x=>x=="--home3d-self-check"||x=="--walk-audit"||x=="--estate-audit"||x=="--estate-follow-audit"||x=="--domestic-audit"||x=="--laundry-audit");
        string review=HomeDomesticUse.AuditDirectory();path=review!=null?Path.Combine(review,"harvest-state.json"):Path.Combine(Application.persistentDataPath,audit?"studio-check-"+Guid.NewGuid().ToString("N")+".json":"valley-harvest-v1.json");
        foreach(var a in FindObjectsByType<Home3DInteractable>())if(a.action==Home3DInteractable.Kind.Pick)scene.Add(a.name,a);
        Restore();
    }
    void Restore(){
        try{
            ledger=File.Exists(path)?JsonUtility.FromJson<Ledger>(File.ReadAllText(path)):new Ledger();
            if(ledger==null||ledger.version!=1||ledger.entries.Any(e=>!scene.ContainsKey(e.id)||e.id=="Fruit bowl"||!(e.owner=="vine"||e.owner=="bag"||e.owner=="bowl"||e.owner=="eaten"||e.owner=="kitchen"))||ledger.entries.Select(e=>e.id).Distinct().Count()!=ledger.entries.Count)throw new InvalidDataException();
            if(ledger.kitchenStage<0||ledger.kitchenStage>3||ledger.meals<0||ledger.meals>100000||ledger.entries.Count(e=>e.owner=="kitchen")!=(ledger.kitchenStage==0?0:2)||ledger.kitchenStage==2&&ledger.simmerUntil<=0)throw new InvalidDataException("Kitchen quantities or recipe state invalid");
            foreach(var id in scene.Keys.OrderBy(x=>x))if(id!="Fruit bowl"&&!ledger.entries.Any(e=>e.id==id))ledger.entries.Add(new Fruit{id=id});
            Draw();
        }catch(Exception error){Debug.LogWarning("Harvest protected: "+error);readOnly=true;}
    }
    float checkDue;
    void Update(){
        if(readOnly||audit||Time.time<checkDue)return;
        checkDue=Time.time+10;
        var climate=GetComponent<Home3DEnvironmentController>();
        if(climate.Warmth<4||climate.SnowDepth>.01f)return;
        foreach(var e in ledger.entries){
            if(e.owner!="eaten"||DateTime.UtcNow.Ticks-e.picked<TimeSpan.TicksPerHour*4)continue;
            e.generation++;if(!Move(e,"vine"))e.generation--;
        }
    }
    void Draw(){
        int i=0;
        foreach(var e in ledger.entries){
            var a=scene[e.id];var mesh=a.pivot;
            a.GetComponent<Collider>().enabled=e.owner=="vine";
            mesh.gameObject.SetActive(e.owner=="vine"||e.owner=="bowl");
            if(e.owner=="vine"){mesh.position=a.transform.position;mesh.localScale=Vector3.one;}
            if(e.owner=="bowl"){
                float angle=2.4f*i,r=.037f*Mathf.Sqrt(i);
                mesh.position=scene["Fruit bowl"].transform.position+new Vector3(Mathf.Cos(angle)*r,.009f*i-.077f,Mathf.Sin(angle)*r);
                mesh.localScale=Vector3.one*.61f;i++;
            }
        }
    }
    bool Move(Fruit e,string owner){
        if(e==null||readOnly||e.owner==owner||owner=="bag"&&Count(owner)>=12||owner=="bowl"&&Count(owner)>=8)return false;
        string before=e.owner;long stamp=e.picked;
        e.owner=owner;
        if(before=="vine")e.picked=DateTime.UtcNow.Ticks;
        if(!CommitLedger()){e.owner=before;e.picked=stamp;return false;}
        Draw();Transferred?.Invoke(e.id,owner);return true;
    }
    bool CommitLedger(){
        if(readOnly)return false;
        try{string tmp=path+".new";File.WriteAllText(tmp,JsonUtility.ToJson(ledger));if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);return true;}
        catch(Exception ex){Debug.LogWarning(ex);return false;}
    }
    public int KitchenStage=>ledger?.kitchenStage??0;
    public int PreparedMeals=>ledger?.meals??0;
    bool CommitRecipe(string prior){if(CommitLedger()){Draw();return true;}ledger=JsonUtility.FromJson<Ledger>(prior);return false;}
    public string CookAction()=>CookAt(DateTime.UtcNow.Ticks);
    internal string CookAt(long now){
        if(readOnly)return "莓果或厨房存档版本异常，原文件已保护";
        string prior=JsonUtility.ToJson(ledger);
        if(ledger.kitchenStage==0){
            var fruit=ledger.entries.Where(e=>e.owner=="bowl").Take(2).ToArray();if(fruit.Length!=2)return "果碗里至少放两颗红莓，再来清洗准备";
            foreach(var e in fruit)e.owner="kitchen";ledger.kitchenStage=1;ledger.simmerUntil=0;
            return CommitRecipe(prior)?"已清洗两颗红莓，准备好再按 E 小火熬煮":"保存失败，食材仍在果碗里";
        }
        if(ledger.kitchenStage==1){ledger.kitchenStage=2;ledger.simmerUntil=now+TimeSpan.TicksPerSecond*8;return CommitRecipe(prior)?"红莓开始小火熬煮，等等香气":"保存失败，食材还在准备台";}
        if(ledger.kitchenStage==2){
            if(now<ledger.simmerUntil)return $"还在慢熬，约 {Math.Ceiling((ledger.simmerUntil-now)/(double)TimeSpan.TicksPerSecond)} 秒";
            ledger.kitchenStage=3;return CommitRecipe(prior)?"莓果酱已经煮好，可以盛出":"保存失败，仍在保温";
        }
        foreach(var e in ledger.entries.Where(e=>e.owner=="kitchen"))e.owner="eaten";ledger.kitchenStage=0;ledger.simmerUntil=0;ledger.meals++;
        return CommitRecipe(prior)?$"盛出一份莓果酱，累计 {ledger.meals} 份":"保存失败，莓果酱仍在锅里";
    }
    public void TickKitchen(){if(!readOnly&&ledger.kitchenStage==2&&DateTime.UtcNow.Ticks>=ledger.simmerUntil)CookAt(DateTime.UtcNow.Ticks);}
    public string CancelKitchen(){
        if(readOnly)return "厨房存档已保护";if(ledger.kitchenStage!=1)return "只有未加热的食材可以放回果碗";if(Count("bowl")>6)return "果碗空位不够，食材保留在准备台";
        string prior=JsonUtility.ToJson(ledger);foreach(var e in ledger.entries.Where(e=>e.owner=="kitchen"))e.owner="bowl";ledger.kitchenStage=0;ledger.simmerUntil=0;
        return CommitRecipe(prior)?"两颗红莓原样放回果碗":"保存失败，食材仍在准备台";
    }
    internal bool VerifyKitchen(){
        if(!audit||readOnly)return false;var bowl=scene["Fruit bowl"];
        bool Gather(int qty){for(int i=0;i<qty;i++){var fruit=ledger.entries.FirstOrDefault(e=>e.owner=="vine");if(fruit==null)return false;Tick(scene[fruit.id],true,false,.8f);Tick(bowl,true,false,.8f);}return Count("bowl")>=qty;}
        if(!Gather(2))return false;int before=Count("eaten"),meals=ledger.meals;long t=DateTime.UtcNow.Ticks;
        CookAt(t);Restore();if(KitchenStage!=1||Count("kitchen")!=2)return false;
        CookAt(t+TimeSpan.TicksPerSecond);Restore();if(KitchenStage!=2||Count("kitchen")!=2)return false;
        CookAt(t+TimeSpan.TicksPerSecond*4);if(KitchenStage!=2)return false;
        CookAt(t+TimeSpan.TicksPerSecond*10);Restore();if(KitchenStage!=3)return false;
        CookAt(t+TimeSpan.TicksPerSecond*11);Restore();if(KitchenStage!=0||Count("kitchen")!=0||Count("eaten")!=before+2||PreparedMeals!=meals+1)return false;
        if(!Gather(2))return false;int berries=Count("bowl");CookAt(t);CancelKitchen();Restore();return KitchenStage==0&&Count("bowl")==berries&&Count("kitchen")==0;
    }
    public void Cancel(){
        if(focus&&focus.name!="Fruit bowl")focus.pivot.position=focus.transform.position;
        progress=0;focus=null;
    }
    public string Tick(Home3DInteractable a,bool held,bool take,float dt){
        if(!held||a!=focus)Cancel();
        if(!held||readOnly)return null;
        focus=a;
        progress=Mathf.Clamp01(progress+dt/.72f);
        if(a.name!="Fruit bowl")a.pivot.position=a.transform.position+(-transform.forward*.12f+Vector3.up*.064f)*progress;
        if(progress<1)return null;
        Cancel();
        if(a.name=="Fruit bowl"){
            var fruit=ledger.entries.LastOrDefault(e=>e.owner==(take?"bowl":"bag"));
            if(fruit==null)return take?"果碗空了":"先去东边果园采些红莓";
            return Move(fruit,take?"bag":"bowl")?(take?"收回篮子":"放入果碗"):"容器已满或写入失败";
        }
        var e=ledger.entries.Find(f=>f.id==a.name);
        return e.owner=="vine"&&Move(e,"bag")?"已放进随身篮":"随身篮已满或写入失败";
    }
    public bool Verify(){
        if(!audit||readOnly||scene.Count<3)return false;
        var a=scene[ledger.entries[0].id];var p=a.transform.position;
        Tick(a,true,false,.32f);Cancel();
        if(progress!=0||a.pivot.position!=p||Count("bag")!=0)return false;
        Tick(a,true,false,.8f);Restore();
        if(Count("bag")!=1||a.pivot.gameObject.activeSelf)return false;
        var bowl=scene["Fruit bowl"];
        Tick(bowl,true,false,.8f);Restore();
        if(Count("bag")!=0||Count("bowl")!=1||!a.pivot.gameObject.activeSelf)return false;
        Tick(bowl,true,true,.8f);Tick(bowl,true,true,.8f);Restore();
        if(Count("bag")!=1||Count("bowl")!=0)return false;
        Tick(bowl,true,false,.8f);if(!Eat()||Eat())return false;Restore();return Count("eaten")==1&&Count("bowl")==0;
    }
}
