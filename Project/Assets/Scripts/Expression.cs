using System.Linq;
using UnityEngine;
public partial class Chengdu {
    sealed class Portrait {
        readonly Transform[] eyes;
        readonly Transform mouth;
        readonly float phase;
        public Portrait(Transform model,float offset){
            phase=offset;
            var parts=model.GetComponentsInChildren<Transform>();
            eyes=parts.Where(t=>t.name.StartsWith("Eye.")).ToArray();
            mouth=parts.First(t=>t.name=="Smile");
        }
        public void Pose(float close,float smile,float gaze=0,float down=0,float part=0,float press=0){
            foreach(var eye in eyes){
                eye.localScale=P(.029f,Mathf.Lerp(.043f,.004f,close),.02f);
                eye.localPosition=P((eye.name=="Eye.L"?-.057f:.057f)+.006f*gaze,.006f-.005f*down,.144f);
            }
            mouth.localScale=P(.051f+.026f*smile,.011f+.019f*part-.004f*press,.011f);
        }
        public void Animate(float clock,bool driving,float steer){
            float t=clock+phase;
            // Fixations with short saccades, irregular bilateral blinks and
            // occasional double blinks. Animation follows the saved world clock.
            float at=Mathf.Repeat(t,14.92f);
            float Pulse(float start,float width){
                float u=(at-start)/width;
                return u<0||u>1?0:Mathf.SmoothStep(0,1,u<.38f?u/.38f:(1-u)/.62f);
            }
            float blink=Pulse(2.41f,.193f)+Pulse(7.18f,.246f)+Pulse(7.53f,.157f)+Pulse(10.59f,.218f);
            float smile=(driving?.12f:.18f)+(driving?.20f:.42f)*Mathf.SmoothStep(0,1,.5f+.5f*Mathf.Sin(t*.71f));
            float Fix(float start,float end)=>Mathf.SmoothStep(0,1,(at-start)*9)*Mathf.SmoothStep(0,1,(end-at)*8);
            float gaze=driving?.79f*steer-.42f*Fix(3.32f,3.93f)+.34f*Fix(8.35f,8.84f):
                .69f*Fix(.86f,2.52f)-.81f*Fix(4.67f,7.25f)+.45f*Fix(7.53f,8.25f)-.52f*Fix(10.68f,13.39f);
            gaze+=.026f*Mathf.Sin(t*7.43f)+.019f*Mathf.Sin(t*13.17f);
            // Passengers glance down. During a quiet breath their lips may
            // part without pulling the corners into an exaggerated smile.
            float down=driving?0:.81f*Fix(8.91f,10.27f)+.58f*Fix(13.38f,14.14f);
            float part=driving?0:.39f*Fix(8.75f,10.41f);
            float press=.49f*Pulse(4.14f,1.91f)+.26f*Pulse(11.72f,1.42f);
            Pose(blink,smile*(1-.89f*down),gaze,down,part,press);
        }
    }
    Portrait adult,boy;
}
