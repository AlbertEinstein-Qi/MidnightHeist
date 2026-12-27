using UnityEngine;
using UnityEngine.AI;
public class TreePanel:MonoBehaviour
{
    HeistGame g;
    GUIStyle label;
    HeistUI skin;
    Font font;
    LineRenderer path;
    readonly Vector3[] points=new Vector3[96];
    void Start()
    {
        skin=GetComponent<HeistUI>();
        g=GetComponent<HeistGame>();
        font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},18);
        path=new GameObject("Live route").AddComponent<LineRenderer>();
        path.sharedMaterial=new Material(Shader.Find("Sprites/Default"));
        path.startColor=path.endColor=new Color(.2f,1,.84f);
        path.widthMultiplier=.095f;
        path.positionCount=0;
    }
    float refresh;
    void LateUpdate()
    {
        var a=g.ai.Agent;
        path.enabled=g.debug && !g.hide && !g.paused && a.hasPath;
        if(!path.enabled||Time.unscaledTime<refresh)return;
        refresh=Time.unscaledTime+.12f;
        int count=a.path.GetCornersNonAlloc(points);
        path.positionCount=count;
        for(int i=0;i<count;i++)path.SetPosition(i,points[i]+Vector3.up*.15f);
    }
    void Text(float x,float y,string s,Color c,int size=16)
    {
        label.normal.textColor=c;label.fontSize=size;
        GUI.Label(new Rect(x,y,460,32),s,label);
    }
    readonly Color mint=HeistUI.aqua,gold=HeistUI.gold,weak=HeistUI.mid;
    void Draw(Node n,int depth,ref float y)
    {
        var c=!n.Last.HasValue?weak:n.Last==Node.Status.RUNNING?gold:n.Last==Node.Status.SUCCESS?mint:new Color(1,.4f,.43f);
        if(n.Last==Node.Status.RUNNING && n.Children.Count==0)skin.Panel(17,y,404,29,gold);
        Text(26+depth*20,y,(depth==0?"":"└  ")+n.name,c);
        Text(325,y,n.Last.HasValue?n.Last.Value.ToString():"—",c,14);
        y+=29;
        for(int i=0;i<n.Children.Count;i++)Draw(n.Children[i],depth+1,ref y);
    }
    void OnGUI()
    {
        if(!g.debug||g.paused||g.ended||g.hide||g.mode==0)return;
        if(label==null)label=new GUIStyle(GUI.skin.label){font=font};
        var old=GUI.matrix;
        float s=Mathf.Min(Screen.height/640f,Screen.width/990f);
        GUI.matrix=Matrix4x4.TRS(new Vector3(16,(Screen.height-618*s)*.5f),Quaternion.identity,Vector3.one*s);
        skin.Panel(0,0,440,618,gold);
        skin.Art("monitor",0,0,440,78);
        skin.Art("thistle",0,563,440,55);
        skin.Art("line",16,318,408,16);
        var ai=g.ai;
        float y=79;
        if(g.mode==3 && g.security && g.security.PatrolTree!=null)
        {
            Text(24,y,"巡逻队 01   /   玩家控制小偷",mint);
            y+=32;Draw(g.security.PatrolTree,0,ref y);
        }
        else Draw(ai.Tree,0,ref y);
        Text(24,332,g.objective,Color.white,18);
        Text(24,366,"余额  "+ai.money+"    速度  "+ai.Agent.velocity.magnitude.ToString("F1")+" m/s    "+ai.Agent.pathStatus,weak);
        Text(24,398,"前门  "+Door(ai.Front)+"       后门  "+Door(ai.Back)+"      "+(ai.Carrying?"携带钻石":"未携带"),mint);
        Text(24,430,g.AutoLab?$"警卫  {g.security.state}     等待 {g.Planner.Waits} 次     绕行 {g.Planner.Detours} 次":g.security?"安保  "+g.security.state:ai.Running?"当前行为执行中    /    R 重置":"待机时调节余额     < 500",gold);
        if(g.mode==1 && (ai.Current==RobberBehaviour.Phase.Standby||ai.Current==RobberBehaviour.Phase.Blocked))
        {
            int value=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(25,467,380,20),ai.money,0,1000));
            ai.money=value;
        }
        if(skin.Button(16,491,96,39,g.slow?"T  正常":"T  慢放")){g.slow=!g.slow;g.Clock();}
        if(skin.Button(120,491,96,39,"Tab 地图"))g.overview=!g.overview;
        if(skin.Button(224,491,96,39,"R  重置"))g.Restart();
        if(skin.Button(328,491,96,39,"F1 返回"))g.debug=false;
        Text(24,533,"Esc  暂停      H  隐藏界面",weak,15);
        GUI.matrix=old;
    }
    string Door(Lock d)=>d.IsOpen?"已开":d.isLocked?"上锁":"可用";
}



