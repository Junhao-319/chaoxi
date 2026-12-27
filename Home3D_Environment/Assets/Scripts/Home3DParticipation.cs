using UnityEngine;
using System.Collections.Generic;
using K=Home3DInteractable.Kind;

// Camera-local registry. A character adapter can reserve a second slot without depending on a rig.
public sealed class Home3DParticipation:MonoBehaviour {
    public readonly struct Anchor {
        public readonly Pose pose, approach;
        public readonly float clearance;
        public Anchor(Pose p, Pose step, float space){pose=p;approach=step;clearance=space;}
    }
    readonly Dictionary<(Home3DInteractable,int),Transform> owners=new();
    public event System.Action<Home3DInteractable,int,Transform> Changed;
    public int Capacity(Home3DInteractable a)=>a.action is K.Sofa or K.Swing or K.Bed or K.Seat?2:1;
    public bool Describe(Home3DInteractable a,int index,out Anchor result){
        result=default;
        if(!a||index<0||index>=Capacity(a))return false;
        var facing=a.action switch{
            K.Sofa=>-90f,K.Swing or K.Bed=>180f,K.Scope=>-90f,
            K.Seat=>Quaternion.LookRotation(new Vector3(-3,0,-2)-Vector3.Scale(a.transform.position,new Vector3(1,0,1))).eulerAngles.y,
            _=>a.transform.eulerAngles.y
        };
        var orientation=Quaternion.Euler(0,facing,0);
        var delta=Capacity(a)==2?(index==0?-.42f:.42f):0f;
        var origin=a.transform.position+orientation*Vector3.right*delta;
        var look=orientation*Vector3.forward;
        var approach=origin+look*(a.action==K.Bed?1.74f:.92f);
        if(a.action==K.Chair||a.action==K.Pavilion)approach=origin-look*.8f;
        bool resolved=false;
        bool SeatKind=a.action is K.Sofa or K.Swing or K.Bed or K.Seat or K.Chair or K.Pavilion or K.Scope;
        bool StandAt(Vector3 v,out Vector3 ground){
            float floor=Terrain.activeTerrain.SampleHeight(v);
            // Identical ground layer and sampling height as actual player controller.
            if(Physics.Raycast(new Vector3(v.x,4.4f,v.z),Vector3.down,out var hit,5,1<<8))floor=Mathf.Max(floor,hit.point.y);
            ground=new Vector3(v.x,floor,v.z);
            return floor>=1.78f&&!Physics.CheckCapsule(ground+Vector3.up*.31f,ground+Vector3.up*1.58f,.24f,1<<9,QueryTriggerInteraction.Ignore);
        }
        // Bed slots have two poses but a shared room approach. Discover the main usable floor component
        // at the true bed floor level rather than selecting a clear isolated strip next to the mattress.
        const int sideN=23;const float cell=.32f;int[] zones=null;Vector3[] groundPoints=null;int mainZone=0;
        if(a.action==K.Bed){
            StandAt(a.transform.position,out var bedFloor);
            zones=new int[sideN*sideN];groundPoints=new Vector3[zones.Length];
            for(int z=0;z<sideN;z++)for(int x=0;x<sideN;x++){
                int i=z*sideN+x;var p=a.transform.position+new Vector3((x-sideN/2)*cell,0,(z-sideN/2)*cell);
                bool clear=StandAt(p,out groundPoints[i]);if(!clear||Mathf.Abs(groundPoints[i].y-bedFloor.y)>.23f)zones[i]=-1;
            }
            int serial=0,biggest=0;var q=new Queue<int>();
            for(int i=0;i<zones.Length;i++){
                if(zones[i]!=0)continue;int size=0;zones[i]=++serial;q.Enqueue(i);
                while(q.Count>0){int from=q.Dequeue();size++;
                    foreach(int off in new[]{1,-1,sideN,-sideN}){
                        int to=from+off;if(to<0||to>=zones.Length||zones[to]!=0||Mathf.Abs(to%sideN-from%sideN)>1)continue;
                        if(!StandAt((groundPoints[from]+groundPoints[to])*.5f,out var mid)||Mathf.Abs(mid.y-bedFloor.y)>.23f)continue;
                        zones[to]=serial;q.Enqueue(to);
                    }
                }
                if(size>biggest){biggest=size;mainZone=serial;}
            }
        }
        bool InMainBedAisle(Vector3 p){
            if(zones==null)return true;
            for(int i=0;i<zones.Length;i++)if(zones[i]==mainZone&&Vector3.Distance(p,groundPoints[i])<=.37f&&StandAt((p+groundPoints[i])*.5f,out var mid)&&Mathf.Abs(mid.y-p.y)<.22f)return true;
            return false;
        }
        if(SeatKind){
            // A realistic approach from the front first. Test farther/side aisles when a coffee table, wall,
            // bed cabinet or another chair occupies the old fixed distance. Prefer connected-looking open space.
            var radii=a.action==K.Bed?new[]{1.38f,1.65f,1.92f,2.19f,2.46f,2.73f}:new[]{.83f,1.08f,1.33f,1.58f,1.83f,2.08f,2.33f,2.58f,2.83f};
            float best=float.MaxValue;
            foreach(float d in radii)foreach(float angle in new[]{0f,45f,-45f,90f,-90f,135f,-135f,180f}){
                var forward=Quaternion.Euler(0,angle,0)*look;
                var side=Vector3.Cross(Vector3.up,forward);
                if(!StandAt(origin+forward*d,out var test))continue;
                // Reject an isolated toe-sized pocket between real furniture members or behind a bed.
                bool outward=StandAt(test+forward*.36f,out var ext)&&Mathf.Abs(ext.y-test.y)<.34f;
                bool left=StandAt(test+side*.27f,out var side1)&&Mathf.Abs(side1.y-test.y)<.32f;
                bool right=StandAt(test-side*.27f,out var side2)&&Mathf.Abs(side2.y-test.y)<.32f;
                if(!outward||!left&&!right)continue;
                if(a.action==K.Bed){
                    int openArcs=0;
                    foreach(float around in new[]{0f,45f,-45f,90f,-90f,135f,-135f,180f}){
                        var v=Quaternion.Euler(0,around,0)*forward;
                        if(StandAt(test+v*.34f,out var q1)&&StandAt(test+v*.67f,out var q2)&&Mathf.Abs(q2.y-test.y)<.32f&&StandAt(test+v*1.0f,out var q3)&&Mathf.Abs(q3.y-test.y)<.32f)openArcs++;
                    }
                    // A narrow bedside pocket behind a wardrobe or between mattress and wall is not an accessible aisle.
                    if(openArcs<3||!InMainBedAisle(test))continue;
                }
                float value=d+Mathf.Abs(angle)*.009f+(left&&right?0:.18f);
                if(value>=best)continue;
                approach=test;best=value;resolved=true;
            }
        }else{
            // Non-seating actions keep their existing local search behavior.
            for(int i=0;i<8;i++){
                var test=origin+Quaternion.Euler(0,i*45,0)*(approach-origin);
                if(!StandAt(test,out var floor))continue;
                approach=floor;resolved=true;break;
            }
        }
        if(!resolved)return false;
        result=new Anchor(new Pose(origin,orientation),new Pose(approach,Quaternion.LookRotation(Vector3.ProjectOnPlane(origin-approach,Vector3.up))),.48f);
        return true;
    }
    public bool Reserve(Home3DInteractable a,int i,Transform actor){
        if(!actor||i<0||i>=Capacity(a))return false;
        if(owners.TryGetValue((a,i),out var owner)&&owner)return owner==actor;
        owners[(a,i)]=actor;Changed?.Invoke(a,i,actor);return true;
    }
    public void Release(Home3DInteractable a,int i,Transform actor){
        if(owners.TryGetValue((a,i),out var owner)&&owner==actor){owners.Remove((a,i));Changed?.Invoke(a,i,null);}
    }
}

