using UnityEngine;

public partial class Chengdu {
    // Rigid segments pivot independently so both forms share the walking and cabin IK.
    Transform Traveler(Transform parent,bool kid,bool seated,Vector3 origin){
        var actor=Root(kid?"Scout":"Guide",parent);
        actor.localPosition=origin;
        actor.localScale=Vector3.one*(kid?.735f:1);
        string coat=kid?"ec9642":"258f89",dark=kid?"394965":"223459",skin="eda880";
        const string hair="39252b",cream="fff0ce";
        Transform Joint(Transform p,string id,Vector3 at){
            var node=Root(id,p);node.localPosition=at;return node;
        }
        Transform Oval(Transform p,string c,Vector3 pos,float w,float h,float d){
            return Part(p,c,pos,P(w,h,d),0,false,PrimitiveType.Sphere);
        }
        void Limb(Transform p,string c,Vector3 end,float width){
            var t=Part(p,c,end*.5f,P(width,(end.magnitude+width*.68f)*.5f,width),0,false,PrimitiveType.Capsule);
            t.localRotation=Quaternion.FromToRotation(Vector3.up,end);
        }
        Oval(actor,dark,P(0,.02f,0),.33f,.24f,.25f);
        Oval(actor,coat,P(0,.265f,0),.392f,.59f,.266f);
        Oval(actor,coat,P(0,.126f,0),.373f,.24f,.27f);
        Oval(actor,cream,P(0,.462f,.006f),.295f,.118f,.26f);
        Oval(actor,skin,P(0,.523f,0),.145f,.186f,.144f);
        Part(actor,cream,P(0,.265f,.131f),P(.009f,.30f,.008f));
        Oval(actor,cream,P(.087f,.343f,.117f),.043f,.043f,.014f);
        var head=Joint(actor,"Head",P(0,.676f,.004f));
        if(kid)head.localScale=Vector3.one*1.12f;
        Oval(head,skin,P(0,0,.009f),.302f,.343f,.292f);
        Oval(head,hair,P(0,.064f,-.025f),.33f,.316f,.306f);
        Oval(head,hair,P(-.047f,.113f,.087f),.225f,.106f,.139f).localRotation=Quaternion.Euler(0,0,17);
        if(kid){
            Oval(head,"cf4936",P(0,.142f,0),.367f,.182f,.365f);
            Oval(head,"ed6047",P(0,.113f,.15f),.319f,.028f,.22f);
        }else{
            Oval(head,hair,P(0,.205f,-.091f),.183f,.167f,.169f);
            Oval(head,"e0ab60",P(0,.152f,-.082f),.155f,.044f,.143f);
        }
        Oval(head,"db8864",P(0,-.022f,.154f),.029f,.024f,.025f);
        Oval(head,"843d3e",P(0,-.068f,.144f),.058f,.011f,.011f).name="Smile";
        for(int s=-1;s<=1;s+=2){
            var side=s<0?".L":".R";
            Oval(head,skin,P(s*.145f,0,0),.051f,.075f,.043f);
            Oval(head,"39242b",P(s*.057f,.006f,.144f),.029f,.043f,.02f).name="Eye"+side;
            Oval(head,hair,P(s*.06f,.049f,.134f),.052f,.012f,.014f);
            Oval(head,"ea8b75",P(s*.088f,-.026f,.12f),.051f,.022f,.017f);
            var upper=Joint(actor,"Arm"+side,P(.177f*s,.431f,0));
            var elbow=seated?P(s*.037f,-.239f,.149f):P(s*.036f,-.286f,-.028f);
            var fore=Joint(upper,"Forearm"+side,elbow);
            var hand=seated?(kid?P(s*.111f,.143f,.31f):P(s*.152f,.387f,.423f))-upper.localPosition-elbow:P(0,-.26f,.055f);
            Limb(upper,coat,elbow,.124f);Limb(fore,coat,hand*.87f,.104f);
            Limb(fore,cream,hand*.9f,.085f);
            Oval(fore,skin,hand,.089f,.117f,.096f);
            var thigh=Joint(actor,"Thigh"+side,P(.086f*s,0,0));
            var knee=seated?P(0,.016f,.403f):P(0,-.403f,.012f);
            var leg=Joint(thigh,"Leg"+side,knee);
            var ankle=seated?P(0,-.366f,.133f):P(0,-.39f,-.012f);
            var shoe=Joint(leg,"Shoe"+side,ankle);
            Limb(thigh,dark,knee,.151f);Limb(leg,dark,ankle,.121f);
            Oval(shoe,cream,P(0,-.021f,.051f),.129f,.111f,.254f);
            Oval(shoe,coat,P(0,-.049f,.056f),.132f,.054f,.266f);
        }
        return actor;
    }
}
