using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Runtime;
using Microsoft.Maui.Controls;
using System;

namespace REKO
{
    [Activity(Theme = "@style/Maui.AppTheme", MainLauncher = true, Exported = true, Name = "com.saes.reko.MainActivity", LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            //if (Intent?.Extras != null && Intent.GetBooleanExtra("showIntervencion", false))
            //{
            //    Device.BeginInvokeOnMainThread(async () =>
            //    {
            //        await Task.Delay(800);

            //        var appName = Intent.GetStringExtra("blockedAppName") ?? "esa app";

            //        var navigation = Microsoft.Maui.Controls.Application.Current?.MainPage?.Navigation;
            //        if (navigation != null)
            //        {
            //            await navigation.PushAsync(new IntervencionPage(appName));
            //        }
            //    });
            //}

            //Android.Util.Log.Debug("REKO", "MainActivity creada");

            //AndroidEnvironment.UnhandledExceptionRaiser += (sender, args) => {
            //    Android.Util.Log.Error("REKO", $"CRASH: {args.Exception}");
            //};

            //TryHandleInterventionIntent(Intent);
        }

        protected override void OnNewIntent(Intent? intent)
        {
            base.OnNewIntent(intent);
            TryHandleInterventionIntent(intent);
        }

        protected override async void OnActivityResult(int requestCode, Result resultCode, Intent data)
        {
            base.OnActivityResult(requestCode, resultCode, data);
            try
            {
                if (requestCode == 100)
                {
                    if (REKO.Classes.FocusPermissions.TieneUsageAccess())
                    {
                        //await Microsoft.Maui.Controls.Application.Current.MainPage.DisplayAlert("Éxito", "Permiso de acceso de uso concedido.", "OK");
                    }
                    else
                    {
                        //await Microsoft.Maui.Controls.Application.Current.MainPage.DisplayAlert("Error", "El permiso de acceso de uso es requerido.", "OK");
                    }
                }
                else if (requestCode == 101)
                {
                    if (REKO.Classes.FocusPermissions.TieneNotiListener())
                    {
                        //await Microsoft.Maui.Controls.Application.Current.MainPage.DisplayAlert("Éxito", "Permiso de notificaciones concedido.", "OK");
                    }
                    else
                    {
                        //await Microsoft.Maui.Controls.Application.Current.MainPage.DisplayAlert("Error", "El permiso de notificaciones es requerido.", "OK");
                    }
                }

                if (REKO.Classes.FocusPermissions.TieneUsageAccess() && REKO.Classes.FocusPermissions.TieneNotiListener())
                {
                    Preferences.Default.Set("FirstRunSetupDone_v1", true);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error en OnActivityResult: {ex}");
                if (Microsoft.Maui.Controls.Application.Current?.MainPage != null)
                {
                    //await Microsoft.Maui.Controls.Application.Current.MainPage.DisplayAlert("Error", $"Error al procesar permisos: {ex.Message}", "OK");
                }
            }
        }

        private void TryHandleInterventionIntent(Intent? intent)
        {
            if (intent == null) return;
            var show = intent.GetBooleanExtra("showIntervention", false);
            if (!show) return;

            try
            {
                var pkg = intent.GetStringExtra("blockedPackage") ?? "";
                var appName = PkgToNiceName(pkg);

                Microsoft.Maui.Controls.Application.Current?.Dispatcher.Dispatch(async () =>
                {
                    try
                    {
                        var nav = Microsoft.Maui.Controls.Application.Current?.MainPage?.Navigation;
                        if (nav != null)
                        {
                            await nav.PushAsync(new IntervencionPage(appName));
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine("Error: NavigationPage no está configurada.");
                            if (Microsoft.Maui.Controls.Application.Current?.MainPage != null)
                            {
                                //await Microsoft.Maui.Controls.Application.Current.MainPage.DisplayAlert("Error", "La navegación no está disponible.", "OK");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Error en navegación a IntervencionPage: {ex}");
                        if (Microsoft.Maui.Controls.Application.Current?.MainPage != null)
                        {
                            //await Microsoft.Maui.Controls.Application.Current.MainPage.DisplayAlert("Error", $"No se pudo mostrar la página de intervención: {ex.Message}", "OK");
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error en TryHandleInterventionIntent: {ex}");
            }
        }
        
        private string PkgToNiceName(string pkg)
        {
            if (string.IsNullOrEmpty(pkg)) return "esa app";
            if (pkg.Contains("facebook")) return "Facebook";
            if (pkg.Contains("instagram")) return "Instagram";
            if (pkg.Contains("youtube")) return "YouTube";
            return pkg;
        }
    }
}