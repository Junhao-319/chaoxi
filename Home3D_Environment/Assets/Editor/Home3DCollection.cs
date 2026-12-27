using UnityEditor;
using UnityEngine;
using System.Linq;
using System.Collections.Generic;
using System.IO;
public static partial class Home3DShowcaseBuilder{
 static void Collections(){
    const string label="Studio • collected furniture";
    var prior=GameObject.Find(label);
    if(prior)Object.DestroyImmediate(prior);
    var parent=new GameObject(label).transform;
    var objects=new List<BoxCollider>();
    var used=new HashSet<string>();int count=0;
    float Place(string id,float x,float z,float yaw,float width,float y=FloorLevel,bool solid=true,bool seat=false){
        if(!File.Exists(Studio+id+"/LICENSE.md"))throw new IOException("Unverified model "+id);
        var anchor=new GameObject("Collection • "+id).transform;anchor.SetParent(parent,false);
        var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Studio+id+"/model.fbx"),anchor);
        var pieces=model.GetComponentsInChildren<Renderer>();
        var b=pieces[0].bounds;
        foreach(var part in pieces){
            b.Encapsulate(part.bounds);
            part.gameObject.layer=13;
            part.sharedMaterials=part.sharedMaterials.Select(slot=>{
                var m=FinishPart(id,slot.name);
                if(slot.name.EndsWith("_leaves")){
                    m.SetFloat("_Cull",0);m.SetFloat("_Smoothness",.42f);EditorUtility.SetDirty(m);
                }
                return m;
            }).ToArray();
        }
        float scale=width/b.size.x;var size=b.size*scale;
        if(size.y>3.06f||size.z>2.15f)throw new IOException(id+" exceeds envelope "+size);
        model.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
        anchor.localScale=Vector3.one*scale;
        anchor.SetPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(0,yaw,0));
        if(id=="painted_wooden_cabinet_02"||id=="wooden_display_shelves_01"){
            var areas=new Dictionary<int,float>();
            foreach(var filter in model.GetComponentsInChildren<MeshFilter>()){
                var m=filter.sharedMesh;
                if(!m)continue;
                var verts=m.vertices;var tris=m.triangles;
                for(int i=0;i<verts.Length;i++)verts[i]=filter.transform.TransformPoint(verts[i])-anchor.position;
                for(int i=0;i<tris.Length;i+=3){
                    var a=verts[tris[i]];var cross=Vector3.Cross(verts[tris[i+1]]-a,verts[tris[i+2]]-a);
                    if(cross.y<.96f*cross.magnitude||a.y<size.y*.28f||a.y>size.y-.21f)continue;
                    int key=Mathf.RoundToInt(a.y*100);
                    areas.TryGetValue(key,out var area);areas[key]=area+cross.y*.5f;
                }
            }
            float last=0;int row=0;
            foreach(var level in areas.OrderBy(t=>t.Key)){
                float up=level.Key*.01f;
                if(up-last<.24f||level.Value<width*.067f)continue;
                last=up;
                var dir=anchor.right*(row%2==0?1:-1);
                bool cubby=id=="wooden_display_shelves_01";var p=anchor.position+dir*width*(cubby?.32f:.169f);
                var alt=anchor.position-dir*width*(cubby?.32f:.228f);
                if(!cubby&&row%2==0)Place("book_encyclopedia_set_01",p.x,p.z,yaw,.514f,y+up,false);
                else Place("wicker_basket_02",p.x,p.z,yaw,.185f,y+up,false);
                Place(row%2==0?"brass_vase_03":"ceramic_vase_03",alt.x,alt.z,yaw,.070f,y+up,false);
                row++;
            }
            Debug.Log("SHELVES "+id+" rows="+row);
        }
        if(solid){
            var hit=new GameObject("Body • "+id){layer=9};
            hit.transform.SetParent(anchor,false);
            var box=hit.AddComponent<BoxCollider>();
            float eyeBase=seat?.47f:size.y*.5f;
            hit.transform.localPosition=Vector3.up*eyeBase/scale;
            box.center=Vector3.up*(size.y*.5f-eyeBase)/scale;
            box.size=Vector3.Scale(b.size,new Vector3(.92f,1,.92f));
            if(seat){var a=hit.AddComponent<Home3DInteractable>();a.action=Home3DInteractable.Kind.Chair;a.prompt="坐下休息";}
            objects.Add(box);
        }
        count++;used.Add(id);return y+size.y;
    }
    void Green(float x,float z,float width,float y=FloorLevel,bool tall=true){
        Place(tall?"potted_plant_01":"potted_plant_02",x,z,(x*71+z*37)%360,width,y,y==FloorLevel);
    }
    void Cabinet(float x,float z,float yaw,float w){
        float top=Place("painted_wooden_cabinet",x,z,yaw,w);
        var right=Quaternion.Euler(0,yaw,0)*Vector3.right*w*.27f;
        Place("antique_ceramic_vase_01",x+right.x,z+right.z,32,.194f,top,false);
        Green(x-right.x,z-right.z,.32f,top,false);
    }
    void Tea(float x,float z,float width=.83f){
        float top=Place("coffee_table_round_01",x,z,13,width);
        Place("brass_vase_03",x-.145f,z+.043f,13,.109f,top,false);
        Place("wicker_basket_02",x+.101f,z-.052f,24,.23f,top,false);
    }
    void Rocker(float x,float z,float yaw)=>Place("Rockingchair_01",x,z,yaw,.79f,FloorLevel,true,true);
    void Tall(float x,float z,float yaw,float w=.94f)=>Place("painted_wooden_cabinet_02",x,z,yaw,w);
    void Foot(float x,float z,float yaw)=>Place("folding_wooden_stool",x,z,yaw,.535f,FloorLevel,true,true);
    // Reception: seating is grouped around the main rug, the entrance remains free.
    Rocker(-6.25f,14.47f,153);
    float h=Place("side_table_tall_01",-5.21f,14.56f,12,.401f);
    Place("vintage_oil_lamp",-5.21f,14.56f,20,.158f,h,false);
    Green(-3.94f,13.84f,.72f);
    Green(-11.93f,15.86f,.83f);
    Place("chinese_cabinet",-8.31f,16.69f,180,1.18f);
    Cabinet(-5.98f,16.64f,180,1.76f);
    Green(-4.48f,16.57f,.67f);
    Tall(2.82f,11.47f,-90,.975f);
    Place("painted_wooden_sofa",.64f,16.37f,180,2.35f,FloorLevel,true,true);
    Tea(.06f,15.27f,.96f);
    Green(2.43f,16.21f,.74f);
    Cabinet(1.22f,6.92f,0,1.52f);
    Green(-7.21f,8.02f,.60f);
    Green(-12.57f,7.52f,.76f);
    h=Place("side_table_tall_01",-9.39f,8.64f,7,.395f);
    Place("ceramic_vase_03",-9.39f,8.64f,64,.119f,h,false);
    Place("painted_wooden_stool",-7.18f,10.88f,24,.365f);
    Place("modern_arm_chair_01",-9.36f,12.86f,-116,.92f,FloorLevel,true,true);
    h=Place("side_table_01",-9.51f,13.72f,5,.515f);
    Place("ceramic_vase_01",-9.51f,13.72f,31,.18f,h,false);
    Place("modern_arm_chair_01",-9.36f,10.21f,-63,.92f,FloorLevel,true,true);
    Tea(-10.64f,11.5f,.84f);
    Place("painted_wooden_bench",9.34f,12.25f,0,1.54f,FloorLevel,true,true);
    Place("wicker_basket_01",10.52f,12.29f,12,.44f);
    Place("painted_wooden_bench",-17.71f,6.95f,0,1.61f,FloorLevel,true,true);
    Green(-16.37f,7.01f,.55f);
    // Bedroom sitting area, linen storage and the writing nook.
    Place("chinese_cabinet",-21.31f,26.93f,90,1.12f);
    Cabinet(-21.22f,20.44f,90,1.33f);
    Place("painted_wooden_sofa",-16.36f,18.39f,0,1.91f,FloorLevel,true,true);
    Tea(-15.66f,19.72f,1.04f);
    Green(-14.18f,19.6f,.69f);
    Rocker(-14.20f,25.47f,220);
    Green(-12.59f,27.28f,.65f);
    Place("wooden_display_shelves_01",-8.42f,24.62f,-90,1.41f);
    Foot(-16.20f,23.37f,9);
    Place("wicker_basket_02",-19.81f,25.38f,37,.57f);
    // Library: two-sided study zone and a bookcase return.
    Place("chinese_cabinet",-7.21f,21.82f,90,1.175f);
    Green(-6.74f,23.38f,.72f);
    Cabinet(-5.27f,18.21f,0,1.57f);
    Place("wooden_display_shelves_01",2.86f,19.87f,-90,1.19f);
    Green(1.32f,27.43f,.805f);
    h=Place("side_table_tall_01",.19f,23.56f,-23,.392f);
    Place("ceramic_vase_03",.19f,23.56f,11,.103f,h,false);
    Foot(-2.62f,25.33f,-13);
    // Galley: prep seating, pantry and a dining hutch.
    Tall(4.27f,21.92f,90,1.02f);
    Cabinet(4.26f,24.26f,90,1.55f);
    Place("bar_chair_round_01",7.54f,20.15f,90,.414f);
    Place("bar_chair_round_01",7.54f,21.07f,90,.414f);
    Green(11.08f,26.95f,.72f);
    Place("chinese_cabinet",10.4f,18.06f,0,1.116f);
    Place("painted_wooden_bench",6.39f,27.63f,180,1.64f,FloorLevel,true,true);
    Place("wicker_basket_02",5.13f,27.25f,21,.49f);
    // Bath and wash room.
    Tall(-14.31f,8.22f,-90,.879f);
    Green(-15.22f,7.21f,.69f);
    Cabinet(-14.29f,13.77f,-90,1.58f);
    Place("painted_wooden_stool",-19.72f,14.95f,27,.415f);
    Place("wicker_basket_02",-19.76f,13.92f,105,.46f);
    Green(-21.09f,16.17f,.79f);
    Place("wooden_display_shelves_01",8.79f,16.61f,180,1.232f);
    Place("wicker_basket_02",8.39f,15.84f,47,.462f);
    Green(10.99f,15.65f,.55f,FloorLevel,false);
    Foot(5.94f,15.38f,-17);
    Green(-14.31f,12.521f,.284f,3.454f,false);
    Place("wicker_basket_02",-14.316f,11.869f,-82,.322f,3.454f,false);
    Place("antique_ceramic_vase_01",11.02f,20.665f,28,.167f,3.479f,false);
    Place("brass_pot_01",10.96f,21.176f,-48,.317f,3.479f,false);
    Place("wicker_basket_02",8.638f,13.957f,-18,.412f,3.513f,false);
    Place("wicker_basket_01",8.64f,14.311f,-15,.412f,2.796f,false);
    Green(9.437f,26.615f,.58f);
    // Outdoor reading corner.
    Rocker(5.64f,7.39f,38);
    h=Place("side_table_tall_01",6.44f,7.16f,22,.403f);
    Green(6.44f,7.16f,.315f,h,false);
    Green(10.96f,10.39f,.73f);
    Physics.SyncTransforms();
    foreach(var box in objects){
        var b=box.bounds;
        foreach(var hit in Physics.OverlapBox(b.center,Vector3.Scale(box.size,box.transform.lossyScale)*.475f,box.transform.rotation,1<<9,QueryTriggerInteraction.Ignore))
            if(hit!=box)Debug.Log("FURNITURE_OVERLAP "+box.name+" "+b.center+" vs "+hit.name+" "+hit.bounds.center);
    }
    Debug.Log($"COLLECTED {count} pieces {used.Count} models {objects.Count} solids");
 }
}





