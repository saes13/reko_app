using System.Threading.Tasks;

namespace REKO;

public partial class MemoriaIntroPage : ContentPage
{
	public MemoriaIntroPage()
	{
		InitializeComponent();
	}

    private async void Comenzarjuego(object sender, EventArgs e) => await Navigation.PushAsync(new MemoriaPage());
    private async void OnHomeIconTapped(object sender, EventArgs e) => await Navigation.PushAsync(new HomePage());
    private async void IrAEstablecerEnfoque(object sender, EventArgs e) => await Navigation.PushAsync(new EstablecerEnfoquePage());
    private async void IrAMinijuegos(object sender, EventArgs e) => await Navigation.PushAsync(new MinijuegosPage());
    private async void IrAAprender(object sender, EventArgs e) => await Navigation.PushAsync(new AprenderPage());
    private void OnFabPlusTapped(object sender, TappedEventArgs e) => Navigation.PushAsync(new SuperFocusPage());
    private async void IrAMiPerfil(object sender, TappedEventArgs e) => await Navigation.PushAsync(new PerfilPage());
}