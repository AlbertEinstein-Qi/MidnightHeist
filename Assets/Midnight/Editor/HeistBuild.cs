using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;
public static class HeistBuild
{
    const string path="Assets/Midnight/MidnightHeist.unity";
    public static void Make()
    {
        var scene=EditorSceneManager.OpenScene(GalleryBuild.ScenePath);
        EditorSceneManager.SaveScene(scene,path);
        var old=UnityEngine.Object.FindObjectOfType<GalleryGame>();
        var cam=old.gameObject;
        var game=cam.AddComponent<HeistGame>();
        game.ai=old.ai;
        game.guard=old.guard;
        UnityEngine.Object.DestroyImmediate(old);
        game.ai.gameObject.AddComponent<FigureMotion>();
        game.guard.gameObject.AddComponent<FigureMotion>();
        cam.AddComponent<HeistUI>();
        cam.AddComponent<TreePanel>();
        cam.AddComponent<HeistProof>();
        MuseumArt.Build();
        EditorSceneManager.SaveScene(scene,path);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true),new EditorBuildSettingsScene(GalleryBuild.ScenePath,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("MIDNIGHT SCENE READY");
    }
    public static void Check()
    {
        Make();
        EditorApplication.EnterPlaymode();
    }
    public static void Export()
    {
        var report=BuildPipeline.BuildPlayer(new[]{path,GalleryBuild.ScenePath},"../MidnightHeist/MidnightHeist.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Export failed");
    }
    public static void Open()
    {
        EditorSceneManager.OpenScene(path);
        EditorApplication.delayCall+=async ()=>{
            var bridge=MCPForUnity.Editor.Services.MCPServiceLocator.Bridge;
            if(!bridge.IsRunning)await bridge.StartAsync();
            Debug.Log("MIDNIGHT MCP "+bridge.IsRunning);
        };
    }
}
