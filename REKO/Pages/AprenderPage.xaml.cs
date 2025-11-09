using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Globalization;

namespace REKO;

public partial class AprenderPage : ContentPage
{
    private readonly HttpClient _http;
    private const string FirebaseUrl = "https://reko-ce579-default-rtdb.firebaseio.com/";

    private LessonDto? _leccionDelDia;
    private TipsDto? _tips;
    private bool _isFetchingLesson;

    public AprenderPage()
    {
        InitializeComponent();
        _http = new HttpClient();
        ContarLeccionesPorCategoriaAsync();
        CargarTipsAsync();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        var leccion = await CargarLeccionDelDiaAsync();

        if (leccion != null)
        {
            _leccionDelDia = leccion;
            MostrarLeccionDelDia();
        }
        else
        {
            //await DisplayAlert("Ups", "No se encontraron lecciones disponibles hoy.", "OK");
        }
    }

    private void MostrarLeccionDelDia()
    {
        if (_leccionDelDia == null)
            return;

        leccionDelDiaHeader.Text = _leccionDelDia.Summary ?? "";

        TitleLeccionDelDia.Text = _leccionDelDia.Title ?? "Sin título";
        //subTitleLeccionDelDia.Text = _leccionDelDia.Summary ?? "";
        ContenidoLeccionDelDia.Text = _leccionDelDia.Content ?? _leccionDelDia.FullContent ?? "Contenido no disponible";

        // Si durationMinutes no está seteado, intenta extraer de la propiedad Duration (texto)
        var mins = _leccionDelDia.DurationMinutes;
        if (mins <= 0 && !string.IsNullOrWhiteSpace(_leccionDelDia.Duration))
        {
            var digits = new string((_leccionDelDia.Duration ?? "").Where(char.IsDigit).ToArray());
            if (int.TryParse(digits, out var m)) mins = m;
        }
        //Duration.Text = $"{mins} min";
    }

    private async Task<LessonDto?> CargarLeccionDelDiaAsync()
    {
        try
        {
            _isFetchingLesson = true;
            if (BtnIniciarLeccion != null) BtnIniciarLeccion.IsEnabled = false;

            LessonDto? dto = null;
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            string url = $"{FirebaseUrl}Aprender/LeccionDelDia.json";

            var resp = await _http.GetAsync(url);
            if (resp.IsSuccessStatusCode)
            {
                dto = await resp.Content.ReadFromJsonAsync<LessonDto>(opts);
            }

            if (dto == null)
            {
                dto = new LessonDto
                {
                    Title = "Entendiendo la dopamina",
                    DurationMinutes = 8,
                    Summary = "Cómo afecta la dopamina a tu concentración",
                    Content = "La dopamina es un neurotransmisor clave en el cerebro...",
                    ImageUrl = "book.png"
                };
            }

            _leccionDelDia = dto;
            return dto;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al cargar la lección desde Firebase: {ex.Message}");
            return null;
        }
        finally
        {
            _isFetchingLesson = false;
            if (BtnIniciarLeccion != null) BtnIniciarLeccion.IsEnabled = true;
        }
    }

    private async Task ContarLeccionesPorCategoriaAsync()
    {
        try
        {
            string url = "https://reko-ce579-default-rtdb.firebaseio.com/Aprender/Lecciones.json";
            var response = await _http.GetStringAsync(url);

            if (string.IsNullOrEmpty(response))
            {
                //await DisplayAlert("Error", "No se pudieron cargar las lecciones.", "OK");
                return;
            }

            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var dict = JsonSerializer.Deserialize<Dictionary<string, LessonDto>>(response, opts);

            if (dict == null)
            {
                //await DisplayAlert("Error", "No se encontraron datos en Firebase.", "OK");
                return;
            }

            var conteo = dict.Values
                .Where(l => !string.IsNullOrEmpty(l.Category))
                .GroupBy(l => l.Category)
                .Select(g => new { Categoria = g.Key, Cantidad = g.Count() })
                .ToList();

            string resumen = "";
            int total = 0;
            int totalBienestar = 0;
            int totalEnfoque = 0;
            int totalDopamina = 0;
            int totalProductividad = 0;

            foreach (var item in conteo)
            {
                resumen += $"{item.Categoria}: {item.Cantidad}\n";
                total += item.Cantidad;
                if (item.Categoria == "Bienestar")
                {
                    totalBienestar += item.Cantidad;
                }
                else if (item.Categoria == "Enfoque")
                {
                    totalEnfoque += item.Cantidad;
                }
                else if (item.Categoria == "Dopamina")
                {
                    totalDopamina += item.Cantidad;
                }
                else if (item.Categoria == "Productividad")
                {
                    totalProductividad += item.Cantidad;
                }
            }

            numLeccionesEnfoque.Text = totalEnfoque.ToString() + " lecciones";
            numLeccionesDopamina.Text = totalDopamina.ToString() + " lecciones";
            numLeccionesBienestar.Text = totalBienestar.ToString() + " lecciones";
            numLeccionesProductividad.Text = totalProductividad.ToString() + " lecciones";

            resumen += $"\nTotal de lecciones: {total}";

            //await DisplayAlert("Conteo de categorías", resumen, "OK");
        }
        catch (Exception ex)
        {
            //await DisplayAlert("Error", $"No se pudo contar las lecciones: {ex.Message}", "OK");
        }
    }

