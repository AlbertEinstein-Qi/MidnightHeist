using UnityEngine;
using UnityEngine.AI;

// Interrupt the current movement leaf without resetting the theft sequence.
public sealed class LabEvasion
{
    readonly RobberBehaviour ai;
    readonly SecurityTeam team;
    readonly NavMeshPath path=new NavMeshPath();
    readonly Vector3[] corners=new Vector3[48];
    float next,until,spent;
    bool holding,diverting;
    public int Waits {get;private set;}
    public int Detours {get;private set;}
    public string Action=>holding?"等待警卫转身":diverting?"绕开警卫视野":null;
    public LabEvasion(RobberBehaviour robber,SecurityTeam security){ai=robber;team=security;}

    // Sample a moving target along actual NavMesh corners, not through walls.
    float Evaluate(Vector3 start,Vector3 goal,float delay,out float length)
    {
        length=0;
        if(!NavMesh.CalculatePath(start,goal,ai.Agent.areaMask,path) ||
           path.status!=NavMeshPathStatus.PathComplete)return 1000;
        int count=path.GetCornersNonAlloc(corners);
        if(count<1 || count==corners.Length)return 1000;
        float risk=0;
        for(int i=1;i<count;i++)
        {
            float span=Vector3.Distance(corners[i-1],corners[i]);
            int steps=Mathf.CeilToInt(span/1.25f);
            for(int k=1;k<=steps;k++)
            {
                float t=(length+span*k/steps)/ai.Agent.speed+delay;
                if(t>3.5f)break;
                risk+=team.Exposure(Vector3.Lerp(corners[i-1],corners[i],(float)k/steps),t);
            }
            length+=span;
        }
        return risk;
    }
    bool Resume()
    {
        holding=diverting=false;
        ai.Agent.isStopped=false;
        ai.ResumeRoute();
        next=Time.time+.85f;
        return false;
    }
    public bool Tick()
    {
        var a=ai.Agent;
        if(!ai.Running || !a.isOnNavMesh)return false;
        float now=Time.time;
        var pos=a.transform.position;
        if(diverting)
        {
            if(now<until && (a.pathPending || (a.hasPath && a.remainingDistance>.65f)))return true;
            return Resume();
        }
        if(holding)
        {
            if(now<until && team.Exposure(pos,0)==0)return true;
            return Resume();
        }
        if(now<next || !a.hasPath || a.pathPending || a.remainingDistance<1.5f)return false;
        next=now+.3f;
        var goal=a.destination;
        float risk=Evaluate(pos,goal,0,out float direct);
        if(risk<1 || risk>=1000){spent=Mathf.Max(0,spent-.35f);return false;}
        if(spent>=7)return false; // Bound interruptions on a guarded choke point.
        float best=direct+4*risk;
        Vector3 choice=pos;
        float delay=0;
        if(team.Exposure(pos,0)==0)
        {
            for(float t=.6f;t<=1.81f;t+=.6f)
            {
                if(team.Exposure(pos,t)>0)break;
                float score=4*Evaluate(pos,goal,t,out _)+direct+t*a.speed;
                if(score<best-1){best=score;delay=t;}
            }
        }
        for(int i=0;i<8;i++)
        {
            var probe=pos+Quaternion.Euler(0,i*45,0)*Vector3.forward*6;
            if(!NavMesh.SamplePosition(probe,out var hit,2,a.areaMask))continue;
            float first=Evaluate(pos,hit.position,0,out float d1);
            if(d1<3 || d1>9 || first>=risk)continue;
            float second=Evaluate(hit.position,goal,d1/a.speed,out float d2);
            float score=d1+d2+4*(first+second);
            if(score>=best-1)continue;
            best=score;delay=0;choice=hit.position;
        }
        if(delay>0)
        {
            holding=true;a.isStopped=true;until=now+delay;spent+=delay;Waits++;
            return true;
        }
        if(choice==pos || !a.SetDestination(choice))return false;
        diverting=true;until=now+2;spent+=1.5f;Detours++;
        return true;
    }
}
