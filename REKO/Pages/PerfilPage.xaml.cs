using System.Net.Http;
using System.Text.Json;

namespace REKO;

public partial class PerfilPage : ContentPage
{
    private readonly HttpClient _http = new()
    {
        BaseAddress = new Uri("https://rekoapi.pacientix.com/api/")
    };

    public PerfilPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        CargarPerfilLocal();
        _ = CargarResumenAsync();
        _ = CargarPreferenciasAsync();
    }

    private void CargarPerfilLocal()
    {
        int userId = Preferences.Default.Get("UserId", 0);
        string nombre = Preferences.Default.Get("UserName", "Usuario");
        string email = Preferences.Default.Get("UserEmail", "—");

        LblNombre.Text = nombre;
        LblEmail.Text = email;
        LblUserId.Text = $"ID: {(userId == 0 ? "—" : userId)}";

        int xp = Preferences.Default.Get("XP_Total", 0);
        LblXP.Text = xp.ToString();
    }

    private async Task CargarResumenAsync()
    {
        int userId = Preferences.Default.Get("UserId", 0);
        if (userId == 0) return;

        try
        {
            var resp = await _http.GetAsync($"FocusStats/{userId}");
            if (!resp.IsSuccessStatusCode) return;

            var json = await resp.Content.ReadAsStringAsync();
            var stats = JsonSerializer.Deserialize<List<FocusStatDto>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new();

            var desde = DateTime.Today.AddDays(-6);
            var semana = stats.Where(s => s.FocusDate.Date >= desde).ToList();

            int totalMin = semana.Sum(s => s.FocusMinutes);
            int totalBreaks = semana.Sum(s => s.BreaksTaken);
            int totalMini = semana.Sum(s => s.MiniGamesPlayed);
            int diasConSesion = semana.Select(s => s.FocusDate.Date).Distinct().Count();

            LblTiempoSemanal.Text = $"{totalMin / 60}h {totalMin % 60}m";
            LblDescansos.Text = totalBreaks.ToString();
            LblMiniGames.Text = totalMini.ToString();

            int racha = CalcularRacha(stats);
            LblRacha.Text = $"{racha} días";
        }
        catch
        {
            
        }
    }

    private int CalcularRacha(List<FocusStatDto> stats)
    {
        var dias = stats.Select(s => s.FocusDate.Date).Distinct().OrderByDescending(d => d).ToList();
        int racha = 0;
        var hoy = DateTime.Today;

        foreach (var d in dias)
        {
            if (d == hoy.AddDays(-racha)) racha++;
            else break;
        }
        return racha;
    }

    private Task CargarPreferenciasAsync()
    {
        string start = Preferences.Default.Get("StartHour", "");
        string end = Preferences.Default.Get("EndHour", "");
        string days = Preferences.Default.Get("SelectedDays", "");
        LblHorarioActual.Text = string.IsNullOrWhiteSpace(days)
            ? "Sin días configurados"
            : $"{days.Replace(",", " - ")}: {FormatearHora(start)} - {FormatearHora(end)}";

        string apps = Preferences.Default.Get("RedesBloqueadas", "");
        LblAppsBloqueadas.Text = string.IsNullOrWhiteSpace(apps) ? "Ninguna" : apps.Replace(",", ", ");

        return Task.CompletedTask;
    }

    private static string FormatearHora(string? time)
    {
        if (TimeSpan.TryParse(time, out var t)) return t.ToString(@"hh\:mm");
        return "—";
    }

    private async void OnEditarPerfilClicked(object sender, EventArgs e)
    {
        //await DisplayAlert("Editar", "Editando perfil del usuario.", "OK");
    }

    private async void OnCerrarSesionClicked(object sender, EventArgs e)
    {
        Preferences.Default.Remove("WelcomeShown_v1");
        bool ok = await DisplayAlert("Cerrar sesión", "¿Seguro que deseas salir?", "Sí", "No");
        if (!ok) return;

        Preferences.Default.Remove("UserId");
        Preferences.Default.Remove("UserName");
        Preferences.Default.Remove("UserEmail");
        Preferences.Default.Remove("XP_Total");
        Preferences.Default.Remove("StartHour");
        Preferences.Default.Remove("EndHour");
        Preferences.Default.Remove("SelectedDays");
        Preferences.Default.Remove("RedesBloqueadas");

        Application.Current.MainPage = new NavigationPage(new LoginPage());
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

    private async void OnHomeIconTapped(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new HomePage());
    }

    private async void IrAMiPerfil(object sender, TappedEventArgs e)
    {
        await Navigation.PushAsync(new PerfilPage());
    }

    private async void OnVerTutorialClicked(object sender, EventArgs e)
    {
        Preferences.Default.Set("TutorialDone", false);
        await Navigation.PushAsync(new OnboardingPage());
    }

    private class FocusStatDto
    {
        public DateTime FocusDate { get; set; }
        public int FocusMinutes { get; set; }
        public int BreaksTaken { get; set; }
        public int MiniGamesPlayed { get; set; }
    }

    private void OnFabPlusTapped(object sender, TappedEventArgs e)
    {

    }
}
