using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public class Home3DKoiFish : MonoBehaviour
{
    public int index;
    Vector3 start,control,end;
    float elapsed,duration,nextRipple;
    static float lastRipple;

    // Midpoints between successive controls give a continuous tangent.
    // Both convex swimming areas leave a buffer around the two rows of piers.
    Vector3 Destination(){
        Vector2 d=Random.insideUnitCircle;
        bool south=index<7;
        return new Vector3(6+d.x*(south?3.37f:2.82f),Random.Range(1.43f,1.69f),
            south?-2+d.y*2.22f:5.32f+d.y*1.55f);
    }
    void Start(){
        start=transform.position;
        control=start+transform.forward*.43f;
        Next();
        nextRipple=Time.time+Random.Range(1f,12f);
    }
    void Next(){
        end=(control+Destination())*.5f;
        duration=Max(1.7f,(Vector3.Distance(start,control)+Vector3.Distance(control,end))/Random.Range(.28f,.53f));
        elapsed=0;
    }
    void Update(){
        var feed=Shader.GetGlobalVector("_Feed");
        if(feed.w>0&&Time.time-feed.z<8&&(feed.y<2)==(index<7)){
            var center=new Vector2(6,index<7?-2:5.32f);
            var at=center+Vector2.ClampMagnitude(new Vector2(feed.x,feed.y)-center,index<7?1.72f:1.11f);
            var goal=new Vector3(at.x+.48f*Cos(index*2.4f+Time.time),1.66f,at.y+.37f*Sin(index*2.4f+Time.time));
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(goal-transform.position),160*Time.deltaTime);
            start=transform.position=Vector3.MoveTowards(transform.position,goal,Time.deltaTime*1.12f);
            control=start+transform.forward*.32f;Next();return;
        }
        elapsed+=Time.deltaTime;
        float t=Clamp01(elapsed/duration);
        var a=Vector3.Lerp(start,control,t);
        var b=Vector3.Lerp(control,end,t);
        transform.position=Vector3.Lerp(a,b,t);
        Vector3 dir=b-a;dir.y=0;
        if(dir.sqrMagnitude>.00001f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(dir),135*Time.deltaTime);
        if(t>=1){start=end;control=2*end-control;Next();}
        if(Time.time>nextRipple && Time.time-lastRipple>2.4f && transform.position.y>1.54f){
            lastRipple=Time.time;
            nextRipple=Time.time+Random.Range(15f,32f);
            Shader.SetGlobalVector("_KoiRing",new Vector4(transform.position.x,transform.position.z,lastRipple,1));
        }
    }

    public static Mesh Sculpt(int id){
        var points=new List<Vector3>();
        var faces=new List<int>();
        var colors=new List<Color>();
        void Add(Vector3 p,Color c,int i,int j,int stride){
            int k=points.Count;
            points.Add(p);colors.Add(c);
            if(i*j>0)faces.AddRange(new[]{k-stride-1,k-1,k,k,k-stride,k-stride-1});
        }
        Color ivory=new(1,.95f,.83f),red=new(1,.19f,.055f),gold=new(1,.65f,.09f),ink=new(.1f,.09f,.12f);
        for(int i=0;i<=40;i++){
            float t=i/40f;
            float radius=.074f*Sqrt(Max(0,Sin(PI*t)))*(1.28f-.79f*t)+.012f*t;
            for(int j=0;j<=24;j++){
                float a=j*PI/12;
                var p=new Vector3(radius*Cos(a),radius*Sin(a)*.91f,.222f-.439f*t);
                float spot=Sin(t*19+id+Cos(a)*1.8f)+.54f*Sin(5*a+32*t);
                Color c=id%3==0?(spot>.11f?red:ivory):id%3==1?Color.Lerp(red,gold,.66f+.32f*spot):(spot>.55f?ink:Color.Lerp(red,gold,.3f));
                if(i>=4&&i<=7&&Abs(Sin(a)-.26f)<.23f)c=i==5&&Sin(a)>.24f?ivory:ink;
                Add(p,c*(.85f+.15f*Sin(a)),i,j,25);
            }
        }
        // Paired fork lobes, pectorals and a swept dorsal sail.
        for(int f=0;f<5;f++){
            int sign=f%2==0?1:-1;
            for(int i=0;i<=12;i++)for(int j=0;j<=8;j++){
                float t=i/12f,u=j/8f;
                Vector3 p;
                if(f<2)p=new(sign*t*(.006f+.09f*u),t*(u-.42f)*.138f*sign,-.191f-t*(.094f+.089f*u));
                else if(f<4)p=new(sign*(.053f+t*(.068f+.012f*Sin(PI*u))),-.015f-.029f*t*t,.106f-.04f*u-t*(.052f+.072f*u));
                else p=new(0,.04f+.062f*Sin(PI*t)*u,.105f-.224f*t-.04f*u);
                Add(p,Color.Lerp(id%3==0?red:gold,ivory,.25f+.56f*t)*(j%2==0?.93f:1),i,j,9);
            }
        }
        var mesh=new Mesh();
        mesh.SetVertices(points);mesh.SetTriangles(faces,0);mesh.SetColors(colors);mesh.RecalculateNormals();
        return mesh;
    }
}
