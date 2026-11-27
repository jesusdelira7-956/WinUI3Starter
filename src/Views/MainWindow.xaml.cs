using System;
using System.IO;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;
using WinUI3Starter.Infrastructure.Windowing;

namespace WinUI3Starter.Views
{
    public sealed partial class MainWindow : Window
    {
        private readonly NativeWindowBridge _windowBridge;

        public MainWindow()
        {
            InitializeComponent();

            _windowBridge = new NativeWindowBridge(this)
            {
                MinWidth = 720,
                MinHeight = 480,
                InitialFocusTarget = ShellPage.InitialFocusElement
            };

            string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
            if (File.Exists(iconPath))
            {
                _windowBridge.AppWindow.SetIcon(iconPath);
            }

            _windowBridge.AppWindow.Resize(new SizeInt32(1040, 680));
            _windowBridge.ConfigureCustomTitleBar(ShellPage.DragRegionElement, ShellPage.ThemeRootElement);

            VisibilityChanged += OnWindowVisibilityChanged;
            _windowBridge.AppWindow.Changed += OnAppWindowChanged;
            Closed += OnWindowClosed;
        }

        internal void BringToForeground()
        {
            DispatcherQueue.TryEnqueue(() => _windowBridge.BringToForeground());
        }

        private void OnWindowVisibilityChanged(object sender, WindowVisibilityChangedEventArgs args)
        {
            UpdatePollingState();
        }

        private void OnAppWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
        {
            if (args.DidPresenterChange || args.DidVisibilityChange)
            {
                UpdatePollingState();
            }
        }

        private void UpdatePollingState()
        {
            bool isHiddenOrMinimized = !Visible ||
                (_windowBridge.AppWindow.Presenter is OverlappedPresenter presenter &&
                 presenter.State == OverlappedPresenterState.Minimized);

            ShellPage.SetPollingPaused(isHiddenOrMinimized);
        }

        private void OnWindowClosed(object sender, WindowEventArgs args)
        {
            VisibilityChanged -= OnWindowVisibilityChanged;
            _windowBridge.AppWindow.Changed -= OnAppWindowChanged;
            ShellPage.StopPolling();
            _windowBridge.Dispose();
        }
    }
}
