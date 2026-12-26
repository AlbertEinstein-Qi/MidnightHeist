using UnityEngine;
using UnityEngine.AI;
public class TreePanel:MonoBehaviour
{
    HeistGame g;
    GUIStyle label;
    Font font;
    LineRenderer path;
    readonly Vector3[] points=new Vector3[96];
    void Start()
    {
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
    readonly Color mint=new Color(.31f,1,.8f), gold=new Color(1,.78f,.39f),weak=new Color(.63f,.71f,.82f);
    void Draw(Node n,int depth,ref float y)
    {
        var c=!n.Last.HasValue?weak:n.Last==Node.Status.RUNNING?gold:n.Last==Node.Status.SUCCESS?mint:new Color(1,.4f,.43f);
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
        GUI.matrix=Matrix4x4.TRS(new Vector3(16,(Screen.height-564*s)*.5f),Quaternion.identity,Vector3.one*s);
        GUI.color=new Color(.025f,.06f,.12f,.95f);GUI.DrawTexture(new Rect(0,0,440,564),Texture2D.whiteTexture);GUI.color=Color.white;
        Text(24,18,"F1    /    行为树监视器",gold,21);
        var ai=g.ai;
        float y=68;
        if(g.mode==3 && g.security && g.security.PatrolTree!=null)
        {
            Text(24,y,"巡逻队 01   /   玩家控制小偷",mint);
            y+=32;Draw(g.security.PatrolTree,0,ref y);
        }
        else Draw(ai.Tree,0,ref y);
        Text(24,309,g.objective,Color.white,18);
        Text(24,346,"余额  "+ai.money+"    速度  "+ai.Agent.velocity.magnitude.ToString("F1")+" m/s    "+ai.Agent.pathStatus,weak);
        Text(24,378,"前门  "+Door(ai.Front)+"       后门  "+Door(ai.Back)+"      "+(ai.Carrying?"携带钻石":"未携带"),mint);
        Text(24,410,g.security?"安保  "+g.security.state:ai.Running?"当前行为执行中    /    R 重置":"待机时调节余额     < 500",gold);
        if(g.mode==1 && (ai.Current==RobberBehaviour.Phase.Standby||ai.Current==RobberBehaviour.Phase.Blocked))
        {
            int value=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(25,451,380,20),ai.money,0,1000));
            ai.money=value;
        }
        if(GUI.Button(new Rect(24,483,120,31),g.slow?"1.0 x":"0.35 x")) {g.slow=!g.slow;g.Clock();}
        if(GUI.Button(new Rect(157,483,120,31),"TAB   /   MAP"))g.overview=!g.overview;
        if(GUI.Button(new Rect(290,483,120,31),"R   /   RESET"))g.Restart();
        Text(24,526,"T  慢放      Esc  暂停      F1  返回游戏",weak,15);
        GUI.matrix=old;
    }
    string Door(Lock d)=>d.IsOpen?"已开":d.isLocked?"上锁":"可用";
}
