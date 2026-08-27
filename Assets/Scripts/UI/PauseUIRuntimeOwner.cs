using UnityEngine;

/// <summary>
/// Runtime marker used to prevent multiple legacy MainMenu components from
/// generating and controlling the same pause overlay.
/// </summary>
[DisallowMultipleComponent]
public sealed class PauseUIRuntimeOwner : MonoBehaviour
{
    private MainMenu _owner;

    public bool TryClaim(MainMenu candidate)
    {
        if (_owner != null) return _owner == candidate;
        _owner = candidate;
        return true;
    }
}
