public sealed class Leaf : Node
{
    public delegate Status Tick();
    public readonly Tick ProcessMethod;
    public Leaf(string label, Tick action) : base(label) { ProcessMethod = action; }
    public override Status Process() => ProcessMethod();
}
