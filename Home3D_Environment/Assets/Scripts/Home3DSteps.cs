using UnityEngine;
public class Home3DSteps:MonoBehaviour {
    readonly AudioClip[,] clips=new AudioClip[4,3];
    AudioSource speaker;Vector3 last;float progress;int step;
    Home3DFirstPersonController fp;Home3DEnvironmentController climate;
    void Start(){
        speaker=gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;
        fp=GetComponent<Home3DFirstPersonController>();climate=GetComponent<Home3DEnvironmentController>();last=transform.position;
        var rng=new System.Random(452);
        for(int type=0;type<4;type++)for(int j=0;j<3;j++){
            var data=new float[9600];float low=0,high=0;
            for(int i=0;i<data.Length;i++){
                float t=i/24000f;
                float a=(float)rng.NextDouble()*2-1;
                low+=(a-low)*.064f;high+=(a-high)*.54f;
                float echo=Mathf.Max(0,t-.109f);
                float grain=type==0?low:type==1?.39f*high:type==2?low+.12f*a:high*.49f+low;
                float pulse=Mathf.Exp(-t*(type==3?10:22))+(echo>0?.42f*Mathf.Exp(-echo*24):0);
                float baseNote=type==0?112:type==1?148:75;
                data[i]=Mathf.Clamp((grain*pulse+Mathf.Sin(t*6.283f*(baseNote+2*j-23*t))*.18f*Mathf.Exp(-t*34))*Mathf.Min(1,t*260),-1,1);
            }
            var clip=AudioClip.Create("Footfall "+type,9600,1,24000,false);clip.SetData(data,0);clips[type,j]=clip;
        }
    }
    void LateUpdate(){
        var p=transform.position;float d=Vector3.Distance(p,last);last=p;
        if(fp.seated||!fp.enabled||d>.43f||d<.001f)return;
        progress+=d;if(progress<.79f)return;progress=0;
        bool deck=Physics.Raycast(p,Vector3.down,2.1f,1<<8);
        int type=climate.SnowDepth>.022f&&!Home3DEnvironmentController.Sheltered(p)?3:deck?0:Mathf.Abs(p.x)<1.36f&&p.z<0?1:2;
        speaker.pitch=Random.Range(.91f,1.05f);speaker.PlayOneShot(clips[type,step++%3],.24f);
    }
}
