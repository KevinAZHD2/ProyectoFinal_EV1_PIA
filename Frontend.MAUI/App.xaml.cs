using Microsoft.Maui.Platform;

#if WINDOWS
using Microsoft.UI;
using Microsoft.UI.Windowing;
using WinRT.Interop;
using Windows.Graphics; // Necesario para PointInt32
#endif

namespace Frontend.MAUI
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            MainPage = new AppShell();
        }

        protected override Window CreateWindow(IActivationState activationState)
        {
            var window = base.CreateWindow(activationState);

            window.Title = "Anime Manager";
            window.MinimumWidth = 1300;
            window.MinimumHeight = 810;

            window.Created += (s, e) =>
            {
                ConfigureWindow(window);

                if (window.Page is Shell shell)
                {
                    shell.Navigated += (sender, args) =>
                    {
                        if (shell.CurrentPage != null)
                        {
                            window.Title = $"Anime Manager - {shell.CurrentPage.Title}";
                        }
                    };
                }
            };

            return window;
        }

        private void ConfigureWindow(Window window)
        {
#if WINDOWS
            try
            {
                var nativeWindow = window.Handler.PlatformView;
                IntPtr windowHandle = WindowNative.GetWindowHandle(nativeWindow);
                WindowId windowId = Win32Interop.GetWindowIdFromWindow(windowHandle);
                AppWindow appWindow = AppWindow.GetFromWindowId(windowId);

                appWindow.SetIcon("appicon.ico");

                var displayArea = DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Primary);

                if (displayArea != null)
                {
                    var workArea = displayArea.WorkArea;

                    int centerX = workArea.X + (workArea.Width - appWindow.Size.Width) / 2;
                    int centerY = workArea.Y + (workArea.Height - appWindow.Size.Height) / 2;

                    appWindow.Move(new PointInt32(centerX, centerY));
                }
            }
            catch { }
#endif
        }
    }
}