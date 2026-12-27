using UnityEngine;
using static UnityEngine.Mathf;
using K=Home3DInteractable.Kind;
public static partial class Home3DShowcaseBuilder {
    static void FitRooms(Material blue,Material coral,Material gold,Material cream,Material ink,Material shade,
        System.Action<Vector3,float,bool> lightAt,System.Action<Vector3,float> pot,System.Action<Vector3,int> chair,System.Action<Vector3,float> lampAt){
        var sea=Dye("Sea glass","648C91");sea.SetFloat("_Smoothness",.33f);
        var nickel=Dye("Brushed nickel","9DA19A");nickel.SetFloat("_Metallic",.78f);nickel.SetFloat("_Smoothness",.38f);
        var mirror=Dye("Silver mirror","BDD3D6");mirror.SetFloat("_Metallic",.92f);mirror.SetFloat("_Smoothness",.94f);
        var screen=Dye("Midnight TV","171F2D");screen.SetFloat("_Smoothness",.51f);
        var bathWater=Dye("Bath water","A2D2C8");bathWater.SetFloat("_Smoothness",.71f);
        void Handle(Vector3 a,Vector3 b){
            Rod(a,b,.023f,bronze,true);
            foreach(var p in new[]{a,b})Ball(p,.039f,.039f,.039f,bronze);
        }
        void Runner(Vector3 p,float w,float d,Material cloth){
            B(p+U*.012f,w,.021f,d,cloth);
            foreach(int s in signs){
                B(p+U*.026f+Z*s*(d*.5f-.08f),w-.09f,.009f,.029f,cream);
                B(p+U*.026f+X*s*(w*.5f-.08f),.03f,.009f,d-.12f,cream);
                for(int j=0;j<22;j++)B(p+V(w*(j-10.5f)/23,.014f,s*d*.5f),.019f,.012f,.119f,cloth);
            }
        }
        void Console(Vector3 p,float w,float d,float h,Material color,int count,int face=-1){
            B(p+U*h*.51f,w-.055f,h*.92f,d-.03f,oak);
            B(p+U*h,w+.035f,.064f,d+.041f,oak);
            Block(p+U*.6f,V(w,1.27f,d));
            for(int j=0;j<count;j++){
                var front=p+X*w*((j+.5f)/count-.5f)+Z*face*d*.5f;
                B(front+U*h*.5f,w/count-.031f,h-.13f,.038f,color);
                B(front+U*h*.5f+Z*face*.019f,w/count-.107f,h-.215f,.02f,color);
                Ball(front+U*h*.77f+Z*face*.057f,.054f,.054f,.05f,bronze);
            }
        }
        Begin("Overhead fixtures");
        void Pendant(Vector3 p,float h,float power,bool shadow=false){
            Rod(p,p+U*h,.021f,bronze,true);
            Rod(p+U*.085f,p+U*.172f,.096f,bronze,true);
            for(int i=0;i<11;i++)Rod(p-U*i*.019f,p-U*(i+1)*.019f,.22f+.039f*i,i==10?bronze:shade,true);
            Ball(p-U*.215f,.16f,.15f,.16f,shade);
            lightAt(p-U*.4f,power,shadow);
        }
        Pendant(Q(-.51f,2.43f,2.34f),.83f,7.1f,true);
        Pendant(Q(-3.64f,2.04f,6.29f),.55f,4.3f);
        Pendant(Q(.5f,2.34f,6.3f),.92f,4.5f);
        Pendant(Q(4.29f,2.16f,6.54f),.62f,4.8f);
        Pendant(Q(-4.72f,2.07f,2.17f),.55f,3.7f);
        Pendant(Q(4.41f,2.07f,3.16f),.55f,2.4f);
        Pendant(Q(4.52f,2.07f,.82f),.55f,1.7f);
        Begin("Cottage • entry");
        Runner(Q(0,0,.55f),1.48f,.71f,blue);
        Console(Q(-1.18f,0,.31f),.83f,.38f,.55f,wainscot,2,1);
        pot(Q(-1.32f,.586f,.32f),.63f);
        foreach(int s in signs)B(Q(-1.06f+s*.072f,.609f,.34f),.081f,.027f,.113f,bronze,yaw:s*11);
        Begin("Cottage • media");
        var second=Q(2.28f,0,2.91f);
        Piece("mid_century_lounge_chair",second,1,-128);
        Use(K.Chair,"坐在窗旁",second+U*.51f,V(1,1.03f,1.08f),true).transform.Rotate(0,-128,0);
        var side=second-X*.93f-Z*.22f;Piece("round_wooden_table_02",side,.632f,0,.56f);
        Block(side+U*.47f,V(.62f,.96f,.62f));pot(side+U*.56f,.8f);
        Runner(Q(1.99f,0,2.46f),2.65f,2.77f,cream);
        var tv=Q(-2.88f,0,2.02f);
        B(tv+U*.27f,.475f,.43f,2.23f,oak);B(tv+U*.505f,.53f,.063f,2.29f,oak);
        Block(tv+U*.56f,V(.54f,1.2f,2.26f));
        for(int j=-1;j<=1;j++){
            var p=tv+V(.245f,.272f,j*.73f);
            B(p,.034f,.346f,.697f,wainscot);
            Handle(p+V(.042f,.074f,-.081f),p+V(.042f,.074f,.081f));
        }
        B(tv+U*1.17f,.084f,1.059f,1.86f,ink);
        B(tv+U*1.17f+X*.047f,.017f,.984f,1.79f,screen);
        foreach(int s in signs)Rod(tv+V(0,.68f,s*.61f),tv+V(.121f,.54f,s*.72f),.04f,ink);
        Ball(tv+V(.047f,.663f,.86f),.019f,.015f,.015f,light);
        var read=Q(-2.02f,0,.87f);Piece("mid_century_lounge_chair",read,.94f,32);Use(K.Chair,"坐在窗前",read+U*.515f,V(.93f,1.04f,.99f),true).transform.Rotate(0,32,0);
        pot(Q(-2.68f,0,3.66f),1.47f);pot(Q(2.74f,0,3.5f),1.33f);
        Begin("Cottage • bedroom wardrobe");
        Runner(Q(-2.86f,0,5.95f),2.82f,2.01f,coral);
        var wardrobe=Q(-3.54f,0,4.52f);Piece("drawer_cabinet",wardrobe,1.23f,0);Block(wardrobe+U,V(1.23f,2,.55f));
        
        B(Q(-1.267f,1.38f,5.85f),.24f,1.66f,.89f,oak);
        B(Q(-1.394f,1.38f,5.85f),.029f,1.54f,.783f,mirror);
        pot(Q(-5.94f,0,4.66f),1.24f);
        Begin("Cottage • writing nook");
        Runner(Q(.68f,0,6.13f),4.12f,3.04f,blue);
        var desk=Q(.157f,0,6.25f);
        foreach(int i in signs)foreach(int j in signs)B(desk+V(i*.8f,.398f,j*.325f),.084f,.792f,.088f,oak);
        B(desk+U*.79f,1.91f,.087f,.88f,oak);Block(desk+U*.57f,V(1.91f,1.12f,.88f));
        chair(desk-Z*.81f,-1);
        lampAt(desk+V(-.64f,.836f,.061f),.41f);
        B(desk+V(0,.858f,.21f),.37f,.047f,.237f,nickel);
        B(desk+V(0,1.051f,.24f),.072f,.37f,.059f,nickel);
        B(desk+V(0,1.287f,.22f),.871f,.51f,.056f,ink);
        B(desk+V(0,1.293f,.187f),.821f,.452f,.013f,screen);
        B(desk+V(0,.856f,-.213f),.53f,.042f,.17f,nickel);
        for(int i=0;i<12;i++)for(int j=0;j<4;j++)B(desk+V(-.225f+i*.041f,.881f,-.265f+j*.034f),.034f,.013f,.027f,ink);
        Notebook(desk+V(.599f,.85f,-.079f),cream,ink);
        Use(K.Book,"读日记",desk+U*1.12f,V(1.92f,.74f,.91f));
        pot(Q(2.71f,0,7.72f),1.34f);
        Begin("Cottage • kitchen");
        group.transform.position+=Q(5.94f,0,5.04f);group.transform.rotation=Quaternion.Euler(0,90,0);var fridge=Vector3.zero;
        B(fridge+U*.974f,.88f,1.94f,.82f,porcelain);
        Block(fridge+U*.995f,V(.93f,2,.95f));
        foreach(float y in new[]{.35f,1.31f}){
            B(fridge+V(0,y,-.422f),.857f,y<1?.626f:1.239f,.088f,trim);
            Handle(fridge+V(.326f,y-.19f,-.512f),fridge+V(.326f,y+.19f,-.512f));
        }
        Begin("Cottage • breakfast");Console(Q(5.43f,0,7.977f),1.32f,.582f,.92f,leaf,2);
        pot(Q(5.62f,.962f,7.951f),.79f);
        var bowl=Q(5.23f,.955f,7.93f);
        Bowl(bowl);
        Use(K.Pick,"放入果碗",bowl+U*.152f,V(.5f,.26f,.51f)).name="Fruit bowl";
        Begin("Cottage • bathroom");
        Runner(Q(-4.41f,0,2.42f),1.39f,.77f,blue);
        var tub=Q(-5.94f,0,3.05f);
        B(tub+U*.117f,.81f,.213f,1.69f,porcelain);
        foreach(int s in signs){
            B(tub+V(s*.401f,.325f,0),.091f,.55f,1.72f,porcelain);
            B(tub+V(0,.325f,s*.82f),.815f,.55f,.091f,porcelain);
            B(tub+V(s*.401f,.612f,0),.112f,.061f,1.765f,trim);
        }
        B(tub+U*.482f,.737f,.027f,1.572f,bathWater);
        Block(tub+U*.56f,V(.917f,1.19f,1.73f));
        Rod(tub+V(-.28f,.63f,.73f),tub+V(-.28f,1.94f,.73f),.037f,nickel,true);
        Rod(tub+V(-.28f,1.94f,.73f),tub+V(-.28f,1.94f,.48f),.037f,nickel,true);
        Rod(tub+V(-.28f,1.91f,.48f),tub+V(-.28f,1.95f,.48f),.19f,nickel,true);
        var wc=Q(-5.77f,0,.59f);
        Ball(wc+U*.24f,.48f,.48f,.68f,porcelain);
        Ball(wc+U*.438f,.505f,.084f,.7f,trim);
        B(wc+V(0,.56f,-.31f),.56f,.69f,.23f,porcelain);
        Ball(wc+V(0,.926f,-.31f),.091f,.024f,.063f,nickel);
        Block(wc+U*.52f,V(.59f,1.11f,.8f));
        var vanity=Q(-3.48f,0,1.69f);
        B(vanity+U*.38f,.681f,.72f,1.33f,wainscot);
        B(vanity+U*.769f,.77f,.085f,1.43f,porcelain);
        Ball(vanity+U*.843f,.58f,.207f,.624f,porcelain);
        Ball(vanity+U*.924f,.433f,.071f,.459f,sea);
        Rod(vanity+V(.292f,.81f,0),vanity+V(.292f,1.12f,0),.044f,nickel,true);
        Rod(vanity+V(.292f,1.12f,0),vanity+V(.119f,1.12f,0),.042f,nickel,true);
        Rod(vanity+V(.446f,1.66f,0),vanity+V(.481f,1.66f,0),.99f,bronze,true);
        Rod(vanity+V(.432f,1.66f,0),vanity+V(.45f,1.66f,0),.921f,mirror,true);
        Block(vanity+U*.53f,V(.76f,1.15f,1.43f));
        pot(vanity+V(.07f,.826f,.54f),.57f);
        Begin("Cottage • waterside balcony");
        var tea=Q(5.12f,0,.747f);
        Rod(tea,tea+U*.73f,.092f,bronze,true);
        Rod(tea,tea+U*.053f,.54f,oak,true);
        Rod(tea+U*.708f,tea+U*.792f,.789f,oak,true);
        Block(tea+U*.56f,V(.734f,1.13f,.734f));
        chair(tea+Z*.747f,1);pot(tea+U*.801f,.6f);
        Rod(tea+V(-.217f,.799f,0),tea+V(-.217f,.94f,0),.156f,porcelain,true);
        Use(K.Tea,"喝一口热茶",tea+U*.91f,V(.87f,.38f,.87f));
        foreach(int s in signs)pot(Q(4.74f+s*1.15f,0,.361f),1.17f);
        Begin("Cottage • laundry");
        Console(Q(5.6f,0,3.85f),.962f,.62f,.79f,trim,2);
        for(int i=0;i<4;i++)B(Q(5.62f,.864f+.084f*i,3.85f),.56f,.088f,.399f,i%2==0?blue:cream);
        foreach(int s in signs)Rod(Q(3.62f,0,3.12f+.63f*s),Q(3.62f,1.41f,3.12f+.63f*s),.044f,nickel,true);
        Rod(Q(3.62f,1.41f,2.49f),Q(3.62f,1.41f,3.75f),.048f,nickel,true);
        for(int i=0;i<3;i++)B(Q(3.62f,1.046f,2.73f+.39f*i),.074f,.75f,.323f,i==1?coral:cream);
        Block(Q(3.62f,.66f,3.12f),V(.29f,1.38f,1.34f));
    }
}
