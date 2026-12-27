using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;

public static partial class Home3DShowcaseBuilder {
    static void ClearancePass(){
        var tea=GameObject.Find("Tea and embers");
        Vector3 move=new Vector3(-.47f,0,-1.68f);
        bool Table(Vector3 p)=>p.x< -8.65f&&p.x> -11.35f&&p.y<3.65f&&p.z>=-1.24f&&p.z<=1.24f;
        foreach(var f in tea.GetComponentsInChildren<MeshFilter>()){
            if(f.sharedMesh.name.StartsWith("Clearway "))continue;
            var v=f.sharedMesh.vertices;
            int count=0;
            for(int i=0;i<v.Length;i++){
                var p=f.transform.TransformPoint(v[i]);
                if(!Table(p))continue;
                v[i]=f.transform.InverseTransformPoint(p+move);
                count++;
            }
            if(count==0)continue;
            var m=Object.Instantiate(f.sharedMesh);
            m.vertices=v;m.RecalculateBounds();
            f.sharedMesh=StoreNatural(m,"Clearway Tea "+f.name);
            Debug.Log($"P0_TEA {f.name} {count}");
        }
        foreach(var l in tea.GetComponentsInChildren<Light>())
            if(Table(l.transform.position))l.transform.position+=move;
        foreach(var plant in Object.FindObjectsByType<LODGroup>()){
            var t=plant.transform;
            var p=t.position;
            if(!plant.name.StartsWith("Flower border "))continue;
            if(p.x>=-12&&p.x<=-8.38f&&p.z>=-3.3f&&p.z<=-1.85f)p.z-=1.43f;
            else if(p.x< -12||p.x> -10.85f||p.z< -5.85f||p.z> -3.3f)continue;
            // Stay clear of the entire swing arc as well as its two A-frames.
            if(p.x< -10.85f)p.x=-14.9f;
            p.y=Terrain.activeTerrain.SampleHeight(p);
            t.position=p;
            Debug.Log($"P0_BORDER {plant.name} {p}");
        }
        var all=Object.FindObjectsByType<BoxCollider>();
        foreach(var b in all){
            var p=b.transform.position;
            if((b.transform.root.gameObject==tea||b.name=="喝一口热茶")&&Mathf.Abs(p.x+10)<.01f&&Table(p)){
                b.transform.position+=move;
                if(b.name=="Solid"&&Mathf.Abs(p.z)>.8f){
                    b.size=new Vector3(2.16f,.556f,.56f);
                    b.center=new Vector3(0,-.31f,0);
                }
            }
            // The expanded house covers the old northern strip. Use the open southern bank.
            if(b.name=="池塘喂鱼"&&Vector3.Distance(b.bounds.center,new Vector3(6,1.83f,7.6f))<.05f){
                b.transform.position=new Vector3(6,1.83f,-6.45f);
                b.size=new Vector3(1.95f,.05f,.36f);
            }
            // The rigid planter ends at the rim. Foliage above it can be picked through.
            if(b.name=="Solid"){
                var owner=b.transform.root.name;
                if(owner=="East berry garden"&&Mathf.Abs(b.size.x-1.98f)<.01f){
                    b.size=new Vector3(1.98f,.475f,.87f);
                    b.center=Vector3.down*.2725f;
                }
                if(owner=="Rose garden"&&(Mathf.Abs(b.size.x-3.16f)<.01f||Mathf.Abs(b.size.x-4.05f)<.01f)){
                    bool wide=b.size.x>4;
                    b.size=new Vector3(b.size.x,wide?.48f:.525f,b.size.z);
                    b.center=Vector3.down*(wide?.43f:.3525f);
                }
                if(owner=="Tea and embers"&&Mathf.Abs(p.x+10.47f)<.02f&&Mathf.Abs(p.z+1.68f)<.02f){
                    b.size=new Vector3(2.56f,.91f,1.04f);
                    b.center=Vector3.down*.219f;
                }
            }
            if(b.name=="坐下赏鱼")b.size=new Vector3(1.14f,.64f,.418f);
            if(b.name=="摸摸小石猫")b.size=new Vector3(.75f,1.27f,.88f);
            if(b.name=="坐在窗旁")b.size=new Vector3(.84f,1.03f,.90f);
            if(b.name=="躺下休息"){
                var body=all.FirstOrDefault(c=>c.transform.parent==b.transform.parent&&c.name=="Solid"&&Vector3.Distance(c.bounds.center,b.bounds.center)<.1f);
                if(body){
                    b.size=Vector3.Max(b.size,body.size);
                    Object.DestroyImmediate(body);
                }
            }
        }
        // Each seat board in the original timber batch is a 24-vertex box.
        var pavilion=GameObject.Find("Pond pavilion");
        var seats=pavilion.GetComponentsInChildren<BoxCollider>().Where(c=>c.name=="坐下赏鱼").ToArray();
        foreach(var f in pavilion.GetComponentsInChildren<MeshFilter>()){
            if(f.sharedMesh.name.StartsWith("Clearway "))continue;
            var v=f.sharedMesh.vertices;
            int boards=0;
            foreach(var b in seats){
                var ids=new List<int>();
                for(int i=0;i<v.Length;i++){
                    var p=b.transform.InverseTransformPoint(f.transform.TransformPoint(v[i]));
                    if(Mathf.Abs(Mathf.Abs(p.x)-.715f)<.002f&&Mathf.Abs(Mathf.Abs(p.y)-.055f)<.002f&&Mathf.Abs(Mathf.Abs(p.z)-.215f)<.002f)ids.Add(i);
                }
                if(ids.Count!=24)continue;
                foreach(int i in ids){
                    var p=b.transform.InverseTransformPoint(f.transform.TransformPoint(v[i]));
                    p.x=Mathf.Sign(p.x)*.582f;
                    v[i]=f.transform.InverseTransformPoint(b.transform.TransformPoint(p));
                }
                boards++;
            }
            if(boards==0)continue;
            var mesh=Object.Instantiate(f.sharedMesh);
            mesh.vertices=v;mesh.RecalculateBounds();
            f.sharedMesh=StoreNatural(mesh,"Clearway Pavilion "+f.name);
            Debug.Log($"P0_BOARDS {boards}");
        }
    }
    static void CheckReach(){
        var swing=GameObject.Find("Swing").transform;
        var box=swing.GetComponentInChildren<BoxCollider>();
        var bushes=Object.FindObjectsByType<LODGroup>().Where(g=>g.name.StartsWith("Flower border ")).ToArray();
        int contacts=0;
        for(int i=-12;i<=12;i++){
            var q=Quaternion.Euler(i*.47f*UnityEngine.Mathf.Rad2Deg/12,0,0);
            var center=swing.position+q*(box.bounds.center-swing.position);
            foreach(var bush in bushes){
                var r=bush.GetLODs()[0].renderers[0];
                if(r.bounds.Intersects(new Bounds(center,new Vector3(2.2f,1.36f,1.29f))))contacts++;
            }
        }
        Debug.Log($"P0_SWING samples=25 shrubBoundsContacts={contacts}");
        var lines=new List<string>();
        foreach(var a in Object.FindObjectsByType<Home3DInteractable>()){
            if(!a.TryGetComponent<Collider>(out var c)||!c.enabled)continue;
            var p=c.bounds.center;
            int hits=0;
            var e=c.bounds.extents;
            var targets=new List<Vector3>{p};
            if(e.x>1||e.z>1){
                foreach(float x in new[]{-.9f,-.5f,0,.5f,.9f})
                    foreach(float z in new[]{-.82f,0,.82f})
                        targets.Add(p+new Vector3(e.x*x,0,e.z*z));
            }
            foreach(var aim in targets){
            for(int i=0;i<16;i++){
                var d=Quaternion.Euler(0,i*22.5f,0)*Vector3.forward;
                for(float r=.9f;r<4;r+=.45f){
                    var eye=aim+d*r;
                    float y=Terrain.activeTerrain.SampleHeight(eye);
                    if(Physics.Raycast(new Vector3(eye.x,4.4f,eye.z),Vector3.down,out var floor,5,1<<8))y=Mathf.Max(y,floor.point.y);
                    if(y<1.78f)continue;
                    eye.y=y+1.63f;
                    if(Physics.CheckCapsule(eye-Vector3.up*1.22f,eye-Vector3.up*.08f,.215f,1<<9,QueryTriggerInteraction.Ignore))continue;
                    if(Physics.Raycast(eye,aim-eye,out var h,4.4f,7<<8,QueryTriggerInteraction.Collide)&&h.collider==c){hits++;break;}
                }
            }
            if(hits>0)break;
            }
            lines.Add($"{hits:D2} {a.name} {p:F2}");
        }
        lines.Sort();System.IO.File.WriteAllLines("P0-reach.txt",lines);
        Debug.Log($"P0_REACH targets={lines.Count} unconfirmed={lines.Count(s=>s.StartsWith("00 "))}");
    }
}





