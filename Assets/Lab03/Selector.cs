public sealed class Selector : Node
{
    public Selector(string label) : base(label) { }
    public override Status Process() => Traverse(Status.SUCCESS);
}
