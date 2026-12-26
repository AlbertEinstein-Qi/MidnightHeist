using System.Collections.Generic;

public abstract class Node
{
    public enum Status { SUCCESS, RUNNING, FAILURE }
    public readonly string name;
    protected readonly List<Node> children = new List<Node>();
    protected int currentChild;
    public Status? Last { get; private set; }
    public IReadOnlyList<Node> Children => children;
    public Status TickTracked() => (Last = Process()).Value;
    protected Node(string label) { name = label; }
    public void AddChild(Node child) => children.Add(child);
    public abstract Status Process();
    public virtual void Reset()
    {
        Last = null;
        currentChild = 0;
        foreach (var child in children) child.Reset();
    }

    // Preserve the running child across frames. Sequence and Selector use opposite stop conditions.
    protected Status Traverse(Status stop)
    {
        while (currentChild < children.Count)
        {
            Status status = children[currentChild].TickTracked();
            if (status == Status.RUNNING) return status;
            if (status == stop) { currentChild = 0; return status; }
            currentChild++;
        }
        currentChild = 0;
        return stop == Status.SUCCESS ? Status.FAILURE : Status.SUCCESS;
    }

    public string Describe(string indent = "")
    {
        string result = indent + name;
        foreach (var child in children) result += "\n" + child.Describe(indent + "  ");
        return result;
    }
}
