using UnityEngine;

public sealed class ScrewableBulb : MonoBehaviour
{
    public bool IsInstalled { get; private set; }

    public void MarkInstalled()
    {
        IsInstalled = true;
    }

    public void MarkRemoved()
    {
        IsInstalled = false;
    }
}
