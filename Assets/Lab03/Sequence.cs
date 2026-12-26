public sealed class Sequence : Node
{
    public Sequence(string label) : base(label) { }
    public override Status Process() => Traverse(Status.FAILURE);
}
