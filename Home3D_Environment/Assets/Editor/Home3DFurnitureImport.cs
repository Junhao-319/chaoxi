using UnityEditor;
using UnityEngine;
public static partial class Home3DShowcaseBuilder {
    // Visual-only overrides. Keep the original room, floor, trigger anchors and seat controllers.
    static void FurnitureOverrides(){
        void Fit(string node,string file,Vector3 anchor,Vector3 span){
            string path="Assets/Home3D/Furniture/"+file+".prefab";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!prefab)return;
            var parent=GameObject.Find("Cottage • "+node).transform;
            var old=parent.GetComponentsInChildren<MeshRenderer>();
            var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
            var m=model.transform;
            m.localPosition=Vector3.zero;
            bool first=true;Bounds box=new Bounds();
            foreach(var r in model.GetComponentsInChildren<Renderer>()){
                if(!r.enabled)continue;
                var b=r.localBounds;
                for(int i=0;i<8;i++){
                    var corner=b.center+Vector3.Scale(b.extents,V((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    var point=parent.InverseTransformPoint(r.transform.TransformPoint(corner));
                    if(first){first=false;box=new Bounds(point,Vector3.zero);}else box.Encapsulate(point);
                }
            }
            if(first||box.size.x<=0||box.size.y<=0||box.size.z<=0){
                Object.DestroyImmediate(model);Debug.LogWarning("Empty furniture "+path);return;
            }
            float scale=Mathf.Min(span.x/box.size.x,span.y/box.size.y,span.z/box.size.z);
            m.localScale*=scale;
            m.localPosition=anchor-scale*V(box.center.x,box.min.y,box.center.z);
            foreach(var c in model.GetComponentsInChildren<Collider>())c.enabled=false;
            foreach(var r in old)r.enabled=false;
            Debug.Log("FURNITURE_OVERRIDE "+file);
        }
        Fit("Sofa","Sofa",Vector3.zero,V(2.74f,1.29f,1.03f));
        Fit("bedroom","Bed",Q(-4.83f,0,7.08f),V(1.95f,1.38f,2.35f));
        Fit("Dining set","DiningSet",Q(3.99f,0,6.69f),V(1.06f,1.01f,2.21f));
    }
}
