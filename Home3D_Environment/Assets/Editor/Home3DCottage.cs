using UnityEngine;
using UnityEditor;
using System.Linq;
using static UnityEngine.Mathf;
using K=Home3DInteractable.Kind;

public static partial class Home3DShowcaseBuilder
{
    static Home3DInteractable door;
    static BoxCollider Block(Vector3 p,Vector3 size,string name="Solid"){
        var g=new GameObject(name){layer=9};
        g.transform.SetParent(group.transform,false);g.transform.localPosition=p;
        var c=g.AddComponent<BoxCollider>();c.size=size;return c;
    }
    static Home3DInteractable Use(K kind,string title,Vector3 p,Vector3 size,bool solid=false){
        var box=Block(p,size,title);
        if(!solid){box.gameObject.layer=10;box.isTrigger=true;}
        var a=box.gameObject.AddComponent<Home3DInteractable>();a.action=kind;a.prompt=title;
        return a;
    }
    static void Wire(GameObject camera){
        camera.AddComponent<Home3DBreezeBridge>();camera.AddComponent<Home3DHarvest>();
        var m=camera.AddComponent<Home3DInteractionManager>();
        m.fire=GameObject.Find("FirePit");
        m.honey=light;m.dark=bronze;
        m.bulbs=Object.FindObjectsByType<MeshRenderer>().Where(r=>r.sharedMaterial==light).ToArray();
        m.garden=Object.FindObjectsByType<Light>().Where(l=>l.name=="Honey light").ToArray();
    }
    static void Door(){
        Begin("Cottage • hinged door");
        var hinge=group.transform;hinge.position+=V(-4.66f,0,5.9f);
        B(V(.66f,1.72f,0),1.32f,2.38f,.14f);
        foreach(int s in signs)foreach(int t in signs){
            foreach(float y in new[]{1.15f,2.24f}){
                B(V(.66f+.3f*s,y,.08f*t),.53f,.91f,.06f,bronze);
                B(V(.66f+.3f*s,y,.12f*t),.46f,.82f,.04f,oak);
            }
            Ball(V(1.16f,1.62f,.18f*t),.13f,.13f,.13f,bronze);
        }
        for(int j=0;j<3;j++)Rod(V(.01f,.78f+j*.94f,-.084f),V(.01f,.94f+j*.94f,-.084f),.045f,bronze,true);
        door=Use(K.Door,"推开门",V(.66f,1.72f,0),V(1.32f,2.39f,.23f),true);
        door.pivot=hinge;
        Begin("Porch");
    }
    static void Kitten(Vector3 p){
        var stone=Dye("Weathered limestone","ECE9E1",rock);
        stone.SetFloat("_BumpScale",.85f);
        stone.SetTexture("_BaseMap",null);
        stone.SetTexture("_BumpMap",granite.GetTexture("_BumpMap"));
        stone.color=new Color(.76f,.77f,.69f);
        Glow(p+V(.45f,1.38f,-1.13f),2.4f,2.9f);
        var moss=Dye("Lichen","829D50",rock);
        Ball(p+V(0,.38f,.07f),.52f,.82f,.57f,stone,-8);
        Ball(p+V(.04f,.87f,-.1f),.67f,.55f,.55f,stone,-8);
        foreach(int s in signs){
            Ball(p+V(s*.21f,.22f,.08f),.28f,.42f,.46f,stone);
            Ball(p+V(s*.115f,.29f,-.19f),.145f,.52f,.16f,stone,s*4);
            Ball(p+V(s*.115f,.08f,-.25f),.19f,.15f,.25f,stone);
            var cheek=p+V(.04f+s*.086f,.79f,-.344f);
            Ball(cheek,.21f,.15f,.115f,stone);
            for(int i=0;i<5;i++){
                Rod(cheek+V(s*(.022f+i*.023f),.097f+.024f*Sin(i*.72f),-.01f+i*.008f),
                    cheek+V(s*(.045f+i*.023f),.097f+.024f*Sin((i+1)*.72f),-.002f+i*.008f),.019f,oak,true);
                Ball(cheek+V(s*(.1f+i*.019f),.005f,-.017f+i*.008f),.013f,.013f,.013f,bronze);
            }
            for(int i=0;i<14;i++)Ball(p+V(.04f+s*(.192f+.007f*i),1.03f+i*.019f+s*.023f,-.09f),.232f-.016f*i,.081f,.19f-.012f*i,stone);
        }
        Ball(p+V(.04f,.834f,-.405f),.079f,.055f,.042f,bronze);
        for(int i=0;i<28;i++){
            float t=i*.091f;
            Ball(p+V(.383f*Sin(t),.09f+.029f*Sin(t*4),.42f*Cos(t)),.119f,.114f,.12f,stone);
        }
        for(int i=0;i<32;i++)Ball(p+Rad(i)*(.28f+R()*.19f),.12f,.044f+R()*.06f,.09f,moss);
        Use(K.Cat,"摸摸小石猫",p+U*.59f,V(.88f,1.27f,.88f),true).pivot=group.transform;
    }
    static void Details(){
        Begin("Garden keepsakes");
        foreach(int s in signs){
            var pot=Ground(-5+s*4.5f,2.31f);
            Rod(pot,pot+U*.5f,.59f,oak,true);
            for(int i=0;i<15;i++)Rod(pot+Rad(i*.419f)*.28f,pot+Rad(i*.419f)*.28f+U*.51f,.082f,oak,true);
            Bed(pot+U*.49f,52,.27f,.82f,false);
            Use(K.Water,"给花浇水",pot+U*.48f,V(.85f,1,.85f));
            Use(K.Water,"给花浇水",V(-5+s*3.879f,1.53f,5.1f),V(1.61f,.59f,.55f));
            Use(K.Lights,"开关庭院灯",V(s<0?0:12,1.46f,1.14f),V(.7f,1.16f,.67f));
            Use(K.Seat,"坐下烤火",s<0?V(-4.84f,.68f,-1.64f):V(-2.96f,.68f,-.3f),V(2.16f,1,.74f),true).transform.Rotate(0,s<0?-69:8,0);
            for(int i=0;i<62;i++){
                float z=-17+i*.33f;
                var p=Ground(PathX(z)+s*(.78f+R()*.14f),z);
                Stone(p,.18f,.13f,.24f,i*13);
                for(int j=0;j<3;j++)Ball(p+Rad(j*2.1f)*.089f+U*.08f,.11f,.028f,.12f,leaf);
            }
            for(int i=0;i<8;i++){
                var p=Ground(s<0?.75f:11.42f,(i%2==0?.62f:3.37f)+.28f*Sin(i));
                Bed(p,43,.54f,.84f);
            }
        }
        var can=V(-6.03f,0,3.31f);
        Rod(can,can+U*.34f,.37f,leaf,true);Rod(can+.1f*U,can+V(.42f,.41f,0),.067f,leaf,true);
        Ball(can+V(.42f,.41f,0),.15f,.06f,.14f,bronze,39);
        for(int i=0;i<12;i++)Rod(can+V(.18f*Cos(i*.262f),.32f+.18f*Sin(i*.262f),0),can+V(.18f*Cos((i+1)*.262f),.32f+.18f*Sin((i+1)*.262f),0),.025f,bronze,true);
        Use(K.Water,"给花浇水",can+U*.26f,V(.66f,.55f,.52f));
        Begin("Chimes");group.transform.position+=V(-7,3.03f,2.34f);Use(K.Chime,"敲风铃",V(.14f,-.52f,0),V(.68f,1,.55f)).pivot=group.transform;
        for(int i=0;i<5;i++){
            var a=V(i*.073f,0,0);
            Rod(a,a-U*.36f,.009f,bronze);
            Rod(a-U*.36f,a-U*(.58f+.058f*i),.036f,bronze,true);
        }
        Begin("Trail marker");B(V(.84f,1.32f,-.874f),1,.32f,.08f);
        var sign=new GameObject("Trail").AddComponent<TextMesh>();
        sign.transform.position=V(.84f,3.32f,-.92f);sign.text="POND  →";sign.anchor=TextAnchor.MiddleCenter;sign.fontSize=64;sign.characterSize=.032f;
        Use(K.Fire,"开关篝火",V(-3,.5f,-2),V(1.45f,1.25f,1.42f),true);
        Use(K.Tea,"喝一口热茶",V(-10,1,0),V(2.32f,.65f,1.1f));
        Use(K.Lights,"开关庭院灯",V(-5,2.72f,3.08f),V(.68f,.77f,.71f));
        Use(K.Lights,"开关庭院灯",V(-7.23f,2.33f,5.38f),V(.65f,.58f,.55f));
        for(int i=-5;i<=5;i++)Use(K.Fish,"池塘喂鱼",V(6,-.17f,1+i*1.32f),V(9.98f*Sqrt(1-i*i/36f),.05f,1.32f));
        Mist(V(6,.26f,1),true);
    }
    static Mesh pillow;
    static void Cushion(Vector3 p,Material cloth,float angle){
        if(!pillow){
            pillow=Object.Instantiate(shapes[PrimitiveType.Sphere]);
            var v=pillow.vertices;
            float Curve(float f)=>.5f*Sign(f)*Pow(Abs(f*2),.57f);
            for(int j=0;j<v.Length;j++)v[j]=V(Curve(v[j].x),Curve(v[j].y),v[j].z);
            pillow.vertices=v;pillow.RecalculateNormals();pillow.RecalculateTangents();
        }
        if(!batches.ContainsKey(cloth))batches[cloth]=new();
        batches[cloth].Add(new CombineInstance{mesh=pillow,transform=Matrix4x4.TRS(p,Quaternion.Euler(9,0,angle),V(.54f,.54f,.33f))});
    }
    static void VerifyHouse(){
        Physics.SyncTransforms();
        var actions=Object.FindObjectsByType<Home3DInteractable>();
        if(actions.Select(a=>a.action).Distinct().Count()!=System.Enum.GetValues(typeof(K)).Length)throw new System.Exception("Missing actions");
        if(!Physics.Raycast(V(-5,4.15f,4.5f),Z,out var hit,2,1<<9)||hit.collider.gameObject!=door.gameObject)
            throw new System.Exception("Door cannot be targeted");
        door.pivot.localRotation=Quaternion.Euler(0,-97,0);
        Physics.SyncTransforms();
        for(int i=0;i<32;i++){
            var p=V(-5,3.9f,4.3f+i*.1f);
            if(Physics.CheckSphere(p,.21f,1<<9)||!Physics.Raycast(p,-U,2,1<<8))
                throw new System.Exception("Blocked entry "+p);
        }
        Debug.Log($"HOME_ENTRY_OK 32 samples, {actions.Length} targets, all actions");
    }
    static void Interior(){
        Begin("Cottage • hearth room");
        var coral=Dye("Rose linen","AB6555",paint);
        var blue=Dye("Duck egg","698D80",paint);
        var gold=Dye("Saffron","C8985E",paint);
        var cream=Dye("Flax","FFF0D5",paint);
        var shade=Dye("Lamp silk","FFD58D",null,2.4f);
        var ink=Dye("Enamel","253135");
        Weave(blue,coral,gold,cream);
        foreach(var pos in new[]{Q(-2,1.8f,.72f),Q(2,1.75f,.8f),Q(-3.63f,1.58f,7.71f),Q(-.21f,1.54f,7.44f),Q(5.15f,1.8f,6.32f),Q(-5.52f,1.72f,2.51f)})Skylight(pos,5.8f);
        var books=new[]{coral,leaf,blue,gold,trim,ink};
        Vector3 P(float x,float y,float z)=>Q(x,y,z);
        void RoomLight(Vector3 pos,float power,bool shadow=false){
            var l=new GameObject("Candlelight").AddComponent<Light>();
            l.transform.SetParent(group.transform,false);l.transform.localPosition=pos;l.type=LightType.Point;l.range=shadow?9:5.1f;
            l.intensity=power*1.07f;l.useColorTemperature=true;l.colorTemperature=shadow?3450:3020;
            if(shadow){l.shadows=LightShadows.Soft;l.shadowBias=.027f;l.shadowNormalBias=.23f;}
        }
        void LampAt(Vector3 p,float h){
            Rod(p,p+U*.045f,.29f,bronze,true);
            Rod(p,p+U*h,.042f,bronze,true);
            for(int i=0;i<12;i++)Rod(p+U*(h+i*.026f),p+U*(h+i*.026f+.027f),.43f-i*.012f,shade,true);
            Ball(p+U*(h+.34f),.065f,.075f,.065f,bronze);
            RoomLight(p+U*(h-.07f),.72f);
        }
        void Pot(Vector3 p,float s=1){
            Ball(p+U*.13f*s,.27f*s,.3f*s,.27f*s,blue);
            Rod(p+.19f*s*U,p+.32f*s*U,.13f*s,trim,true);
            Bed(p+.29f*s*U,18,.09f*s,.65f*s,false);
            for(int i=-2;i<=2;i++)Ball(p+V(i*.057f,.418f,.04f*Sin(i))*s,.086f*s,.31f*s,.091f*s,leaf,-i*27);
        }
        void Table(Vector3 p,float w,float d,float h){
            B(p+U*(h-.034f),w,.068f,d,boards[1]);
            B(p+U*(h-.085f),w-.072f,.039f,d-.072f,oak);
            foreach(int i in signs)foreach(int j in signs)Turn(p+V(i*(w*.5f-.071f),0,j*(d*.5f-.071f)),p+V(i*(w*.5f-.103f),h-.073f,j*(d*.5f-.103f)),.076f);
            Block(p+U*.6f,V(w,1.4f,d));
        }
        void Cup(Vector3 p){
            Rod(p,p+.018f*U,.21f,porcelain,true);Rod(p,p+.14f*U,.137f,porcelain,true);
            Rod(p+.14f*U,p+.144f*U,.116f,oak,true);
            Ball(p+V(.084f,.08f,0),.072f,.077f,.024f,porcelain);
            var steam=new GameObject("Tea steam").AddComponent<ParticleSystem>();
            steam.transform.SetParent(group.transform,false);steam.transform.localPosition=p+U*.15f;
            steam.transform.localRotation=Quaternion.Euler(-90,0,0);steam.Stop();
            var main=steam.main;main.startLifetime=1.35f;main.startSpeed=.105f;main.startSize=.042f;
            var shape=steam.shape;shape.radius=.021f;shape.angle=7;
            var emission=steam.emission;emission.rateOverTime=3;
            steam.GetComponent<ParticleSystemRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(MatDir+"/Chimney.mat");
        }
        void Stack(Vector3 p){
            for(int i=0;i<3;i++){
                B(p+U*(i*.061f+.03f),.33f,.059f,.22f,books[i],0,9*i);
                B(p+U*(i*.061f+.03f)-.005f*Z,.323f,.043f,.221f,trim,0,9*i);
            }
        }
        // Pendant and timber ceiling
        FitRooms(blue,coral,gold,cream,ink,shade,RoomLight,Pot,Chair,LampAt);
        Begin("Cottage • living room");
        group.transform.position+=Q(.24f,0,2.18f);group.transform.rotation=Quaternion.Euler(0,90,0);
        // Patterned pile with fringe
        var rug=V(0,.014f,-.68f);
        for(int i=0;i<6;i++)B(rug+U*.004f*i,3.51f-i*.13f,.018f,2.48f-i*.13f,new[]{coral,gold,blue,cream,gold,coral}[i]);
        foreach(int s in signs){
            for(int i=0;i<50;i++)B(rug+V(s*1.79f,.01f,-1.19f+i*.048f),.15f,.016f,.022f,cream);
            for(int i=0;i<15;i++)B(rug+V(-1.41f+i*.2f,.031f,s*.98f),.083f,.012f,.083f,cream,0,45);
        }
        for(int i=-3;i<=3;i++)for(int j=-1;j<=1;j++)B(rug+V(i*.38f,.032f,j*.37f),.167f,.013f,.167f,(i+j)%2==0?gold:cream,0,45);
        var living=group.transform;var origin=living.position;var angle=living.rotation;
        Begin("Cottage • Sofa");group.transform.SetPositionAndRotation(origin,angle);
        var couch=Vector3.zero;
        Piece("sofa_03",couch+U*.054f,2.58f,180);Use(K.Sofa,"坐沙发",couch+U*.54f,V(2.55f,1.02f,.91f),true);
        Begin("Cottage • Floor lamp");group.transform.SetPositionAndRotation(origin,angle);
        LampAt(V(-1.58f,0,-.66f),1.49f);
        Begin("Cottage • Coffee table");group.transform.SetPositionAndRotation(origin,angle);
        var tea=V(0,0,-1.29f);
        Piece("modern_coffee_table_01",tea+U*.056f,1.36f);Block(tea+U*.25f,V(1.36f,.50f,.68f));
        PlaceKettle(Piece("tea_set_01",tea+U*.50f,.81f).transform);Use(K.Tea,"喝一口热茶",tea+U*.606f,V(1.22f,.24f,.59f));
        // Bookcase, framed botanical prints and writing nook
        Begin("Cottage • study");
        var lounge=Q(2.35f,0,6.52f);Piece("mid_century_lounge_chair",lounge,.98f,-104);Use(K.Chair,"坐下读书",lounge+U*.51f,V(.96f,1.02f,1.14f),true).transform.Rotate(0,-104,0);LampAt(lounge+Z*.79f,1.45f);
        var shelf=Q(1.32f,0,8.13f);
        Use(K.Book,"翻阅藏书",shelf+U-Z*.32f,V(2.2f,2,.34f));Block(shelf+U,V(2.15f,2.6f,.56f));
        B(shelf+U*1.23f+Z*.22f,2.1f,2.46f,.075f,oak);
        for(int i=-1;i<=1;i++)B(shelf+X*i+U*1.23f,.08f,2.46f,.49f);
        for(int j=0;j<=5;j++){
            var p=shelf+U*(.08f+.47f*j);
            B(p,2.14f,.078f,.55f);
            foreach(int s in signs){
                var q=p+X*.5f*s+U*.04f;
                if(j==5||j==3&&s==1||j==1&&s<0){Pot(q,.86f);continue;}
                for(int i=0;i<10;i++){
                    float h=.22f+R()*.19f;
                    var b=q+X*(i-4.5f)*.086f;
                    B(b+U*h*.5f,.079f,h,.31f,books[(int)(R()*6)]);
                    B(b+U*h*.78f-Z*.157f,.065f,.016f,.01f,bronze);
                }
            }
        }
        Begin("Cottage • Writing desk");var desk=Q(-2.05f,0,8.05f);
        Table(desk,1.71f,.76f,.78f);LampAt(desk+V(-.53f,.78f,0),.41f);
        Notebook(desk+V(0,.805f,0),cream,ink);Stack(desk+V(.51f,.78f,.1f));B(desk+U*.789f,.45f,.012f,.31f,cream,0,12);
        void Chair(Vector3 p,int side){Piece("dining_chair_02",p,.46f,side>0?180:0);var a=Use(K.Chair,"坐在椅子上",p+U*.52f,V(.47f,1.04f,.55f),true);if(side>0)a.transform.localRotation=Quaternion.Euler(0,180,0);}
        Use(K.Book,"读日记",desk+U*.86f,V(2,.44f,.89f));Chair(desk-Z*.77f,-1);
        for(int i=0;i<4;i++){
            var p=i<2?Q(-5.73f+i*.786f,1.71f,8.269f):Q(-.61f+(i-2)*.82f,1.63f,4.081f);
            B(p,.72f,.94f,.08f);B(p-Z*.05f,.64f,.86f,.04f,cream);
            B(p-Z*.08f,.53f,.73f,.018f,Landscape(i));
        }
        var clock=Q(2.58f,2.01f,4.09f);
        Rod(clock,clock-Z*.12f,.76f,oak,true);clock-=Z*.13f;
        Rod(clock,clock-Z*.03f,.65f,cream,true);
        for(int i=0;i<12;i++)B(clock+V(.27f*Cos(i*PI/6),.27f*Sin(i*PI/6),-.04f),.053f,.017f,.02f,oak,i*30);
        Clockwork(clock,ink);
        // Rest corner
        Begin("Cottage • bedroom");
        var reading=Q(-2.42f,0,5.88f);
        Piece("mid_century_lounge_chair",reading,.89f,-46);
        Use(K.Chair,"坐在阅读角",reading+U*.5f,V(.91f,1.04f,.98f),true).transform.Rotate(0,-46,0);
        LampAt(reading+V(.69f,0,-.24f),1.34f);
        var low=reading+V(-.96f,0,.26f);
        Piece("round_wooden_table_02",low,.51f,0,.48f);Block(low+U*.45f,V(.51f,.92f,.51f));
        Stack(low+U*.48f);
        var bed=Q(-4.87f,0,7.63f);Use(K.Bed,"躺下休息",bed+U*.63f,V(2,1,2.5f),true);
        var blanket=bed-Z*1.03f;B(blanket+U*.012f,3.46f,.022f,2.18f,blue);foreach(int i in signs)B(blanket+V(1.61f*i,.026f,0),.036f,.009f,2.1f,cream);
        Table(bed,1.72f,2.29f,.32f);B(bed+V(0,.7f,1.08f),1.81f,1.28f,.13f);
        Upholster(bed+U*.49f,V(1.71f,.29f,2.17f),cream);
        foreach(int s in signs)Upholster(bed+V(.427f*s,1.014f,.99f),V(.844f,.63f,.112f),gold);
        B(bed+V(0,.62f,-.32f),1.76f,.24f,1.62f,coral);
        Quilt(bed,coral);
        B(bed+V(0,.794f,-.79f),1.8f,.075f,.36f,gold);
        foreach(int s in signs)Upholster(bed+V(s*.413f,.782f,.701f),V(.806f,.32f,.534f),cream,-8,s*4,.56f);
        Begin("Cottage • Nightstand");Table(Q(-4.09f,0,7.97f),.72f,.69f,.59f);
        for(int i=0;i<2;i++){
            B(Q(-4.09f,.145f+i*.23f,7.97f),.66f,.218f,.67f);
            Ball(Q(-4.09f,.145f+i*.23f,7.77f),.064f,.064f,.064f,bronze);
        }
        LampAt(Q(-4.09f,.59f,7.97f),.33f);
        Begin("Cottage • kitchen and laundry");
        for(int i=0;i<4;i++){
            var p=i==0?Q(5.98f,0,2.78f):Q(5.96f,0,6.6f)+Z*(i-2)*.75f;
            var unit=group.transform;Begin("Cottage • base cabinets "+i);group.transform.position+=p;group.transform.localScale=V(1,.92f,1);p=Vector3.zero;B(p+U*.45f,.79f,.9f,.735f,i==0?trim:leaf);B(p+U*.94f,.91f,.09f,.75f,porcelain);
            Galley(p,i,ink);
            if(i==0){Rod(p+U*.4f,p+V(-.45f,.4f,0),.55f,trim,true);Rod(p+U*.4f,p+V(-.46f,.4f,0),.43f,ink,true);}
            if(i==2){
                Rod(p+U*.98f,p+U*1.02f,.52f,ink,true);
                Ball(p+U*1.18f,.42f,.39f,.42f,coral);Rod(p+U*1.36f,p+U*1.4f,.29f,bronze,true);
                Rod(p+U*1.19f,p+V(-.32f,1.38f,0),.09f,coral,true);
                for(int k=0;k<12;k++)Rod(p+V(.19f*Cos(k*.262f),1.28f+.31f*Sin(k*.262f),0),p+V(.19f*Cos((k+1)*.262f),1.28f+.31f*Sin((k+1)*.262f),0),.03f,ink,true);
            }
            if(i==3)Pot(p+U*.99f);
        }
        Begin("Cottage • counters");Use(K.Wash,"洗衣服",Q(5.71f,.53f,2.78f),V(.23f,.88f,.81f));Block(Q(5.98f,.62f,2.78f),V(.84f,1.4f,.74f));
        Block(Q(5.96f,.62f,6.6f),V(.84f,1.4f,2.24f));
        var prep=Q(5.96f,0,6.6f)-Z*1.72f;
        B(prep+U*.43f,.79f,.86f,1.186f,leaf);B(prep+U*.86f,.91f,.08f,1.186f,porcelain);
        Block(prep+U*.57f,V(.82f,1.2f,1.18f));
        B(prep+U*.917f,.4f,.031f,.51f,boards[0],yaw:12);
        for(int i=0;i<4;i++){var jar=prep+V(.24f,.91f,-.36f+i*.22f);Rod(jar,jar+U*(.21f+.03f*i),.129f,cream,true);Rod(jar+U*(.21f+.03f*i),jar+U*(.241f+.03f*i),.135f,oak,true);}
        Begin("Cottage • Dining set");var table=Q(4.29f,0,6.54f);
        Piece("round_wooden_table_02",table,1.15f,0,.78f);Block(table+U*.55f,V(.99f,1.1f,.99f));
        foreach(int s in signs){Chair(table+Z*s*.839f,s);Cup(table+V(.19f*s,.78f,.28f*s));}
        Piece("potted_plant_04",table+U*.78f,.245f);
        Use(K.Tea,"喝一口热茶",table+U*.95f,V(1.13f,.4f,.97f));
        // Pleated voile
        var silk=Dye("Voile","FFEAC9",cream);
        silk.SetFloat("_Surface",1);silk.SetFloat("_SrcBlend",5);silk.SetFloat("_DstBlend",10);silk.SetFloat("_ZWrite",0);
        silk.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");silk.renderQueue=3000;silk.color=new Color(1,.91f,.79f,.53f);
        foreach(int s in signs)foreach(int j in signs){
            Begin("Voile");
            var p=P(s*2.155f+j*.56f,2.6f,.18f);
            group.transform.position+=p;group.AddComponent<Home3DVoile>();Use(K.Curtain,"开合窗帘",-U,V(.7f,2,.31f));
            for(int i=-5;i<=5;i++)B(V(i*.056f,-1,.049f*Cos(i*2)),.085f,2,.023f,silk,0,i%2==0?36:-36);
        }
        Begin("Window trim");
        foreach(int s in signs)Rod(P(s*2.155f-1,2.64f,.22f),P(s*2.155f+1,2.64f,.22f),.046f,bronze,true);
    }
}
