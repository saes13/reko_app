// Platforms/Android/AndroidHelpers.cs
using Android.Content;
using Android.OS;
using Microsoft.Maui.ApplicationModel;

namespace REKO.Platforms.Android
{
    public static class AndroidHelpers
    {
        private static readonly string ServiceClassName = "com.saes.reko.FocusMonitorService";

        public static void StartFocusMonitorService(List<string> appsBloqueadas)
        {
            try
            {
                var context = Platform.AppContext;
                var intent = new Intent();
                intent.SetComponent(new ComponentName("com.saes.reko", ServiceClassName));
                intent.PutExtra("apps", string.Join(",", appsBloqueadas));

                if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
                {
                    context.StartForegroundService(intent);
                }
                else
                {
                    context.StartService(intent);
                }

                Console.WriteLine($"SERVICIO INICIADO con {appsBloqueadas.Count} apps bloqueadas");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR iniciando FocusMonitorService: {ex.Message}");
            }
        }

        public static void StopFocusMonitorService()
        {
            try
            {
                var context = Platform.AppContext;
                var intent = new Intent();
                intent.SetComponent(new ComponentName("com.saes.reko", ServiceClassName));
                context.StopService(intent);

                Console.WriteLine("SERVICIO DETENIDO");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR deteniendo servicio: {ex.Message}");
            }
        }
    }
}