using System;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;

public static class GalleryBuild
{
    public const string ScenePath = "Assets/Lab03/NightGallery.unity";
    const float Floor = 1.375f;
    static Transform detail;
    static Material ink, brass, mint, ember, ivory;
    static Color Hex(string code) { ColorUtility.TryParseHtmlString("#"+code,out Color color); return color; }
    static Material Mat(string name,string color,float glow=0)
    {
        string path = "Assets/Lab03/"+name+".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m,path); }
        m.color = Hex(color);
        m.SetFloat("_Glossiness",.32f);
        if (glow>0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",m.color*glow); }
        EditorUtility.SetDirty(m);
        return m;
    }
    static GameObject Box(string name,Vector3 pos,Vector3 scale,Material mat,bool solid=false)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name=name;
        obj.transform.SetParent(detail);
        obj.transform.position=pos;
        obj.transform.localScale=scale;
        obj.GetComponent<Renderer>().sharedMaterial=mat;
        if (!solid) Object.DestroyImmediate(obj.GetComponent<Collider>());
        else obj.layer=8;
        return obj;
    }
    static void Lamp(Vector3 pos,Color color,float power,float range,Transform parent=null)
    {
        var l=new GameObject("Accent").AddComponent<Light>();
        l.transform.SetParent(parent ? parent : detail);
        l.type=LightType.Point;
        l.transform.position=pos;
        l.intensity=power;
        l.range=range;
        l.color=color;
    }
    static Transform Marker(string name,float x,float z)
    {
        var t=new GameObject(name).transform;
        t.SetParent(detail);
        t.position=new Vector3(x,Floor,z);
        return t;
    }
    static Bounds BoundsOf(GameObject obj)
    {
        var list=obj.GetComponentsInChildren<Renderer>();
        var b=list[0].bounds;
        foreach (var r in list) b.Encapsulate(r.bounds);
        return b;
    }
    static void Ground(GameObject obj,Vector3 center)
    {
        var b=BoundsOf(obj);
        obj.transform.position+=center-new Vector3(b.center.x,b.min.y,b.center.z);
        Debug.Log("[Bounds] "+obj.name+" "+BoundsOf(obj));
    }
    static Lock Gate(string name,int sign)
    {
        var obj=GameObject.Find(name);
        var gate=obj.AddComponent<Lock>();
        var p=obj.transform.position;
        gate.outside=new Vector3(p.x+sign*1.65f,Floor,p.z);
        gate.locked=ember;
        gate.available=mint;
        gate.SetLock(false);
        var obstacle=obj.GetComponent<NavMeshObstacle>();
        obstacle.enabled=obstacle.carving=true;
        obstacle.carveOnlyStationary=false;
        obstacle.size=new Vector3(1.2f,1,1.08f);
        foreach(int side in new[]{-1,1})
        {
            Box("Gate pillar",p+new Vector3(0,.15f,side*2.22f),new Vector3(1,4.35f,.32f),ink,true);
            var strip=Box("Gate brass",p+new Vector3(.52f*sign,.15f,side*2.22f),new Vector3(.04f,4.3f,.09f),brass);
            if(side==1) for(int n=0;n<(sign==1?1:2);n++)
                Box("Entrance index",p+new Vector3(.53f*sign,2.3f,n*.4f-.1f),new Vector3(.06f,.42f,.18f),ivory);
        }
        Box("Gate lintel",p+Vector3.up*2.32f,new Vector3(1, .64f,4.8f),ink);
        Lamp(p+new Vector3(2*sign,1.6f,0),Hex("FFD08C"),1.55f,8);
        return gate;
    }
    [MenuItem("Lab03/Rebuild from GalleryStarter")]
    public static void Create()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var src=EditorSceneManager.OpenScene("Assets/BTree.unity");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        foreach(var root in src.GetRootGameObjects()) SceneManager.MoveGameObjectToScene(root,scene);
        EditorSceneManager.CloseScene(src,true);
        detail=new GameObject("Night Gallery").transform;
        ink=Mat("Midnight","1D2943");
        brass=Mat("Gold","E09A43",.3f);
        ivory=Mat("Light","FFDB90",1.1f);
        ember=Mat("Sealed","EF425D",.45f);
        mint=Mat("Unlocked","16A5A2",.45f);
        var jewel=Mat("Prism","33EEFF",.7f);
        var tile=Mat("Marble","62748B");
        tile.mainTexture=AssetDatabase.LoadAssetAtPath<Texture>("Assets/Textures/TexturesCom_Marble_TilesDiagonal_512_albedo.tif");
        tile.mainTextureScale=new Vector2(64,64);
        var gallery=GameObject.Find("Gallery");
        gallery.GetComponent<Renderer>().sharedMaterial=tile;
        gallery.layer=8;
        var sand=Mat("Travertine","E3CBA8");
        foreach(var r in gallery.GetComponentsInChildren<Renderer>())
        {
            if (r.name!="Wall") continue;
            r.gameObject.layer=8;
            var b=r.bounds;
            r.sharedMaterial=sand;
            Box("Cornice",b.center+Vector3.up*b.extents.y,b.size+new Vector3(.16f,.18f-b.size.y,.16f),ink);
            Box("Crown light",b.center+Vector3.up*(b.extents.y+.106f),new Vector3(b.size.x,.04f,b.size.z),brass);
            Box("Skirting",new Vector3(b.center.x,Floor+.14f,b.center.z),new Vector3(b.size.x+.1f,.28f,b.size.z+.1f),ink);
        }
        var plinth=GameObject.Find("Plinth");
        plinth.layer=8;
        plinth.GetComponent<Renderer>().sharedMaterial=ink;
        Box("Display lip",new Vector3(3.29f,2.96f,11.75f),new Vector3(1.68f,.08f,1.68f),brass);
        Lamp(new Vector3(3.29f,4,11.75f),Color.cyan,3,7);
        var diamond=GameObject.Find("H3DDiamond");
        if (diamond.GetComponent<Rotate>()) Object.DestroyImmediate(diamond.GetComponent<Rotate>());
        foreach(var r in diamond.GetComponentsInChildren<Renderer>()) r.sharedMaterial=jewel;
        diamond.transform.localScale*=.52f;
        Ground(diamond,new Vector3(3.29f,3.36f,11.75f));
        var van=GameObject.Find("GetawayVan");
        Ground(van,new Vector3(26,Floor,-9));
        var vb=BoundsOf(van);
        var hull=Box("Van collider",vb.center, vb.size,ink,true);
        hull.GetComponent<Renderer>().enabled=false;
        var front=Gate("FrontDoor",1);
        var back=Gate("BackDoor",-1);
        var robber=GameObject.Find("Robber");
        var agent=robber.GetComponent<NavMeshAgent>();
        agent.enabled=false;
        agent.speed=6.6f;
        agent.acceleration=25;
        agent.angularSpeed=500;
        agent.stoppingDistance=.12f;
        agent.baseOffset=1;
        robber.transform.SetPositionAndRotation(new Vector3(23,Floor+1,-2),Quaternion.Euler(0,-9,0));
        
