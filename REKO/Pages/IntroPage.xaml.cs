// Pages/IntroPage.xaml.cs
using REKO.Services;
using REKO.Classes;
using Microsoft.Maui.Controls;

namespace REKO.Pages;

public partial class IntroPage : ContentPage
{
    private bool _yaAnimado = false;
    private readonly SemaphoreSlim _popupSemaphore = new SemaphoreSlim(0);

    public IntroPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_yaAnimado) return;
        _yaAnimado = true;

        try
        {
            // Animación
            LogoImage.Opacity = 0;
            LblNombre.Opacity = 0;
            LblEslogan.Opacity = 0;
            BarraProgreso.Progress = 0;

            await LogoImage.FadeTo(1, 1000, Easing.CubicIn);
            await LblNombre.FadeTo(1, 800, Easing.CubicInOut);
            await LblEslogan.FadeTo(1, 800, Easing.CubicInOut);
            await BarraProgreso.ProgressTo(1, 2500, Easing.Linear);
            await Task.Delay(300);

            // Verificar todo en orden
            await CheckAuthenticationAndPermissions();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error en animación: {ex.Message}");
            await NavigateSafely(new MainPage());
        }
    }

    private async Task CheckAuthenticationAndPermissions()
    {
        try
        {
            bool isLoggedIn = SessionService.IsLoggedIn();

            bool hasUsage = FocusPermissions.TieneUsageAccess();
            bool hasNoti = FocusPermissions.TieneNotiListener();
            bool hasOverlay = FocusPermissions.TieneOverlayPermission(); // ← NUEVO

            Console.WriteLine($"Permisos → Usage: {hasUsage} | Noti: {hasNoti} | Overlay: {hasOverlay}");

            if (!hasUsage || !hasNoti || !hasOverlay)
            {
                await ShowPermissionsRequiredPopup(hasUsage, hasNoti, hasOverlay);
                return;
            }

            // Todo OK → navegar
            if (isLoggedIn)
                await NavigateSafely(new HomePage());
            else
                await NavigateSafely(new MainPage());
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            await NavigateSafely(new MainPage());
        }
    }

    private async Task ShowPermissionsRequiredPopup(bool hasUsage, bool hasNoti, bool hasOverlay)
    {
        string mensaje = "REKO necesita estos permisos para funcionar al 100%:\n\n";

        if (!hasUsage) mensaje += "• Acceso al uso de aplicaciones (detectar apps)\n";
        if (!hasNoti) mensaje += "• Acceso a notificaciones (bloquear distracciones)\n";
        if (!hasOverlay) mensaje += "• Aparecer encima de otras apps (bloqueo visual)\n\n";

        mensaje += "Sin ellos, no podremos protegerte de las distracciones.";

        PopupMessageLabel.Text = mensaje;

        // Animación bonita
        PermissionsPopup.Scale = 0.8;
        PermissionsPopup.Opacity = 0;
        PermissionsPopup.IsVisible = true;
        await PermissionsPopup.FadeTo(1, 250);
        await PermissionsPopup.ScaleTo(1, 300, Easing.BounceOut);

        await _popupSemaphore.WaitAsync();
    }

    private async Task OpenPermissionSettings()
    {
#if ANDROID
    var context = Android.App.Application.Context;

    if (!FocusPermissions.TieneUsageAccess())
    {
        var intent = new Android.Content.Intent(Android.Provider.Settings.ActionUsageAccessSettings);
        intent.SetFlags(Android.Content.ActivityFlags.NewTask);
        context.StartActivity(intent);
        await Task.Delay(1000);
    }

    if (!FocusPermissions.TieneNotiListener())
    {
        var intent = new Android.Content.Intent("android.settings.ACTION_NOTIFICATION_LISTENER_SETTINGS");
        intent.SetFlags(Android.Content.ActivityFlags.NewTask);
        context.StartActivity(intent);
        await Task.Delay(1000);
    }

    if (!FocusPermissions.TieneOverlayPermission())
    {
        var intent = new Android.Content.Intent(Android.Provider.Settings.ActionManageOverlayPermission);
        intent.SetData(Android.Net.Uri.Parse("package:" + context.PackageName));
        intent.SetFlags(Android.Content.ActivityFlags.NewTask);
        context.StartActivity(intent);
        await Task.Delay(1000);
    }

    // Volver a verificar
    await Task.Delay(2000);
    await CheckAuthenticationAndPermissions();
#else
        await NavigateSafely(new MainPage());
#endif
    }

    private async Task NavigateSafely(Page page)
    {
        try
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                Application.Current.MainPage = new NavigationPage(page);
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error en navegación: {ex.Message}");
            Application.Current.MainPage = new NavigationPage(new MainPage());
        }
    }

    private async void OnIrAPermisosClicked(object sender, EventArgs e)
    {
        PermissionsPopup.IsVisible = false;
        _popupSemaphore.Release();
        await OpenPermissionSettings();
    }
}