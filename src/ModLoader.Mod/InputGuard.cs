using Il2Cpp;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ModLoader.Mod;

/// <summary>Frees the mouse and keeps clicks and keys away from the game while the panel is open.</summary>
internal sealed class InputGuard
{
    private readonly List<InputAction> _pausedActions = [];
    private InteractionLockBroker? _lockBroker;
    private InteractionLockBroker.LockHandle _lock;
    private CursorLockMode _previousLockState;
    private bool _wasCursorVisible;

    public bool IsActive { get; private set; }

    public void Activate()
    {
        if (IsActive)
        {
            return;
        }

        IsActive = true;
        _previousLockState = Cursor.lockState;
        _wasCursorVisible = Cursor.visible;

        // The lock can switch action maps, so take it before pausing the actions that are left on.
        TakeGameLock();
        KeepActive();
    }

    /// <summary>
    /// Call this every frame. The game turns actions back on and hides the cursor on its own, for example when a
    /// scene loads.
    /// </summary>
    public void KeepActive()
    {
        PauseEnabledActions();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Release()
    {
        if (!IsActive)
        {
            return;
        }

        IsActive = false;
        foreach (InputAction action in _pausedActions)
        {
            action.Enable();
        }

        _pausedActions.Clear();

        // After turning the actions back on, so that the game's own choice of action map wins.
        ReleaseGameLock();
        Cursor.lockState = _previousLockState;
        Cursor.visible = _wasCursorVisible;
    }

    private void PauseEnabledActions()
    {
        var enabledActions = InputSystem.ListEnabledActions();
        for (int i = 0; i < enabledActions.Count; i++)
        {
            InputAction action = enabledActions[i];
            action.Disable();
            _pausedActions.Add(action);
        }
    }

    // The game uses this lock for its own menus. It freezes the player and hides the game's drawn cursor.
    private void TakeGameLock()
    {
        _lockBroker = InteractionLockBroker.FindOrNull();
        if (_lockBroker == null)
        {
            return;
        }

        var request = new InteractionLockBroker.LockRequest
        {
            FreezePlayerController = true,
            UseFreeMouse = true,
            HideVirtualCursorAndBlockWorld = true,
            DebugLabel = "ModLoader panel",
        };
        _lock = _lockBroker.Acquire(request);
    }

    private void ReleaseGameLock()
    {
        // Null also when a scene change destroyed the broker, and the lock with it.
        if (_lockBroker != null)
        {
            _lockBroker.Release(_lock);
        }

        _lockBroker = null;
    }
}
