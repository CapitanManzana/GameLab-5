using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// Centralized helper for managing cursor visibility and lock state safely across Standalone and WebGL builds.
/// Prevents browser "InUseAttributeError: Pointer is already locked" exceptions in WebGL iframes (e.g., itch.io)
/// by installing a JavaScript guard and debouncing redundant lock requests.
/// </summary>
public static class CursorHelper
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void InstallSafePointerLockPatch();
#endif

    private static int _lastLockRequestFrame = -10;
    private static bool _patchInstalled = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        EnsurePatchInstalled();
    }

    private static void EnsurePatchInstalled()
    {
        if (_patchInstalled) return;
        _patchInstalled = true;

#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            InstallSafePointerLockPatch();
        }
        catch
        {
            // Ignore if running outside standard WebGL runtime
        }
#endif
    }

    /// <summary>
    /// Safely locks and hides the mouse cursor for first-person gameplay.
    /// In WebGL, avoids duplicate lock calls on the same frame or when already locked.
    /// </summary>
    /// <param name="fromUserGesture">True if called directly in response to a mouse click or key press.</param>
    public static void LockCursor(bool fromUserGesture = false)
    {
        EnsurePatchInstalled();

        Cursor.visible = false;

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            return;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // In WebGL, requesting pointer lock outside a user gesture or multiple times in consecutive frames
        // while the browser is still processing a lock request can trigger InUseAttributeError.
        if (!fromUserGesture)
        {
            return;
        }

        if (Time.frameCount - _lastLockRequestFrame <= 2)
        {
            return;
        }
#endif

        _lastLockRequestFrame = Time.frameCount;
        Cursor.lockState = CursorLockMode.Locked;
    }

    /// <summary>
    /// Safely unlocks and reveals the mouse cursor for UI menus, puzzles, and cutscenes.
    /// </summary>
    public static void UnlockCursor()
    {
        EnsurePatchInstalled();

        _lastLockRequestFrame = -10;
        if (Cursor.lockState != CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.None;
        }
        Cursor.visible = true;
    }
}
