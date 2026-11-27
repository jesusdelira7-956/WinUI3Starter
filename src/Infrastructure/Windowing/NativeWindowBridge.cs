using System;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;
using Windows.UI;
using WinRT.Interop;

namespace WinUI3Starter.Infrastructure.Windowing
{
    public sealed partial class NativeWindowBridge : IDisposable
    {
        private const int GWL_WNDPROC = -4;
        private const uint WM_ACTIVATE = 0x0006;
        private const uint WM_GETMINMAXINFO = 0x0024;
        private const uint WM_DPICHANGED = 0x02E0;

        private readonly Window _window;
        private readonly nint _hwnd;
        private readonly AppWindow _appWindow;
        private readonly WndProcDelegate _newWndProc;
        private nint _oldWndProc;
        private FrameworkElement? _titleBarDragElement;
        private FrameworkElement? _rootThemeElement;
        private bool _initialFocusApplied;
        private bool _disposed;

        public int MinWidth { get; set; } = 640;
        public int MinHeight { get; set; } = 420;
        public int? MaxWidth { get; set; }
        public int? MaxHeight { get; set; }
        public UIElement? InitialFocusTarget { get; set; }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate nint WndProcDelegate(nint hWnd, uint msg, nint wParam, nint lParam);

        public NativeWindowBridge(Window window)
        {
            ArgumentNullException.ThrowIfNull(window);
            _window = window;
            _hwnd = WindowNative.GetWindowHandle(window);
            if (_hwnd == nint.Zero)
            {
                throw new InvalidOperationException("Window HWND has not been initialized.");
            }

            var windowId = Win32Interop.GetWindowIdFromWindow(_hwnd);
            _appWindow = AppWindow.GetFromWindowId(windowId);

            _newWndProc = CustomWndProc;
            _oldWndProc = SetWindowLongPtrW(_hwnd, GWL_WNDPROC, Marshal.GetFunctionPointerForDelegate(_newWndProc));
        }

        public AppWindow AppWindow => _appWindow;

        public void ConfigureCustomTitleBar(FrameworkElement dragRegionElement, FrameworkElement rootThemeElement)
        {
            ArgumentNullException.ThrowIfNull(dragRegionElement);
            ArgumentNullException.ThrowIfNull(rootThemeElement);

            if (!AppWindowTitleBar.IsCustomizationSupported())
            {
                return;
            }

            _titleBarDragElement = dragRegionElement;
            _rootThemeElement = rootThemeElement;

            var titleBar = _appWindow.TitleBar;
            titleBar.ExtendsContentIntoTitleBar = true;
            titleBar.PreferredHeightOption = TitleBarHeightOption.Tall;

            _titleBarDragElement.SizeChanged += OnDragRegionSizeChanged;
            _titleBarDragElement.Loaded += OnDragRegionLoaded;
            _rootThemeElement.ActualThemeChanged += OnActualThemeChanged;

            SyncTitleBarThemeColors(_rootThemeElement.ActualTheme);
            UpdateDragRectangles();
        }

        private void OnDragRegionSizeChanged(object sender, SizeChangedEventArgs e) => UpdateDragRectangles();

        private void OnDragRegionLoaded(object sender, RoutedEventArgs e) => UpdateDragRectangles();

        private void OnActualThemeChanged(FrameworkElement sender, object args) => SyncTitleBarThemeColors(sender.ActualTheme);

        public void UpdateDragRectangles()
        {
            if (_disposed || _titleBarDragElement is null || !_titleBarDragElement.IsLoaded || !AppWindowTitleBar.IsCustomizationSupported())
            {
                return;
            }

            double scale = _titleBarDragElement.XamlRoot?.RasterizationScale ?? (GetDpiForWindow(_hwnd) / 96.0);
            var transform = _titleBarDragElement.TransformToVisual(null);
            var origin = transform.TransformPoint(new Windows.Foundation.Point(0, 0));

            int x = (int)Math.Floor(origin.X * scale);
            int y = (int)Math.Floor(origin.Y * scale);
            int width = (int)Math.Ceiling(_titleBarDragElement.ActualWidth * scale);
            int height = (int)Math.Ceiling(_titleBarDragElement.ActualHeight * scale);

            if (width > 0 && height > 0)
            {
                _appWindow.TitleBar.SetDragRectangles(new[]
                {
                    new RectInt32(x, y, width, height)
                });
            }
            else
            {
                _appWindow.TitleBar.SetDragRectangles(Array.Empty<RectInt32>());
            }
        }

        public void BringToForeground()
        {
            if (_disposed)
            {
                return;
            }

            if (_appWindow.Presenter is OverlappedPresenter presenter &&
                presenter.State == OverlappedPresenterState.Minimized)
            {
                presenter.Restore();
            }

            _window.Activate();
            SetForegroundWindow(_hwnd);
        }

