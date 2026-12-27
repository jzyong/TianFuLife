using UnityEngine;
public partial class Chengdu {
    AudioSource engine,siren;
    void AudioSetup(){
        AudioSource Voice(string id,bool tone){
            var clip=AudioClip.Create(id,44100,1,44100,false);
            float[] a=new float[44100];float phase=0;
            for(int j=0;j<a.Length;j++){
                float t=j/44100f;
                phase+=Mathf.PI*2*(tone?750-225*Mathf.Cos(2*Mathf.PI*t):43)/44100;
                a[j]=Mathf.Sin(phase)*.51f+Mathf.Sin(phase*2)*.27f+Mathf.Sin(phase*4)*.084f;
                if(!tone)a[j]*=.88f+.11f*Mathf.Cos(16*Mathf.PI*t);
            }
            clip.SetData(a,0);
            var source=gameObject.AddComponent<AudioSource>();
            source.loop=true;source.clip=clip;source.volume=0;source.Play();return source;
        }
        CollisionAudio();
        engine=Voice("Idle",false);siren=Voice("Alert",true);
    }
    void Sound(){
        float speed=Mathf.Abs(s.speed);
        scrapeSource.volume=Mathf.MoveTowards(scrapeSource.volume,menu==0&&s.clock<scrapeUntil?.38f:0,Time.unscaledDeltaTime*4);
        scrapeSource.pitch=.65f+Mathf.Min(speed,34)*.03f;
        engine.pitch=train?.5f+speed*.03f:Mathf.Lerp(engine.pitch,s.car==0?.54f+s.chassis.rpm*.00039f:.8f+Mathf.Repeat(speed,10)*.106f+Mathf.Abs(throttle)*.4f,Time.deltaTime*5);
        engine.volume=walking||menu!=0?0:Mathf.Min(.24f,.092f+speed*.013f);
        siren.volume=menu==0&&s.beacon&&s.car>=9&&s.car<=11?.075f:0;
    }
}
