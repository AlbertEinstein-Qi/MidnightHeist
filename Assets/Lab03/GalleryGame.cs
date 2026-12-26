using UnityEngine;
using UnityEngine.AI;
using Phase=RobberBehaviour.Phase;

public sealed class GalleryGame : MonoBehaviour
{
    public RobberBehaviour ai;
    public NavMeshAgent guard;
    public int View { get; private set; }
    float yaw=-12, pitch=28, distance=8;
    bool snap=true, show=true;
    Camera lens;
    Vector3 initial;
    Quaternion heading;
    GUIStyle style;
    Font font;
    readonly Color night=new Color(.025f,.054f,.108f,.94f), teal=new Color(.25f,1,.87f),
        muted=new Color(.68f,.77f,.86f), gold=new Color(1,.77f,.39f), rose=new Color(1,.42f,.48f);
    static readonly string[] States={"余额充足，等待触发","前往前门检查门锁","前门无法通行，改走后门","进入展厅，接近钻石","已取钻石，返回货车","交付成功    +300","双门已锁，等待解锁","警卫已拦截小偷","路径中断，请重置"};
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    // Optional unattended startup check of the packaged game, including its HUD.
    System.Collections.IEnumerator Start()
    {
        if(!System.Array.Exists(System.Environment.GetCommandLineArgs(), a=>a=="-galleryProof")) yield break;
        Application.runInBackground=true;
        yield return new WaitForSeconds(1);
        ScreenCapture.CaptureScreenshot("GalleryProof.png");
        yield return new WaitForSeconds(.5f);
        Debug.Log("[Proof] agents=" + ai.Agent.isOnNavMesh + "/" + guard.isOnNavMesh);
        ai.Front.SetLock(true);
        ai.money=400;
        Time.timeScale=3;
        bool collected=false;
        while(Time.time<65 && ai.Current!=Phase.Complete && ai.Current!=Phase.NoPath)
        {
            if(!collected && ai.Carrying)
            {
                collected=true;
                ScreenCapture.CaptureScreenshot("GalleryPickup.png");
            }
            yield return null;
        }
        bool success=collected && ai.money==700 && ai.Back.IsOpen && !ai.Front.IsOpen;
        Debug.Log("[Proof] back route="+success);
        Application.Quit(success?0:1);
    }
#endif
    void Awake()
    {
        lens=GetComponent<Camera>();
        guard.enabled=true;
        initial=guard.transform.position;
        heading=guard.transform.rotation;
        font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},22);
        Application.targetFrameRate=90;
    }
    public void ChangeView(int view)
    {
        View=view;
        yaw=view==0?ai.transform.eulerAngles.y:guard.transform.eulerAngles.y;
        snap=true;
    }
    public void ResetRound()
    {
        ai.Restart();
        guard.Warp(initial);
        guard.transform.rotation=heading;
        ChangeView(0);
    }
    public void MoveGuard(Vector3 input)
    {
        var delta=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(input,1);
        guard.Move(delta*(9f*Time.deltaTime));
        if(delta.sqrMagnitude>.01f)
            guard.transform.rotation=Quaternion.LookRotation(delta);
    }
    bool Near()
    {
        var d=ai.transform.position-guard.transform.position;
        return d.sqrMagnitude<7.84f && !Physics.Linecast(guard.transform.position,ai.transform.position,(1<<8)|1);
    }
    public bool TryArrest()
    {
        if(View!=1 || !ai.Running || !Near()) return false;
        ai.Catch();
        return true;
    }
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.R)) ResetRound();
        if(Input.GetKeyDown(KeyCode.H)) show=!show;
        if(Input.GetKeyDown(KeyCode.C)) ChangeView(View==1?0:1);
        if(Input.GetKeyDown(KeyCode.Tab)) ChangeView(View==2?0:2);
        if(ai.Current==Phase.Standby || ai.Current==Phase.Blocked)
        {
            if(Input.GetKeyDown(KeyCode.Alpha1)) ai.Front.SetLock(!ai.Front.isLocked);
            if(Input.GetKeyDown(KeyCode.Alpha2)) ai.Back.SetLock(!ai.Back.isLocked);
            if(Input.GetKeyDown(KeyCode.Space)) ai.money=400;
        }
        if(View!=2)
        {
            if(Input.GetMouseButton(1))
            {
                yaw+=Input.GetAxis("Mouse X")*4;
                pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*3,12,68);
            }
            else if(View==0 && ai.Agent.velocity.sqrMagnitude>.5f)
                yaw=Mathf.LerpAngle(yaw,ai.transform.eulerAngles.y,1-Mathf.Exp(-4*Time.deltaTime));
            distance=Mathf.Clamp(distance-Input.mouseScrollDelta.y,4,16);
        }
        if(View==1)
        {
            MoveGuard(new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")));
            if(Input.GetKeyDown(KeyCode.E)) TryArrest();
        }
        ai.diamond.transform.Rotate(Vector3.up,72*Time.deltaTime,Space.World);
    }
    void LateUpdate()
    {
        lens.orthographic=View==2;
        if(View==2)
        {
            lens.orthographicSize=Mathf.Max(34,34/lens.aspect);
            transform.SetPositionAndRotation(new Vector3(5,58,16),Quaternion.Euler(90,0,0));
            return;
        }
        Vector3 target=(View==0?ai.transform:guard.transform).position+Vector3.up*.55f;
        var offset=Quaternion.Euler(pitch,yaw,0)*Vector3.back;

        var dest=target+offset*distance;
        if(Physics.SphereCast(target,.22f,offset,out RaycastHit hit,distance,(1<<8)|1))
        {
            // Rise over the open gallery walls instead of clipping through them.
            dest=target+Quaternion.Euler(68,yaw,0)*Vector3.back*distance;
        }
        Vector3 candidate=snap?dest:Vector3.Lerp(transform.position,dest,1-Mathf.Exp(-11*Time.deltaTime));
        if(Physics.Linecast(target,candidate,(1<<8)|1))
            candidate=target+Vector3.up*distance+offset*.45f;
        transform.position=candidate;
        transform.LookAt(target);
        snap=false;
    }
    void Box(float x,float y,float w,float h,Color color)
    {
        GUI.color=color; GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture); GUI.color=Color.white;
    }
    void Label(float x,float y,float w,float h,string text,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
    {
        style.fontSize=size; style.alignment=align; style.normal.textColor=color;
        GUI.Label(new Rect(x,y,w,h),text,style);
    }
    void Tag(Vector3 pos,string text,Color color,float scale)
    {
        var v=lens.WorldToScreenPoint(pos);
        if(v.z<=0 || v.y<64*scale || v.y>Screen.height-36*scale) return;
        float x=v.x/scale, y=(Screen.height-v.y)/scale;
        Box(x-37,y-12,74,24,night);
        Label(x-37,y-12,74,24,text,14,color,TextAnchor.MiddleCenter);
    }
    void Door(float x,float y,Lock gate,string name)
    {
        var color=gate.isLocked?rose:teal;
        Box(x,y+8,5,12,color);
        Label(x+13,y,130,28,name+(gate.IsOpen?"  已打开":gate.isLocked?"  已上锁":"  可通行"),15,color);
    }
    void OnGUI()
    {
        if (!show || !ai.Front || Event.current.type!=EventType.Repaint) return;
        if(style==null) style=new GUIStyle(GUI.skin.label){font=font,padding=new RectOffset()};
        float s=Mathf.Min(Screen.width/1250f,Screen.height/710f);
        var old=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        float w=Screen.width/s, h=Screen.height/s;
        if(View==2 || View==1) Tag(ai.transform.position+Vector3.up*2.2f,"小偷",gold,s);
        if(View==2)
        {
            Tag(guard.transform.position,"警卫",teal,s);
            Tag(ai.frontdoor.transform.position,"前门",Color.white,s);
            Tag(ai.backdoor.transform.position,"后门",Color.white,s);
            Tag(ai.dropoff.position+Vector3.back*4,"货车",gold,s);
            if(!ai.Carrying && ai.diamond.activeSelf) Tag(ai.diamond.transform.position,"钻石",teal,s);
        }
        Box(24,24,316,158,night);
        Box(24,24,4,158,gold);
        Label(44,35,230,24,"夜巡美术馆    /    LAB 03",16,gold);
        Label(43,62,286,40,States[(int)ai.Current],22,Color.white);
        Label(44,106,260,22,$"余额   {ai.money}     /     触发条件   < 500",15,muted);
        Door(44,139,ai.Front,"1  前门"); Door(188,139,ai.Back,"2  后门");
        Box(w-220,24,196,151,night);
        Label(w-201,35,190,22,View==0?"小偷跟拍":View==1?"第三人称警卫":"全馆俯视",16,gold);
        int stage=ai.Current==Phase.Complete?4:ai.Carrying?3:ai.Current==Phase.Collect?2:ai.money<500?1:0;
        for(int i=0;i<4;i++)
        {
            var c=stage>i?teal:stage==i?gold:muted;
            Box(w-199,72+25*i,7,7,c);
            Label(w-179,63+25*i,142,24,i==0?"01    检查余额":i==1?"02    选择入口":i==2?"03    拾取钻石":"04    返回货车",15,c);
        }
        Box(0,h-54,w,54,night);
        string action=View==1?"WASD  移动     E  近身拦截":ai.Current==Phase.Standby?"空格  降至 400 并开始":ai.Current==Phase.Blocked?"按 1 或 2 解锁入口":"右键  旋转     滚轮  缩放";
        Label(26,h-54,342,54,action,18,gold);
        Label(w-850,h-54,824,54,"1 / 2   待机切锁        C   警卫 / 跟拍        Tab   俯视        R   重置        H   界面",16,Color.white,TextAnchor.MiddleRight);
        GUI.matrix=old;
    }
}
