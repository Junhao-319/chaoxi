using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
public sealed class Home3DVisibility:MonoBehaviour {
    [System.Serializable] public struct Cell {
        public MeshFilter filter;
        public MeshRenderer renderer;
        public Mesh high,low;
    }
    public Cell[] cells=System.Array.Empty<Cell>();
    struct Item {
        public MeshRenderer renderer;
        public Vector3 center;
        public int levels; public float furnitureRange;
        public bool canopy,stone,small;
        public ShadowCastingMode original;
    }
    readonly List<Item> items=new();
    Vector3 last;Home3DRoute route33;readonly bool profile33Requested=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--profile33")>=0;
    void Start(){
        route33=GetComponent<Home3DRoute>();
        // Only affect visual children of known interior sets. No navigation or collision layers change.
        foreach(var label in new[]{"Coffee table","Nightstand","living room","Floor lamp","bedroom","laundry",
            "Dining set","counters","study","bedroom wardrobe","writing nook","bathroom","media","Writing desk",
            "kitchen","Sofa","hearth room","breakfast","kitchen and laundry","base cabinets 0","base cabinets 1",
            "base cabinets 2","base cabinets 3"}){
            var room=GameObject.Find("Cottage • "+label);
            if(!room)continue;
            foreach(var renderer in room.GetComponentsInChildren<MeshRenderer>())
                if(renderer.gameObject.layer==0&&!renderer.GetComponent<Collider>())renderer.gameObject.layer=13;
        }
        foreach(var set in new[]{"Studio • crafted furnishings","Studio • tailored rooms","Estate • fitted joinery"})
            if(GameObject.Find(set) is GameObject roomRoot)
                foreach(var r in roomRoot.GetComponentsInChildren<MeshRenderer>())
                    if(r.gameObject.layer==0&&!r.GetComponent<Collider>())r.gameObject.layer=13;
        foreach(var f in FindObjectsByType<MeshFilter>()){
            var m=f.sharedMesh;
            if(!m||!f.TryGetComponent<MeshRenderer>(out var r)||!r.sharedMaterial)continue;
            string name=r.sharedMaterial.name;
            bool tree=name.StartsWith("IslandTree")||name=="Orchard canopy"||name.StartsWith("Fir");
            bool stone=name=="Boulder"||f.transform.parent&&f.transform.parent.name=="Beach stone";
            bool small=name=="Fern"||name=="Shrub";
            bool indoor=r.gameObject.layer==13&&r.bounds.size.sqrMagnitude<26;if(!indoor&&!tree&&!stone&&!small&&m.lodCount<2)continue;
            items.Add(new Item{renderer=r,furnitureRange=indoor?Mathf.Clamp(10+r.bounds.size.magnitude*4,12,25):0,center=r.bounds.center,levels=m.lodCount,canopy=tree,stone=stone,small=small,original=r.shadowCastingMode});
        }
        Debug.Log("PHASE1_MANAGED "+items.Count);
        Refresh();
    }
    void Update(){
        if((last-transform.position).sqrMagnitude>.64f)Refresh();
    }
    static float MinOverviewDistance(Vector3 p,Vector3 q)=>Mathf.Min(9,Vector2.Distance(new Vector2(p.x,p.z),new Vector2(q.x,q.z))*.54f+4);
    void Refresh(){
        if(profile33Requested&&!route33)route33=GetComponent<Home3DRoute>();
        long begin33=route33&&route33.ProfileEnabled33?System.Diagnostics.Stopwatch.GetTimestamp():0;
        last=transform.position;
        foreach(var c in cells){
            float d=c.high.bounds.SqrDistance(last);
            var mesh=d<42?c.high:c.low;
            if(c.filter.sharedMesh!=mesh)c.filter.sharedMesh=mesh;
            var shadow=d<64?ShadowCastingMode.On:ShadowCastingMode.Off;
            if(c.renderer.shadowCastingMode!=shadow)c.renderer.shadowCastingMode=shadow;
            if(c.renderer.forceRenderingOff!=(d>2500))c.renderer.forceRenderingOff=d>2500;
        }
        foreach(var item in items){
            var r=item.renderer;
            float d=Vector3.Distance(last,item.center);if(last.y>24&&item.furnitureRange>0)d=MinOverviewDistance(last,item.center);
            int lod=item.canopy?(d<11?0:d<18?2:d<28?4:d<48?5:6):(d<1.6f?0:d<4?3:d<8?5:d<16?7:8);

            // Compute the final state once. Keep the original distance thresholds and
            // consult the renderer so that overview and weather changes remain visible.
            bool hidden=item.furnitureRange>0&&d>item.furnitureRange;
            bool off=hidden||(item.small&&d>30)||(item.stone&&d>48);
            if(r.forceRenderingOff!=off)r.forceRenderingOff=off;
            if(hidden)continue;
            if(item.furnitureRange>0)lod=d<3.4f?0:d<5.4f?2:d<9?4:6;
            if(item.levels>1){
                short level=(short)Mathf.Min(item.levels-1,lod);
                if(r.forceMeshLod!=level)r.forceMeshLod=level;
            }
            var shadow=d>(item.canopy?19:9)?ShadowCastingMode.Off:item.original;
            if(r.shadowCastingMode!=shadow)r.shadowCastingMode=shadow;
        }
        if(begin33!=0)route33.MarkVisibility33(System.Diagnostics.Stopwatch.GetTimestamp()-begin33);
    }
}




