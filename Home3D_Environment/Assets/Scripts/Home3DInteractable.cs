using UnityEngine;

public class Home3DInteractable : MonoBehaviour
{
    public enum Kind { Door, Seat, Fire, Lights, Tea, Cat, Water, Fish, Friend, Swing, Pavilion, Chime, Room, Curtain, Sofa, Bed, Book, Wash, Lantern, Chair, Scope, Pick, Kite, Television, Sound, Desk, Cook, Window, Fixture, Field, Storage, Stock, Creel, Fuel, Row, Grill, Camp, SnowPlay, Botany, Nature, Animal, Kitchen, Retreat }
    public Kind action;
    public string prompt;
    public bool open;
    public Transform pivot;
    [System.NonSerialized] public HomeLivingRoom living;
    [System.NonSerialized] public float travel=97,direction=-1;
    public bool Obstructed{get;private set;}
    public bool StepLeaf(float dt,Vector3 eye){
        if((action!=Kind.Door&&action!=Kind.Window)||!pivot)return false;
        var next=Quaternion.RotateTowards(pivot.localRotation,Quaternion.Euler(0,open?direction*travel:0,0),115*Mathf.Min(.08f,dt));
        if(Quaternion.Angle(next,pivot.localRotation)<.0001f){Obstructed=false;return false;}
        if(living&&GetComponent<BoxCollider>() is BoxCollider box){
            var parent=pivot.parent?pivot.parent.localToWorldMatrix:Matrix4x4.identity;
            var mat=parent*Matrix4x4.TRS(pivot.localPosition,next,pivot.localScale)*pivot.worldToLocalMatrix*transform.localToWorldMatrix;
            var inv=mat.inverse;var ext=box.size*.5f;Obstructed=false;
            for(int i=0;i<6;i++){var probe=eye-Vector3.up*(.08f+i*.228f);var p=inv.MultiplyPoint3x4(probe)-box.center;
                var closest=Vector3.Max(-ext,Vector3.Min(ext,p))+box.center;
                if((mat.MultiplyPoint3x4(closest)-probe).sqrMagnitude<.216f*.216f){Obstructed=true;return false;}}
        }
        pivot.localRotation=next;return true;
    }
    public void Update(){if(action!=Kind.Door&&action!=Kind.Window)return;StepLeaf(Time.deltaTime,living?living.transform.position:Vector3.one*10000);}
}

