using Microcharts.Maui;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.LifecycleEvents;
using Microsoft.Maui.Platform;
#if ANDROID
using REKO.Platforms.Android;
# endif
#if WINDOWS
using Microsoft.UI;
using Microsoft.UI.Windowing;
#endif
using REKO.Classes;
using REKO.Services;
using System.IO;
//using UXDivers.Grial;

//#if ANDROID
//using Firebase;
//#endif

namespace REKO
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMicrocharts()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    fonts.AddFont("Poppins-Regular.ttf", "Poppins");
                });

            builder.Services.AddSingleton<FirebaseDatabaseService>();
            builder.Services.AddTransient<EstablecerEnfoquePage>();
            builder.Services.AddTransient<HomePage>();
            builder.Services.AddTransient<MemoriaPage>();

            string dbPath = Path.Combine(FileSystem.AppDataDirectory, "reko.db3");
            // En el método ConfigureServices:
            //builder.Services.AddSingleton<IFocusMonitorService, FocusMonitorServiceImplementation>();

            // Y también registrar para Dependency Service (por si acaso)
            //DependencyService.Register<IFocusMonitorService, FocusMonitorServiceImplementation>();
            builder.Services.AddSingleton(new DatabaseService(dbPath));
#if DEBUG
            builder.Logging.AddDebug();
#endif

#if WINDOWS
        // CLAVE: Permitir control total de la ventana en Windows
        builder.ConfigureLifecycleEvents(events =>
        {
            events.AddWindows(windows => windows
                .OnWindowCreated(window =>
                {
                    // Aquí puedes manipular la ventana directamente
                    var handle = window.GetWindowHandle();
                    var windowId = Win32Interop.GetWindowIdFromWindow(handle);
                    var appWindow = AppWindow.GetFromWindowId(windowId);

                    if (appWindow != null)
                    {
                        appWindow.Resize(new Windows.Graphics.SizeInt32(500, 1020));

                        if (appWindow.Presenter is OverlappedPresenter p)
                        {
                            p.IsResizable = false;
                            p.IsMaximizable = false;
                            p.SetBorderAndTitleBar(true, true);
                        }

                        // Centrar
                        var display = DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Nearest);
                        if (display != null)
                        {
                            int x = (display.WorkArea.Width - 500) / 2;
                            int y = (display.WorkArea.Height - 1020) / 2;
                            appWindow.Move(new Windows.Graphics.PointInt32(x, y));
                        }
                    }
                }));
        });
#endif

            var app = builder.Build();
            return app;
        }
    }
}
