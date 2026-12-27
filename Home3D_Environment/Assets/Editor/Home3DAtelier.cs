using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
public static partial class Home3DShowcaseBuilder {
    // Closed rounded upholstery. Horizontal rings share vertices along the stitched edge.
    static void Upholster(Vector3 p,Vector3 size,Material m,float pitch=0,float roll=0,float power=.38f){
        var rot=Quaternion.Euler(pitch,0,roll);
        var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
        float Curve(float x)=>Sign(x)*Pow(Abs(x),power);
        for(int j=0;j<=24;j++)for(int i=0;i<=48;i++){
            float a=i*PI/24,b=(j-12)*PI/24;
            float c=Curve(Cos(b)),x=c*Curve(Cos(a)),z=c*Curve(Sin(a));
            float y=Curve(Sin(b))*(1+.032f*Sin(13*x+z)*Pow(Abs(z),5));
            v.Add(p+rot*Vector3.Scale(size,V(x,y,z))*.5f);
            uv.Add(new Vector2(i/24f,j/24f));int k=v.Count-1;
            if(i*j>0)t.AddRange(new[]{k-50,k-1,k,k-50,k,k-49});
        }
        var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.SetUVs(0,uv);
        mesh.RecalculateNormals();mesh.RecalculateTangents();SaveMesh(mesh,m);
    }
    static void Turn(Vector3 bottom,Vector3 top,float width){
        Vector3 P(float t)=>Vector3.Lerp(bottom,top,t);
        Rod(bottom,P(.13f),width*.72f,bronze,true);
        Rod(P(.11f),P(.82f),width*.81f,oak,true);
        Rod(P(.73f),top,width,oak,true);
        Rod(P(.74f),P(.78f),width*1.11f,bronze,true);
        Ball(P(.83f),width*1.19f,width*1.55f,width*1.19f,oak);
    }
    static void Windsor(Vector3 p,int side,Material fabric){
        foreach(int a in signs){
            foreach(int b in signs)Turn(p+V(.234f*a,0,.235f*b),p+V(.17f*a,.44f,.17f*b),.049f);
            Rod(p+V(a*.207f,.185f,-.206f),p+V(a*.207f,.185f,.206f),.029f,oak,true);
        }
        Rod(p+V(-.206f,.19f,0),p+V(.206f,.19f,0),.031f,oak,true);
        Rod(p+U*.394f,p+U*.446f,.513f,oak,true);
        Upholster(p+U*.466f,V(.498f,.081f,.486f),fabric,0,0,.59f);
        Vector3 Bow(float a)=>p+V(.269f*Sin(a),.935f+.055f*Cos(a),side*(.079f+.194f*Cos(a)));
        for(int i=-12;i<12;i++)Rod(Bow(i*.113f),Bow((i+1)*.113f),.056f,oak,true);
        for(int i=-4;i<=4;i++){
            var pos=Bow(i*.305f);
            Rod(p+Vector3.Scale(pos-p,V(.85f,0,.83f))+U*.423f,pos,Abs(i)==4?.038f:.022f,oak,true);
        }
        var chair=Use(Home3DInteractable.Kind.Chair,"坐在椅子上",p+U*.54f,V(.51f,1.04f,.51f),true);
        if(side>0)chair.transform.localRotation=Quaternion.Euler(0,180,0);
    }
    static void Skylight(Vector3 p,float energy){
        var l=new GameObject("Window bounce").AddComponent<Light>();
        l.transform.SetParent(group.transform,false);l.transform.localPosition=p;
        l.color=new Color(.94f,.957f,1);l.range=5.8f;l.intensity=energy;l.type=LightType.Point;
    }
}
