using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshObstacle))]
public class Lock : MonoBehaviour
{
    public bool isLocked;
    public Material locked, available;
    public Vector3 outside;
    public bool IsOpen { get; private set; }
    bool shown;
    void Awake() => SetLock(isLocked);
    void Update() { if (shown != isLocked && !IsOpen) SetLock(isLocked); }
    public void SetLock(bool value)
    {
        shown = isLocked = value;
        IsOpen = false;
        gameObject.SetActive(true);
        GetComponent<Renderer>().sharedMaterial = value ? locked : available;
    }
    public void Open()
    {
        if (isLocked) return;
        IsOpen = true;
        gameObject.SetActive(false);
    }
}
