using System;
using System.Runtime.InteropServices;

namespace AEBeyondDimensions;

// Prefer the IME's own direct-input mode so the player's usual toggle still works.
internal static class SearchInputMode
{
    private static IntPtr window;
    private static IntPtr layout;
    private static IntPtr originalContext;

    internal static void OnFocus()
    {
        if (!OperatingSystem.IsWindows() || window != IntPtr.Zero) return;
        IntPtr focused = GetFocus();
        if (focused == IntPtr.Zero) return;
        IntPtr context = ImmGetContext(focused);
        if (context == IntPtr.Zero) return;
        try
        {
            if (!ImmGetOpenStatus(context)) return;
            IntPtr activeLayout = GetKeyboardLayout(0);
            if (ImmSetOpenStatus(context, false) && !ImmGetOpenStatus(context))
            {
                window = focused;
                originalContext = context;
                layout = activeLayout;
            }
        }
        finally { ImmReleaseContext(focused, context); }
    }

    internal static void OnBlur()
    {
        if (window == IntPtr.Zero) return;
        IntPtr previous = window;
        window = IntPtr.Zero;
        if (GetKeyboardLayout(0) != layout) return;
        IntPtr context = ImmGetContext(previous);
        if (context == IntPtr.Zero) return;
        try
        {
            if (context == originalContext && !ImmGetOpenStatus(context))
                ImmSetOpenStatus(context, true);
        }
        finally { ImmReleaseContext(previous, context); }
    }

    [DllImport("user32.dll")] private static extern IntPtr GetFocus();
    [DllImport("user32.dll")] private static extern IntPtr GetKeyboardLayout(uint threadId);
    [DllImport("imm32.dll")] private static extern IntPtr ImmGetContext(IntPtr hwnd);
    [DllImport("imm32.dll")] private static extern bool ImmReleaseContext(IntPtr hwnd, IntPtr context);
    [DllImport("imm32.dll")] private static extern bool ImmGetOpenStatus(IntPtr context);
    [DllImport("imm32.dll")] private static extern bool ImmSetOpenStatus(IntPtr context, bool open);
}
