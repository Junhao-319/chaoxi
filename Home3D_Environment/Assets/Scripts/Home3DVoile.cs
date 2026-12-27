using UnityEngine;

public sealed class Home3DVoile : MonoBehaviour
{
    public bool closed;
    void Update(){
        var scale=transform.localScale;
        scale.x=Mathf.MoveTowards(scale.x,closed?3.13f:1,Time.deltaTime*3);
        transform.localScale=scale;
        transform.localRotation=Quaternion.Euler(-3+2.7f*Mathf.Sin(Time.time*1.42f+transform.position.x),0,1.5f*Mathf.Sin(Time.time));
    }
}
