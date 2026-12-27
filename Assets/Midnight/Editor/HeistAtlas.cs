using System.IO;
using UnityEngine;
using UnityEditor;

// Slice only the ornamental areas of the approved boards. Coordinates use preview widths.
public static class HeistAtlas
{
    [MenuItem("Midnight/Import UI ornaments")]
    public static void Bake()
    {
        var output="Assets/Midnight/Resources/Engravings";
        Directory.CreateDirectory(output);
        Texture2D src=null;
        float ratio=1;
        void Board(string name,int width=840)
        {
            if(src)Object.DestroyImmediate(src);
            src=new Texture2D(2,2);
            src.LoadImage(File.ReadAllBytes("../../specs/midnight-heist/assets/pages/"+name+"-v1.png"));
            ratio=src.width/(float)width;
        }
        void Part(string name,int x,int y,int w,int h,float radius=0)
        {
            int W=Mathf.RoundToInt(w*ratio),H=Mathf.RoundToInt(h*ratio);
            var pixels=src.GetPixels(Mathf.RoundToInt(x*ratio),src.height-Mathf.RoundToInt(y*ratio)-H,W,H);
            if(radius>0)
                for(int j=0;j<H;j++)for(int i=0;i<W;i++)
                {
                    var d=new Vector2(i-W*.5f,j-H*.5f).magnitude/ratio;
                    if(name=="compass" && d<71)pixels[j*W+i]=new Color(.063f,.063f,.114f,1);
                    if(name=="compass" && Mathf.Abs(i-W*.5f)<14*ratio && j>H*.8f)continue;
                    pixels[j*W+i].a=Mathf.Clamp01(radius+.5f-d);
                }
            var tile=new Texture2D(W,H);
            tile.SetPixels(pixels);tile.Apply();
            File.WriteAllBytes(output+"/"+name+".png",tile.EncodeToPNG());
            Object.DestroyImmediate(tile);
        }
        Board("menu");
        Part("title",5,10,338,147);
        Part("foot",5,387,338,68);
        Part("left",5,158,13,184);
        Part("right",327,158,16,184);
        Part("mode1",81,166,42,33);
        Part("mode2",81,221,42,33);
        Part("mode3",81,277,42,33);
        Board("tree");
        Part("monitor",6,12,336,63);
        Part("thistle",6,412,336,40);
        Board("result");
        Part("laurel",243,34,354,54);
        Part("ribbon",265,219,310,58);
        Part("edge",240,89,55,166);
        Part("end",239,358,359,32);
        Board("thief-hud");
        Part("castle",12,18,45,65);
        Board("ui-kit",1112);
        Part("compass",462,318,190,188,81);
        Part("skill",773,115,124,124,61);
        Part("eye",422,128,54,36);
        Part("coin",769,384,56,49);
        Part("lock0",73,372,42,53);
        Part("lock1",181,372,42,53);
        Part("lock2",288,372,42,53);
        Part("line",93,510,923,26);
        Part("paper",191,557,90,33);
        Part("foil",324,558,90,32);
        Object.DestroyImmediate(src);
        AssetDatabase.Refresh();
    }
}
