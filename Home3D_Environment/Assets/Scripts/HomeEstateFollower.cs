using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

// Collision-aware movement for the environment companion adapter. It never changes a character rig.
public sealed class HomeEstateFollower {
    const float Cell=.4f;
    readonly List<Vector3> path=new();readonly List<Vector3> crumbs=new();
    int pathIndex;float planDelay;Vector3 plannedGoal,lastPlayer;bool havePlayer;
    public int Plans {get;private set;}
    public int SuccessfulPlans {get;private set;}
    public int RejectedSegments {get;private set;}
    static float FlatDistance(Vector3 a,Vector3 b)=>Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
    static bool Ground(Vector3 p,out Vector3 floor){bool clear=HomeEstateGrid.Ground(p,out float y);floor=new Vector3(p.x,y,p.z);return clear;}
    public static bool ClearSegment(Vector3 a,Vector3 b){
        if(!Ground(a,out var previous))return false;
        int n=Mathf.Max(1,Mathf.CeilToInt(FlatDistance(a,b)/.17f));
        for(int i=1;i<=n;i++){
            if(!Ground(Vector3.Lerp(a,b,i/(float)n),out var p)||Mathf.Abs(p.y-previous.y)>.28f)return false;
            previous=p;
        }
        return true;
    }
    public void Reset(){path.Clear();crumbs.Clear();pathIndex=0;planDelay=0;havePlayer=false;}
    List<Vector3> Goals(Vector3 actor,Transform player){
        var move=havePlayer?Vector3.ProjectOnPlane(player.position-lastPlayer,Vector3.up):Vector3.zero;
        Vector3 forward=move.sqrMagnitude>.00045f?move.normalized:Vector3.ProjectOnPlane(player.forward,Vector3.up).normalized;
        if(forward.sqrMagnitude<.01f)forward=Vector3.forward;
        var right=Vector3.Cross(Vector3.up,forward);var center=player.position;
        // Keep a moving companion beside/behind the actual travel line; choose a front-side position while idle.
        var preferred=move.sqrMagnitude>.00045f?new[]{-1.45f*forward+.7f*right,-1.45f*forward-.7f*right,1.35f*right,-1.35f*right,-1.82f*forward,1.5f*forward}:
           new[]{1.2f*forward+.95f*right,1.2f*forward-.95f*right,1.4f*right,-1.4f*right,-1.55f*forward,-1.1f*forward+.9f*right};
        var result=new List<Vector3>(preferred.Length);
        if(Ground(player.position,out var actualFloor)&&(crumbs.Count==0||FlatDistance(crumbs[^1],actualFloor)>.32f)){
            crumbs.Add(actualFloor);if(crumbs.Count>96)crumbs.RemoveAt(0);
        }
        // A recent physical breadcrumb is the natural goal through a doorway, not a point through its wall.
        if(move.sqrMagnitude>.00045f){
            float trail=0;
            for(int i=crumbs.Count-1;i>0;i--){trail+=FlatDistance(crumbs[i],crumbs[i-1]);if(trail<1.7f)continue;
                if(Ground(crumbs[i-1],out var earlier))result.Add(earlier);break;
            }
        }
        foreach(var offset in preferred){
            Vector3 dest=center+offset;
            if(FlatDistance(actor,dest)>19){dest=actor+Vector3.ClampMagnitude(Vector3.ProjectOnPlane(dest-actor,Vector3.up),17);}
            if(Ground(dest,out var p)&&!result.Any(g=>FlatDistance(g,p)<.18f))result.Add(p);
        }
        return result;
    }
    bool MakePath(Vector3 actor,List<Vector3> goals){
        Plans++;path.Clear();pathIndex=0;if(goals.Count==0)return false;
        float x0=Mathf.Floor((Mathf.Min(actor.x,goals.Min(a=>a.x))-3.6f)/Cell)*Cell;
        float z0=Mathf.Floor((Mathf.Min(actor.z,goals.Min(a=>a.z))-3.6f)/Cell)*Cell;
        int nx=Mathf.Min(72,Mathf.CeilToInt((Mathf.Max(actor.x,goals.Max(a=>a.x))+3.6f-x0)/Cell)+1);
        int nz=Mathf.Min(72,Mathf.CeilToInt((Mathf.Max(actor.z,goals.Max(a=>a.z))+3.6f-z0)/Cell)+1);
        int size=nx*nz;var gpos=new Vector3[size];var status=new byte[size];var parent=Enumerable.Repeat(-2,size).ToArray();var costs=Enumerable.Repeat(float.MaxValue,size).ToArray();
        int CellAt(Vector3 p)=>Mathf.Clamp(Mathf.RoundToInt((p.z-z0)/Cell),0,nz-1)*nx+Mathf.Clamp(Mathf.RoundToInt((p.x-x0)/Cell),0,nx-1);
        bool Probe(int i){
            if(status[i]>0)return status[i]==1;
            bool ok=Ground(new Vector3(x0+(i%nx)*Cell,0,z0+(i/nx)*Cell),out gpos[i]);status[i]=(byte)(ok?1:2);return ok;
        }
        int nearest(Vector3 target,Vector3? actual){
            int c=CellAt(target),best=-1;float d=float.MaxValue;
            for(int dz=-2;dz<=2;dz++)for(int dx=-2;dx<=2;dx++){
                int i=c+dx+dz*nx;if(i<0||i>=size||Mathf.Abs(i%nx-c%nx)>2||!Probe(i))continue;
                float m=FlatDistance(target,gpos[i]);if(m>.77f||m>=d||actual.HasValue&&!ClearSegment(actual.Value,gpos[i]))continue;
                best=i;d=m;
            }
            return best;
        }
        int start=nearest(actor,actor);if(start<0)return false;
        var destinations=new List<(int cell,float preference,Vector3 exact)>();
        for(int i=0;i<goals.Count;i++){
            int node=nearest(goals[i],goals[i]);if(node<0||destinations.Any(p=>p.cell==node))continue;
            destinations.Add((node,i*.18f,goals[i]));
        }
        if(destinations.Count==0)return false;
        float H(int a){float best=float.MaxValue;foreach(var e in destinations){int dx=Mathf.Abs(a%nx-e.cell%nx),dz=Mathf.Abs(a/nx-e.cell/nx);best=Mathf.Min(best,(dx+dz)*Cell+e.preference);}return best;}
        var heap=new List<(int i,float p)>();
        void Push(int i,float p){int k=heap.Count;heap.Add((i,p));while(k>0){int q=(k-1)/2;if(heap[q].p<=heap[k].p)break;(heap[k],heap[q])=(heap[q],heap[k]);k=q;}}
        (int i,float p) Pop(){var item=heap[0];var tail=heap[^1];heap.RemoveAt(heap.Count-1);if(heap.Count!=0){heap[0]=tail;int k=0;while(true){int q=k*2+1;if(q>=heap.Count)break;if(q+1<heap.Count&&heap[q+1].p<heap[q].p)q++;if(heap[k].p<=heap[q].p)break;(heap[k],heap[q])=(heap[q],heap[k]);k=q;}}return item;}
        costs[start]=0;parent[start]=-1;Push(start,H(start));int visited=0,chosen=-1;Vector3 exact=default;
        while(heap.Count>0&&visited<1550){
            var e=Pop();int a=e.i;if(e.p>costs[a]+H(a)+.001f)continue;visited++;
            foreach(var goal in destinations)if(a==goal.cell){chosen=a;exact=goal.exact;break;}
            if(chosen>=0)break;
            foreach(int off in new[]{1,-1,nx,-nx}){
                int b=a+off;if(b<0||b>=size||Mathf.Abs(b%nx-a%nx)>1||!Probe(b)||Mathf.Abs(gpos[b].y-gpos[a].y)>.48f)continue;
                float cost=costs[a]+Cell+.12f*Mathf.Abs(gpos[b].y-gpos[a].y);if(cost>=costs[b])continue;
                if(!ClearSegment(gpos[a],gpos[b]))continue;
                parent[b]=a;costs[b]=cost;Push(b,cost+H(b));
            }
        }
        if(chosen<0)return false;
        for(int i=chosen;i>=0;i=parent[i])path.Add(gpos[i]);path.Reverse();path.Add(exact);
        // Shortcut only through the same continuous physical capsule clearance. Do not cut corners through walls.
        for(int i=0;i+2<path.Count;){int far=Mathf.Min(i+7,path.Count-1);for(;far>i+1;far--)if(ClearSegment(path[i],path[far]))break;if(far>i+1)path.RemoveRange(i+1,far-i-1);i++;}
        plannedGoal=exact;SuccessfulPlans++;return true;
    }
    public bool Tick(Transform actor,Transform player,float dt){
        if(!actor||!player||dt<=0||!Ground(actor.position,out var floor))return false;
        var goals=Goals(floor,player);lastPlayer=player.position;havePlayer=true;planDelay-=dt;
        if(goals.Count==0)return true;Vector3 next=floor;bool direct=false;
        foreach(var g in goals){
            if(FlatDistance(floor,g)<2.8f&&ClearSegment(floor,g)){next=g;direct=true;break;}
        }
        if(direct){path.Clear();pathIndex=0;planDelay=.18f;}
        else{
            if(planDelay<=0&&(pathIndex>=path.Count||!goals.Any(g=>FlatDistance(g,plannedGoal)<1.35f)||!ClearSegment(floor,path[pathIndex]))){MakePath(floor,goals);planDelay=.48f;}
            while(pathIndex<path.Count&&FlatDistance(floor,path[pathIndex])<.12f)pathIndex++;
            if(pathIndex<path.Count)next=path[pathIndex];else return true;
        }
        float distance=FlatDistance(floor,next);if(distance<.12f)return true;
        float gap=FlatDistance(actor.position,player.position);float speed=gap>5?6.2f:gap>2.8f?4.15f:2.8f;
        Vector3 q=Vector3.MoveTowards(floor,new Vector3(next.x,floor.y,next.z),speed*Mathf.Min(dt,.045f));
        if(!ClearSegment(floor,q)||!Ground(q,out var step)){RejectedSegments++;planDelay=0;path.Clear();pathIndex=0;return true;}
        // Existing environment billboard/character-adapter root sits .81 m above the real ground.
        actor.position=step+Vector3.up*.81f;return true;
    }
}