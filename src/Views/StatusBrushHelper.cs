using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace WinUI3Starter.Views
{
    public static class StatusBrushHelper
    {
        [ThreadStatic]
        private static SolidColorBrush? s_onlineBackground;

        [ThreadStatic]
        private static SolidColorBrush? s_offlineBackground;

        [ThreadStatic]
        private static SolidColorBrush? s_onlineBorder;

        [ThreadStatic]
        private static SolidColorBrush? s_offlineBorder;

        [ThreadStatic]
        private static SolidColorBrush? s_onlineForeground;

        [ThreadStatic]
        private static SolidColorBrush? s_offlineForeground;

        public static Visibility BoolToVisibility(bool value) =>
            value ? Visibility.Visible : Visibility.Collapsed;

        public static Brush GetBadgeBackground(bool isOnline) =>
            isOnline
                ? (s_onlineBackground ??= new SolidColorBrush(Color.FromArgb(0x30, 0x22, 0xC5, 0x5E)))
                : (s_offlineBackground ??= new SolidColorBrush(Color.FromArgb(0xCC, 0x13, 0x1E, 0x38)));

        public static Brush GetBadgeBorder(bool isOnline) =>
            isOnline
                ? (s_onlineBorder ??= new SolidColorBrush(Color.FromArgb(0xB3, 0x4A, 0xDE, 0x80)))
                : (s_offlineBorder ??= new SolidColorBrush(Color.FromArgb(0x55, 0x7D, 0xD3, 0xFC)));

        public static Brush GetBadgeForeground(bool isOnline) =>
            isOnline
                ? (s_onlineForeground ??= new SolidColorBrush(Color.FromArgb(0xFF, 0x4A, 0xDE, 0x80)))
                : (s_offlineForeground ??= new SolidColorBrush(Color.FromArgb(0xFF, 0xE2, 0xE8, 0xF0)));
    }
}
