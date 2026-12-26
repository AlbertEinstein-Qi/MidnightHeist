using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using MCPForUnity.Editor.Services;
using P=RobberBehaviour.Phase;

[InitializeOnLoad]
public static class GalleryCheck
{
    const string Key="Gallery.PlayCheck";
    static int step;
    static bool rear, picked, entrance;
    static Vector3 start;
    static GalleryCheck() { EditorApplication.update+=Tick; }
    public static void Run()
    {
        EditorSceneManager.OpenScene(GalleryBuild.ScenePath);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    public static void RebuildAndRun() { GalleryBuild.Create(); Run(); }
    [MenuItem("Lab03/Open gallery and connect MCP")]
    public static void Connect()
    {
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(GalleryBuild.ScenePath);
        EditorApplication.delayCall+=async () =>
        {
            if (!MCPServiceLocator.Bridge.IsRunning) await MCPServiceLocator.Bridge.StartAsync();
            Debug.Log("[Gallery] MCP connected="+MCPServiceLocator.Bridge.IsRunning);
        };
    }
    static void Shot(string key)
    {
        var cam=Camera.main;
        RenderTexture rt=RenderTexture.GetTemporary(1200,700,24);
        var old=RenderTexture.active;
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        var tex=new Texture2D(1200,700,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,1200,700),0,0);
        tex.Apply();
        File.WriteAllBytes("../_搭建记录/"+key+".png",tex.EncodeToPNG());
        cam.targetTexture=null;
        RenderTexture.active=old;
        RenderTexture.ReleaseTemporary(rt);
        UnityEngine.Object.Destroy(tex);
    }
    static void Check(bool ok,string msg)
    {
        if(!ok) throw new Exception("FAIL "+msg);
        Debug.Log("[PASS] "+msg);
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false) || !EditorApplication.isPlaying || Time.time<.4f) return;
        try
        {
            var game=Camera.main.GetComponent<GalleryGame>();
            var ai=game.ai;
            var p=ai.Current;
            if(Time.time>155 || p==P.NoPath) throw new Exception("Timeout or path failure "+step+" "+p+" "+ai.transform.position);
            switch(step)
            {
                case 0:
                    Check(ai.Agent.isOnNavMesh && game.guard.isOnNavMesh,"Agents placed");
                    start=ai.transform.position;
                    ai.money=500;
                    Time.timeScale=3;
                    step++; break;
                case 1:
                    if(Time.time<1.2f) return;
                    Check(p==P.Standby && ai.transform.position==start,"500 holds");
                    Shot("Start"); game.ChangeView(2); step++; break;
                case 2:
                    if(Time.time<1.7f)return;
                    Shot("Plan"); game.ChangeView(0); ai.money=499; step++; break;
                case 3:
                    if(p==P.Front && ai.transform.position.z>4 && !entrance) {Shot("Front"); entrance=true;}
                    if(p==P.Collect && ai.transform.position.x<11 && !picked) {Shot("Display"); picked=true;}
                    if(p==P.Return && ai.Carrying && ai.diamond.transform.parent==ai.transform && !rear) {Shot("Carry"); rear=true;}
                    if(p!=P.Complete)return;
                    Check(entrance && picked && rear && ai.money==799 && ai.Front.IsOpen && !ai.Back.IsOpen && !ai.diamond.activeSelf,"499 front pickup return +300");
                    game.ResetRound(); ai.Front.SetLock(true); ai.money=400; rear=picked=false; step++; break;
                case 4:
                    if(p==P.Back) rear=true;
                    if(p==P.Return && ai.Carrying) picked=true;
                    if(p!=P.Complete) return;
                    Check(rear && picked && ai.money==700 && ai.Back.IsOpen && !ai.Front.IsOpen,"front locked back entry return");
                    game.ResetRound(); ai.Front.SetLock(true); ai.Back.SetLock(true); ai.money=400; step++; break;
                case 5:
                    if(p!=P.Blocked) return;
                    Check(ai.money==400 && !ai.Carrying && ai.diamond.activeSelf,"both locked");
                    ai.Back.SetLock(false); step++; break;
                case 6:
                    if(!ai.Running) return;
                    Check(true,"unlock retries");
                    game.ResetRound(); game.ChangeView(1); start=game.guard.transform.position; step++; break;
                case 7:
                    if((game.guard.transform.position-start).magnitude<1) {game.MoveGuard(Vector3.right);return;}
                    Shot("Player");
                    Check(game.View==1,"guard movement");
                    ai.money=400; step++; break;
                case 8:
                    if(!ai.Running) return;
                    if(!game.TryArrest())
                    {
                        if(p!=P.Front) throw new Exception("Missed interception");
                        return;
                    }
                    Check(ai.Current==P.Caught,"guard proximity and line of sight");
                    game.ResetRound();
                    Check(ai.money==800 && ai.diamond.activeSelf && ai.Current==P.Standby,"reset");
                    Debug.Log("[PASS] GALLERY COMPLETE");
                    SessionState.EraseBool(Key);
                    EditorApplication.Exit(0);break;
            }
        }
        catch(Exception e) { Debug.LogException(e); SessionState.EraseBool(Key); EditorApplication.Exit(1); }
    }
}
