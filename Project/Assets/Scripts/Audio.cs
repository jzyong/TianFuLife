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
        // The normal interactive path opts in after all replay entry points.
        SetOutput(false);
    }
    bool interactiveAudio;
    void SetOutput(bool active){
        if(!engine)return;
        engine.mute=siren.mute=impacts.mute=scrapeSource.mute=!active;
        if(!active)StopContacts();
    }
    void Sound(){
        float speed=Mathf.Abs(s.speed);
        if(scrapeSource.isPlaying&&(walking||menu!=0||s.parked||speed<.35f))scrapeSource.Stop();
        engine.pitch=train?.5f+speed*.03f:Mathf.Lerp(engine.pitch,s.car==0?.54f+s.chassis.rpm*.00039f:.8f+Mathf.Repeat(speed,10)*.106f+Mathf.Abs(throttle)*.4f,Time.deltaTime*5);
        float motor=walking||menu!=0||s.parked?0:Mathf.Min(.19f,.044f+speed*.011f);
        engine.volume=Mathf.MoveTowards(engine.volume,motor,Time.unscaledDeltaTime*1.75f);
        siren.volume=menu==0&&!walking&&s.beacon&&s.car>=9&&s.car<=11?.075f:0;
    }
}
