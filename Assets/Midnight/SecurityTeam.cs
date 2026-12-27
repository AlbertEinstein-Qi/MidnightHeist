using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Status = Node.Status;

public sealed class SecurityTeam : MonoBehaviour
{
    public bool caught;
    public float alert;
    public string state = "巡逻";
    public readonly List<NavMeshAgent> officers = new List<NavMeshAgent>();
    const int Mask = (1 << 8) | 1;
    const float Ground = 1.46f;
    const int Rays = 25;
    static Vector3 Point(float x,float z) => new Vector3(x,Ground,z);
    static readonly Vector3[][] circuits = {
        new[]{Point(13,36),Point(14,7),Point(-6,5),Point(-7,39)},
        new[]{Point(-15,38),Point(-15,-2),Point(21,-2),Point(21,38)},
        new[]{Point(5,32),Point(-5,32),Point(-6,40),Point(6,40)},
        new[]{Point(14,18),Point(14,4),Point(2,4),Point(2,10)},
        new[]{Point(-7,17),Point(-7,36),Point(4,38)}
    };
    sealed class Watch
    {
        public NavMeshAgent agent;
        public Transform sensor;
        public Selector decision;
        public Vector3[] route;
        public Vector3 memory;
        public int waypoint, priority;
        public float sight, scan, heading, halfAngle, distance, deadline, repath, contact;
        public bool visible, heard;
        public Mesh mesh;
        public MeshRenderer fan;
        public Vector3[] vertices = new Vector3[Rays+1];
    }
    readonly List<Watch> watches=new List<Watch>();
    readonly List<Transform> beams=new List<Transform>();
    readonly List<Material> materials=new List<Material>();
    Transform rig, target;
    Material blue, amber, red, device, beam;
    float clock, pulse, reportUntil;
    Vector3 report;
    bool thief,lab;
    public bool ManualLead;
    static readonly Vector3[][] labRoutes={
        new[]{Point(14,24),Point(14,5),Point(3,5),Point(3,9),Point(14,9)},
        new[]{Point(-6,35),Point(-6,9),Point(-3,6),Point(-3,37),Point(9,37)}
    };
    public void SetupLab(RobberBehaviour ai,NavMeshAgent guard,int difficulty)
    {
        lab=true;
        Setup(ai,guard,difficulty,true);
    }
    public float Exposure(Vector3 point,float seconds)
    {
        float risk=0;
        foreach(var w in watches)
        {
            var a=w.agent;
            Vector3 eye=a.transform.position;
            if(a.hasPath && !(ManualLead && a==officers[0]))
                eye=Vector3.MoveTowards(eye,a.steeringTarget,a.speed*seconds);
            eye.y=point.y=2.65f;
            Vector3 d=point-eye;
            float r=d.magnitude;
            if(r>w.distance || Physics.Linecast(eye,point,Mask))continue;
            if(r<2)risk+=3;
            else if(Vector3.Angle(a.transform.forward,d)<w.halfAngle+6)risk+=2-r/w.distance;
        }
        return risk;
    }
    float disabledUntil;
    public float Offline=>Mathf.Max(0,disabledUntil-clock);
    public void Jam(){disabledUntil=clock+9;}
    public void Dispatch(Vector3 p){report=p;reportUntil=clock+5;}
    public Node PatrolTree=>watches.Count==0?null:watches[0].decision;
    int level;
    Material Tint(Color color)
    {
        var m=new Material(Shader.Find("Sprites/Default"));
        m.color=color;
        materials.Add(m);
        return m;
    }
    Transform Hardware(string label,Vector3 pos,Vector3 size,Material material)
    {
        var t=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
        t.name=label;
        t.SetParent(rig);
        t.position=pos;
        t.localScale=size;
        t.GetComponent<Collider>().enabled=false;
        t.GetComponent<Renderer>().sharedMaterial=material;
        return t;
    }
    public void Setup(RobberBehaviour ai,NavMeshAgent guard,int difficulty,bool playerThief)
    {
        target=ai.transform;
        level=Mathf.Clamp(difficulty,0,2);
        thief=playerThief;
        rig=new GameObject("Museum security").transform;
        blue=Tint(new Color(.12f,.85f,1,.24f));
        amber=Tint(new Color(1,.6f,.09f,.33f));
        red=Tint(new Color(1,.08f,.17f,.38f));
        device=Tint(new Color(.08f,.14f,.24f,1));
        beam=Tint(new Color(1,.08f,.17f,.94f));
        // The human officer commands a smaller support unit.
        int count=lab?2:thief ? 1+level*2 : 1+level;
        for(int i=0;i<count;i++)
        {
            var route=lab?labRoutes[i]:circuits[i];
            var cop=thief && i==0 ? guard : Instantiate(guard,route[0]+Vector3.up,Quaternion.identity,rig);
            cop.name="Patrol "+(i+1);
            cop.enabled=true;
            cop.updateRotation=true;
            cop.angularSpeed=230;
            cop.acceleration=16;
            cop.stoppingDistance=.5f;
            cop.avoidancePriority=65+i;
            if(NavMesh.SamplePosition(route[0],out var hit,3,NavMesh.AllAreas))
                cop.Warp(hit.position);
            officers.Add(cop);
            var w=new Watch{agent=cop,sensor=cop.transform,route=route,waypoint=1,
                halfAngle=36+level*4,distance=9+level*3};
            w.decision=new Selector("警卫优先级");
            w.decision.AddChild(new Leaf("近身拦截",()=>Arrest(w)));
            w.decision.AddChild(new Leaf("追击",()=>Chase(w)));
            w.decision.AddChild(new Leaf("调查与搜索",()=>Search(w)));
            w.decision.AddChild(new Leaf("巡逻",()=>Patrol(w)));
            AddSector(w);
        }
        if(lab)return;
        CameraPost(16,8,-20); CameraPost(-8,23,12);
        if(level>0)
        {
            CameraPost(9,16,205); CameraPost(20,19,174);
            Tripwire(11,17,10);
            Tripwire(-9,-4,25);
        }
        if(level==2)
        {
            CameraPost(-13,33,179); CameraPost(11,41,173);
            CameraPost(-7,39,94); CameraPost(6,7,-12);
            Tripwire(.6f,7,8); Tripwire(-9,-4,12);
        }
    }
    void Tripwire(float left,float right,float z)
    {
        beams.Add(Hardware("Laser",new Vector3((left+right)*.5f,2,z),
            new Vector3(right-left,.055f,.055f),beam));
        foreach(float x in new[]{left,right})
            Hardware("Emitter",new Vector3(x,1.87f,z),new Vector3(.19f,1,.19f),device);
    }
    void CameraPost(float x,float z,float bearing)
    {
        var p=new Vector3(x,4.4f,z);
        var head=Hardware("CCTV",p,new Vector3(.4f,.36f,.77f),device);
        var lens=Hardware("Sensor",p,new Vector3(.19f,.18f,.06f),beam);
        lens.SetParent(head);
        lens.localPosition=Vector3.forward*.52f;
        Hardware("Mount",p+Vector3.up*.42f,new Vector3(.09f,.65f,.09f),device);
        AddSector(new Watch{sensor=head,heading=bearing,distance=8+level,halfAngle=18});
    }
    void AddSector(Watch w)
    {
        var go=new GameObject("Sight",typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(rig);
        w.mesh=new Mesh{name="Clipped vision"};
        w.mesh.MarkDynamic();
        w.mesh.vertices=w.vertices;
        var indices=new int[(Rays-1)*3];
        for(int i=0;i<Rays-1;i++){indices[i*3+1]=i+1;indices[i*3+2]=i+2;}
        w.mesh.triangles=indices;
        go.GetComponent<MeshFilter>().sharedMesh=w.mesh;
        w.fan=go.GetComponent<MeshRenderer>();
        w.fan.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        watches.Add(w);
    }
    void Sense(Watch w,bool noisy)
    {
        if(!w.agent)w.sensor.rotation=Quaternion.Euler(0,w.heading+Mathf.Sin(clock*.87f+w.heading)*46,0);
        var eye=w.sensor.position;eye.y=2.65f;
        var d=target.position-eye;
        d.y=0;
        float r=d.magnitude;
        bool clear=r<w.distance && !Physics.Linecast(eye,target.position,Mask);
        w.visible=clear && ((r<1.6f && w.agent) || Vector3.Angle(w.sensor.forward,d)<w.halfAngle);
        w.heard=w.agent && noisy && r<6+level;
        w.vertices[0]=new Vector3(eye.x,Ground,eye.z);
        for(int i=0;i<Rays;i++)
        {
            var dir=Quaternion.AngleAxis(w.halfAngle*(2f*i/(Rays-1)-1),Vector3.up)*w.sensor.forward;
            float len=Physics.Raycast(eye,dir,out var hit,w.distance,Mask)?hit.distance:w.distance;
            w.vertices[i+1]=w.vertices[0]+dir*len;
        }
        w.mesh.vertices=w.vertices;
        w.mesh.RecalculateBounds();
    }
    void Report()
    {
        report=target.position;
        reportUntil=clock+3+level;
    }
    public void Step(bool noisy)
    {
        if(!rig || caught || Time.deltaTime<=0)return;
        clock+=Time.deltaTime;
        bool update=clock>=pulse;
        if(update)pulse=clock+.075f;
        bool trip=false;
        int k=0;
        foreach(var b in beams)
        {
            bool active=Offline<=0 && Mathf.Repeat(clock+k++*1.4f,5f)<3f;
            if(b.gameObject.activeSelf!=active)b.gameObject.SetActive(active);
            var d=target.position-b.position;
            if(active && Mathf.Abs(d.x)<b.localScale.x*.5f && Mathf.Abs(d.z)<.44f)trip=true;
        }
        if(trip)Report();
        alert=trip?1:0;
        int rank=0;
        foreach(var w in watches)
        {
            if(!w.agent)
            {
                w.fan.enabled=Offline<=0;
                if(Offline>0){w.visible=false;w.sight=0;continue;}
            }
            if(update)Sense(w,noisy);
            w.sight=Mathf.MoveTowards(w.sight,w.visible?1:0,Time.deltaTime*(w.visible?.74f+level*.32f:.45f));
            if(w.sight>=.95f && w.visible)Report();
            alert=Mathf.Max(alert,w.sight);
            if(w.agent && w.agent.isOnNavMesh && !(ManualLead && w.agent==officers[0]))w.decision.TickTracked();
            else w.priority=w.visible?1:0;
            rank=Mathf.Max(rank,w.priority);
            if(update)w.fan.sharedMaterial=w.priority>=3||w.sight>.85f?red:w.priority>0||!w.agent?amber:blue;
        }
        if(reportUntil>clock)alert=Mathf.Max(alert,.7f);
        state=caught?"抓捕":trip?"激光触发":rank>=3?"追击":rank==2?"搜索":rank==1?"调查":"巡逻";
    }
    Status Arrest(Watch w)
    {
        bool near=w.visible && w.sight>.72f && (w.sensor.position-target.position).sqrMagnitude<2.65f;
        w.contact=near?w.contact+Time.deltaTime:0;
        if(w.contact<(lab?.72f-.2f*level:thief?.32f:1.8f))return Status.FAILURE;
        caught=true;
        return Status.SUCCESS;
    }
    void Go(Watch w,Vector3 p,float speed)
    {
        w.agent.speed=speed;
        if(clock<w.repath)return;
        w.repath=clock+.24f;
        w.agent.SetDestination(p);
    }
    Status Chase(Watch w)
    {
        if(!w.visible || w.sight<.72f)return Status.FAILURE;
        w.memory=target.position;
        w.deadline=clock+6;
        w.priority=3;
        Go(w,w.memory,thief?5.2f+level:3.9f);
        return Status.SUCCESS;
    }
    Status Search(Watch w)
    {
        if(w.heard || w.visible || clock<reportUntil)
        {
            w.memory=w.heard || w.visible?target.position:report;
            w.deadline=clock+4;
        }
        if(clock>=w.deadline)return Status.FAILURE;
        w.priority=1;
        if((w.memory-w.sensor.position).sqrMagnitude<2 && !w.visible)
        {
            w.priority=2;
            if(w.agent.hasPath)w.agent.ResetPath();
            w.sensor.Rotate(0,112*Time.deltaTime,0);
        }
        else Go(w,w.memory,3.5f);
        return Status.SUCCESS;
    }
    Status Patrol(Watch w)
    {
        w.priority=0;
        if(!w.agent.pathPending && (w.agent.pathStatus!=NavMeshPathStatus.PathComplete ||
            (w.sensor.position-w.route[w.waypoint]).sqrMagnitude<3))
            w.waypoint=(w.waypoint+1)%w.route.Length;
        Go(w,w.route[w.waypoint],2.25f+level*.28f);
        return Status.SUCCESS;
    }
    public void Shutdown()
    {
        if(rig){rig.gameObject.SetActive(false);Destroy(rig.gameObject);}
        foreach(var w in watches)if(w.mesh)Destroy(w.mesh);
        foreach(var m in materials)if(m)Destroy(m);
        watches.Clear();materials.Clear();officers.Clear();beams.Clear();
        rig=null;
    }
    void OnDestroy()=>Shutdown();
}



