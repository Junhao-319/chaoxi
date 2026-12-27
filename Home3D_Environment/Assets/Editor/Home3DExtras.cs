using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using K=Home3DInteractable.Kind;
public static partial class Home3DShowcaseBuilder {
    static Material lens;
    static void Extras(){
        Begin("Pond pavilion");
        var c=V(6,1.08f,2);
        for(int i=0;i<8;i++){
            float a=i*PI/4;
            var d=Rad(a);var side=Rad(a+PI/2);
            var p=c+d*1.98f;
            var q=p+side*.82f;
            Block(q+U*.92f,V(.182f,2.7f,.182f));Rod(q-U*2,q+U*2.73f,.155f,oak);
            Rod(q+U*2.66f,p-side*.82f+U*2.66f,.18f,oak);
            Rod(q+U*2.04f,q+U*2.66f-side*.57f,.09f,trim);
            Rod(q+U*2.04f,q+U*2.66f+d*.57f,.09f,trim);
            if(i%4!=0){
                Rod(p-side*.81f+U*.92f,p+side*.81f+U*.92f,.095f,oak);
                var bench=p-d*.24f+U*.52f;
                B(bench,1.43f,.11f,.43f,oak,yaw:90-a*Rad2Deg);
                foreach(int sign in signs)B(bench+side*.52f*sign-U*.24f,.11f,.52f,.29f,oak,yaw:90-a*Rad2Deg);
                Use(K.Pavilion,"坐下赏鱼",bench,V(1.46f,.88f,.54f),true).transform.Rotate(0,90-a*Rad2Deg,0);
            }
            if(i%2==1)Lamp(p+U*1.99f,.97f);
            for(int j=0;j<18;j++){
                float t=j/18f,r=2.52f*(1-t);
                var center=c+d*r+U*(2.78f+1.77f*t*t);
                B(center,.84f*r+.09f,.115f,.245f,tile,yaw:90-a*Rad2Deg,pitch:Atan(1.405f*t)*Rad2Deg);
                Rod(center+side*r*.414f,center+side*(r-.14f)*.414f-d*.14f+U*(.197f*t+.006f),.123f,bronze,true);
            }
        }
        Ball(c+U*4.6f,.3f,.49f,.3f,bronze);
        for(int i=-10;i<=10;i++)B(c+Z*i*.19f,4.16f-Max(0,Abs(i)-4)*.38f,.15f,.188f,oak,walk:true);
        var top=V(-12,3.13f,-4);
        foreach(int s in signs){
            var a=top+X*1.6f*s;
            foreach(int t in signs)Rod(a,a+V(0,-3.27f,t*1.14f),.18f,oak,true);
            Rod(a+V(0,-2,.7f),a+V(0,-2,-.7f),.13f,oak);
            Vine(a+V(0,-3,-1.16f),a);
            Lamp(a+X*.32f*s-U*.6f,.88f);
        }
        Glow(top+V(0,-1.34f,-1.18f),9,5);
        Rod(top-X*2.12f,top+X*2.12f,.235f,oak,true);
        Vine(top-X*2,top+X*2);
        for(int i=-8;i<=8;i++)Bed(top+X*i*.22f-U*(.15f+R()*.47f),19,.21f,.79f,false);
        FinishBeds();
        Begin("Swing");
        group.transform.position+=top;
        var seat=-U*2.64f;
        for(int i=-1;i<=1;i++)B(seat+Z*i*.19f,2.16f,.105f,.182f,oak);
        foreach(int s in signs)B(seat+V(s*.92f,.33f,.26f),.1f,.74f,.09f,oak,pitch:-9);
        for(int j=0;j<3;j++)B(seat+V(0,.24f+j*.165f,.29f+j*.024f),2.1f,.155f,.08f,oak,pitch:-9);
        B(seat+U*.11f,2.11f,.16f,.56f,trim);
        foreach(int s in signs){
            foreach(int j in signs)Rod(X*s*.94f,seat+V(s*.94f,0,j*.28f),.04f,trim,true);
            Cushion(seat+V(s*.68f,.4f,.12f),clay,11*s);
        }
        Use(K.Swing,"坐上秋千",seat+U*.36f,V(2.15f,1,.82f),true).pivot=group.transform;
        Begin("Rose garden");
        foreach(int s in signs){
            var p=Ground(s*7.89f,-7.46f);
            Block(p+U*.57f,V(3.16f,1.19f,1.55f));B(p+U*.16f,2.98f,.34f,1.25f,rock);
            foreach(int j in signs){
                Rod(p+V(-1.54f,.39f,j*.64f),p+V(1.54f,.39f,j*.64f),.177f,oak,true);
                B(p+X*j*1.48f+U*.2f,.16f,.48f,1.3f,oak);
            }
            for(int j=-2;j<=2;j++)Bed(p+U*.36f+X*j*.54f,99,.47f,1.18f,false);
            Use(K.Water,"浇灌花圃",p+U*.58f,V(3,1,1.4f));
            var tag=p-Z*.8f;
            for(int j=-1;j<=1;j++){
                var basePoint=p+V(j*.92f,0,.76f);
                Rod(basePoint,basePoint+U*1.35f,.072f,oak,true);
                Rod(basePoint+U*.59f,basePoint+U*1.33f+X*.46f,.044f,trim);
                Vine(basePoint+U*.5f,basePoint+U*1.28f);
            }
            B(p+V(.18f,1.32f,.76f),2.5f,.08f,.11f,oak);
            B(tag+U*.35f,.08f,.72f,.08f);B(tag+U*.67f,.66f,.25f,.07f,trim);
            Ball(tag+U*.68f-Z*.05f,.16f,.17f,.03f,clay);
            Rod(tag+X*.42f,tag+X*.68f+U*.81f,.046f,oak,true);
            Ball(tag+V(.49f,.14f,0),.17f,.32f,.044f,bronze,-18);
        }
        foreach(int s in signs){
            var p=V(s*7.8f,0,-12.4f);
            for(int j=-3;j<=3;j++){
                foreach(int k in signs)B(p+V(j*.55f,.19f,k*.81f),.54f,.42f,.19f,rock);
                Bed(p+X*j*.55f+U*.35f,86,.53f,1.27f,false);
            }
            Block(p+U*.63f,V(4.05f,1.35f,1.74f));B(p+U*.14f,3.78f,.36f,1.5f,oak);
            foreach(int k in signs)B(p+X*1.95f*k+U*.18f,.22f,.44f,1.8f,rock);
            Use(K.Water,"浇灌花圃",p+U*.59f,V(4,1,1.8f));
        }
        var sw=V(-3.21f,2.15f,6.21f);
        B(sw,.22f,.34f,.12f,bronze);Ball(sw-Z*.08f,.13f,.16f,.08f,trim);
        Use(K.Room,"开关室内灯",sw,V(.55f,.77f,.43f));
        Lamp(V(11.5f,.23f,-3.95f),1.3f);
        Use(K.Lantern,"放飞孔明灯",V(11.5f,.68f,-3.95f),Vector3.one);
        var friend=Use(K.Friend,"摸摸小鱼丸",V(-3.72f,1.59f,3.31f),V(1.19f,1.61f,.34f));
        var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.SetParent(friend.transform,false);
        quad.transform.localScale=V(1.27f,1.6f,1);
        var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/xiaoyuwan_chibi.png"));
        mat.SetFloat("_AlphaClip",1);mat.SetFloat("_Cutoff",.21f);mat.EnableKeyword("_ALPHATEST_ON");mat.SetFloat("_Cull",0);
        AssetDatabase.CreateAsset(mat,MatDir+"/Yuwan.mat");quad.GetComponent<Renderer>().sharedMaterial=mat;
        friend.pivot=quad.transform;
    }
}
