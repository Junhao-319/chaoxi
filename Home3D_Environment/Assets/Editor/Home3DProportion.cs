using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Mathf;
public static partial class Home3DShowcaseBuilder {
    const float FloorLevel=2.5886f, HeaderLift=.565f;
    static float Taller(float y)=>y+HeaderLift*Clamp01((y-3.46f)/1.48f);
    static void RaiseRooms(){
        var home=GameObject.Find("Cedar cottage").transform;
        if(home.Find("Reframed openings"))return;
        var marker=new GameObject("Reframed openings").transform;
        marker.SetParent(home,false);
        int serial=0;
        void Lift(MeshFilter f,bool weather=false){
            if(!f.sharedMesh||!f.sharedMesh.isReadable)return;
            var t=f.transform;
            var points=f.sharedMesh.vertices;
            bool changed=false;
            for(int i=0;i<points.Length;i++){
                Vector3 p=t.TransformPoint(points[i]);
                if(p.y<=3.46f||weather&&(p.x< -23.7f||p.x>13.7f||p.z< -1.5f||p.z>31.4f||p.y<4.85f))continue;
                p.y=Taller(p.y);
                points[i]=t.InverseTransformPoint(p);changed=true;
            }
            if(!changed)return;
            var mesh=Object.Instantiate(f.sharedMesh);
            mesh.vertices=points;mesh.RecalculateBounds();
            if(mesh.uv.Length==points.Length)mesh.RecalculateTangents();
            f.sharedMesh=StoreNatural(mesh,"Vault "+(serial++).ToString("D2"));
        }
        var door=home.GetComponentsInChildren<Home3DInteractable>().First(a=>a.action==Home3DInteractable.Kind.Door);
        foreach(var f in home.GetComponentsInChildren<MeshFilter>())
            if(!f.transform.IsChildOf(door.pivot))Lift(f);
        foreach(var c in home.GetComponentsInChildren<BoxCollider>()){
            if(c.gameObject.layer!=9||c.gameObject==door.gameObject)continue;
            var b=c.bounds;
            if(b.max.y<=3.46f)continue;
            float lo=Taller(b.min.y),hi=Taller(b.max.y);
            var center=b.center;center.y=(lo+hi)*.5f;
            c.center=c.transform.InverseTransformPoint(center);
            var size=c.size;size.y=(hi-lo)/Abs(c.transform.lossyScale.y);c.size=size;
        }
        foreach(var f in Object.FindObjectsByType<MeshFilter>()){
            if(f.name=="Weather film"||f.name=="Rain sheen")Lift(f,true);
        }
        foreach(var t in Object.FindObjectsByType<Home3DVoile>()){
            t.transform.position+=Vector3.up*HeaderLift;
            var scale=t.transform.localScale;scale.y*=1.275f;t.transform.localScale=scale;
        }
        foreach(var t in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()){
            if(t.name=="Window trim")t.transform.position+=Vector3.up*HeaderLift;
            if(t.name=="Overhead fixtures"){
                foreach(var f in t.GetComponentsInChildren<MeshFilter>())Lift(f);
                foreach(var l in t.GetComponentsInChildren<Light>()){
                    var p=l.transform.position;p.y=Taller(p.y);l.transform.position=p;
                }
            }
        }
        // Re-size the door around its hinge rather than scaling the approach or camera.
        var hinge=door.pivot;
        hinge.localScale=new Vector3(1.56f/3.564f,3.035f/2.5704f,.37f);
        hinge.position=new Vector3(-5.78f,FloorLevel-.53f*1.08f*hinge.localScale.y,5.76f);
        var hit=door.GetComponent<BoxCollider>();hit.size=new Vector3(1.32f,2.38f,.16f);
        var cabin=GameObject.Find("Studio • crafted furnishings");
        foreach(Transform t in cabin.transform)if(t.name.Contains("modern_ceiling_lamp")||t.name=="Candlelight")t.position+=Vector3.up*HeaderLift;
        Debug.Log("REHEIGHT meshes="+serial+" door="+hit.bounds.size.ToString("F3")+" sill="+hit.bounds.min.y);
    }
    static void MeasureOpenings(){
        Physics.SyncTransforms();
        var door=GameObject.Find("Cedar cottage").GetComponentsInChildren<Home3DInteractable>().First(a=>a.action==Home3DInteractable.Kind.Door);
        var b=door.GetComponent<BoxCollider>().bounds;
        Debug.Log("ENTRY_LEAF "+b.size.ToString("F3")+" sill="+b.min.y.ToString("F3"));
        if(Abs(b.min.y-FloorLevel)>.025f)throw new System.Exception("Door sill out of range");
        var sample=new[]{new Vector2(-4.3f,13),new Vector2(7.24f,21.1f),new Vector2(-18,26),new Vector2(-4,22),new Vector2(-18,10)};
        var roofs=GameObject.Find("Cedar cottage").GetComponentsInChildren<MeshFilter>().Where(m=>m.transform.parent.name=="Lift roof").ToArray();
        foreach(var at in sample){
            float ceiling=99;
            foreach(var mf in roofs){
                var mesh=mf.sharedMesh;if(!mesh||!mesh.isReadable)continue;
                var v=mesh.vertices;var t=mesh.triangles;
                for(int k=0;k<t.Length;k+=3){
                    var a=mf.transform.TransformPoint(v[t[k]]);var d=mf.transform.TransformPoint(v[t[k+1]])-a;var e=mf.transform.TransformPoint(v[t[k+2]])-a;
                    float det=d.x*e.z-d.z*e.x;if(Abs(det)<.000001f)continue;
                    float u=((at.x-a.x)*e.z-(at.y-a.z)*e.x)/det;
                    float w=((at.y-a.z)*d.x-(at.x-a.x)*d.z)/det;
                    if(u<0||w<0||u+w>1)continue;
                    float y=a.y+u*d.y+w*e.y-FloorLevel;
                    if(y>1.96f)ceiling=Min(ceiling,y);
                }
            }
            Debug.Log("CEILING "+at+" clear="+ceiling.ToString("F3"));
        }
    }
    static void Frames(Transform root){
        var timber=Finish("white_oak_veneer","Oiled casing",new Color(1.24f,1.11f,.98f),.44f,.59f);
        var inset=Finish("american_walnut_veneer","Recessed walnut",new Color(1.52f,1.31f,1.09f),.53f,.55f);
        var brass=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/Brass.mat");
        var lists=new Dictionary<Material,List<CombineInstance>>();
        void Portal(float x,float z,float span,float clear,bool across=false,bool entry=false){
            var q=Quaternion.Euler(0,across?90:0,0);
            float height=entry?3.051f:2.904f;
            Vector3 At(float dx,float y,float dz)=>new Vector3(x,FloorLevel+y,z)+q*new Vector3(dx,y*0,dz);
            void Rail(Material mat,float dx,float y,float dz,float w,float h,float d){
                if(!lists.TryGetValue(mat,out var batch))lists[mat]=batch=new();
                batch.Add(new CombineInstance{mesh=MillPanel(new Vector3(w,h,d),.008f),transform=Matrix4x4.TRS(At(dx,y,dz),q,Vector3.one)});
            }
            float shoulder=(span-clear)*.5f;
            foreach(int s in new[]{-1,1}){
                float u=s*(clear+shoulder)*.5f;
                Rail(timber,u,height*.5f,0,shoulder+.01f,height,.439f);
                var solid=new GameObject("Jamb"){layer=9};
                solid.transform.SetParent(root,false);solid.transform.SetPositionAndRotation(At(u,height*.5f,0),q);
                solid.AddComponent<BoxCollider>().size=new Vector3(shoulder,height,.44f);
                foreach(int face in new[]{1,-1}){
                    Rail(inset,u,height*.51f,.227f*face,shoulder-.107f,height-.33f,.018f);
                    Rail(timber,u,height*.51f,.244f*face,shoulder-.153f,height-.39f,.023f);
                    Rail(inset,s*(clear*.5f+.036f),height*.5f,face*.257f,.069f,height,.079f);
                    Rail(timber,u,.135f,.249f*face,shoulder+.062f,.27f,.099f);
                    Rail(timber,u,height-.057f,.248f*face,shoulder+.09f,.115f,.097f);
                    Rail(brass,u,height-.136f,.256f*face,shoulder+.04f,.013f,.061f);
                    if(entry)for(int j=0;j<3;j++)
                        Rail(inset,u,.625f+j*.879f,.269f*face,shoulder-.29f,.747f,.037f);
                }
            }
            Rail(inset,0,height+.052f,0,span+.161f,.106f,.61f);
            Rail(timber,0,height+.133f,0,span+.252f,.067f,.675f);
            Rail(brass,0,height+.096f,0,span+.178f,.011f,.633f);
            Debug.Log($"PORTAL {x:F2} {z:F2} clear={clear:F2} x {height:F2}");
        }
        Portal(-5,5.95f,3.73f,1.61f,false,true);
        Portal(-17.798f,17.34f,2.808f,1.84f);
        Portal(-11.453f,17.34f,3.024f,2.03f);
        Portal(-1.544f,17.34f,3.105f,2.14f);
        Portal(6.772f,17.34f,3.024f,2.08f);
        Portal(6.772f,11.67f,3.024f,2.12f);
        Portal(3.505f,8.835f,3.429f,2.44f,true);
        Portal(3.505f,19.608f,2.808f,1.94f,true);
        foreach(var pair in lists){
            var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.CombineMeshes(pair.Value.ToArray());
            foreach(var c in pair.Value)Object.DestroyImmediate(c.mesh);
            NaturalMesh(root,mesh,pair.Key,"Moulded portals "+pair.Key.name);
        }
    }
}

