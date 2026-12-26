using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace CalendarFlyout;

/// <summary>
/// Скрытое окно-хост трей-иконки: двойной клик — открыть/закрыть календарь,
/// правый клик — меню «Календарь / Выход». Видимого окна у приложения больше нет,
/// поэтому трей — единственный способ управления.
/// </summary>
internal sealed class TrayHost : IDisposable
{
    private const uint NIM_ADD = 0x00000000;
    private const uint NIM_DELETE = 0x00000002;
    private const uint NIF_MESSAGE = 0x00000001;
    private const uint NIF_ICON = 0x00000002;
    private const uint NIF_TIP = 0x00000004;

    private const int WM_COMMAND = 0x0111;
    private const int WM_INITMENUPOPUP = 0x0116;
    private const int WM_LBUTTONDBLCLK = 0x0203;
    private const int WM_RBUTTONUP = 0x0205;
    private const int WM_CANCELMODE = 0x001F;

    private const int ID_TOGGLE = 1;
    private const int ID_EXIT = 2;

    private const uint MF_STRING = 0x00000000;
    private const uint MF_SEPARATOR = 0x00000800;
    private const uint MF_BYPOSITION = 0x00000400;
    private const uint TPM_RIGHTBUTTON = 0x00000002;

    private readonly HwndSource _source;
    private readonly Action _onToggle;
    private readonly Action _onExit;
    private readonly Func<bool> _isFlyoutOpen;
    private readonly int _callbackMessage;
    private IntPtr _icon;
    private bool _added;

    public TrayHost(Action onToggle, Action onExit, Func<bool> isFlyoutOpen)
    {
        _onToggle = onToggle;
        _onExit = onExit;
        _isFlyoutOpen = isFlyoutOpen;

        var parameters = new HwndSourceParameters("CalendarFlyoutTray")
        {
            Width = 0,
            Height = 0,
            PositionX = -32000,
            PositionY = -32000,
            WindowStyle = unchecked((int)0x80000000), // WS_POPUP, без WS_VISIBLE — окно невидимо
        };

        _source = new HwndSource(parameters);
        _source.AddHook(HookProc);
        _callbackMessage = 0x8000 + 101; // WM_APP + 101

        InstallIcon();
    }

    private void InstallIcon()
    {
        _icon = CreateAppIcon();

        var data = new NOTIFYICONDATA
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(),
            hWnd = _source.Handle,
            uID = 1,
            uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP,
            uCallbackMessage = (uint)_callbackMessage,
            hIcon = _icon,
            szTip = "Calendar Flyout — календарь по клику на часы",
        };

        _added = Shell_NotifyIcon(NIM_ADD, ref data);
    }

    /// <summary>Иконка приложения: извлекается из собственного .exe (встроена через
    /// &lt;ApplicationIcon&gt;); при неудаче — стандартная системная.</summary>
    private static IntPtr CreateAppIcon()
    {
        try
        {
            var exePath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exePath))
            {
                var large = new IntPtr[1];
                var small = new IntPtr[1];
                ExtractIconEx(exePath, 0, large, small, 1);
                if (large[0] != IntPtr.Zero)
                    return large[0];
            }
        }
        catch
        {
            // fallback ниже
        }

        // IDI_APPLICATION = 32512, IMAGE_ICON = 1, LR_DEFAULTSIZE = 0x40
        return LoadImage(IntPtr.Zero, new IntPtr(32512), 1, 0, 0, 0x40);
    }

    private IntPtr HookProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == _callbackMessage)
        {
            // Сообщения о мышце могут приходить в wParam или lParam — проверяем оба.
            var mouse = NormalizeMouse((int)wParam.ToInt64());
            if (mouse == 0)
                mouse = NormalizeMouse((int)lParam.ToInt64());

            if (mouse == WM_LBUTTONDBLCLK)
            {
                _onToggle();
                handled = true;
            }
            else if (mouse == WM_RBUTTONUP)
            {
                ShowMenu(hwnd);
                handled = true;
            }

            return IntPtr.Zero;
        }

        if (msg == WM_COMMAND)
        {
            var id = (int)(wParam.ToInt64() & 0xFFFF);
            if (id == ID_TOGGLE)
            {
                _onToggle();
                handled = true;
            }
            else if (id == ID_EXIT)
            {
                _onExit();
                handled = true;
            }

            return IntPtr.Zero;
        }

        if (msg == WM_INITMENUPOPUP && wParam != IntPtr.Zero)
        {
            // Подписываем первый пункт по состоянию flyout.
            ModifyMenu(wParam, 0, MF_STRING | MF_BYPOSITION, (UIntPtr)ID_TOGGLE,
                _isFlyoutOpen() ? "Закрыть календарь" : "Открыть календарь");
            return IntPtr.Zero;
        }

        return IntPtr.Zero;
    }

    private static int NormalizeMouse(int value) => value is >= 0x0200 and <= 0x020B ? value : 0;

    private void ShowMenu(IntPtr hwnd)
    {
        GetCursorPos(out var point);

        var hMenu = CreatePopupMenu();
        try
        {
            AppendMenu(hMenu, MF_STRING, (UIntPtr)ID_TOGGLE, "Календарь");
            AppendMenu(hMenu, MF_SEPARATOR, UIntPtr.Zero, null);
            AppendMenu(hMenu, MF_STRING, (UIntPtr)ID_EXIT, "Выход");

            SetForegroundWindow(hwnd);
            TrackPopupMenu(hMenu, TPM_RIGHTBUTTON, point.X, point.Y, 0, hwnd, IntPtr.Zero);
            PostMessage(hwnd, WM_CANCELMODE, IntPtr.Zero, IntPtr.Zero);
        }
        finally
        {
            DestroyMenu(hMenu);
        }
    }

    public void Dispose()
    {
        if (_added)
        {
            var data = new NOTIFYICONDATA
            {
                cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(),
                hWnd = _source.Handle,
                uID = 1,
            };
            Shell_NotifyIcon(NIM_DELETE, ref data);
            _added = false;
        }

        if (_icon != IntPtr.Zero)
        {
            DestroyIcon(_icon);
            _icon = IntPtr.Zero;
        }

        _source.RemoveHook(HookProc);
        _source.Dispose();
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATA
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;

        public uint dwState;
        public uint dwStateMask;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;

        public uint uTimeoutOrVersion;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;

        public uint dwInfoFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X, Y;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIcon(uint dwMessage, ref NOTIFYICONDATA lpdata);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint ExtractIconEx(string lpszFile, int nIconIndex, IntPtr[] phiconLarge, IntPtr[] phiconSmall, uint nIcons);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr LoadImage(IntPtr hInstance, IntPtr name, uint type, int cx, int cy, uint fuFlags);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("user32.dll")]
    private static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool AppendMenu(IntPtr hMenu, uint uFlags, UIntPtr uIDNewItem, string? lpNewItem);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool ModifyMenu(IntPtr hMenu, uint uPosition, uint uFlags, UIntPtr uIDNewItem, string lpNewItem);

    [DllImport("user32.dll")]
    private static extern bool DestroyMenu(IntPtr hMenu);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool TrackPopupMenu(IntPtr hMenu, uint uFlags, int x, int y, int nReserved, IntPtr hWnd, IntPtr prcRect);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT lpPoint);
}