        private void SyncTitleBarThemeColors(ElementTheme theme)
        {
            if (!AppWindowTitleBar.IsCustomizationSupported())
            {
                return;
            }

            var titleBar = _appWindow.TitleBar;
            bool isDark = theme == ElementTheme.Dark;

            titleBar.ButtonBackgroundColor = Colors.Transparent;
            titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
            titleBar.ButtonForegroundColor = isDark ? Colors.White : Color.FromArgb(255, 24, 24, 24);
            titleBar.ButtonInactiveForegroundColor = isDark
                ? Color.FromArgb(255, 150, 150, 150)
                : Color.FromArgb(255, 110, 110, 110);
            titleBar.ButtonHoverBackgroundColor = isDark
                ? Color.FromArgb(25, 255, 255, 255)
                : Color.FromArgb(18, 0, 0, 0);
            titleBar.ButtonHoverForegroundColor = isDark ? Colors.White : Colors.Black;
        }

        private nint CustomWndProc(nint hWnd, uint msg, nint wParam, nint lParam)
        {
            switch (msg)
            {
                case WM_GETMINMAXINFO:
                {
                    nint result = CallWindowProcW(_oldWndProc, hWnd, msg, wParam, lParam);
                    ApplyMinMaxTrackSize(hWnd, lParam);
                    return result;
                }

                case WM_DPICHANGED:
                    _window.DispatcherQueue?.TryEnqueue(UpdateDragRectangles);
                    break;

                case WM_ACTIVATE:
                    if (!_initialFocusApplied && (wParam.ToInt64() & 0xFFFF) != 0 && InitialFocusTarget is not null)
                    {
                        _initialFocusApplied = true;
                        ApplyInitialFocus(InitialFocusTarget);
                    }
                    break;
            }

            return CallWindowProcW(_oldWndProc, hWnd, msg, wParam, lParam);
        }

        private void ApplyInitialFocus(UIElement target)
        {
            if (target is FrameworkElement fe && !fe.IsLoaded)
            {
                void OnLoaded(object sender, RoutedEventArgs args)
                {
                    fe.Loaded -= OnLoaded;
                    if (!_disposed)
                    {
                        fe.Focus(FocusState.Programmatic);
                    }
                }

                fe.Loaded += OnLoaded;
            }
            else
            {
                target.DispatcherQueue?.TryEnqueue(() =>
                {
                    if (!_disposed)
                    {
                        target.Focus(FocusState.Programmatic);
                    }
                });
            }
        }

        private unsafe void ApplyMinMaxTrackSize(nint hWnd, nint lParam)
        {
            if (lParam == nint.Zero)
            {
                return;
            }

            double scale = GetDpiForWindow(hWnd) / 96.0;
            MINMAXINFO* info = (MINMAXINFO*)lParam;

            info->ptMinTrackSize.x = (int)Math.Ceiling(MinWidth * scale);
            info->ptMinTrackSize.y = (int)Math.Ceiling(MinHeight * scale);

            if (MaxWidth.HasValue)
            {
                info->ptMaxTrackSize.x = (int)Math.Ceiling(MaxWidth.Value * scale);
            }
            if (MaxHeight.HasValue)
            {
                info->ptMaxTrackSize.y = (int)Math.Ceiling(MaxHeight.Value * scale);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;

            if (_titleBarDragElement is not null)
            {
                _titleBarDragElement.SizeChanged -= OnDragRegionSizeChanged;
                _titleBarDragElement.Loaded -= OnDragRegionLoaded;
            }
            if (_rootThemeElement is not null)
            {
                _rootThemeElement.ActualThemeChanged -= OnActualThemeChanged;
            }

            if (_oldWndProc != nint.Zero && _hwnd != nint.Zero)
            {
                SetWindowLongPtrW(_hwnd, GWL_WNDPROC, _oldWndProc);
                _oldWndProc = nint.Zero;
            }

            _disposed = true;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int x; public int y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public POINT ptReserved;
            public POINT ptMaxSize;
            public POINT ptMaxPosition;
            public POINT ptMinTrackSize;
            public POINT ptMaxTrackSize;
        }

        [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
        private static partial nint SetWindowLongPtrW(nint hWnd, int nIndex, nint dwNewLong);

        [LibraryImport("user32.dll", EntryPoint = "CallWindowProcW")]
        private static partial nint CallWindowProcW(nint lpPrevWndFunc, nint hWnd, uint msg, nint wParam, nint lParam);

        [LibraryImport("user32.dll")]
        private static partial uint GetDpiForWindow(nint hwnd);

        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool SetForegroundWindow(nint hWnd);
    }
}
