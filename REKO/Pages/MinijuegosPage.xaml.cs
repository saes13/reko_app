namespace REKO;

public partial class MinijuegosPage : ContentPage
{
	public MinijuegosPage()
	{
		InitializeComponent();
    }

    private async void OnPausaDeEstiramientoClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new PausaPage());
    }

    private async void OnDescansoOcularClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new DescansoOcularPage());
    }

    private async void OnMemoriaClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new MemoriaIntroPage());
    }

    private async void OnPuzzleClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new PuzzleIntroPage());
    }

    private async void OnTriviaClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new TriviaIntroPage());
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