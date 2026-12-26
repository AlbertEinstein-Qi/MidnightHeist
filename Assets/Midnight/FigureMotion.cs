using UnityEngine;
using UnityEngine.AI;

// Animate the course figures without moving their navigation pivots.
public class FigureMotion:MonoBehaviour
{
    Transform model;
    Vector3 rest,last;
    Quaternion upright;
    float phase,pace;
    void Start()
    {
        model=transform.GetChild(0);
        rest=model.localPosition;
        upright=model.localRotation;
        last=transform.position;
    }
    void LateUpdate()
    {
        if(Time.deltaTime<=0)return;
        float distance=Vector3.Distance(last,transform.position);
        last=transform.position;
        if(distance>1.5f) distance=0;
        pace=Mathf.MoveTowards(pace,Mathf.Clamp01(distance/(Time.deltaTime*5)),6*Time.deltaTime);
        phase+=distance*3;
        model.localPosition=rest+Vector3.up*(Mathf.Abs(Mathf.Sin(phase))*.105f*pace+.012f*Mathf.Sin(Time.time*3));
        model.localRotation=Quaternion.Euler(6*pace,0,5*pace*Mathf.Sin(phase))*upright;
    }
}
