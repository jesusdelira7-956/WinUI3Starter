using System;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI3Starter.ViewModels;

namespace WinUI3Starter.Views
{
    public sealed partial class MainPage : Page
    {
        private readonly DispatcherQueueTimer _pollTimer;
        private bool _isPollingPaused;

        public ControlCenterViewModel ViewModel { get; } = new();

        internal FrameworkElement DragRegionElement => TitleBarDragRegion;
        internal FrameworkElement ThemeRootElement => RootLayout;
        internal UIElement InitialFocusElement => CommandSearchBox;

        public MainPage()
        {
            InitializeComponent();

            _pollTimer = DispatcherQueue.CreateTimer();
            _pollTimer.Interval = TimeSpan.FromSeconds(15);
            _pollTimer.Tick += OnPollTimerTick;

            Loaded += OnPageLoaded;
        }

        internal void SetPollingPaused(bool paused)
        {
            if (_isPollingPaused == paused)
            {
                return;
            }

            _isPollingPaused = paused;
            if (paused)
            {
                _pollTimer.Stop();
                ViewModel.CancelActiveProbe();
            }
            else if (IsLoaded)
            {
                _pollTimer.Start();
                if (ViewModel.RefreshAllCommand.CanExecute(null))
                {
                    _ = ViewModel.RefreshAllCommand.ExecuteAsync(null);
                }
            }
        }

        internal void StopPolling()
        {
            _isPollingPaused = true;
            _pollTimer.Stop();
            _pollTimer.Tick -= OnPollTimerTick;
            ViewModel.CancelActiveProbe();
        }

        private async void OnPageLoaded(object sender, RoutedEventArgs e)
        {
            Loaded -= OnPageLoaded;
            await ViewModel.RefreshAllCommand.ExecuteAsync(null);
            if (!_isPollingPaused)
            {
                _pollTimer.Start();
            }
        }

        private void OnPollTimerTick(DispatcherQueueTimer sender, object args)
        {
            if (!_isPollingPaused && ViewModel.RefreshAllCommand.CanExecute(null))
            {
                _ = ViewModel.RefreshAllCommand.ExecuteAsync(null);
            }
        }

        private void OnNavigationSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            if (args.SelectedItemContainer?.Tag is string section)
            {
                ViewModel.ApplyFilter(CommandSearchBox?.Text, section);
                WorkspaceContentGrid.Visibility = ViewModel.IsHelpVisible
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
        }

        private void OnHelpButtonClick(object sender, RoutedEventArgs e)
        {
            WorkspaceNavigation.SelectedItem = ViewModel.IsHelpVisible ? NavOverviewItem : NavHelpItem;
        }

        private void OnBackToOverviewClick(object sender, RoutedEventArgs e)
        {
            WorkspaceNavigation.SelectedItem = NavOverviewItem;
        }

        private void OnFilterTextChanged(object sender, TextChangedEventArgs e)
        {
            ViewModel.ApplyFilter(CommandSearchBox.Text, ViewModel.SelectedSection);
        }
    }
}
