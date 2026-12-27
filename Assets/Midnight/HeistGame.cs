using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using P=RobberBehaviour.Phase;

[DefaultExecutionOrder(100)]
public class HeistGame : MonoBehaviour
{
    public RobberBehaviour ai;
    public NavMeshAgent guard;
    public SecurityTeam security;
    public int mode,difficulty;
    public bool paused,ended,won,debug,hide;
    public string objective="",result="";
    public float elapsed,limit,stamina=1;
    public bool overview,asGuard,slow;
    static int pending,level;
    float yaw=-12,pitch=26,zoom=8,until,cooldown,evadeUntil;
    bool evading,snap=true;
    string hint;
    Camera lens;
    TextMesh[] signs;
    Light torch;
    Vector3 home;
    Quaternion facing;
    public LabEvasion Planner {get;private set;}
    public bool Evading=>evading || Planner?.Action!=null;
    public bool AutoLab=>mode==1 && Planner!=null;
    public void ConfigureLab(bool auto)
    {
        if(mode!=1)return;
        if(security){security.Shutdown();Destroy(security);security=null;}
        ai.AvoidThreat=null;
        Planner=null;
        ai.Agent.isStopped=false;
        guard.updateRotation=false;guard.isStopped=false;
        ai.Restart();guard.ResetPath();guard.Warp(home);guard.transform.rotation=facing;
        paused=ended=asGuard=overview=slow=alerted=false;elapsed=0;until=0;stamina=1;alarms=0;
        torch.enabled=false;yaw=-12;snap=true;Clock();
        if(!auto)return;
        security=gameObject.AddComponent<SecurityTeam>();
        security.SetupLab(ai,guard,difficulty);
        Planner=new LabEvasion(ai,security);
        ai.AvoidThreat=Planner.Tick;
        ai.money=400;
    }
    public void ToggleOfficer()
    {
        asGuard=!asGuard;
        if(AutoLab)
        {
            security.ManualLead=asGuard;
            guard.ResetPath();guard.updateRotation=!asGuard;
        }
        yaw=Player.transform.eulerAngles.y;snap=true;overview=false;
    }
    public float gadget;
    public int alarms;
    bool alerted;
    public string Grade=>!won?"—":alarms==0 && elapsed<limit*.6f?"S":alarms<=2?"A":"B";
    float energyLock;
    public NavMeshAgent Player=>asGuard?guard:ai.Agent;
    static readonly string[] tasks={"等待余额低于 500","检查前门","检查后门","进入展厅，寻找钻石","携带钻石返回货车","交付成功   +300","双门已锁，按 1 或 2 解锁","小偷已被拦截","路线中断，按 R 重试"};
    void Start()
    {
        Time.timeScale=1;
        Application.targetFrameRate=90;
        lens=GetComponent<Camera>();
        signs=FindObjectsOfType<TextMesh>();
        ai.Manual=true; // The menu never starts a run, even with a low Inspector balance.
        guard.enabled=true;
        guard.updateRotation=false;
        home=guard.transform.position;
        facing=guard.transform.rotation;
        difficulty=level;
        torch=new GameObject("Patrol light").AddComponent<Light>();
        torch.type=LightType.Spot;
        torch.range=16;torch.spotAngle=50;torch.intensity=4;torch.enabled=false;
        if(pending!=0){int next=pending; pending=0; Begin(next);}
    }
    public void Begin(int choice)
    {
        if(mode!=0)return;
        mode=choice;
        ai.Manual=mode==3;
        level=difficulty;
        asGuard=mode==2;
        snap=true;
        limit=mode==1?0:mode==2?110+20*difficulty:300-60*difficulty;
        if(mode==1){ConfigureLab(true);return;}
        ai.money=400;
        if(mode==2)
        {
            guard.Warp(new Vector3(13,1.41f,23));
            guard.transform.rotation=Quaternion.Euler(0,145,0);
            yaw=145;
            ai.Agent.speed=5+difficulty*.8f;
            ai.AvoidThreat=Avoid;
            ai.BypassFront=()=>!ai.Back.isLocked && Flat(guard.transform.position,ai.Front.outside)<6;
        }
        else
        {
            ai.Manual=true;
            ai.Agent.updateRotation=false;
            if(difficulty==2)ai.Front.SetLock(true);
        }
        security=gameObject.AddComponent<SecurityTeam>();
        security.Setup(ai,guard,difficulty,mode==3);
        if(mode==2)guard.updateRotation=false;
    }
    bool Avoid()
    {
        var a=ai.Agent;
        if(evading)
        {
            if(Time.time<evadeUntil && (a.pathPending || a.remainingDistance>.5f))return true;
            ai.ResumeRoute();evading=false;
            return false;
        }
        var from=a.transform.position;
        Vector3 away=from-guard.transform.position;
        if(!ai.Running || Time.time<cooldown || away.magnitude>6 || Physics.Linecast(from,guard.transform.position,1<<8))return false;
        cooldown=Time.time+6;
        for(int i=0;i<4;i++)
        {
            Vector3 goal=from+Quaternion.Euler(0,i%2==0?40+i*25:-40-i*20,0)*away.normalized*7;
            if(!NavMesh.SamplePosition(goal,out var hit,2,NavMesh.AllAreas))continue;
            var path=new NavMeshPath();
            if(!a.CalculatePath(hit.position,path)||path.status!=NavMeshPathStatus.PathComplete)continue;
            a.SetPath(path);evading=true; evadeUntil=Time.time+1.45f;
            return true;
        }
        return false;
    }
    public void Restart(){if(mode==1){ResetLab();return;} pending=mode; Menu();}
    public void Menu()
    {
        level=difficulty;
        Time.timeScale=1;
        SceneManager.LoadScene(gameObject.scene.name);
    }
    public void Quit()
    {
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
        #else
        Application.Quit();
        #endif
    }
    public void Pause(){if(ended||mode==0)return; paused=!paused; Clock();}
    public void Clock(){Time.timeScale=paused||ended?0:slow?.35f:1;}
    public void ResetLab()=>ConfigureLab(AutoLab);
    public static float Flat(Vector3 a,Vector3 b){a.y=b.y;return (a-b).magnitude;}
    public void End(bool success,string description)
    {
        if(ended)return;
        ended=true; won=success; result=description; debug=hide=false;Clock();
        Debug.Log("[Midnight] "+description+" time="+elapsed);
    }
    void Hint(string s){hint=s;until=Time.time+1.6f;}
    public void Interact()
    {
        if(asGuard)
        {
            if(ai.Running && Vector3.Distance(guard.transform.position,ai.transform.position)<2.8f &&
                !Physics.Linecast(guard.transform.position,ai.transform.position,(1<<8)|1))
            {
                ai.Catch();if(mode==2)End(true,"已拦截小偷，展品安全");
            }
            else if(mode==2 && Flat(guard.transform.position,ai.frontdoor.transform.position)<2.5f && !ai.Front.IsOpen)
            {ai.Front.Open();Hint("前门已打开");}
            else if(mode==2 && Flat(guard.transform.position,ai.backdoor.transform.position)<2.5f && !ai.Back.IsOpen)
            {ai.Back.Open();Hint("后门已打开");}
            else Hint("接近小偷至 2.8 米内再按 E");
            return;
        }
        if(mode!=3)return;
        var pos=ai.transform.position;
        Lock door=Flat(pos,ai.Front.outside)<3?ai.Front:Flat(pos,ai.Back.outside)<3?ai.Back:null;
        if(door && !door.IsOpen)
        {
            if(door.isLocked)Hint("入口上锁，请绕至后门");
            else {door.Open();Hint("门已打开");}
        }
        else if(!ai.Carrying && Flat(pos,ai.diamond.transform.position)<2.6f)
        {ai.TakeJewel(); Hint("已拿到钻石，前往停车场");}
        else if(ai.Carrying && Flat(pos,ai.dropoff.position)<3)
        {ai.Deliver();End(true,"钻石已交付，收入 +300");}
        else Hint("靠近门、钻石或货车尾部再交互");
    }
    void Update()
    {
        if(mode==0 || ended)return;
        if(Input.GetKeyDown(KeyCode.Escape))Pause();
        if(paused)return;
        if(Input.GetKeyDown(KeyCode.R)){Restart();return;}
        if(Input.GetKeyDown(KeyCode.H)) hide=!hide;
        if(Input.GetKeyDown(KeyCode.F1)){debug=!debug;hide=false;}
        if(Input.GetKeyDown(KeyCode.Tab)){overview=!overview;snap=true;}
        if(Input.GetKeyDown(KeyCode.T)){slow=!slow;Clock();}
        if(mode==1)
        {
            if(Input.GetKeyDown(KeyCode.B)){ConfigureLab(!AutoLab);return;}
            if(Input.GetKeyDown(KeyCode.C))ToggleOfficer();
            if(ai.Current==P.Standby || ai.Current==P.Blocked)
            {
                if(Input.GetKeyDown(KeyCode.Alpha1))ai.Front.SetLock(!ai.Front.isLocked);
                if(Input.GetKeyDown(KeyCode.Alpha2))ai.Back.SetLock(!ai.Back.isLocked);
                if(Input.GetKeyDown(KeyCode.Space)) ai.money=400;
            }
        }
        if(!overview)
        {
            if(Input.GetMouseButton(1))
            {
                yaw+=Input.GetAxis("Mouse X")*4;
                pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*3,10,72);
            }
            else if(mode==1 && !asGuard && ai.Agent.velocity.sqrMagnitude>.4f)
                yaw=Mathf.LerpAngle(yaw,ai.transform.eulerAngles.y,1-Mathf.Exp(-4*Time.deltaTime));
            zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y,4,16);
        }
        bool sprint=false;
        if(asGuard || mode==3)
        {
            var input=Vector3.ClampMagnitude(new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")),1);
            bool sneak=Input.GetKey(KeyCode.LeftControl);
            if(stamina<.03f)energyLock=Time.time+2;
            sprint=!sneak && Input.GetKey(KeyCode.LeftShift) && Time.time>=energyLock && input.sqrMagnitude>.1f;
            stamina=Mathf.Clamp01(stamina+Time.deltaTime*(sprint?-.22f:.13f));
            var motion=Quaternion.Euler(0,overview?0:yaw,0)*input;
            if(motion.sqrMagnitude>.01f)
            {
                Player.Move(motion*Time.deltaTime*(sneak?2.6f:sprint?10.5f:6.3f));
                Player.transform.rotation=Quaternion.LookRotation(motion);
            }
            if(Input.GetKeyDown(KeyCode.E))Interact();
        }
        if(asGuard && Input.GetKeyDown(KeyCode.F))torch.enabled=!torch.enabled;
        if(!asGuard)torch.enabled=false;
        torch.transform.SetPositionAndRotation(guard.transform.position+Vector3.up*.45f,guard.transform.rotation);
        if(ended)return;
        if(AutoLab && (ai.Current==P.Caught || ai.Current==P.Complete))
        {
            foreach(var officer in security.officers)if(!officer.isStopped)officer.isStopped=true;
            objective=ai.Current==P.Complete?"撤离成功  +300    R 重开":"警卫拦截成功    R 重开";
            return;
        }
        elapsed+=Time.deltaTime;
        if(AutoLab)
        {
            if(ai.Current!=P.Caught && ai.Current!=P.Complete)
            {
                security.Step(false);
                if(security.caught && ai.Running)ai.Catch();
            }
        }
        else if(security)
        {
            gadget=Mathf.Max(0,gadget-Time.deltaTime);
            if(Input.GetKeyDown(KeyCode.Q) && gadget<=0)
            {
                if(mode==2){security.Dispatch(guard.transform.position);Hint("支援警卫正在赶来");}
                else {security.Jam();Hint("监控和激光已暂停 9 秒");}
                gadget=25;
            }
            security.Step(mode==3?sprint:ai.Agent.velocity.magnitude>6);
            if(!alerted && security.alert>=.7f){alarms++;alerted=true;}
            if(security.alert<.25f)alerted=false;
            if(security.caught)End(mode==2,"巡逻队已抓获小偷");
            else if(ai.Current==P.Complete)End(mode==3,"钻石已运离美术馆");
            else if(elapsed>=limit)End(mode==2,mode==2?"守馆成功":"撤离超时");
        }
        objective=Time.time<until?hint:mode==1?(AutoLab && ai.Current==P.Standby && ai.money<500?"观察巡逻路线":(ai.Running?Planner?.Action:null)??tasks[(int)ai.Current]):
            mode==2?(evading?"小偷正在躲避追捕":ai.Carrying?"截断小偷的撤离路线":"找到小偷，近身按 E 抓捕"):
            ai.Carrying?"到货车尾部按 E 交付":ai.Front.IsOpen||ai.Back.IsOpen?"靠近钻石按 E 拾取":ai.Front.isLocked?"绕至后门，按 E 开门":"靠近入口，按 E 开门";
    }
    void LateUpdate()
    {
        if(paused||ended)return;
        ai.diamond.transform.Rotate(Vector3.up,65*Time.deltaTime,Space.World);
        lens.orthographic=overview;
        if(mode==0)
        {
            float t=Time.time*.12f;
            transform.position=new Vector3(8+Mathf.Sin(t)*1.5f,5.5f,7.5f+Mathf.Cos(t)*.9f);
            transform.LookAt(new Vector3(3.29f,4.05f,11.75f));
            transform.Rotate(0,-19,0,Space.World);
            return;
        }
        if(overview)
        {
            lens.orthographicSize=Mathf.Max(35,37/lens.aspect);
            transform.SetPositionAndRotation(new Vector3(5,55,16),Quaternion.Euler(90,0,0));
            return;
        }
        Vector3 target=Player.transform.position+Vector3.up*.52f;
        var dest=target+Quaternion.Euler(pitch,yaw,0)*Vector3.back*zoom;
        if(Physics.Linecast(target,dest,(1<<8)|1))dest=target+Quaternion.Euler(69,yaw,0)*Vector3.back*zoom;
        var candidate=snap?dest:Vector3.Lerp(transform.position,dest,1-Mathf.Exp(-12*Time.deltaTime));
        if(Physics.Linecast(target,candidate,(1<<8)|1))candidate=target+Vector3.up*zoom+Quaternion.Euler(0,yaw,0)*Vector3.back*.35f;
        transform.position=candidate;transform.LookAt(target);snap=false;
    }
    void OnPreCull()
    {
        if(signs==null)return;
        foreach(var sign in signs)
            if(sign)sign.GetComponent<Renderer>().enabled=Vector3.Dot(sign.transform.forward,sign.transform.position-transform.position)>0;
    }
    void OnDestroy(){Time.timeScale=1;}
}



