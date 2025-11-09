namespace REKO;

public partial class DetalleLeccionPage : ContentPage
{
    private double progreso = 0;

    public DetalleLeccionPage()
        : this("Lección", "0 min", "Contenido no disponible", null)
    {
    }

    public DetalleLeccionPage(string titulo, string duracion, string contenido, string imagen = null)
    {
        InitializeComponent();

        LblTituloLeccion.Text = titulo;
        //LblDuracionLeccion.Text = $"Duración: {duracion}";
        LblContenidoLeccion.Text = contenido;

        // mostrar/ocultar imagen según parámetro
        ImgLeccion.IsVisible = !string.IsNullOrEmpty(imagen);
        if (ImgLeccion.IsVisible)
            ImgLeccion.Source = imagen;
    }

    private async void OnCompletarLeccionClicked(object sender, EventArgs e)
    {
        progreso = 1;
        //ProgressLeccion.Progress = progreso;

        //await DisplayAlert("¡Lección completada! 🎉",
        //                   "Has ganado 10 XP por completar esta lección.",
        //                   "OK");

        Preferences.Default.Set("XP_Total", Preferences.Default.Get("XP_Total", 0) + 10);
        await Navigation.PopAsync();
    }

    private async void OnHomeIconTapped(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new HomePage());
    }

    private async void IrAEstablecerEnfoque(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new EstablecerEnfoquePage());
    }

    private async void IrAMinijuegos(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new MinijuegosPage());
    }

    private async void IrAAprender(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new AprenderPage());
    }

    private async void IrAMisEstadisticas(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new EstadisticasPage());
    }

    private async void IrAEstadisticasDeJuegos(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new EstadisticasMemoriaPage());
    }

    private void OnFabPlusTapped(object sender, TappedEventArgs e)
    {
        
    }

    private void IrAMiPerfil(object sender, TappedEventArgs e)
    {

    }
}
