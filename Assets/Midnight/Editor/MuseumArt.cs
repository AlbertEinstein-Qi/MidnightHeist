using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Decoration pass for the duplicate gallery. All geometry is render-only.
public static class MuseumArt
{
    const float Y = 1.375f;
    const string Folder = "Assets/Midnight/Museum";
    static readonly Dictionary<Material,List<CombineInstance>> batches = new Dictionary<Material,List<CombineInstance>>();
    static Transform root;
    static Mesh cube;
    static Material navy, gold, lamp, cyan, stone, oak, green, glass, rose;
    static Color Tint(string rgb)
    {
        ColorUtility.TryParseHtmlString("#" + rgb, out var color);
        return color;
    }

    static Material Surface(string label,string rgb,float glow=0,float polish=.32f)
    {
        string path=Folder+"/"+label+".mat";
        var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(existing) return existing;
        var material=new Material(Shader.Find("Standard")) {name=label,color=Tint(rgb)};
        material.SetFloat("_Glossiness",polish);
        if(glow>0)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor",material.color*glow);
        }
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    static void Block(Material m,Vector3 p,Vector3 size,float yaw=0,float roll=0)
    {
        if(!batches.TryGetValue(m,out var list)) batches[m]=list=new List<CombineInstance>();
        list.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(p,Quaternion.Euler(0,yaw,roll),size)});
    }

    static void Flush(string area)
    {
        foreach(var batch in batches)
        {
            var label=area+"_"+batch.Key.name;
            var mesh=new Mesh {name=label,indexFormat=IndexFormat.UInt32};
            mesh.CombineMeshes(batch.Value.ToArray());
            var path=Folder+"/"+label+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing)
            {
                EditorUtility.CopySerialized(mesh,existing);
                Object.DestroyImmediate(mesh);
                mesh=existing;
                EditorUtility.SetDirty(existing);
            }
            else AssetDatabase.CreateAsset(mesh,path);
            var go=new GameObject(label);
            go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var render=go.AddComponent<MeshRenderer>();
            render.sharedMaterial=batch.Key;
            render.shadowCastingMode=ShadowCastingMode.Off;
        }
        batches.Clear();
    }

    static void Sign(string text,Vector3 pos,float rotation,float size)
    {
        var sign=new GameObject(text).AddComponent<TextMesh>();
        sign.transform.SetParent(root,false);
        sign.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,rotation,0));
        sign.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        sign.GetComponent<MeshRenderer>().sharedMaterial=sign.font.material;
        sign.fontSize=80;
        sign.characterSize=size/8f;
        sign.anchor=TextAnchor.MiddleCenter;
        sign.alignment=TextAlignment.Center;
        sign.color=Tint("FFE5AD");
        sign.text=text;
    }

    static void Spot(Vector3 pos,Vector3 target,float angle,float intensity,string color)
    {
        var spot=new GameObject("Track light").AddComponent<Light>();
        spot.transform.SetParent(root,false);
        spot.transform.position=pos;
        spot.transform.LookAt(target);
        spot.type=LightType.Spot;
        spot.color=Tint(color);
        spot.spotAngle=angle;
        spot.range=9;
        spot.intensity=intensity;
        spot.shadows=LightShadows.None;
        Block(navy,pos+Vector3.up*.09f,new Vector3(.3f,.2f,.3f));
        Block(lamp,pos,new Vector3(.21f,.05f,.21f));
    }

    static void Portal(string name,int side)
    {
        var door=GameObject.Find(name).transform;
        var p=door.position;
        float yaw=side==-1?90:-90;
        var origin=new Vector3(p.x,Y,p.z);
        var normal=Vector3.right*side;
        var along=Vector3.forward*side;
        Block(navy,origin+Vector3.up*4.38f,new Vector3(1.35f,.88f,6.2f));
        Sign(side==1?"01   /   GRAND HALL":"02   /   SERVICE",origin+Vector3.up*4.39f+normal*.69f,yaw,.46f);
        Block(lamp,origin+Vector3.up*3.95f,new Vector3(1.36f,.052f,6.23f));
        for(int i=-1;i<=1;i+=2)
        {
            var jamb=origin+along*(i*2.65f);
            for(int j=0;j<3;j++)
                Block(j==1?lamp:gold,jamb+along*(i*j*.19f)+Vector3.up*2.1f,new Vector3(.95f,.1f+4.12f-j*.26f,.077f));
            for(int j=0;j<7;j++)
                Block(lamp,origin+along*(i*1.94f)+normal*(1+j*.55f)+Vector3.up*.04f,new Vector3(.32f,.03f,.075f));
        }
        // These inlays follow the door when the access logic hides it.
        foreach(float offset in new[]{-1f,1f})
        {
            var stripe=new GameObject("Sliding panel detail");
            stripe.transform.position=p+Vector3.forward*offset;
            stripe.transform.localScale=new Vector3(.64f,2.89f,1.58f);
            stripe.transform.SetParent(door,true);
            stripe.AddComponent<MeshFilter>().sharedMesh=cube;
            stripe.AddComponent<MeshRenderer>().sharedMaterial=glass;
        }
        for(int i=0;i<2;i++)
        {
            var mark=new GameObject("Access stripe");
            mark.transform.position=p+Vector3.up*(.42f+i*.21f);
            mark.transform.localScale=new Vector3(.66f,.05f,3.93f);
            mark.transform.SetParent(door,true);
            mark.AddComponent<MeshFilter>().sharedMesh=cube;
            mark.AddComponent<MeshRenderer>().sharedMaterial=gold;
        }
    }

    static void Exterior()
    {
        Portal("FrontDoor",1);
        Portal("BackDoor",-1);
        // Recessed, illuminated art-deco panels along the long exterior walls.
        foreach(int side in new[]{-1,1})
        {
            float x=side>0?17.28f:-9.88f;
            float zGate=side>0?13.65f:30.7f;
            for(int i=0;i<10;i++)
            {
                float z=3.58f+4.07f*i;
                if(Mathf.Abs(z-zGate)<4.3f) continue;
                var p=new Vector3(x,3.13f,z);
                Block(navy,p,new Vector3(.71f,2.86f,3.86f));
                Block(glass,p,new Vector3(.74f,2.69f,3.64f));
                for(int n=-3;n<=3;n++)
                {
                    float h=2.35f-.48f*Mathf.Abs(n);
                    Block(n==0?lamp:gold,p+Vector3.forward*(n*.35f),new Vector3(.78f,h,.058f));
                }
                Block(gold,p+Vector3.forward*1.97f,new Vector3(.8f,3.48f,.085f));
            }
        }
        var facade=new Vector3(3.46f,3.22f,1.16f);
        Block(navy,facade,new Vector3(26.96f,2.97f,.38f));
        Sign("M  I  D  N  I  G  H  T",facade+new Vector3(0,.38f,-.22f),0,.96f);
        Sign("M U S E U M     O F     M O D E R N     A R T",facade+new Vector3(0,-.52f,-.22f),0,.29f);
        for(int i=0;i<11;i++)
        foreach(int side in new[]{-1,1})
            Block(i%4==0?lamp:gold,facade+new Vector3((6+i*.69f)*side,0,-.22f),new Vector3(.065f,2.4f-i%4*.28f,.09f));
        for(int i=0;i<6;i++)
        {
            var p=new Vector3(-8+i*4.64f,4.93f,1.18f);
            Block(navy,p,new Vector3(.12f,.13f,1.12f));
            Spot(p+Vector3.back*.55f,p+new Vector3(0,-3,-.8f),66,2.5f,"FFD599");
        }
        Flush("Facade");
    }

    static void Exhibition()
    {
        var floor=new Vector3(3.67f,Y+.008f,22.15f);
        Block(stone,floor,new Vector3(27,.013f,41.26f));
        for(int i=0;i<10;i++)
            Block(oak,floor+new Vector3(0,.01f,(i-4.5f)*4.04f),new Vector3(26.8f,.01f,.026f));
        for(int i=0;i<7;i++)
            Block(oak,floor+new Vector3((i-3)*4.15f,.01f,0),new Vector3(.026f,.01f,41));
        var jewel=new Vector3(3.29f,Y,11.75f);
        for(int i=0;i<64;i++)
        {
            float a=i*360f/64;
            var axis=Quaternion.Euler(0,a,0)*Vector3.forward;
            Block(gold,jewel+axis*2.94f+Vector3.up*.032f,new Vector3(.3f,.015f,.063f),a);
            Block(i%8==0?cyan:oak,jewel+axis*2.63f+Vector3.up*.038f,new Vector3(.051f,.015f,i%8==0?.43f:.19f),a);
        }
        for(int i=0;i<4;i++)
        {
            float a=i*90;
            var axis=Quaternion.Euler(0,a,0)*Vector3.forward;
            Block(cyan,jewel+axis*.804f+Vector3.up*.18f,new Vector3(1.56f,.066f,.042f),a);
            Block(gold,jewel+axis*.804f+Vector3.up*1.31f,new Vector3(1.56f,.022f,.042f),a);
        }
        // A relief installation on the inner north wall of the jewel room.
        var center=new Vector3(3.47f,3.16f,17.15f);
        Block(navy,center,new Vector3(9.1f,2.87f,.18f));
        for(int i=-18;i<=18;i++)
        {
            var height=.26f+1.84f*Mathf.Abs(Mathf.Cos(i*.22f));
            Block(i%6==0?cyan:gold,center+new Vector3(.227f*i,0,-.11f),new Vector3(.102f,height,.08f));
        }
        Sign("P R I S M    /    0 3",center+new Vector3(0,-1.24f,-.12f),0,.29f);
        foreach(float x in new[]{.52f,6.35f})
        {
            Block(navy,new Vector3(x,4.96f,16.51f),new Vector3(.1f,.12f,2));
            Spot(new Vector3(x,4.85f,15.57f),new Vector3(x,2.2f,17.1f),65,4,"FFCD87");
        }
        GameObject.Find("Logo")?.SetActive(false);
        foreach(string title in new[]{"Cafe","MonaLisa","Mondrian","Waterlillies","Sunflowers","Gothic","Face"})
        {
            var painting=GameObject.Find(title);
            if(!painting) continue;
            var pos=painting.transform.position;
            var normal=pos.z>40?Vector3.back:(pos.x>12?Vector3.left:Vector3.right);
            var track=pos+Vector3.up*1.8f;
            Block(navy,track+normal*.92f,new Vector3(.088f,.09f,2.24f),normal.x==0?0:90);
            Spot(track+normal*1.93f,pos,71,3.7f,"FFE4B1");
        }
        Flush("Collection");
    }

    static void City()
    {
        var rng=new System.Random(61);
        foreach(Transform child in GameObject.Find("Night Gallery").transform)
        {
            if(child.name=="Walkway") child.GetComponent<Renderer>().sharedMaterial=oak;
            if(child.name!="Skyline") continue;
            var b=child.GetComponent<Renderer>().bounds;
            var inward=new Vector3(4-b.center.x,0,16-b.center.z);
            bool east=Mathf.Abs(inward.x)>Mathf.Abs(inward.z);
            var direction=east?Vector3.right*Mathf.Sign(inward.x):Vector3.forward*Mathf.Sign(inward.z);
            var cross=Vector3.Cross(direction,Vector3.up);
            var start=b.center+direction*(east?3.54f:4.04f);
            for(float j=3;j<b.size.y-1;j+=1.47f)
                for(int k=-2;k<=2;k++)
                {
                    if(rng.NextDouble()>.44) continue;
                    var p=start+cross*(k*1.19f)+Vector3.up*(j-b.extents.y);
                    Block(rng.Next(5)==0?gold:glass,p,new Vector3(.79f,.51f,.07f),east?90:0);
                }
            Block(rose,new Vector3(start.x,b.max.y+.12f,start.z),Vector3.one*.19f);
        }
        for(int side=-1;side<=1;side+=2)
            for(int i=0;i<10;i++)
            {
                var p=new Vector3(4+side*31.4f,Y,-14+7.2f*i);
                Block(navy,p+Vector3.up*.47f,new Vector3(2.4f,.94f,5.3f));
                Block(gold,p+Vector3.up*.88f,new Vector3(2.44f,.04f,5.32f));
                Block(green,p+Vector3.up*1.18f,new Vector3(2.08f,.65f,5.04f));
                Block(oak,p+Vector3.up*2.56f,new Vector3(.34f,3,.34f));
                for(int j=0;j<3;j++)
                    Block(green,p+Vector3.up*(4.1f+j*.72f),new Vector3(3.14f-.61f*j,1.7f,3.14f-.61f*j),i*32+j*19);
            }
        Flush("Boulevard");
    }

    public static void Build()
    {
        if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Midnight","Museum");
        root=new GameObject("Museum | Midnight collection").transform;
        batches.Clear();
        cube=GameObject.Find("FrontDoor").GetComponent<MeshFilter>().sharedMesh;
        navy=Surface("Lacquer","13203D",.05f,.62f);
        gold=Surface("Champagne","DE9C48",.4f,.56f);
        lamp=Surface("Filament","FFD492",1.32f);
        cyan=Surface("Optical","42F4F2",1.12f);
        stone=Surface("Terrazzo","697B95",.072f,.48f);
        green=Surface("Juniper","1E5856",.10f);
        oak=Surface("Bronze","976538",.14f);
        glass=Surface("Sapphire","224D76",.45f,.63f);
        rose=Surface("Aviation","FF4659",1.2f);
        var sun=GameObject.Find("Directional Light").GetComponent<Light>();
        sun.intensity=.63f;
        sun.color=Tint("AFCAFF");
        sun.shadowStrength=.62f;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=Tint("839CCA");
        RenderSettings.ambientEquatorColor=Tint("56638A");
        RenderSettings.ambientGroundColor=Tint("354162");
        RenderSettings.fogColor=Tint("101B3C");
        RenderSettings.fogStartDistance=48;
        RenderSettings.fogEndDistance=104;
        if(Camera.main) Camera.main.backgroundColor=RenderSettings.fogColor;
        Exterior();
        Exhibition();
        City();
        AssetDatabase.SaveAssets();
    }
}
