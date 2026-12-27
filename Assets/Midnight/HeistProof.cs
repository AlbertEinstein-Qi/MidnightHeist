using UnityEngine;
using System.Collections;
using P=RobberBehaviour.Phase;

// Explicit smoke test only. Normal launches do not change game state.
[DefaultExecutionOrder(300)]
public class HeistProof:MonoBehaviour
{
    static int round;
    bool active;
    float start;
    HeistGame g;
    void Finish(int code)
    {
        active=false;
        Debug.Log("MIDNIGHT QA EXIT "+code);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(code);
#else
        Application.Quit(code);
#endif
    }
    bool Verify(bool value,string note)
    {
        Debug.Log("MIDNIGHT "+note+" "+value);
        if(!value)Finish(1);
        return value;
    }
    void Update()
    {
        if(active && Time.realtimeSinceStartup-start>70) Finish(2);
    }
    IEnumerator Walk(Vector3 goal)
    {
        var a=g.ai.Agent;
        var route=new UnityEngine.AI.NavMeshPath();
        if(!Verify(a.CalculatePath(goal,route) && route.status==UnityEngine.AI.NavMeshPathStatus.PathComplete,"route "+goal))yield break;
        foreach(var corner in route.corners)
        {
            float timeout=Time.time+12;
            while(HeistGame.Flat(corner,a.transform.position)>.25f)
            {
                if(Time.time>=timeout || g.ended){Verify(false,"walk "+corner);yield break;}
                Vector3 d=corner-a.transform.position;d.y=0;
                a.Move(Vector3.ClampMagnitude(d,Time.deltaTime*6.3f));
                a.transform.rotation=Quaternion.LookRotation(d);
                yield return null;
            }
        }
    }
    IEnumerator Start()
    {
        if(!System.Array.Exists(System.Environment.GetCommandLineArgs(),v=>v=="-midnightQA"))yield break;
        Application.runInBackground=true;
        start=Time.realtimeSinceStartup; active=true;
        g=GetComponent<HeistGame>();
        var ai=g.ai;
        yield return new WaitForSecondsRealtime(.8f);
        if(round==0)
        {
            if(!Application.isEditor)ScreenCapture.CaptureScreenshot("Menu.png");
            yield return new WaitForSecondsRealtime(.35f);
            g.Begin(1);
            g.ConfigureLab(false);
            ai.money=500;
            yield return new WaitForSeconds(.5f);
            if(!Verify(ai.Current==P.Standby && ai.Agent.isOnNavMesh && g.guard.isOnNavMesh,"threshold500"))yield break;
            ai.money=499;
            g.debug=true;
            yield return new WaitForSeconds(.8f);
            if(!Application.isEditor)ScreenCapture.CaptureScreenshot("Tree.png");
            yield return new WaitForSecondsRealtime(.3f);
            g.debug=false;
            Time.timeScale=4;
            while(ai.Current!=P.Complete && ai.Current!=P.NoPath)yield return null;
            if(!Verify(ai.Front.IsOpen && ai.money==799 && ai.Tree.Last==Node.Status.SUCCESS,"front"))yield break;
            g.ResetLab();ai.Front.SetLock(true);ai.money=400;Time.timeScale=4;
            while(ai.Current!=P.Complete && ai.Current!=P.NoPath)yield return null;
            if(!Verify(!ai.Front.IsOpen && ai.Back.IsOpen && ai.money==700,"back"))yield break;
            g.ResetLab();ai.Front.SetLock(true);ai.Back.SetLock(true);ai.money=400;Time.timeScale=4;
            while(ai.Current!=P.Blocked && ai.Current!=P.NoPath)yield return null;
            if(!Verify(ai.Current==P.Blocked && ai.diamond.activeSelf,"blocked"))yield break;
            g.ResetLab();round++;g.Menu();yield break;
        }
        if(round==1)
        {
            g.Begin(2);
            yield return new WaitForSeconds(1);
            if(!Application.isEditor)ScreenCapture.CaptureScreenshot("Guard.png");
            yield return new WaitForSeconds(.5f);
            g.guard.Warp(ai.transform.position+Vector3.right*1.4f);g.Interact();
            if(!Verify(g.ended && g.won && ai.Current==P.Caught,"intercept"))yield break;
            round++;g.Menu();yield break;
        }
        if(round>=3)
        {
            g.difficulty=round-2;g.Begin(3);
            yield return new WaitForSeconds(.7f);
            bool ok=g.security.officers.Count==1+2*g.difficulty && ai.Front.isLocked==(round==4);
            foreach(var agent in g.security.officers)ok &= agent.isOnNavMesh;
            if(!Verify(ok,"difficulty "+g.difficulty))yield break;
            if(round==3){round++;g.Menu();yield break;}
            g.overview=true;
            yield return new WaitForSeconds(.3f);
            if(!Application.isEditor)ScreenCapture.CaptureScreenshot("Overview.png");
            yield return new WaitForSecondsRealtime(.5f);
            Finish(0);yield break;
        }
        g.Begin(3);
        yield return new WaitForSeconds(.5f);
        Time.timeScale=1.8f;
        yield return Walk(ai.Front.outside);g.Interact();
        g.security.Jam();
        yield return new WaitForSeconds(.4f);
        if(!Verify(ai.Front.IsOpen,"player door"))yield break;
        yield return Walk(ai.pickup.position);g.Interact();
        if(!Verify(ai.Carrying,"player pickup"))yield break;
        yield return new WaitForSeconds(.3f);
        if(!Application.isEditor)ScreenCapture.CaptureScreenshot("Thief.png");
        yield return new WaitForSeconds(.3f);
        yield return Walk(ai.dropoff.position);g.Interact();
        if(!Verify(ai.money==700 && g.won,"player extraction"))yield break;
        if(!Application.isEditor)ScreenCapture.CaptureScreenshot("Result.png");
        yield return new WaitForSecondsRealtime(.5f);
        round++;g.Menu();
    }
}


