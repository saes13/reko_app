using System.Net.Http;
using System.Text.Json;

namespace REKO;

public partial class EstadisticasMemoriaPage : ContentPage
{
    private readonly HttpClient _httpClient;

    public EstadisticasMemoriaPage()
    {
        InitializeComponent();

        _httpClient = new HttpClient
        {
            BaseAddress = new Uri("https://rekoapi.pacientix.com/api/")
        };

        CargarEstadisticasMemoria();
    }

    private async void CargarEstadisticasMemoria()
    {
        int userId = Preferences.Default.Get("UserId", 0);
        if (userId == 0)
        {
            //await DisplayAlert("Error", "Usuario no autenticado", "OK");
            return;
        }

        try
        {
            var response = await _httpClient.GetAsync($"Minigames/results/{userId}");

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var resultados = JsonSerializer.Deserialize<List<MinigameResultDto>>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                var memoria = resultados.Where(r => r.MinigameID == 1).ToList();

                int jugadas = memoria.Count;
                int ganadas = memoria.Count(r => r.Score == 1);
                int totalSegundos = memoria.Sum(r => r.DurationSeconds);
                int promedio = jugadas > 0 ? totalSegundos / jugadas : 0;

                TimeSpan total = TimeSpan.FromSeconds(totalSegundos);
                TimeSpan avg = TimeSpan.FromSeconds(promedio);

                LblVecesJugadas.Text = $"✅ Veces jugadas: {jugadas}";
                LblVecesGanadas.Text = $"🏆 Veces ganadas: {ganadas}";
                LblTiempoTotal.Text = $"⏱ Tiempo total: {total.Hours}h {total.Minutes}m {total.Seconds}s";
                LblPromedio.Text = $"⏳ Tiempo promedio: {avg.Minutes}m {avg.Seconds}s";
            }
            else
            {
                //await DisplayAlert("Error", "No se pudieron obtener los datos", "OK");
            }
        }
        catch (Exception ex)
        {
            //await DisplayAlert("Error", $"Problema de conexión: {ex.Message}", "OK");
        }
    }

    private async void OnVolverHomeClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new HomePage());
    }

    private class MinigameResultDto
    {
        public int MinigameID { get; set; }
        public int Score { get; set; }
        public int DurationSeconds { get; set; }
    }
}
