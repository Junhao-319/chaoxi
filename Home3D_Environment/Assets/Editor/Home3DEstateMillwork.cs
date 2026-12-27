using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

public static partial class Home3DShowcaseBuilder {
    // Sample the six faces of a box projected onto a filleted core.
    // Keep dimensions in metres for consistent grain across separate rails.
    static Mesh MillPanel(Vector3 size,float radius){
        var half=size*.5f;
        float r=Mathf.Min(radius,.96f*Mathf.Min(half.x,half.y,half.z));
        var core=half-Vector3.one*r;
        var pos=new List<Vector3>();var normals=new List<Vector3>();
        var uv=new List<Vector2>();var tris=new List<int>();
        float Edge(int i,float extent)=>i<4?-extent+r*i/3f:extent-r*(7-i)/3f;
        for(int a=0;a<3;a++)foreach(int side in new[]{1,-1}){
            int u=(a+1)%3,v=(a+2)%3;
            for(int j=0;j<8;j++)for(int i=0;i<8;i++){
                Vector3 p=Vector3.zero;
                p[a]=side*half[a];p[u]=side*Edge(i,half[u]);p[v]=Edge(j,half[v]);
                var center=Vector3.Max(-core,Vector3.Min(core,p));
                var n=(p-center).normalized;
                pos.Add(p=center+n*r);normals.Add(n);
                uv.Add(half[u]>half[v]?new Vector2(p[u],p[v]):new Vector2(p[v],-p[u]));
                int k=pos.Count-1;
                if(i*j>0)tris.AddRange(new[]{k-9,k-8,k,k-9,k,k-1});
            }
        }
        var mesh=new Mesh();mesh.SetVertices(pos);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
        mesh.SetTriangles(tris,0);mesh.RecalculateTangents();return mesh;
    }
    static void Cabinetry(){
        const string label="Estate • fitted joinery";
        var previous=GameObject.Find(label);
        if(previous)Object.DestroyImmediate(previous);
        var root=new GameObject(label);
        Material Stock(string name)=>AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/"+name+".mat");
        var oak=Fabric("red_oak_veneer","Smoked oak",new Color(.82f,.64f,.48f),.56f);
        var sage=Fabric("red_oak_veneer","Celadon oak",new Color(.64f,.91f,.8f),.43f);
        var walnut=Fabric("american_walnut_veneer","Oiled walnut",new Color(1.38f,1.27f,1.16f),.66f);
        var quartz=Fabric("marble_01","Honed marble",new Color(1.19f,1.16f,1.08f),.62f);
        var metal=Stock("Brass");
        var batches=new Dictionary<Material,List<CombineInstance>>();
        void Part(Material m,float x,float y,float z,float w,float h,float d,float r=.005f){
            if(!batches.TryGetValue(m,out var list))batches.Add(m,list=new());
            list.Add(new CombineInstance{mesh=MillPanel(new Vector3(w,h,d),r),transform=Matrix4x4.Translate(new Vector3(x,y,z))});
        }
        void Pull(float x,float y,float z){
            foreach(int s in new[]{-1,1})Part(metal,x-.019f,y,z+s*.094f,.041f,.017f,.017f);
            Part(metal,x-.045f,y,z,.017f,.018f,.246f,.008f);
        }
        void Front(float x,float z,float width,Material m){
            Part(m,x,3.013f,z,.026f,.734f,width);
            foreach(int s in new[]{-1,1}){
                Part(m,x-.022f,3.013f,z+s*(width*.5f-.027f),.022f,.734f,.054f);
                Part(m,x-.022f,3.013f+s*.337f,z,.022f,.06f,width-.108f);
            }
            Pull(x-.032f,3.35f,z);
        }
        for(int i=0;i<3;i++)Front(10.634f,23.07f+i*.75f,.736f,sage);
        for(int i=0;i<3;i++){
            float y=2.776f+i*.244f;
            Part(oak,10.674f,y,22.1f,.042f,.233f,1.16f,.008f);
            Pull(10.653f,y,22.1f);
        }
        // Two enamel doors with independent pulls and a recessed gasket.
        var fridge=GameObject.Find("Cottage • kitchen");
        foreach(var r in fridge.GetComponentsInChildren<MeshRenderer>())
            if(r.name=="Ivory"||r.name=="Brass")r.enabled=false;
        var enamel=Stock("Enamel");
        Part(enamel,10.57f,3.268f,19.61f,.122f,1.284f,.876f,.048f);
        Part(enamel,10.57f,4.222f,19.61f,.122f,.587f,.876f,.048f);
        foreach(float y in new[]{3.677f,4.135f}){
            Part(metal,10.445f,y,19.29f,.027f,.291f,.028f,.013f);
            foreach(int s in new[]{-1,1})Part(metal,10.48f,y+s*.111f,19.29f,.074f,.026f,.026f);
        }
        const float ax=8.47f,az=20.58f;
        Part(walnut,ax,2.646f,az,.654f,.114f,1.61f);
        Part(oak,ax,3.069f,az,.767f,.758f,1.754f,.018f);
        Part(quartz,ax,3.475f,az,.95f,.061f,1.91f,.016f);
        for(int i=-1;i<=1;i++)Front(ax-.394f,az+i*.58f,.566f,sage);
        for(int i=-8;i<=8;i++)Part(walnut,ax+.392f,3.07f,az+i*.1f,.021f,.72f,.038f);
        Part(walnut,ax,3.529f,az-.43f,.49f,.047f,.64f,.021f);
        var hit=new GameObject("Prep island"){layer=9};hit.transform.SetParent(root.transform);
        hit.transform.position=new Vector3(ax,3.047f,az);
        hit.AddComponent<BoxCollider>().size=new Vector3(.95f,.918f,1.91f);
        // A freestanding slatted back panel, just behind the existing media unit.
        Part(walnut,-13.035f,3.86f,11.45f,.055f,2.54f,3.12f);
        for(int j=-19;j<=19;j++)Part(oak,-12.995f,3.86f,11.45f+j*.079f,.035f,2.535f,.047f,.007f);
        foreach(int side in new[]{-1,1})
            Part(metal,-12.996f,3.86f,11.45f+side*1.556f,.037f,2.536f,.009f);
        // A slim drawer pedestal under the left end of the writing table.
        Part(walnut,-5.27f,2.95f,22.89f,.424f,.696f,.62f,.014f);
        for(int j=0;j<3;j++){
            float cy=2.745f+.213f*j;
            Part(oak,-5.27f,cy,22.568f,.405f,.203f,.031f);
            Part(metal,-5.27f,cy+.022f,22.535f,.112f,.019f,.04f);
        }
        // Window seat and fitted book drawers on the north wall.
        Part(oak,-3.94f,2.82f,27.88f,2.35f,.455f,.59f,.018f);
        Part(AssetDatabase.LoadAssetAtPath<Material>(DecorDir+"Juniper wool.mat"),-3.94f,3.103f,27.88f,2.32f,.119f,.605f,.055f);
        for(int j=-1;j<=1;j++){
            float cx=-3.94f+j*.77f;
            Part(walnut,cx,2.82f,27.573f,.751f,.376f,.035f);
            Part(metal,cx,2.87f,27.532f,.144f,.021f,.05f);
        }
        var seat=new GameObject("Window seat footprint"){layer=9};
        seat.transform.SetParent(root.transform);
        seat.transform.SetPositionAndRotation(new Vector3(-3.94f,3.148f,27.88f),Quaternion.Euler(0,180,0));
        var cushion=seat.AddComponent<BoxCollider>();
        cushion.size=new Vector3(2.35f,.60f,.63f);cushion.center=Vector3.down*.259f;
        void SitHere(GameObject target,string text){
            var a=target.GetComponent<Home3DInteractable>();
            if(!a)a=target.AddComponent<Home3DInteractable>();
            a.action=Home3DInteractable.Kind.Chair;a.prompt=text;
        }
        SitHere(seat,"坐在窗边");
        foreach(var box in GameObject.Find("Studio • crafted furnishings").GetComponentsInChildren<BoxCollider>()){
            bool bench=box.name=="Footprint • painted_wooden_bench";
            if(!bench&&box.name!="Footprint • modern_arm_chair_01")continue;
            var mount=box.transform.parent;
            if(bench&&mount.position.x< -17)mount.rotation=Quaternion.Euler(0,180,0);
            Vector3 oldCenter=box.bounds.center;
            box.transform.position=mount.position+Vector3.up*(bench?.47f:.436f);
            box.center=box.transform.InverseTransformPoint(oldCenter);
            SitHere(box.gameObject,bench?"坐在木长凳上":"坐进阅读椅");
        }
        void Body(string name,float x,float z,float w,float d,float h){
            var obj=new GameObject(name){layer=9};
            obj.transform.SetParent(root.transform);
            obj.transform.position=new Vector3(x,FloorLevel+h*.5f,z);
            obj.AddComponent<BoxCollider>().size=new Vector3(w,h,d);
        }
        // Recess the mirror into a timber surround with stone backing.
        Part(walnut,-13.79f,3.87f,10.98f,.166f,2.56f,3.76f,.013f);
        Part(quartz,-13.88f,4.19f,10.56f,.035f,1.65f,1.82f);
        for(int i=0;i<13;i++){
            Part(oak,-13.89f,3.87f,11.526f+i*.106f,.041f,2.53f,.077f,.009f);
            if(i<5)Part(oak,-13.89f,3.87f,9.17f+i*.102f,.041f,2.53f,.075f,.009f);
        }
        foreach(float z in new[]{9.84f,11.28f}){
            Part(metal,-13.945f,4.269f,z,.09f,.046f,.071f);
            Part(metal,-14.013f,4.269f,z,.078f,.48f,.078f,.028f);
            Part(Stock("Ivory"),-14.042f,4.269f,z,.076f,.384f,.077f,.035f);
        }
        for(int i=0;i<3;i++){
            float cy=2.755f+i*.216f;
            Part(oak,-14.757f,cy,10.56f,.04f,.207f,1.287f,.009f);
            Pull(-14.788f,cy,10.56f);
        }
        Part(walnut,-14.275f,2.995f,12.108f,.72f,.811f,1.282f,.016f);
        Part(quartz,-14.31f,3.427f,12.108f,.809f,.054f,1.357f,.013f);
        Front(-14.642f,11.79f,.625f,sage);Front(-14.642f,12.426f,.625f,sage);
        Body("Linen press",-14.31f,12.108f,.81f,1.35f,.865f);
        Part(metal,-14.092f,4.31f,12.12f,.032f,.032f,.998f,.015f);
        foreach(float z in new[]{11.651f,12.589f})Part(metal,-13.996f,4.31f,z,.201f,.032f,.034f);
        var terry=Fabric("rough_linen","Bath linen",new Color(1.19f,1.09f,.937f),.112f);
        for(int j=0;j<2;j++){
            float z=11.905f+j*.426f;
            var cloth=j==0?terry:AssetDatabase.LoadAssetAtPath<Material>(DecorDir+"Juniper wool.mat");
            for(int i=0;i<24;i++){
                float off=Mathf.Sin(i*.535f+j)*.009f;
                float length=.544f-.081f*j+off*.42f;
                Part(cloth,-14.115f+off,4.332f-length*.5f,z+(i-11.5f)*.014f,.021f,length,.017f,.005f);
            }
            Part(cloth,-14.092f,4.326f,z,.064f,.039f,.34f,.018f);
        }
        // China dresser facing the dining table with an open work surface.
        Part(walnut,11.109f,3.003f,20.923f,.742f,.822f,1.119f,.013f);
        Part(quartz,11.08f,3.447f,20.923f,.842f,.064f,1.155f,.012f);
        for(int j=0;j<2;j++)Front(10.73f,20.64f+.557f*j,.548f,sage);
        Body("China dresser",11.08f,20.923f,.844f,1.15f,.892f);
        Part(walnut,11.381f,4.28f,20.923f,.055f,1.606f,1.119f);
        for(int j=0;j<3;j++)Part(oak,11.216f,4.147f+j*.45f,20.923f,.402f,.042f,1.155f,.009f);
        foreach(float z in new[]{20.39f,21.456f})Part(oak,11.22f,4.265f,z,.392f,1.58f,.046f);
        for(int j=0;j<2;j++)foreach(float z in new[]{20.648f,21.192f})
            for(int k=0;k<4;k++)Part(quartz,11.181f,4.185f+j*.45f+k*.028f,z,.247f,.026f,.253f,.012f);
        // A lower folding counter in the laundry, between storage and sink.
        Part(oak,8.69f,3.479f,14.34f,.91f,.067f,1.641f,.021f);
        Part(oak,8.69f,2.771f,14.34f,.782f,.05f,1.51f);
        foreach(float x in new[]{8.322f,9.058f})foreach(float z in new[]{13.624f,15.056f})
            Part(walnut,x,3.02f,z,.082f,.856f,.082f,.011f);
        Body("Folding counter",8.69f,14.34f,.898f,1.621f,.922f);
        for(int j=0;j<4;j++)Part(terry,8.665f+.013f*Mathf.Sin(j),3.555f+j*.078f,14.778f,.51f,.082f,.403f,.039f);

        var oldGroup=group;group=root;
        try{
            Piece("potted_plant_04",new Vector3(ax+.1f,3.506f,az+.57f),.36f,55);
            Piece("wicker_basket_01",new Vector3(ax,3.553f,az-.43f),.36f,13);
            Piece("potted_plant_04",new Vector3(-12.73f,3.16f,12.39f),.29f,119);
        }finally{group=oldGroup;}
        foreach(var pair in batches){
            var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,name="Joinery "+pair.Key.name};
            mesh.CombineMeshes(pair.Value.ToArray());
            foreach(var item in pair.Value)Object.DestroyImmediate(item.mesh);
            string path=Craft+mesh.name+".asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved){EditorUtility.CopySerialized(mesh,saved);EditorUtility.SetDirty(saved);Object.DestroyImmediate(mesh);}
            else{AssetDatabase.CreateAsset(mesh,path);saved=mesh;}
            var go=new GameObject(saved.name);go.transform.SetParent(root.transform);
            go.AddComponent<MeshFilter>().sharedMesh=saved;go.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
        }
        void Fill(float x,float y,float z,float power,float range){
            var light=new GameObject("Candlelight").AddComponent<Light>();
            light.transform.SetParent(root.transform);light.transform.position=new Vector3(x,y,z);
            light.type=LightType.Spot;light.spotAngle=152;light.innerSpotAngle=86;
            light.transform.rotation=Quaternion.LookRotation(Vector3.down,Vector3.forward);
            light.range=range;light.intensity=power;light.color=new Color(1,.858f,.719f);
        }
        Fill(-18.22f,4.87f,25.72f,3.28f,5.55f);
        Fill(-3.16f,4.97f,11.92f,3.55f,5.9f);
        Fill(-10.85f,4.85f,11.25f,2.54f,5.3f);
        Fill(7.24f,4.82f,20.56f,4.95f,5.4f);
        Fill(9.92f,4.87f,23.79f,3.47f,4.72f);
        Fill(-3.12f,4.84f,26.7f,2.69f,4.2f);
        Fill(-1.05f,4.92f,22.77f,3.45f,5.65f);
        Fill(-14.79f,4.997f,10.79f,3.71f,3.59f);
        Fill(8.89f,5.28f,14.19f,3.97f,4.41f);
        Fill(.13f,5.79f,15.22f,4.81f,6.15f);
        Fill(-16.3f,5.18f,19.69f,3.64f,4.95f);
        Fill(10.38f,5.16f,20.783f,2.25f,3.49f);
        Debug.Log("MILLWORK "+batches.Values.Sum(v=>v.Count)+" parts, "+batches.Count+" batches");
    }
}

