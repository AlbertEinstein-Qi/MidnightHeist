public sealed class BehaviourTree : Node
{
    public BehaviourTree() : base("BehaviourTree") { }
    public override Status Process() => children[0].TickTracked();
    public void PrintTree() => UnityEngine.Debug.Log(Describe());
}
