using UnityEngine;
using UnityEngine.AI;
using Status = Node.Status;

[RequireComponent(typeof(NavMeshAgent))]
public sealed class RobberBehaviour : MonoBehaviour
{
    public GameObject diamond, van, backdoor, frontdoor;
    public Transform pickup, dropoff;
    [Range(0,1000)] public int money = 800;
    public const int Threshold = 500, Reward = 300;
    public enum Phase { Standby, Front, Back, Collect, Return, Complete, Blocked, Caught, NoPath }
    public Phase Current { get; private set; }
    public bool Carrying { get; private set; }
    public bool Running => Current >= Phase.Front && Current <= Phase.Return;
    public Lock Front { get; private set; }
    public Lock Back { get; private set; }
    public NavMeshAgent Agent { get; private set; }
    BehaviourTree tree;
    public BehaviourTree Tree => tree;
    public bool Manual { get; set; }
    public System.Func<bool> AvoidThreat { get; set; }
    public System.Func<bool> BypassFront { get; set; }
    public void ResumeRoute()
    {
        moving=false;
        attempts=0;
        Agent.ResetPath();
    }
    Vector3 home, jewelStart;
    Quaternion facing;
    Transform originalParent;
    bool moving, initialized;
    float deadline, wait;
    int attempts;
    public int InitialMoney { get; private set; }
    bool frontInitial, backInitial;

    void Start()
    {
        Agent = GetComponent<NavMeshAgent>();
        Agent.enabled = true;
        Front = frontdoor.GetComponent<Lock>();
        Back = backdoor.GetComponent<Lock>();
        home = transform.position;
        facing = transform.rotation;
        originalParent = diamond.transform.parent;
        jewelStart = diamond.transform.position;
        frontInitial = Front.isLocked;
        backInitial = Back.isLocked;
        InitialMoney = money;
        tree = new BehaviourTree();
        var steal = new Sequence("Steal Something");
        var doors = new Selector("Open Door");
        doors.AddChild(new Leaf("Go To Frontdoor", GoToFrontDoor));
        doors.AddChild(new Leaf("Go To Backdoor", GoToBackDoor));
        steal.AddChild(new Leaf("Money < 500", HasMoney));
        steal.AddChild(doors);
        steal.AddChild(new Leaf("Go To Diamond", GoToDiamond));
        steal.AddChild(new Leaf("Go To Van", GoToVan));
        tree.AddChild(steal);
        tree.PrintTree();
        initialized = true;
        wait = Time.time + .25f;
    }
    void Set(Phase phase)
    {
        if (phase == Current) return;
        Current = phase;
        Debug.Log($"[Gallery] {phase}   balance={money}   position={transform.position}");
    }
    public void Restart()
    {
        tree.Reset();
        Agent.ResetPath();
        Agent.Warp(home);
        transform.rotation = facing;
        diamond.transform.SetParent(originalParent, true);
        diamond.transform.position = jewelStart;
        diamond.SetActive(true);
        Front.SetLock(frontInitial);
        Back.SetLock(backInitial);
        money = InitialMoney;
        attempts = 0;
        Carrying = moving = false;
        wait = Time.time + .3f;
        Set(Phase.Standby);
    }
    public void Catch()
    {
        if (!Running) return;
        Agent.ResetPath();
        Set(Phase.Caught);
    }
    public Status HasMoney() => money < Threshold ? Status.SUCCESS : Status.FAILURE;
    public Status GoToFrontDoor()
    {
        if (BypassFront != null && BypassFront()) { ResumeRoute(); return Status.FAILURE; }
        return GoToDoor(frontdoor);
    }
    public Status GoToBackDoor() => GoToDoor(backdoor);
    public Status GoToDoor(GameObject door)
    {
        var gate = door == frontdoor ? Front : Back;
        Set(gate == Front ? Phase.Front : Phase.Back);
        var result = GoToLocation(gate.outside);
        if (result != Status.SUCCESS) return result;
        if (gate.isLocked) return Status.FAILURE;
        gate.Open();
        // Carving updates are applied by the navigation system on subsequent frames.
        wait = Time.time + .26f;
        return Status.SUCCESS;
    }
    public Status GoToDiamond()
    {
        Set(Phase.Collect);
        var result = GoToLocation(pickup.position);
        if (result != Status.SUCCESS) return result;
        TakeJewel();
        return Status.SUCCESS;
    }
    public void TakeJewel()
    {
        if (Carrying || !diamond.activeSelf) return;
        Carrying = true;
        diamond.transform.SetParent(transform, true);
        diamond.transform.localPosition = new Vector3(0,1.75f,0);
        wait = Time.time + .6f;
        if(Manual) Set(Phase.Return);
    }
    public Status GoToVan()
    {
        Set(Phase.Return);
        var result = GoToLocation(dropoff.position);
        if (result != Status.SUCCESS) return result;
        Deliver();
        return Status.SUCCESS;
    }
    public void Deliver()
    {
        if (!Carrying) return;
        diamond.SetActive(false);
        Carrying = false;
        money += Reward;
        Set(Phase.Complete);
    }
    Status GoToLocation(Vector3 point)
    {
        if (Time.time < wait) return Status.RUNNING;
        if (!Agent.isOnNavMesh) return Status.FAILURE;
        if (!moving)
        {
            if (!Agent.SetDestination(point)) return Status.FAILURE;
            moving = true;
            deadline = Time.time + 35;
            return Status.RUNNING;
        }
        if (Time.time < deadline)
        {
            if (Agent.pathPending) return Status.RUNNING;
            // Agent pivot is one metre above the walkable plane.
            Vector3 difference = transform.position - point;
            difference.y = 0;
            if (difference.sqrMagnitude < .32f)
            {
                Agent.ResetPath();
                moving = false;
                attempts = 0;
                wait = Time.time + .36f;
                return Status.SUCCESS;
            }
            if (Agent.hasPath && Agent.pathStatus == NavMeshPathStatus.PathComplete)
                return Status.RUNNING;
        }
        Agent.ResetPath();
        moving = false;
        wait = Time.time + .3f;
        return ++attempts <= 2 ? Status.RUNNING : Status.FAILURE;
    }
    void Update()
    {
        if (!initialized || Manual || Time.timeScale==0 || Time.time < wait) return;
        if (Current == Phase.Blocked && (!Front.isLocked || !Back.isLocked)) Set(Phase.Standby);
        if (!Running && Current != Phase.Standby) return;
        if (AvoidThreat != null && AvoidThreat()) return;
        if (tree.TickTracked() == Status.FAILURE && Current != Phase.Standby)
            Set(Front.isLocked && Back.isLocked ? Phase.Blocked : Phase.NoPath);
    }
}
