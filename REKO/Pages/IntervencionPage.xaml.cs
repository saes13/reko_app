using REKO.Classes;

namespace REKO;

public partial class IntervencionPage : ContentPage
{
    private readonly string _appName;

    public IntervencionPage(string appName = "")
	{
        InitializeComponent();
        _appName = string.IsNullOrWhiteSpace(appName) ? "esa app" : appName;

        this.BackgroundColor = Colors.Black.WithAlpha(0.95f);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

#if ANDROID
    try
    {
        bool tieneUsageAccess = REKO.Classes.FocusPermissions.TieneUsageAccess();
        bool tieneNotiListener = REKO.Classes.FocusPermissions.TieneNotiListener();
        
        if (!tieneUsageAccess || !tieneNotiListener)
        {
            Console.WriteLine($"Permisos insuficientes: UsageAccess={tieneUsageAccess}, NotiListener={tieneNotiListener}");
            // Opcional: mostrar botón para solicitar permisos
            return;
        }
        
        Console.WriteLine("Todos los permisos están concedidos");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error verificando permisos: {ex}");
    }
#endif
    }

    protected override bool OnBackButtonPressed()
    {
        // NO PERMITIR SALIR
        return true;
    }

    private async void IrADescansos(object sender, EventArgs e)
    {
        await FocusAutoScheduler.AddBreakAsync(1);
        await FocusAutoScheduler.AddMiniGameAsync(1);
        await Navigation.PushAsync(new MinijuegosPage());
    }

    private async void IrAAprender(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new AprenderPage());
    }

    //private void CerrarApp(object sender, TappedEventArgs e)
    //{
    //    Application.Current.Quit();
    //}

    private async void AbrirPageOpciones(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new MinijuegosPage());
    }
}