    private async Task<TipsDto?> CargarTipsAsync()
    {
        try
        {
            _isFetchingLesson = true;
            //if (BtnIniciarLeccion != null) BtnIniciarLeccion.IsEnabled = false;

            TipsDto? dto = null;
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            string url = $"{FirebaseUrl}Aprender/Tips.json";

            var resp = await _http.GetAsync(url);
            if (resp.IsSuccessStatusCode)
            {
                string json = await resp.Content.ReadAsStringAsync();

                if (!string.IsNullOrWhiteSpace(json))
                {
                    dto = JsonSerializer.Deserialize<TipsDto>(json, opts);
                }
            }

            if (dto == null)
            {
                dto = new TipsDto
                {
                    Content = "La persona promedio revisa su teléfono 58 veces al día. Establecer horarios de concentración puede reducir esto hasta en 70%."
                };
            }

            //_tips = dto;
            //if (TipsDelDia != null)
            //    TipsDelDia.Text = _tips.Content;

            return dto;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al cargar tips desde Firebase: {ex.Message}");
            return null;
        }
    }

    private async void OnCategoriaTapped(object sender, EventArgs e)
    {
        if (sender is Frame frame && frame.GestureRecognizers.FirstOrDefault() is TapGestureRecognizer tap)
        {
            string? categoria = tap.CommandParameter?.ToString();
            if (!string.IsNullOrEmpty(categoria))
                await Navigation.PushAsync(new LeccionesPage(categoria));
        }
    }

    private async void OnIniciarLeccionClicked(object sender, EventArgs e)
    {
        var dto = _leccionDelDia;
        if (dto == null)
        {
            //await DisplayAlert("Ups", "No se pudo cargar la lección. Intenta de nuevo.", "OK");
            return;
        }

        var titulo = string.IsNullOrWhiteSpace(dto.Title) ? "Lección" : dto.Title!;
        var duracion = $"{Math.Max(0, dto.DurationMinutes)} min";
        var contenido = dto.FullContent ?? dto.Content ?? dto.Summary ?? "Contenido no disponible";
        var imagen = string.IsNullOrWhiteSpace(dto.ImageUrl) ? null : dto.ImageUrl;

        await Navigation.PushAsync(new DetalleLeccionPage(titulo, duracion, contenido, imagen));
    }

    private async void OnHomeIconTapped(object sender, EventArgs e) => await Navigation.PushAsync(new HomePage());
    private async void IrAEstablecerEnfoque(object sender, EventArgs e) => await Navigation.PushAsync(new EstablecerEnfoquePage());
    private async void IrAMinijuegos(object sender, EventArgs e) => await Navigation.PushAsync(new MinijuegosPage());
    private async void IrAAprender(object sender, EventArgs e) => await Navigation.PushAsync(new AprenderPage());
    private async void IrAMisEstadisticas(object sender, EventArgs e) => await Navigation.PushAsync(new EstadisticasPage());
    private async void IrAEstadisticasDeJuegos(object sender, EventArgs e) => await Navigation.PushAsync(new EstadisticasMemoriaPage());
    private async void OnCategoriaEnfoqueTapped(object sender, EventArgs e) => await Navigation.PushAsync(new LeccionEnfocarPage());
    private async void OnCategoriaDopaminaTapped(object sender, EventArgs e) => await Navigation.PushAsync(new LeccionDopaminaPage());
    private async void OnCategoriaProductividadTapped(object sender, EventArgs e) => await Navigation.PushAsync(new LeccionProductividadPage());
    private async void OnCategoriaBienestarTapped(object sender, EventArgs e) => await Navigation.PushAsync(new LeccionBienestarPage());
    private void OnFabPlusTapped(object sender, TappedEventArgs e) { }
    private void IrAMiPerfil(object sender, TappedEventArgs e) { }

    private class LessonDto
    {
        [JsonPropertyName("title")] public string? Title { get; set; }
        [JsonPropertyName("durationMinutes")] public int DurationMinutes { get; set; }
        [JsonPropertyName("duration")] public string? Duration { get; set; }
        [JsonPropertyName("summary")] public string? Summary { get; set; }
        [JsonPropertyName("content")] public string? Content { get; set; }
        [JsonPropertyName("fullContent")] public string? FullContent { get; set; }
        [JsonPropertyName("imageUrl")] public string? ImageUrl { get; set; }
        [JsonPropertyName("category")] public string? Category { get; set; }
        [JsonPropertyName("date")] public string? Date { get; set; }
    }

    private class TipsDto
    {
        [JsonPropertyName("content")] public string? Content { get; set; }
    }
}
