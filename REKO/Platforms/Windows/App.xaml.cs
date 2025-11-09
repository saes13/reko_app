using Microsoft.UI.Xaml;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Platform;


// NUEVO: Usings necesarios para Windows App SDK
#if WINDOWS
using Microsoft.UI;
using Microsoft.UI.Windowing;
using System;
#endif

namespace REKO.WinUI
{
    public partial class App : MauiWinUIApplication
    {
        public App()
        {
            this.InitializeComponent();
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

        // ¡REEMPLAZA CreateWindow POR OnLaunched!
        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            base.OnLaunched(args);

#if WINDOWS
            var window = Microsoft.UI.Xaml.Window.Current;
            if (window != null)
            {
                ConfigureWindow(window);
            }
#endif
        }

#if WINDOWS
        private void ConfigureWindow(Microsoft.UI.Xaml.Window nativeWindow)
        {
            nativeWindow.Activated += (sender, args) =>
            {
                if (args.WindowActivationState == WindowActivationState.CodeActivated ||
                    args.WindowActivationState == WindowActivationState.PointerActivated)
                {
                    // Ejecutar en el hilo principal con DispatcherQueue
                    nativeWindow.DispatcherQueue.TryEnqueue(() =>
                    {
                        try
                        {
                            var hwnd = nativeWindow.GetWindowHandle();
                            if (hwnd == IntPtr.Zero) return;

                            var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
                            var appWindow = AppWindow.GetFromWindowId(windowId);
                            if (appWindow == null) return;

                            // TAMAÑO FIJO: 400x2800 (o el que quieras)
                            appWindow.Resize(new Windows.Graphics.SizeInt32(800, 1920 ));

                            // No redimensionable
                            if (appWindow.Presenter is OverlappedPresenter presenter)
                            {
                                presenter.IsResizable = false;
                                presenter.IsMaximizable = false;
                                presenter.SetBorderAndTitleBar(true, true);
                            }

                            // Centrar
                            CenterWindow(appWindow, windowId);

                            System.Diagnostics.Debug.WriteLine("Ventana configurada: 400x2800");
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Error: {ex.Message}");
                        }
                    });
                }
            };
        }

        private IntPtr GetHwnd(Microsoft.UI.Xaml.Window window)
        {
            // MÉTODO OFICIAL Y CORRECTO EN .NET 8
            return window.GetWindowHandle();
        }

        private void CenterWindow(AppWindow appWindow, WindowId windowId)
        {
            var displayArea = DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Nearest);
            if (displayArea == null) return;

            var width = appWindow.Size.Width;
            var height = appWindow.Size.Height;
            int x = (displayArea.WorkArea.Width - width) / 2;
            int y = (displayArea.WorkArea.Height - height) / 2;

            appWindow.Move(new Windows.Graphics.PointInt32(x, y));
        }
#endif
    }
}