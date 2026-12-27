using UnityEngine;

public partial class Chengdu {
    // Prices in fen per 500 g, matching the wooden displays at 小满生鲜.
    // 今日鲜果 果园直送
    static readonly string[] FruitName={"红苹果","香梨","蜜橘"};
    static readonly int[] FruitPrice={480,590,650};
    const int OrchardMenu=7;
    sealed class Errand {
        public readonly int[] qty=new int[3];
        // Each kind has its own stack: a return at the till goes back to the
        // last shelf used for that kind, even after switching characters.
        readonly int[,] source=new int[3,6];
        public readonly int[,] taken=new int[4,3];
        public void Change(int kind,int shelf,int delta){
            if(delta==1&&count<6){
                source[kind,qty[kind]++]=shelf;
                taken[shelf,kind]++;
            }else if(delta==-1&&qty[kind]>0){
                taken[source[kind,--qty[kind]],kind]--;
            }
        }
        public int count=>qty[0]+qty[1]+qty[2];
        public int cost=>qty[0]*FruitPrice[0]+qty[1]*FruitPrice[1]+qty[2]*FruitPrice[2];
        public bool paid;
        public int loaded;
        public void Clear(){paid=false;System.Array.Clear(qty,0,qty.Length);System.Array.Clear(taken,0,taken.Length);}
    }
    enum Stall { None, Left, Right, Till }
    static string Yuan(int fen)=>(fen/100)+"."+(fen%100).ToString("00");
    Errand order=>s.fruit;
    Transform groceryBag;
    Transform paperBag;
    readonly Transform[] packed=new Transform[6];
    readonly Mesh[] bagKinds=new Mesh[3];
    readonly Renderer[,,] portions=new Renderer[4,3,6];
    Renderer bottomFruit;
    int shelf;
    Errand displayedOrder;
    Renderer orchardDisplay;
    Stall stall;
    static Vector3 ShopDoor=Flat(Shop(-12,-2.67f));
    bool IsGrocerPin=>s.pin.HasValue&&(s.pin.Value-ShopDoor).sqrMagnitude<.01f;
    // The bend at z=30.72 has no room for a turnout. Park one segment
    // north, leaving the pedestrian destination pinned to the fruit stand.
    Vector3 MarkApproach=>IsGrocerPin?XZ(-98.84f,47.30f):s.pin.Value;
    void MarkGrocer(){
        if(Returning)ToggleReturn();
        MarkPoint(ShopDoor);
        FitRoute();
    }
    bool AtGrocer=>walking&&!park&&!footBelow&&rooftop==null&&foot.y<1&&
        foot.x>=-118.6f&&foot.x< -104&&foot.z>15.18f&&foot.z<22.82f;
    Stall StandHere(){
        if(!AtGrocer||order.paid)return Stall.None;
        float x=foot.z-19,d=-111-foot.x;
        if(d>3.17f&&d<5.25f&&x>.01f&&x<3.56f)return Stall.Till;
        if(d< -3.3f||d>3.75f||Mathf.Abs(d)<.25f&&Mathf.Abs(x)>1)return Stall.None;
        float near=Mathf.Min(Mathf.Abs(d+1.23f),Mathf.Abs(d-2.42f));
        return near<=1.92f?(x>0?Stall.Right:Stall.Left):Stall.None;
    }
    bool Browse(){
        if(menu!=0)return false;
        stall=StandHere();
        if(stall==Stall.None)return false;
        inputStep=footVelocity=Vector3.zero;menu=OrchardMenu;hideHud=false;WalkCursor();
        // Both sides have the same three varieties. View the shelf on the
        // player's side from its aisle so labels are legible at child height.
        var side=stall==Stall.Right?1:-1;
        bool inside=foot.x< -111;
        shelf=(side>0?2:0)+(inside?1:0);
        bool pay=stall==Stall.Till;
        float centre=pay?-10.33f:-12+side*2.4f;
        float z=pay?4.79f:inside?2.42f:-1.23f;
        // Reserve the right 406 HUD units for the basket. The interior lens
        // stays just inside the window so mullions never cut across a label.
        float offset=pay?.48f:.65f;
        cam.transform.position=Shop(centre+offset,z-(pay?2.12f:inside?2.25f:2.45f),pay?1.72f:2.06f);
        cam.transform.LookAt(Shop(centre+offset,z-.16f,pay?1.19f:.97f));
        cam.fieldOfView=pay?46:inside?55:51;
        avatar.Visible(false);buddy.Visible(false);
        return true;
    }
    void LeaveStall(){
        menu=0;stall=Stall.None;
        avatar.Visible(!eyes);buddy.Visible(true);cameraArm=-1;WalkCursor();
    }
    void AddFruit(int id,int amount){
        if(menu!=OrchardMenu||order.paid||id<0||id>2)return;
        if(amount>0&&(stall==Stall.Till||order.count>=6))return;
        order.Change(id,shelf,amount);
        RefreshShelves();
    }
    bool PayFruit(){
        if(menu!=OrchardMenu||stall!=Stall.Till||order.count==0||order.paid)return false;
        order.paid=true;
        PackOrder();
        if(IsGrocerPin)MarkPoint(null);
        LeaveStall();CarryFruit();return true;
    }
    void OrchardKeys(){
        if(Input.GetKeyDown(KeyCode.Escape)){LeaveStall();return;}
        if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)){
            if(stall!=Stall.Till||order.count==0)LeaveStall();else PayFruit();
            return;
        }
        for(int i=0;i<3;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i))
            AddFruit(i,Input.GetKey(KeyCode.LeftShift)?-1:1);
    }
    void PutInCar(){
        if(order.paid){
            order.loaded+=order.count;
            Tell("鲜果已放入后备厢   /   共 "+(order.loaded*.5f).ToString("0.0")+" kg");
        }
        if(walkers[0]!=null)walkers[0].shopping=false;
        ClearBasket();groceryBag.gameObject.SetActive(false);
    }
    // Calibrate in the rest pose before the first animation tick. Follow the
    // actual arm even when the boy becomes the leader. Gravity keeps the bag upright.
    sealed partial class Walker {
        Vector3 grip;
        void LocateGrip(){
            var forearm=joints[7];
            float side=Mathf.Sign(forearm.position.x-root.position.x);
            grip=forearm.InverseTransformDirection(P(.031f*side,-.329f,.081f));
        }
        public Vector3 Grip=>joints[7].position+joints[7].TransformDirection(grip);
        public bool OnScreen=>visible!=false;
        public bool shopping;
    }
    void AttachBag(Transform market){
        groceryBag=Root("小满 · 纸袋",city);groceryBag.position=ShopBase;
        paperBag=Root("牛皮纸",groceryBag);
        foreach(var r in market.GetComponentsInChildren<MeshRenderer>()){
            if(r.name=="MarketGoods")orchardDisplay=r;
            if(r.name=="FruitBase")bottomFruit=r;
            if(r.name.StartsWith("Pick_")){
                var key=r.name.Split('_');
                portions[int.Parse(key[1]),int.Parse(key[2]),int.Parse(key[3])]=r;
            }
            if(r.name=="OrchardBag")r.transform.SetParent(paperBag,true);
            int kind=r.name switch {"Packed0"=>0,"Packed1"=>1,"Packed2"=>2,_=>-1};
            if(kind<0)continue;
            packed[kind]=r.transform;
            bagKinds[kind]=r.GetComponent<MeshFilter>().sharedMesh;
            r.transform.SetParent(groceryBag,true);
        }
        for(int i=3;i<packed.Length;i++)packed[i]=Instantiate(packed[0],groceryBag,false);
        // The city loads before DriveState. Bind the order on the first UpdateGrocer.
        groceryBag.gameObject.SetActive(false);
    }
    void ClearBasket(){
        order.Clear();
        RefreshShelves();
    }
    void RefreshShelves(){
        if(!orchardDisplay)return;
        displayedOrder=order;
        bottomFruit.enabled=orchardDisplay.enabled;
        for(int row=0;row<4;row++)
            for(int kind=0;kind<3;kind++)
                for(int part=0;part<6;part++)
                    portions[row,kind,part].enabled=orchardDisplay.enabled&&part>=order.taken[row,kind];
    }
    void PackOrder(){
        int count=order.count;
        paperBag.localScale=P(1,1,Mathf.Lerp(.94f,1.49f,(count-1)/5f));
        int slot=0;
        for(int kind=0;kind<3;kind++){
            for(int n=0;n<order.qty[kind];n++){
                var fruit=packed[slot];
                int cols=slot<3?Mathf.Min(count,3):count-3;
                float x=(slot%3-(cols-1)*.5f)*.084f;
                float depth=count<=3?0:slot<3?-.041f:.041f;
                fruit.localPosition=P(x,-.161f+count*.005f,depth);
                fruit.GetComponent<MeshFilter>().sharedMesh=bagKinds[kind];
                fruit.gameObject.SetActive(true);
                slot++;
            }
        }
        for(;slot<packed.Length;slot++)packed[slot].gameObject.SetActive(false);
    }
    void UpdateGrocer(){
        if(orchardDisplay){
            float dist=(cam.transform.position-Shop(-12,0)).sqrMagnitude;
            bool near=orchardDisplay.enabled?dist<=51*51:dist<46*46;
            if(near!=orchardDisplay.enabled||displayedOrder!=order){
                orchardDisplay.enabled=near;
                RefreshShelves();
            }
            FruitLighting(dist);
        }
        if(walking||groceryBag&&groceryBag.gameObject.activeSelf)CarryFruit();
        if(!order.paid&&order.count>0&&!AtGrocer)ClearBasket();
    }
    void CarryFruit(){
        if(!groceryBag)return;
        bool carry=walking&&!park&&order.paid;
        if(walkers[0]!=null)walkers[0].shopping=carry;
        bool show=carry&&menu!=OrchardMenu&&walkers[0].OnScreen;
        if(groceryBag.gameObject.activeSelf!=show)groceryBag.gameObject.SetActive(show);
        if(!show)return;
        var adult=walkers[0];
        groceryBag.SetPositionAndRotation(adult.Grip,adult.root.rotation*Q(90));
    }
    void FreshHint(float w){
        if(menu!=0||!walking||park)return;
        var point=StandHere();
        string text;
        if(order.paid){
            text="已装袋   "+(order.count*.5f).ToString("0.0")+" kg    /    回到车旁按 E 上车";
        }else if(point==Stall.Till)text=order.count==0?"收银台   /   请先去果摊挑选":"E   自助结账    /    "+Yuan(order.cost)+" 元";
        else if(point!=Stall.None)text="E   挑选鲜果    /    "+(order.count==0?"小满生鲜":"已选 "+order.count+" 份，店内右后方结账");
        else if(order.count>0)text="已选 "+order.count+" 份   /   到店内右后方结账";
        else if(AtGrocer)text="小满生鲜    /    走近果筐挑选";
        else return;
        RectFill((w-362)/2,569,362,44,Ink);
        TextAt((w-362)/2,575,text,17,Gold,362,TextAnchor.MiddleCenter);
    }
    void OrchardPanel(float w){
        bool till=stall==Stall.Till;
        float x=w-406,y=105;
        Color paper=ColorOf("faf4df"),pine=ColorOf("163d34"),leaf=ColorOf("34684c");
        RectFill(x+5,y+7,368,506,new Color(0,0,0,.26f));
        RectFill(x,y,368,506,paper);RectFill(x,y,368,97,pine);
        TextAt(x+22,y+10,"万安    /    小满生鲜",15,ColorOf("eac481"));
        TextAt(x+20,y+40,till?"自助收银":"挑选鲜果",27,paper);
        TextAt(x+210,y+48,"每份  500 g",15,paper,134,TextAnchor.MiddleRight);
        bool Press(float a,float b,float width,string text,Color bg,Color fg,bool enabled=true){
            var box=new Rect(x+a,y+b,width,42);
            RectFill(box.x,box.y,width,42,!enabled?ColorOf("dedbcf"):box.Contains(Event.current.mousePosition)?leaf:bg);
            TextAt(box.x,box.y+6,text,17,!enabled?ColorOf("8b897f"):box.Contains(Event.current.mousePosition)?Color.white:fg,width,TextAnchor.MiddleCenter);
            return enabled&&GUI.Button(box,"",GUIStyle.none);
        }
        for(int i=0;i<3;i++){
            float z=110+i*68;
            RectFill(x+21,y+z+8,4,42,ColorOf(i==0?"c74530":i==1?"93a343":"ec921e"));
            TextAt(x+36,y+z,""+(i+1)+"   "+FruitName[i],18,pine,139);
            TextAt(x+36,y+z+25,Yuan(FruitPrice[i])+" 元 / 份",14,leaf,168);
            if(Press(197,z+7,42,"－",pine,paper,order.qty[i]>0))AddFruit(i,-1);
            TextAt(x+239,y+z+13,order.qty[i].ToString(),18,pine,62,TextAnchor.MiddleCenter);
            if(till)TextAt(x+291,y+z+14,Yuan(FruitPrice[i]*order.qty[i]),15,pine,54,TextAnchor.MiddleRight);
            else if(Press(301,z+7,42,"+",pine,paper,order.count<6))AddFruit(i,1);
        }
        for(int k=0;k<32;k++)RectFill(x+24+k*10,y+321,5,1,leaf);
        TextAt(x+23,y+333,"共 "+order.count+" / 6 份",18,pine);
        TextAt(x+140,y+327,Yuan(order.cost)+" 元",25,pine,203,TextAnchor.MiddleRight);
        string hint=till?"游戏内模拟结账，不涉及真实付款":order.count==6?"已选满，前往店内右后方的收银台":"数字键加购，按住 Shift 减少";
        TextAt(x+23,y+373,hint,15,leaf,331);
        if(Press(22,411,103,"清空",ColorOf("e7dec5"),pine,order.count>0))ClearBasket();
        if(Press(136,411,209,till?"确认结账   Enter":"选好返回   Enter",pine,paper,!till||order.count>0)){
            if(till)PayFruit();else LeaveStall();
            return;
        }
        TextAt(x+23,y+465,till?"Esc   返回店内":"Esc   保留选择并返回",14,leaf,326);
    }
}
