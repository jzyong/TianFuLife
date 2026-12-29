using UnityEngine;

public partial class Chengdu {
    // Two separate pours, a clear release edge between them. The tray is
    // pooled between visits and independent of the streamed static counter.
    Transform tray,jet;
    readonly Transform[] drinks=new Transform[2];
    readonly float[] levels=new float[2];
    int pouring,drinkBest;
    bool flowing,waitUp,missed;
    float DrinkTarget(int index)=>index==0?.73f:.58f;
    const float Tolerance=.087f;
    static float CupX(int i)=>i==0?-.144f:.144f;
    static bool AtCoffee(Vector3 p){
        if(Mathf.Abs(p.z-9949)>6||Mathf.Abs(p.x+3742)>6)return false;
        var v=Flat(p-CoffeePoint(0,0,0));
        if(p.y>.18f||v.sqrMagnitude>15)return false;
        var d=RingGateAxis(2);
        float front=Vector3.Dot(v,Right(d));
        return front>.67f&&front<2.87f&&Mathf.Abs(Vector3.Dot(v,d))<2.45f;
    }
    bool BeginDrinks(){
        if(!walking||footBelow||InLocal||park||seated||seatProgress>0||spotting||!AtCoffee(foot))return false;
        if(tray)return true;
        if(!barSet)BuildTray();
        tray=barSet;
        tray.gameObject.SetActive(true);
        pouring=0;levels[0]=levels[1]=0;missed=flowing=false;waitUp=true;
        inputStep=footVelocity=Vector3.zero;hideHud=false;
        UpdateDrinks();return true;
    }
    void EndDrinks(){
        if(!tray)return;
        tray.gameObject.SetActive(false);tray=null;
        cameraArm=-1;
        if(walking){avatar.Visible(!eyes);buddy.Visible(true);buddyOccluded=false;}
    }
    int DrinkScore()=>Mathf.RoundToInt(100-165*(Mathf.Abs(levels[0]-DrinkTarget(0))+Mathf.Abs(levels[1]-DrinkTarget(1))));
    void UpdateDrinks(){
        for(int i=0;i<2;i++){
            float h=.002f+.179f*levels[i];
            drinks[i].localScale=P(.119f,h*.5f,.119f);
            drinks[i].localPosition=P(CupX(i),.017f+h*.5f,0);
            foam[i].gameObject.SetActive(i<pouring);
            foam[i].localPosition=P(CupX(i),.017f+h,0);
        }
        jet.gameObject.SetActive(flowing);
        if(!flowing)return;
        float y=.019f+.179f*levels[pouring];
        jet.localPosition=P(CupX(pouring),(.316f+y)*.5f,0);
        jet.localScale=P(.012f,(.316f-y)*.5f,.012f);
    }
    void Pour(bool held,float dt){
        if(waitUp){if(!held)waitUp=false;return;}
        if(pouring>=2){if(held)EndDrinks();return;}
        if(held){
            if(missed){levels[pouring]=0;missed=false;}
            flowing=true;
            levels[pouring]=Mathf.Min(1,levels[pouring]+dt*(pouring==0?.41f:.53f));
        }
        if(flowing&&(!held||levels[pouring]>=1)){
            flowing=false;waitUp=held;
            missed=Mathf.Abs(levels[pouring]-DrinkTarget(pouring))>Tolerance;
            if(!missed){
                pouring++;
                if(pouring==2)drinkBest=Mathf.Max(drinkBest,DrinkScore());
            }
        }
        UpdateDrinks();
    }
    void CoffeeInput(){
        if(!Application.isFocused){flowing=false;waitUp=true;UpdateDrinks();return;}
        if(Input.GetKeyDown(KeyCode.Escape)||solo.back){EndDrinks();return;}
        Pour(Input.GetKey(KeyCode.Space)||Input.GetKey(KeyCode.E)||(soloPad!=null&&soloPad.buttonSouth.isPressed),
            Mathf.Min(Time.deltaTime,.06f));
    }
    void CoffeeCamera(){
        avatar.Visible(false);buddy.Visible(false);
        cam.nearClipPlane=.023f;cam.fieldOfView=40;
        cam.transform.position=CoffeePoint(.035f,1.445f,1.08f);
        cam.transform.LookAt(CoffeePoint(0,1.202f,.32f));
    }
    void CoffeePanel(float width){
        float mid=width*.5f;
        bool done=pouring==2;
        int active=Mathf.Min(1,pouring);
        string drink=active==0?"大人   /   拿铁":"小朋友   /   橙汁";
        RectFill(mid-263,30,526,69,Ink);RectFill(mid-263,30,5,69,Gold);
        TextAt(mid-240,39,"交子之环    /    午后两杯",19,Gold);
        TextAt(mid-240,69,done?"两杯都准备好了":drink,15,Color.white);
        TextAt(mid+65,50,done?"本次得分  "+DrinkScore():(active+1)+"   /   2",19,Mint,174,TextAnchor.MiddleRight);
        RectFill(mid-263,571,526,107,Ink);
        if(done){
            TextAt(mid-236,588,"本次游玩最高分   "+drinkBest,20,Gold);
            TextAt(mid-236,628,GinkgoBay()?"E  回到广场      /      步行时按 I 引导回车":"E  回到广场",16,Color.white);
            return;
        }
        float start=mid-235,t=DrinkTarget(active);
        TextAt(start,577,missed?(levels[active]<t?"少了一点，再试一次":"超过刻度，再试一次"):"对准绿色区间松开",17,missed?Gold:Mint);
        TextAt(mid+80,577,Mathf.RoundToInt(levels[active]*100)+" %",17,Color.white,155,TextAnchor.MiddleRight);
        RectFill(start,613,470,10,ColorOf("48565f"));
        RectFill(start+470*(t-Tolerance),609,940*Tolerance,18,Mint);
        RectFill(start,616,470*levels[active],4,Gold);
        RectFill(start+470*levels[active]-2,606,4,24,Color.white);
        TextAt(start,636,"按住 E 或空格注入      /      松开停止      /      Esc 离开",15,Pale);
    }
}
