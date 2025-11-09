using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace REKO;

public partial class LeccionEnfocarPage : ContentPage
{
    private readonly HttpClient _httpClient;
    private List<LeccionDto> _lecciones;

    public LeccionEnfocarPage()
    {
        InitializeComponent();
        _httpClient = new HttpClient();
        _lecciones = new List<LeccionDto>();
        CargarLeccionesEnfocarAsync();
    }

    private async void CargarLeccionesEnfocarAsync()
    {
        try
        {
            string url = "https://reko-ce579-default-rtdb.firebaseio.com/Aprender/Lecciones.json";
            var response = await _httpClient.GetStringAsync(url);

            if (string.IsNullOrEmpty(response))
            {
                //await DisplayAlert("Error", "No se pudieron cargar las lecciones.", "OK");
                return;
            }

            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var dict = JsonSerializer.Deserialize<Dictionary<string, LeccionDto>>(response, opts);

            if (dict == null)
            {
                //await DisplayAlert("Error", "No se encontraron datos.", "OK");
                return;
            }

            _lecciones = dict.Values
                .Where(l => l.Category != null && l.Category.Equals("Enfocar", StringComparison.OrdinalIgnoreCase))
                .ToList();

            CollectionLecciones.ItemsSource = _lecciones;
        }
        catch (Exception ex)
        {
            //await DisplayAlert("Error", $"No se pudieron obtener los datos: {ex.Message}", "OK");
        }
    }

    private async void OnLeccionClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.BindingContext is LeccionDto leccion)
        {
            await Navigation.PushAsync(new DetalleLeccionPage(
                leccion.Title,
                $"{leccion.DurationMinutes} min",
                leccion.FullContent,
                leccion.ImageUrl
            ));
        }
    }

    private async void OnHomeIconTapped(object sender, EventArgs e) => await Navigation.PushAsync(new HomePage());
    private async void IrAEstablecerEnfoque(object sender, EventArgs e) => await Navigation.PushAsync(new EstablecerEnfoquePage());
    private async void IrAMinijuegos(object sender, EventArgs e) => await Navigation.PushAsync(new MinijuegosPage());
    private async void IrAMisEstadisticas(object sender, EventArgs e) => await Navigation.PushAsync(new EstadisticasPage());
    private async void OnFabPlusTapped(object sender, TappedEventArgs e) => await Navigation.PushAsync(new SuperFocusPage());
    private async void IrAMiPerfil(object sender, TappedEventArgs e) => await Navigation.PushAsync(new PerfilPage());

    private class LeccionDto
    {
        public string Title { get; set; }
        public string Summary { get; set; }
        public string Content { get; set; }
        public string FullContent { get; set; }
        public int DurationMinutes { get; set; }
        public string ImageUrl { get; set; }
        public string Category { get; set; }
        public string Date { get; set; }
    }
}
