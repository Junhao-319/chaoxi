using UnityEngine;
public class Home3DSails:MonoBehaviour {
 public bool HasBrake{get;private set;}public bool Brake{get;private set;}public float AngularSpeed{get;private set;}=11;public float DrivenAngle{get;private set;}float wind=.48f;
 public void Couple(bool latch,float realWind){HasBrake=true;Brake=latch;wind=Mathf.Clamp01(realWind);}
 public void Turn(float dt){float speed=11+6*Mathf.Sin(Time.time*.23f);if(HasBrake){float target=Brake?0:4.5f+wind*16;AngularSpeed=Mathf.MoveTowards(AngularSpeed,target,(Brake?8.3f:2.7f)*dt);speed=AngularSpeed;}else AngularSpeed=speed;float step=Mathf.Max(0,dt)*speed;transform.Rotate(0,0,-step);DrivenAngle+=step;}
 void Update(){Turn(Time.deltaTime);}
}
