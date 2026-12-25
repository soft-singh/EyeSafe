using System.Runtime.InteropServices;

namespace EyeSafe.Core;

/// <summary>
/// Swallows key presses while a break is on screen (Alt+Tab, Alt+F4, Win, Esc, ...).
/// Ctrl+Alt+Del is handled by Windows itself and always remains available.
/// </summary>
public sealed class KeyboardBlocker : IDisposable
{
    private const int VK_SPACE = 0x20;

    // Mute, volume, and media transport keys.
    private const int FirstMediaKey = 0xAD;
    private const int LastMediaKey = 0xB3;

    // Held in a field so the garbage collector does not free the callback.
    private readonly NativeMethods.HookProc _callback;
    private readonly nint _hook;

    public KeyboardBlocker()
    {
        _callback = OnKey;
        _hook = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_KEYBOARD_LL, _callback, NativeMethods.GetModuleHandle(null), 0);
    }

    public event Action? SpacePressed;

    public void Dispose()
    {
        if (_hook != 0)
        {
            NativeMethods.UnhookWindowsHookEx(_hook);
        }
    }

    private nint OnKey(int code, nint wParam, nint lParam)
    {
        // Key releases pass through: a modifier held when the break began must not stay stuck.
        if (code >= 0 && wParam is (NativeMethods.WM_KEYDOWN or NativeMethods.WM_SYSKEYDOWN))
        {
            var key = Marshal.ReadInt32(lParam);
            if (key == VK_SPACE)
            {
                SpacePressed?.Invoke();
            }

            if (key is < FirstMediaKey or > LastMediaKey)
            {
                return 1;
            }
        }

        return NativeMethods.CallNextHookEx(_hook, code, wParam, lParam);
    }
}
