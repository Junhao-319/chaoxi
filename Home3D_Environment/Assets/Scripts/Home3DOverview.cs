using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public sealed class Home3DOverview:MonoBehaviour {
    bool open;
    Vector3 saved;
    Quaternion look;
    float originalSize;
    static readonly List<Renderer> obscuring=new();
    public static void Cutaway(bool show){
        if(!show){
            foreach(var r in obscuring)if(r)r.enabled=true;
            obscuring.Clear();
        }
        foreach(var r in Object.FindObjectsByType<Renderer>()){
            if(show&&r.enabled&&r.sharedMaterial){
                string m=r.sharedMaterial.name;
                if(m.StartsWith("IslandTree")||m.StartsWith("Fir")||m.StartsWith("Orchard canopy")){
                    obscuring.Add(r);r.enabled=false;
                }
            }
            if(r.name.StartsWith("Cedar Gable")||r.name.StartsWith("Cedar Bower")||r.name=="Reflected wash"||r.name=="Rain sheen"||r.transform.parent?.name=="Lift roof"||r.name=="Weather film"||r.transform.parent?.name=="Overhead fixtures")
                r.forceRenderingOff=show;
        }
    }
    Font labels;
    static readonly string[] areas={"卧室","书房","厨房","卫生间","客厅","玄关","阳台","生活阳台"};
    static readonly Vector2[] markers={new(-3.7f,6.3f),new(1.1f,6.34f),new(4.7f,6.34f),new(-4.73f,2.2f),new(-.64f,2.65f),new(0,.55f),new(4.72f,1.03f),new(4.72f,3.15f)};
    void OnGUI(){
        if(!open)return;
        if(!labels)labels=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei"},22);
        var style=new GUIStyle(GUI.skin.box){font=labels,fontSize=Mathf.Clamp(Screen.height/55,12,21),alignment=TextAnchor.MiddleCenter};
        var cam=GetComponent<Camera>();
        for(int i=0;i<areas.Length;i++){
            var p=cam.WorldToScreenPoint(new Vector3(-5+markers[i].x*2.7f,3,6+markers[i].y*2.7f));
            float w=style.fontSize*(areas[i].Length+1.4f),h=style.fontSize*1.7f;
            GUI.Box(new Rect(p.x-w/2,Screen.height-p.y-h/2,w,h),areas[i],style);
        }
        GUI.Box(new Rect(14,14,202,36),"F8 / Esc   返回家园",style);
    }
    void Update(){
        var key=Keyboard.current;
        if(key==null)return;
        var fp=GetComponent<Home3DFirstPersonController>();
        if(!open&&(fp.menu||fp.seated))return;
        if(key.f8Key.wasPressedThisFrame||(open&&key.escapeKey.wasPressedThisFrame)){
            SetOverview(!open);
        }
        if(open)Fit();
    }
    void Fit(){
        var cam=GetComponent<Camera>();
        cam.orthographicSize=Mathf.Max(14.7f,20.1f/cam.aspect);
    }
    public void SetOverview(bool active){
        if(active==open)return;
        open=active;
        var cam=GetComponent<Camera>();
        GetComponent<Home3DFirstPersonController>().enabled=!open;
        GetComponent<Home3DInteractionManager>().enabled=!open;
        Cutaway(open);
        if(open){
            saved=transform.position;look=transform.rotation;originalSize=cam.orthographicSize;
            cam.orthographic=true;Fit();
            transform.SetPositionAndRotation(new(-5,38,17.34f),Quaternion.Euler(90,0,0));
        }else{
            cam.orthographic=false;cam.orthographicSize=originalSize;
            transform.SetPositionAndRotation(saved,look);
        }
    }
    // Flood-fill the actual collision shell using the same player radius and floor masks as walking.
    public static void VerifyRoutes(){
        const int width=197,height=143;
        Vector3 Point(int i)=>new Vector3(-24.6f+.2f*(i%width),3.85f,4.4f+.2f*(i/width));
        var visited=new bool[width*height];
        var queue=new Queue<int>();
        queue.Enqueue(98);visited[98]=true;
        while(queue.Count>0){
            int index=queue.Dequeue();
            foreach(int step in new[]{1,-1,width,-width}){
                int next=index+step;
                if(next<0||next>=visited.Length||visited[next]||Mathf.Abs(next%width-index%width)>1)continue;
                var p=Point(next);
                if(!Physics.Raycast(p+Vector3.up*.55f,Vector3.down,2,1<<8)||
                   Physics.CheckSphere(p,.215f,1<<9,QueryTriggerInteraction.Ignore))continue;
                visited[next]=true;queue.Enqueue(next);
            }
        }
        void Expect(string label,float x,float z){
            var goal=new Vector3(-5+x*2.7f,3.85f,6+z*2.7f);
            for(int i=0;i<visited.Length;i++)if(visited[i]&&(Point(i)-goal).sqrMagnitude<.14f)return;
            throw new System.InvalidOperationException("Unreachable area "+label+" "+goal);
        }
        Expect("entry",0,.5f);Expect("living",-1.78f,2.4f);
        Expect("bedroom",-2.73f,5.72f);Expect("study",1.62f,6.41f);
        Expect("kitchen",4.84f,5.5f);Expect("bath",-4.64f,2.1f);
        Expect("terrace",4.25f,1.34f);Expect("laundry",4.38f,3.2f);
        Expect("west opening",-4.74f,4.2f);Expect("bedroom opening",-2.39f,4.2f);
        Expect("study opening",1.28f,4.2f);Expect("galley opening",3.15f,5.04f);
        Expect("terrace opening",3.15f,1.05f);Expect("utility opening",4.36f,2.1f);
        Expect("back opening",4.36f,4.2f);Expect("front door",0,0);
        Debug.Log("RESIDENCE_ROUTES_OK 8 areas + 8 openings");
    }
}


