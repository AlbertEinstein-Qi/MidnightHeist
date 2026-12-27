using UnityEngine;
using System.Collections.Generic;

public class HeistUI : MonoBehaviour
{
    HeistGame g;
    GUIStyle style;
    Font font;
    float w,h;
    readonly List<Bounds> walls=new List<Bounds>();
    static readonly string[] difficulty={"简单","普通","困难"};
    static readonly string[] modes={"","行为树实验","警卫追捕","钻石潜行"};
    const TextAnchor L=TextAnchor.MiddleLeft,C=TextAnchor.MiddleCenter,R=TextAnchor.MiddleRight;
    void Awake()
    {
        g=GetComponent<HeistGame>();
        font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},26);
        var gallery=GameObject.Find("Gallery");
        if(gallery) foreach(var r in gallery.GetComponentsInChildren<Renderer>())
            if(r.name=="Wall") walls.Add(r.bounds);
    }
    internal static void Fill(float x,float y,float width,float height,Color color)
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
        GUI.matrix=m*Matrix4x4.TRS(a,Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
        Fill(0,-weight*.5f,d.magnitude,weight,color);
        GUI.matrix=m;
    }
    void Gem(float x,float y,float s,Color color)
    {
        Vector2 a=new Vector2(x-s,y-s*.2f),b=new Vector2(x-s*.6f,y-s*.78f),
            c=new Vector2(x+s*.6f,b.y),d=new Vector2(x+s,a.y),e=new Vector2(x,y+s*.9f);
        Stroke(a,b,color);Stroke(b,c,color);Stroke(c,d,color);Stroke(d,e,color);Stroke(e,a,color);
        Stroke(a,d,color); Stroke(b,e,color,1); Stroke(c,e,color,1);
    }
    static Color Ink(uint c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
    internal static readonly Color dark=Ink(0x10101D),gold=Ink(0xDBB773),aqua=Ink(0x74E6CB),red=Ink(0xFF7368),
        white=Ink(0xFFF4D9),mid=Ink(0xAAA7B6),violet=Ink(0xBF93FF),line=Ink(0x594931);
    readonly Dictionary<string,Texture2D> pieces=new Dictionary<string,Texture2D>();
    internal void Art(string key,float x,float y,float width,float height)
    {
        if(Event.current.type!=EventType.Repaint)return;
        if(!pieces.TryGetValue(key,out var texture))pieces[key]=texture=Resources.Load<Texture2D>("Engravings/"+key);
        if(texture)GUI.DrawTextureWithTexCoords(new Rect(x,y,Mathf.Abs(width),height),texture,
            width<0?new Rect(1,0,-1,1):new Rect(0,0,1,1));
    }
    internal void Panel(float x,float y,float width,float height,Color edge,bool bright=false)
    {
        Fill(x+2,y+4,width,height,new Color(0,0,0,.45f));
        Fill(x,y,width,height,dark);
        Art(bright?"foil":"paper",x+2,y+2,width-4,height-4);
        if(!bright)Fill(x+2,y+2,width-4,height-4,new Color(.055f,.045f,.105f,.56f));
        Fill(x+6,y,width-12,1,edge);Fill(x+6,y+height-1,width-12,1,edge);
        Fill(x,y+6,1,height-12,edge);Fill(x+width-1,y+6,1,height-12,edge);
        for(int i=0;i<4;i++)
        {
            float a=i%2==0?x:x+width-1,b=i<2?y:y+height-1;
            Stroke(new Vector2(a,b+(i<2?6:-6)),new Vector2(a+(i%2==0?6:-6),b),edge,1.4f);
        }
    }
    internal bool Button(float x,float y,float width,float height,string label,bool highlight=false)
    {
        var rect=new Rect(x,y,width,height);
        bool hot=rect.Contains(Event.current.mousePosition);
        bool bright=(hot||highlight)&&!(hot&&Input.GetMouseButton(0));
        Panel(x,y,width,height,hot?white:gold,bright);
        Text(x,y,width,height,label,17,bright?dark:white,C,true);
        if(width>230){Gem(x+34,y+height/2,6,bright?dark:gold);Gem(x+width-34,y+height/2,6,bright?dark:gold);}
        return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }
    void Menu()
    {
        float y=(h-680)/2;
        for(int i=0;i<32;i++)Fill(516+i*6,0,7,h,new Color(.04f,.03f,.08f,.84f*(1-i/32f)));
        Fill(0,0,516,h,dark);
        Art("title",6,y,510,222);
        Art("left",6,y+221,20,349);Art("right",492,y+221,24,349);
        for(int i=1;i<=3;i++)
        {
            float top=y+229+(i-1)*82;
            Rect box=new Rect(36,top,449,70);
            bool hot=box.Contains(Event.current.mousePosition);
            Color accent=i==1?gold:i==2?aqua:violet;
            Panel(36,top,449,70,hot?white:gold);
            if(hot)Fill(39,top+2,443,66,new Color(1,.73f,.26f,.19f));
            Text(49,top,51,70,"0"+i,20,accent,C,true);
            Art("mode"+i,102,top+10,61,48);
            Fill(173,top+13,1,44,gold);
            Text(192,top,249,70,modes[i],27,hot?gold:white,L,true);
            Text(434,top,50,70,"›",35,gold,C);
            if(GUI.Button(box,GUIContent.none,GUIStyle.none)){g.Begin(i);return;}
        }
        for(int i=0;i<3;i++)if(Button(60+i*135,y+499,130,48,difficulty[i],g.difficulty==i))g.difficulty=i;
        Art("foot",6,y+569,510,103);
        var quit=new Rect(43,y+581,230,52);
        if(quit.Contains(Event.current.mousePosition))Fill(51,y+584,210,43,new Color(1,.8f,.3f,.19f));
        if(GUI.Button(quit,GUIContent.none,GUIStyle.none))g.Quit();
    }
    static string Clock(float seconds)
    {
        int t=Mathf.Max(0,Mathf.FloorToInt(seconds));
        return $"{t/60:00}:{t%60:00}";
    }
    void Modal()
    {
        Fill(0,0,w,h,new Color(.02f,.015f,.06f,.68f));
        float x=(w-550)/2,y=(h-532)/2;
        Color accent=!g.ended?gold:g.won?aqua:red;
        Panel(x,y+55,550,458,gold);
        Art("laurel",x+3,y,544,83);
        Art("edge",x,y+83,82,249);
        Art("edge",x+468,y+83,-82,249);
        Art("end",x,y+484,550,49);
        Text(x,y+84,550,29,modes[g.mode]+"    /    "+(g.mode==1?"LAB 03":difficulty[g.difficulty]),17,accent,C);
        Text(x,y+112,550,62,!g.ended?"已暂停":g.won?"行动成功":"行动失败",43,white,C,true);
        Text(x+68,y+175,414,36,g.ended?g.result:g.objective,19,white,C);
        Text(x+63,y+211,424,32,"用时   "+Clock(g.elapsed)+"           小偷余额   "+g.ai.money,18,accent,C);
        Art("line",x+96,y+241,358,14);
        if(g.ended)Text(x+65,y+254,420,28,"警戒次数   "+g.alarms+"          评级   "+g.Grade,16,white,C);
        else Text(x+65,y+254,420,28,"右键 转向    滚轮 缩放    H 隐藏    T 慢放    R 重开",15,mid,C);
        Art("ribbon",x+53,y+285,444,83);
        Fill(x+252,y+305,46,42,dark);
        Text(x+233,y+294,84,60,g.ended?g.Grade:"Ⅱ",38,gold,C,true);
        if(Button(x+55,y+375,440,49,g.ended?"再次挑战":"继续游戏",true))
        {if(g.ended)g.Restart();else g.Pause();}
        if(!g.ended && Button(x+55,y+435,213,44,"重新开始"))g.Restart();
        if(Button(x+(g.ended?55:282),y+435,g.ended?440:213,44,"返回主菜单"))g.Menu();
    }
    Color Gate(Lock door)=>door.isLocked?red:door.IsOpen?aqua:gold;
    string Status(Lock door)=>door.isLocked?"已锁":door.IsOpen?"已开":"可开";
    Vector2 MapPoint(Vector3 p)=>new Vector2(w-130,139)+Vector2.ClampMagnitude(new Vector2(p.x-5,16-p.z)*2.16f,93);
    void Dot(Vector3 p,Color c,float size)
    {
        var v=MapPoint(p);
        Fill(v.x-size/2-1,v.y-size/2-1,size+2,size+2,dark);
        Fill(v.x-size/2,v.y-size/2,size,size,c);
    }
    void Map()
    {
        var ai=g.ai;
        Art("compass",w-264,6,268,266);
        foreach(var b in walls)
        {
            var p=MapPoint(b.center);
            float sx=Mathf.Max(2,b.size.x*2.16f),sy=Mathf.Max(2,b.size.z*2.16f);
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
    }
    Lock[] doors;
    void Meter(float y,string title,float value,Color tint)
    {
        Panel(24,y,286,35,gold);
        Text(34,y,50,35,title,16,white,C,true);
        Fill(91,y+13,200,9,line);Fill(91,y+13,200*Mathf.Clamp01(value),9,tint);
    }
    void Hud()
    {
        var ai=g.ai;
        if(!ai.Front||!ai.Back||!g.Player)return;
        if(doors==null)doors=new[]{ai.Front,ai.Back};
        if(!g.overview)Map();
        Panel(18,21,441,148,gold);
        Art("castle",19,23,65,95);
        Text(94,28,225,35,modes[g.mode]+(g.slow?"   ·   慢动作":""),18,gold,L,true);
        if(!g.slow)Art("line",222,35,114,20);
        
        Text(340,27,97,35,Clock(g.limit>0?g.limit-g.elapsed:g.elapsed),21,white,R,true);
        Text(96,63,351,52,g.objective,g.objective.Length>15?18:23,white,L,true);
        Fill(84,119,352,1,line);
        Art("coin",62,131,29,24);
        Text(102,122,77,40,ai.money.ToString(),18,white);
        for(int i=0;i<2;i++)
        {
            float x=174+i*137;
            var door=doors[i];
            Fill(x,131,1,22,line);
            Art(door.isLocked?"lock2":door.IsOpen?"lock1":"lock0",x+15,130,19,24);
            Text(x+43,122,94,40,(i==0?"前门  ":"后门  ")+Status(door),16,Gate(door));
        }
        if(g.security)
        {
            float a=Mathf.Clamp01(g.security.alert);
            Panel(24,h-173,164,39,gold);
            Art("eye",34,h-170,48,32);
            Text(87,h-173,98,39,g.security.state,17,a>.65f?red:white);
            if(a>0)Meter(h-215,"警戒",a,a>.65f?red:gold);
            if(!g.AutoLab)
            {
            var offline=g.security.Offline;
            string skill=offline>0?"干扰中 "+Mathf.CeilToInt(offline)+"s":g.gadget>0?"冷却 "+Mathf.CeilToInt(g.gadget)+"s":g.asGuard?"呼叫支援":"干扰监控";
            float cx=w-125,cy=h-205;
            Art("skill",cx-67,cy-67,134,134);
            for(int i=0;i<60;i++)
            {
                float t=i*Mathf.PI/30;
                Stroke(new Vector2(cx+69*Mathf.Sin(t),cy-69*Mathf.Cos(t)),new Vector2(cx+69*Mathf.Sin(t+.106f),cy-69*Mathf.Cos(t+.106f)),i<60*(1-g.gadget/25)?violet:line,3);
            }
            Panel(cx-19,cy+44,38,30,gold);
            Text(cx-19,cy+44,38,30,"Q",18,white,C,true);
            Panel(cx-91,h-125,182,38,gold);
            Text(cx-91,h-125,182,38,skill,18,violet,C,true);
        }
        }
        if(g.asGuard||g.mode==3)Meter(h-125,"体力",g.stamina,aqua);
        float left=(w-1120)/2;
        Panel(left,h-61,1120,43,gold);
        string keys=g.mode==1?(g.asGuard?"WASD  移动      E  抓捕      F  灯光      C  跟拍":g.AutoLab?"双警卫巡逻    C 接管    B 基础实验    R 重开":"空格 降至400    1 / 2 门锁    C 警卫    B 双警卫"):
            "WASD  移动      Shift  冲刺      Ctrl  慢走      "+(g.asGuard?"E  抓捕      F  灯光":"E  交互");
        Text(left,h-61,550,43,keys,17,white,C);
        Gem(w/2,h-40,8,gold);
        Text(w/2+20,h-61,520,43,(g.overview?"Tab  返回":"Tab  地图")+"         F1  行为树         T  慢放         Esc  暂停",17,white,C);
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






