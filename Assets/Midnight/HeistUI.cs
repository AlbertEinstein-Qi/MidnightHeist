using UnityEngine;
using System.Collections.Generic;

public class HeistUI : MonoBehaviour
{
    HeistGame g;
    GUIStyle style;
    Font font;
    float w,h;
    readonly List<Bounds> walls=new List<Bounds>();
    readonly Color dark=new Color(.025f,.055f,.11f,.94f),gold=new Color(1,.79f,.43f),
        aqua=new Color(.24f,.94f,.86f),red=new Color(1,.36f,.41f), white=new Color(.97f,.97f,.93f),
        mid=new Color(.68f,.76f,.82f),line=new Color(.52f,.68f,.8f,.27f),blue=new Color(.06f,.14f,.22f,.9f);
    static readonly string[] difficulty={"简单","普通","困难"};
    static readonly string[] modes={"","行为树实验","警卫追捕","钻石潜行"};
    static readonly string[] intros={"","观察小偷如何择门、取钻与撤离","与巡逻队协作，在货车前截住小偷","绕开巡逻队，带着钻石撤离"};
    const TextAnchor L=TextAnchor.MiddleLeft,C=TextAnchor.MiddleCenter,R=TextAnchor.MiddleRight;
    void Awake()
    {
        g=GetComponent<HeistGame>();
        font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},26);
        var gallery=GameObject.Find("Gallery");
        if(gallery) foreach(var r in gallery.GetComponentsInChildren<Renderer>())
            if(r.name=="Wall") walls.Add(r.bounds);
    }
    static void Fill(float x,float y,float width,float height,Color color)
    {
        if(Event.current.type!=EventType.Repaint || width<=0 || height<=0)return;
        GUI.color=color;
        GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
    void Text(float x,float y,float width,float height,string label,int size,Color color,TextAnchor align=L,bool bold=false)
    {
        if(Event.current.type!=EventType.Repaint)return;
        style.fontSize=size;style.alignment=align;style.normal.textColor=color;
        style.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        GUI.Label(new Rect(x,y,width,height),label,style);
    }
    void Stroke(Vector2 a,Vector2 b,Color color,float weight=2)
    {
        if(Event.current.type!=EventType.Repaint)return;
        var m=GUI.matrix;
        var d=b-a;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);
        Fill(a.x,a.y-weight*.5f,d.magnitude,weight,color);
        GUI.matrix=m;
    }
    void Gem(float x,float y,float s,Color color)
    {
        Vector2 a=new Vector2(x-s,y-s*.2f),b=new Vector2(x-s*.6f,y-s*.78f),
            c=new Vector2(x+s*.6f,b.y),d=new Vector2(x+s,a.y),e=new Vector2(x,y+s*.9f);
        Stroke(a,b,color);Stroke(b,c,color);Stroke(c,d,color);Stroke(d,e,color);Stroke(e,a,color);
        Stroke(a,d,color); Stroke(b,e,color,1); Stroke(c,e,color,1);
    }
    bool Button(float x,float y,float width,float height,string label,bool highlight=false)
    {
        var rect=new Rect(x,y,width,height);
        bool hot=rect.Contains(Event.current.mousePosition);
        Fill(x,y,width,height,hot?white:highlight?gold:blue);
        Text(x,y,width,height,label,17,hot||highlight?dark:white,C,true);
        return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }
    void Menu()
    {
        Fill(0,0,w,h,new Color(.01f,.035f,.09f,.22f));
        Fill(0,0,530,h,dark);
        for(int i=0;i<48;i++)Fill(530+i*5,0,5,h,new Color(.025f,.055f,.11f,.94f*(1-i/48f)));
        float y=(h-626)/2;
        Gem(84,y+21,18,gold);
        Text(120,y,400,42,"N I G H T   G A L L E R Y     /     0 3",16,gold,L,true);
        Text(61,y+43,446,86,"午夜盗影",64,white,L,true);
        Text(68,y+128,435,32,"夜巡美术馆     ·     选择行动身份",18,mid);
        for(int i=1;i<=3;i++)
        {
            float top=y+190+(i-1)*85;
            Rect box=new Rect(68,top,430,76);
            bool hot=box.Contains(Event.current.mousePosition);
            Color accent=i==1?gold:i==2?aqua:red;
            Fill(68,top,430,76,hot?accent:blue);
            Fill(68,top,3,76,accent);
            Text(86,top,46,76,"0"+i,19,hot?dark:accent,C,true);
            Text(147,top+8,278,31,modes[i],22,hot?dark:white,L,true);
            Text(147,top+38,305,31,intros[i],15,hot?dark:mid);
            Text(441,top,52,76,"›",32,hot?dark:accent,C);
            if(GUI.Button(box,GUIContent.none,GUIStyle.none)){g.Begin(i);return;}
        }
        Text(68,y+466,420,26,"行动难度     /     仅影响追捕与潜行",15,mid);
        for(int i=0;i<3;i++)if(Button(68+i*146,y+504,138,42,difficulty[i],g.difficulty==i)) g.difficulty=i;
        if(Button(68,y+583,138,40,"退出游戏"))g.Quit();
        Text(218,y+583,280,40,"F1    查看实时行为树",15,mid,R);
    }
    static string Clock(float seconds)
    {
        int t=Mathf.Max(0,Mathf.FloorToInt(seconds));
        return $"{t/60:00}:{t%60:00}";
    }
    void Modal()
    {
        Fill(0,0,w,h,new Color(0,.018f,.06f,.65f));
        float x=(w-506)/2,y=(h-392)/2;
        Color accent=!g.ended?gold:g.won?aqua:red;
        Fill(x,y,506,392,dark);Fill(x,y,506,3,accent);
        Text(x,y+30,506,28,modes[g.mode]+"    /    "+(g.mode==1?"LAB 03":difficulty[g.difficulty]),17,accent,C);
        Text(x,y+69,506,62,!g.ended?"已暂停":g.won?"行动成功":"行动失败",40,white,C,true);
        Text(x+10,y+136,486,38,g.ended?g.result:g.objective,18,mid,C);
        Text(x,y+184,506,32,"用时   "+Clock(g.elapsed)+"           小偷余额   "+g.ai.money,17,accent,C);
        if(g.ended)Text(x,y+213,506,25,"警戒次数  "+g.alarms+"       评级  "+g.Grade,15,white,C);
        if(Button(x+48,y+246,410,52,g.ended?"再次挑战":"继续游戏",true))
        {if(g.ended)g.Restart();else g.Pause();}
        if(!g.ended && Button(x+48,y+310,198,44,"重新开始"))g.Restart();
        if(Button(x+(g.ended?48:260),y+310,g.ended?410:198,44,"返回主菜单"))g.Menu();
    }
    Color Gate(Lock door)=>door.isLocked?red:door.IsOpen?aqua:gold;
    string Status(Lock door)=>door.isLocked?"已锁":door.IsOpen?"已开":"可开";
    Vector2 MapPoint(Vector3 p)=>new Vector2(w-131+Mathf.Clamp((p.x-5)*3,-88,88),143+Mathf.Clamp((16-p.z)*3,-107,107));
    void Dot(Vector3 p,Color c,float size)
    {
        var v=MapPoint(p);
        Fill(v.x-size/2-1,v.y-size/2-1,size+2,size+2,dark);
        Fill(v.x-size/2,v.y-size/2,size,size,c);
    }
    void Map()
    {
        var ai=g.ai;
        float x=w-236;
        Fill(x,24,210,274,dark);
        for(int i=-4;i<=4;i++)Fill(w-131+i*21,36,1,218,new Color(.5f,.8f,1,.07f));
        for(int i=-5;i<=5;i++)Fill(x+12,143+i*21,186,1,new Color(.5f,.8f,1,.07f));
        Text(x+8,30,28,24,"N",15,mid,C,true);
        foreach(var b in walls)
        {
            var p=MapPoint(b.center);
            float sx=Mathf.Max(2,b.size.x*3),sy=Mathf.Max(2,b.size.z*3);
            Fill(p.x-sx/2,p.y-sy/2,sx,sy,mid);
        }
        foreach(var door in doors)
        {
            var p=MapPoint(door.transform.position);
            Fill(p.x-2,p.y-6,4,12,Gate(door));
        }
        var van=MapPoint(ai.van.transform.position);
        Text(van.x-28,van.y-9,24,20,"车",13,white,C);
        Dot(ai.van.transform.position,white,8);
        if(g.security)foreach(var agent in g.security.officers)Dot(agent.transform.position,aqua,5);
        Dot(g.guard.transform.position,aqua,8);
        Dot(ai.transform.position,red,8);
        var actor=g.Player.transform;
        Stroke(MapPoint(actor.position),MapPoint(actor.position+actor.forward*4),white);
        if(ai.diamond.activeSelf)
        {
            var gem=MapPoint(ai.diamond.transform.position);
            Gem(gem.x,gem.y-(ai.Carrying?12:0),6,gold);
        }
        Text(x,258,70,30,"警卫",14,aqua,C);Text(x+70,258,70,30,"小偷",14,red,C);Text(x+140,258,70,30,"钻石",14,gold,C);
    }
    Lock[] doors;
    void Hud()
    {
        var ai=g.ai;
        if(!ai.Front||!ai.Back||!g.Player)return;
        if(doors==null)doors=new[]{ai.Front,ai.Back};
        if(!g.overview)Map();
        Fill(25,24,382,145,dark);
        Fill(25,24,4,145,gold);
        Text(46,36,244,26,modes[g.mode]+(g.slow?"    /    慢动作":""),16,gold,L,true);
        Text(294,34,94,30,Clock(g.limit>0?g.limit-g.elapsed:g.elapsed),19,white,R,true);
        Text(46,64,348,47,g.objective,21,white,L,true);
        Text(46,117,110,33,"余额   "+ai.money,16,mid);
        for(int i=0;i<2;i++)Text(163+114*i,117,112,33,(i==0?"前门  ":"后门  ")+Status(doors[i]),16,Gate(doors[i]));
        if(g.security)
        {
            float a=Mathf.Clamp01(g.security.alert);
            Fill(25,176,382,52,dark);
            Text(46,179,345,32,"警戒     "+g.security.state,16,a>.65f?red:mid);
            string skill=g.security.Offline>0?"干扰中 "+Mathf.CeilToInt(g.security.Offline)+"s":g.gadget>0?"Q  冷却 "+Mathf.CeilToInt(g.gadget)+"s":g.asGuard?"Q  呼叫支援":"Q  干扰监控";
            Text(195,179,191,32,skill,15,aqua,R);
            Fill(46,214,340,4,line); Fill(46,214,340*a,4,a>.65f?red:gold);
        }
        if(g.asGuard||g.mode==3)
        {
            Fill(25,h-111,254,42,dark);
            Text(40,h-111,60,42,"体力",16,aqua);
            Fill(92,h-92,170,5,line);Fill(92,h-92,170*g.stamina,5,aqua);
        }
        Fill(0,h-52,w,52,dark);
        string keys=g.mode==1?(g.asGuard?"WASD 移动    E 抓捕    F 灯光    C 跟拍":"空格 降至400    1 / 2 切换门锁    C 警卫"):
            "WASD 移动    Shift 冲刺    Ctrl 慢走    "+(g.asGuard?"E 抓捕    F 灯光":"E 交互");
        Text(25,h-52,540,52,keys,16,gold);
        Text(w-700,h-52,674,52,"右键 转向    滚轮 缩放    Tab 俯视    T 慢放    F1 行为树    H 隐藏    R 重开    Esc 暂停",15,white,R);
    }
    void OnGUI()
    {
        if(!g)return;
        if(style==null)style=new GUIStyle(GUI.skin.label){font=font,padding=new RectOffset(),wordWrap=false,clipping=TextClipping.Clip};
        var matrix=GUI.matrix;
        var color=GUI.color;
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        if(scale<=0)return;
        w=Screen.width/scale;h=Screen.height/scale;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        GUI.color=Color.white;
        try
        {
            if(g.mode==0)Menu();
            else if(g.paused||g.ended)Modal();
            else if(!g.debug && !g.hide && Event.current.type==EventType.Repaint)Hud();
        }
        finally{GUI.matrix=matrix;GUI.color=color;}
    }
}