        Debug.Log("[Bounds] Robber "+BoundsOf(robber));
        var ai=robber.AddComponent<RobberBehaviour>();
        ai.frontdoor=front.gameObject; ai.backdoor=back.gameObject;
        ai.van=van; ai.diamond=diamond;
        ai.pickup=Marker("Pickup",4.88f,11.75f);
        ai.dropoff=Marker("Unload",26,vb.max.z+.95f);
        var cop=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Easy Primitive People/Prefab/Cop.prefab"));
        cop.name="Player";
        cop.transform.rotation=Quaternion.Euler(0,-12,0);
        Ground(cop,new Vector3(20.5f,Floor,3));
        foreach(var actor in new[]{cop,robber})
            foreach(var c in actor.GetComponentsInChildren<Collider>()) c.enabled=false;
        var guard=cop.AddComponent<NavMeshAgent>();
        guard.enabled=false;
        guard.baseOffset=cop.transform.position.y-Floor;
        guard.updateRotation=false;
        guard.obstacleAvoidanceType=ObstacleAvoidanceType.NoObstacleAvoidance;
        var cam=GameObject.Find("Main Camera").GetComponent<Camera>();
        cam.orthographic=false;
        cam.fieldOfView=52;
        cam.nearClipPlane=.08f;
        cam.farClipPlane=260;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=Hex("182746");
        cam.transform.position=new Vector3(30,9,-11);
        cam.transform.LookAt(new Vector3(20,2,4));
        var director=cam.gameObject.AddComponent<GalleryGame>();
        director.ai=ai;
        director.guard=guard;
        var sun=GameObject.Find("Directional Light").GetComponent<Light>();
        sun.color=Hex("FFE0BB"); sun.intensity=1.06f; sun.shadows=LightShadows.Soft;
        sun.transform.rotation=Quaternion.Euler(52,-32,0);
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=Hex("9EABCF");
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogStartDistance=40;
        RenderSettings.fogEndDistance=105;
        RenderSettings.fogColor=cam.backgroundColor;
        Plaza();
        var surface=new GameObject("AI Navigation").AddComponent<NavMeshSurface>();
        surface.layerMask=1<<8;
        surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        surface.collectObjects=CollectObjects.Volume;
        surface.center=new Vector3(4,2,16);
        surface.size=new Vector3(60,4,78);
        surface.overrideVoxelSize=true; surface.voxelSize=.105f;
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        if(!surface.navMeshData) throw new Exception("Missing mesh");
        const string path="Assets/Lab03/GalleryNav.asset";
        var saved=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        if(saved)
        {
            surface.RemoveData();
            EditorUtility.CopySerialized(surface.navMeshData,saved);
            EditorUtility.SetDirty(saved);
            surface.navMeshData=saved;
            surface.AddData();
        }
        else AssetDatabase.CreateAsset(surface.navMeshData,path);
        // Enable in Start, after the surface registers its data.
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        PlayerSettings.productName="Night Gallery";
        PlayerSettings.defaultScreenWidth=1440; PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        AssetDatabase.SaveAssets();
        Debug.Log("[Gallery] Scene ready "+NavMesh.CalculateTriangulation().indices.Length);
    }
    static void Plaza()
    {
        var slate=Mat("Slate","354866");
        for(int i=0;i<4;i++)
        {
            var p=new Vector3(3.5f,Floor+.012f,22);
            bool vertical=i<2;
            p+=vertical ? Vector3.right*(i==0?-15:15) : Vector3.forward*(i==2?-22:22);
            Box("Border",p,vertical?new Vector3(.16f,.02f,44):new Vector3(30,.02f,.16f),brass);
        }
        for(int n=0;n<13;n++)
            Box("Walkway",new Vector3(21.4f,Floor+.023f,13.6f-n*1.55f),new Vector3(1.4f,.025f,.32f),brass);
        for(int i=-2;i<=2;i++)
            Box("Parking",new Vector3(26+i*5,Floor+.01f,-10),new Vector3(.09f,.02f,10),ivory);
        for(int i=0;i<8;i++)
        {
            float x=i<4?-16:28;
            float z=2+12*(i%4);
            Box("Bollard",new Vector3(x,2,z),new Vector3(.54f,1.4f,.54f),ink,true);
            Box("Lantern",new Vector3(x,2.8f,z),new Vector3(.51f,.32f,.51f),ivory);
            Lamp(new Vector3(x,3.4f,z),Hex("FFAE55"),2.5f,8);
        }
        var rng=new System.Random(7);
        for(int i=0;i<48;i++)
        {
            float a=i*Mathf.PI/24;
            float h=rng.Next(6,29);
            Vector3 p=new Vector3(4+48*Mathf.Cos(a),h/2,16+54*Mathf.Sin(a));
            Box("Skyline",p,new Vector3(7,h,8),i%2==0?ink:slate);
            for(int j=0;j<3;j++)
                Box("Penthouse",p+Vector3.up*(h/2-1-j*1.5f),new Vector3(7.05f,.18f,8.05f),i%4==0?brass:slate);
        }
    }
    [MenuItem("Lab03/Build Windows player")]
    public static void Export()
    {
        var r=BuildPipeline.BuildPlayer(new[]{ScenePath},"../NightGallery/NightGallery.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(r.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Windows build failed");
    }
}
