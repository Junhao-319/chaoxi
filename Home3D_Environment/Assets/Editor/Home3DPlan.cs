using UnityEngine;
using static UnityEngine.Mathf;

public static partial class Home3DShowcaseBuilder {
    // Local plan = the original 12 x 8 footprint at 1.05, then the cottage's 2.7 XZ and 1.08 Y scale.
    // Origin sits at the centre of the front wall. Positive z goes towards the back garden.
    static bool furnishing;
    static Vector3 Q(float x,float y,float z)=>furnishing?V(2.7f*x-5,y+.5886f,6+2.7f*z):V(x-4,y+.545f,6+z);
    static Material wainscot,limestone,linenWhite;
    static void PlanShell(){
        wainscot=Dye("Sea salt panelling","739895",oak);
        limestone=Dye("Honed limestone","C4C1AC",paint);
        linenWhite=Dye("Limewash","FFF3D9",paint);
        B(Q(0,-.061f,4.2f),12.6f,.08f,8.4f,oak,walk:true);
        // Keep the substrate continuous at the sill. Terrace floor is supported on piers over the bank.
        B(Q(-1.575f,-.315f,4.2f),9.55f,.58f,8.5f,rock);
        B(Q(4.725f,-.315f,5.25f),3.19f,.58f,6.36f,rock);
        foreach(float x in new[]{3.25f,4.68f,6.18f})Rod(Q(x,-1.74f,.12f),Q(x,-.06f,.12f),.25f,rock,true);
        B(Q(4.73f,-.15f,.04f),3.24f,.25f,.21f,oak);
        for(int row=0;row<42;row++){
            float z=.1f+row*.2f;
            float x=z<4.2f?-3.15f:-6.3f;
            for(int k=0;x<3.149f;k++){
                float stop=Min(3.15f,x+(k==0?1.15f+.64f*(row%3):2.4f));
                if(3.15f-stop<.42f)stop=3.15f;
                B(Q((x+stop)/2,-.018f,z),stop-x-.004f,.036f,.197f,boards[(row+k*3)%4]);
                x=stop;
            }
        }
        foreach(int s in signs)for(int x=0;x<7;x++)for(int z=0;z<(s<0?10:20);z++)
            B(Q(s*(3.375f+.45f*x),-.019f,.21f+.42f*z),.445f,.038f,.415f,(x+z)%4==0?trim:limestone);
        // A run is split into solid sections by real portal or window openings.
        void Run(bool vertical,float fixedAt,float start,float end,float height,params (float centre,float width,bool window)[] gaps){
            Vector3 At(float u,float y)=>vertical?Q(fixedAt,y,u):Q(u,y,fixedAt);
            void Part(float u,float y,float len,float h,float depth,Material m,bool solid=false){
                if(len<=.001f)return;
                var sz=vertical?V(depth,h,len):V(len,h,depth);
                B(At(u,y),sz.x,sz.y,sz.z,m);
                if(solid)Block(At(u,y),sz,"Wall");
            }
            void Wall(float lo,float hi){
                float u=(lo+hi)/2,len=hi-lo;
                Part(u,height*.5f,len,height,.136f,linenWhite,true);
                Part(u,.067f,len,.134f,.175f,oak);
                Part(u,.37f,len,.49f,.146f,wainscot);
                Part(u,.619f,len,.041f,.176f,oak);
                Part(u,height-.09f,len,.18f,.196f,oak);
            }
            float cursor=start;
            foreach(var g in gaps){
                float a=g.centre-g.width/2,b=g.centre+g.width/2;
                Wall(cursor,a);cursor=b;
                float top=g.window?2.36f:2.23f;
                Part(g.centre,(height+top)/2,g.width,height-top,.136f,linenWhite);
                Part(g.centre,top,g.width+.18f,.115f,.213f,oak);
                foreach(int s in signs){
                    Part(g.centre+s*g.width*.5f,top/2,.082f,top,.203f,oak);
                    Part(g.centre+s*(g.width*.5f+.055f),top/2,.031f,top,.173f,trim);
                }
                if(!g.window){
                    Part(g.centre,.009f,g.width,.018f,.21f,bronze);
                    continue;
                }
                Part(g.centre,.39f,g.width,.78f,.136f,linenWhite);
                Part(g.centre,.778f,g.width+.14f,.078f,.34f,oak);
                Part(g.centre,1.57f,g.width,1.57f,.032f,glass);
                Block(At(g.centre,1.1f),vertical?V(.12f,2.2f,g.width):V(g.width,2.2f,.12f),"Window");
                for(int i=-1;i<=1;i++)Part(g.centre+i*g.width*.25f,1.56f,.034f,1.57f,.087f,trim);
                foreach(float y in new[]{1.45f,1.99f})Part(g.centre,y,g.width,.04f,.091f,trim);
            }
            Wall(cursor,end);
        }
        // Living room faces the stone path. The veranda and the utility balcony connect through a second opening.
        Run(true,-3.15f,0,4.2f,3.25f);
        Run(true,3.15f,0,4.2f,3.25f,(1.05f,1.27f,false));
        Run(false,4.2f,-6.3f,6.3f,3.25f,(-4.74f,1.04f,false),(-2.39f,1.12f,false),(1.28f,1.15f,false),(4.36f,1.12f,false));
        Run(true,-1.05f,4.2f,8.4f,3.25f);
        Run(true,3.15f,4.2f,8.4f,3.25f,(5.04f,1.04f,false));
        Run(false,2.1f,3.15f,6.3f,2.57f,(4.36f,1.12f,false));
        Run(false,8.4f,-6.3f,6.3f,2.58f,(-3.63f,1.82f,true),(-.31f,1.02f,true),(4.65f,1.42f,true));
        Run(true,-6.3f,0,8.4f,2.57f,(2.35f,1.2f,true),(6.26f,1.53f,true));
        Run(true,6.3f,2.1f,8.4f,2.57f,(3.16f,1.62f,true),(6.55f,1.53f,true));
        Run(false,0,-6.3f,-3.15f,2.57f,(-4.64f,1.32f,true));
        // Original rose window, door and shutters are retained in House().
        foreach(int s in signs){
            void Front(float x,float y,float w,float h)=>B(Q(x*s,y,0),w,h,.17f,paint);
            Front(1.06f,1.175f,.8f,2.35f);
            Front(3.005f,1.175f,.31f,2.35f);
            Front(2.155f,.325f,1.41f,.65f);
            Front(1.58f,2.805f,3.16f,.91f);
            Block(Q(1.91f*s,1.21f,0),V(2.49f,2.42f,.18f),"Front wall");
            B(Q(s*.732f,1.18f,.094f),.135f,2.36f,.096f,trim);
            foreach(int j in signs)B(Q(s*2.155f+j*.695f,1.5f,-.05f),.103f,1.81f,.37f,trim);
            B(Q(s*2.155f,.642f,.02f),1.64f,.082f,.47f,trim);
        }
        B(Q(0,2.39f,-.118f),1.68f,.14f,.34f,trim);
        B(Q(0,.006f,0),1.39f,.025f,.34f,bronze);
        for(int i=0;i<=14;i++)B(Q(3.19f+i*.219f,.46f,0),.054f,.92f,.056f,trim);
        for(int i=0;i<=9;i++)B(Q(6.3f,.46f,i*.227f),.054f,.92f,.056f,trim);
        Block(Q(4.73f,.67f,0),V(3.25f,1.35f,.12f));Block(Q(6.3f,.67f,1.05f),V(.12f,1.35f,2.12f));
        B(Q(4.73f,.93f,0),3.25f,.102f,.115f,oak);
        B(Q(6.3f,.93f,1.05f),.115f,.102f,2.12f,oak);
        foreach(float x in new[]{3.15f,4.72f,6.3f})B(Q(x,1.29f,0),.138f,2.58f,.14f,oak);
        // Separate roof renderers permit a true cutaway without moving furniture or the player's body.
        Begin("Lift roof");
        B(Q(0,3.28f,4.2f),8.06f,.105f,8.55f,paint);
        for(int i=0;i<10;i++)B(Q(0,3.16f,.18f+i*.89f),8,.185f,.145f,oak);
        foreach(int s in signs){
            B(Q(s*3.976f,2.931f,4.2f),.092f,.742f,8.411f,oak);
            B(Q(s*5.12f,2.86f,4.2f),3.32f,.166f,9.58f,tile,-s*13);
            B(Q(s*5.12f,2.75f,4.2f),3.35f,.095f,9.61f,oak,-s*13);
            B(Q(s*6.69f,2.47f,4.2f),.124f,.17f,9.64f,trim);
            B(Q(s*5.11f,2.59f,4.2f),2.43f,.085f,8.54f,paint);
            foreach(float z in new[]{0f,2.1f,4.2f,8.4f}){
                if(s<0&&z==2.1f)continue;
                B(Q(s*3.57f,2.92f,z),.88f,.7f,.152f,paint);
                for(int j=0;j<12;j++)B(Q(s*(4.1f+.19f*j),2.55f,z),.194f,1.04f-j*.08f,.144f,paint);
            }
            var drain=Q(s*6.77f,2.43f,8.44f);
            Rod(drain-Z*8.92f,drain+Z*.51f,.118f,bronze,true);
            var elbow=Q(s*6.44f,2.15f,8.44f);
            Rod(drain,elbow,.09f,bronze,true);Rod(elbow,elbow-U*2.64f,.09f,bronze,true);
            for(int j=0;j<4;j++)Rod(elbow-U*j*.72f,elbow-U*(j*.72f+.05f),.121f,bronze,true);
        }
        B(Q(0,2.92f,8.4f),8,.73f,.174f,paint);
    }
}
