using UnityEngine;
using static UnityEngine.Mathf;
using K=Home3DInteractable.Kind;
public static partial class Home3DShowcaseBuilder {
    static float Trail(float x,float z){
        float east=Abs(z-2-1.87f*Sin((Abs(x)-34)*.4488f)*SmoothStep(0,1,(Abs(x)-34)/3));
        float north=Abs(x-(z>0?10:0)-2*Sin((Abs(z)-30)*.31416f)*SmoothStep(0,1,(Abs(z)-30)/4));
        float loop=Abs(Sqrt(x*x+z*z)-41-2*Sin(Atan2(z,x)*6));
        return Min(loop,Min(Abs(x)>13?east:100,(z>22||z< -17)?north:100));
    }
    static void Meadow(){
        Begin("Bellflower trail");
        var red=Dye("Raspberry","B63739");var linen=Dye("Sailcloth","FFF0C4",paint);
        for(int k=0;k<180;k++){
            float a=k*2.4f,r=41+2*Sin(6*a)+(k%2==0?1:-1)*(1.7f+R()*3);
            var pos=Ground(r*Cos(a),r*Sin(a));if(Trail(pos.x,pos.z)<1.33f)continue;
            Bed(pos,31,1.27f,1.05f);
        }
        for(int k=0;k<4;k++){
            for(int j=0;j<4;j++){
                float d=16+5*j;if(k==3&&d<31)continue;
                var p=k<2?Ground((k==0?-1:1)*d,3.7f):Ground((k==2?0:10)+1.7f,k==2?-d:d);
                Rod(p-U*.26f,p+U*.71f,.122f,oak,true);Lamp(p+U*.71f,.66f);Bed(p,42,.86f);
            }
        }
        FinishBeds();Begin("West lookout");
        var scope=Ground(-41,2);
        for(int i=0;i<3;i++)Rod(scope+U*1.29f,scope+Rad(i*2*PI/3)*.61f-U*.17f,.051f,oak,true);
        var head=scope+U*1.37f;
        Ball(head,.25f,.26f,.25f,bronze);
        Rod(head+X*.36f,head-X*.53f+U*.081f,.182f,bronze,true);
        Rod(head-X*.49f+U*.078f,head-X*.56f+U*.085f,.22f,glass,true);
        Rod(head+X*.34f,head+X*.48f,.09f,oak,true);
        Use(K.Scope,"远眺山谷",scope+U*1.16f,V(1.15f,1.25f,1),true);
        Begin("East berry garden");
        var soil=Dye("Loam","A79B86");soil.mainTexture=FieldTexture("farm_soil/Diffuse");soil.SetTexture("_BumpMap",FieldTexture("farm_soil/nor_gl",true));soil.EnableKeyword("_NORMALMAP");soil.SetFloat("_Smoothness",.13f);
        for(int i=0;i<6;i++){
            var p=Ground(36+i%3*3,i<3?-1:5);
            Block(p+U*.47f,V(1.98f,1.06f,.87f));
            for(int j=0;j<3;j++)B(p+U*(.075f+j*.144f),2,.134f,.87f,boards[j]);
            B(p+U*.427f,1.91f,.01f,.79f,soil);
            for(int j=0;j<13;j++){
                var stem=p+V((j%7-3)*.258f+R()*.042f,.43f,(j<7?.19f:-.18f)+R()*.059f);
                float h=.37f+R()*.31f;
                root=new(stem.x,stem.y,stem.z,h);
                Rod(stem,stem+U*h,.014f,leaf,true);
                for(int l=0;l<8;l++)LeafArc(stem+U*h*l*.107f,U*.062f,Rad(l*2.4f+j)*.167f,.047f,new(.31f,.42f+.09f*Sin(j),.195f));
                var fruit=Use(K.Pick,"摘红莓",stem+U*(h-.04f),V(.172f,.192f,.172f));
                fruit.name=$"Raspberry-{i:D2}-{j:D2}";
                var cluster=new GameObject("Ripe cluster").transform;
                cluster.SetParent(group.transform,false);cluster.localPosition=fruit.transform.localPosition;fruit.pivot=cluster;
                for(int l=0;l<3;l++){
                    var berry=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    UnityEngine.Object.DestroyImmediate(berry.GetComponent<Collider>());
                    berry.transform.SetParent(cluster,false);berry.transform.localPosition=U*(.039f-.04f*l)+Rad(l*2)*.032f;
                    berry.transform.localScale=V(.067f,.084f,.067f);
                    berry.GetComponent<Renderer>().sharedMaterial=red;
                }
            }
            
        }
        FinishBeds();Begin("South kite field");
        var start=Ground(0,-40);
        B(start+U*.4f,.139f,.91f,.141f);Rod(start+U*.86f-X*.64f,start+U*.86f+X*.64f,.05f,oak,true);
        var hook=Use(K.Kite,"放飞纸鸢",start+U*.96f,V(1.47f,1.93f,.59f),true);
        Begin("Paper kite");group.transform.position+=start+U*1.38f;hook.pivot=group.transform;
        B(Vector3.zero,.839f,.839f,.032f,red,45);B(Z*.019f,.551f,.551f,.013f,linen,45);
        B(Vector3.zero,.031f,1.25f,.078f);B(Vector3.zero,1.22f,.031f,.078f);
        for(int i=0;i<8;i++)B(V(.051f*Sin(i),-.65f-i*.092f,0),.14f,.1f,.028f,i%2==0?red:linen,19*Cos(i));
        Begin("North windmill");
        var hub=Ground(10,45);
        Rod(hub-U*1.8f,hub+U*8,5.6f,paint,true);
        Block(hub+U*3,V(5.5f,9,5.5f));
        for(int j=0;j<20;j++)Rod(hub+U*(7.98f+j*.16f),hub+U*(8.15f+j*.16f),6.7f-.32f*j,tile,true);
        for(int j=0;j<4;j++)Rod(hub+U*(.18f+j*2.48f),hub+U*(.39f+j*2.48f),5.78f,oak,true);
        B(hub+V(0,1,-2.8f),1.4f,2.75f,.19f);
        foreach(int i in signs){
            B(hub+V(1.77f*i,3.85f,-2.16f),1.05f,1.47f,.21f,oak,yaw:-39*i);
            B(hub+V(1.87f*i,3.85f,-2.28f),.84f,1.19f,.11f,glass,yaw:-39*i);
        }
        Begin("Mill sails");group.transform.position+=hub+V(0,7,-3.7f);
        group.AddComponent<Home3DSails>();Rod(Z,-Z*.33f,.69f,oak,true);Ball(-Z*.34f,.55f,.55f,.27f,bronze);
        for(int j=0;j<4;j++){
            float a=j*90+24;var q=Quaternion.Euler(0,0,a);
            B(q*V(0,2.94f,0),.158f,5.96f,.214f,oak,a);
            B(q*V(.59f,3.64f,.035f),1.073f,4.36f,.041f,linen,a);
            for(int i=0;i<=10;i++)B(q*V(.52f,1.46f+i*.436f,0),1.258f,.048f,.081f,oak,a);
        }
    }
}
