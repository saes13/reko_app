using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using REKO.Services;

namespace REKO
{
    public partial class MemoriaPage : ContentPage
    {
        private const int _rows = 4;
        private const int _cols = 4;
        private readonly Random _rng = new();
        private List<Card> _cards = new();
        private List<Button> _buttons = new();
        private Button _firstBtn = null;
        private Button _secondBtn = null;
        private bool _lockInput = false;

        private int _totalPairs = 8;
        private int _foundPairs = 0;
        private int _attempts = 0;

        private bool _isRunning = false;
        private DateTime _startTime;
        private TimeSpan _elapsedPaused = TimeSpan.Zero;

        private readonly FirebaseDatabaseService _firebaseService;
        private string _userId;

        private const string BestTimeKey = "BestMemoryTimeSeconds";
        private bool _loggedEntry;

        private class Card
        {
            public string Symbol { get; set; } = "";
            public bool IsRevealed { get; set; }
            public bool IsMatched { get; set; }
        }

        public MemoriaPage(FirebaseDatabaseService firebaseService)
        {
            InitializeComponent();
            _firebaseService = firebaseService;
            _userId = Preferences.Get("user_id", string.Empty);

            InitializeGameUI();
            StartGame();
        }

        public MemoriaPage() : this(new FirebaseDatabaseService())
        {
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (!_loggedEntry)
            {
                _loggedEntry = true;
                await LogGameStartAsync();
            }
        }

        private async Task LogGameStartAsync()
        {
            try
            {
                if (string.IsNullOrEmpty(_userId))
                {
                    Console.WriteLine("UserId no disponible, no se puede guardar registro");
                    return;
                }

                bool success = await _firebaseService.GuardarInicioMinijuego(
                    _userId,
                    "memoria_juego",
                    "Juego de Memoria"
                );

                if (success)
                {
                    Console.WriteLine("✅ Registro de juego guardado en Firebase");
                }
                else
                {
                    Console.WriteLine("❌ Error al guardar registro en Firebase");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Excepción al guardar registro: {ex.Message}");
            }
        }

        private async Task LogGameCompletionAsync()
        {
            try
            {
                if (string.IsNullOrEmpty(_userId))
                    return;

                var elapsed = GetElapsed();
                var resultados = new
                {
                    UsuarioId = _userId,
                    MinijuegoId = "memoria_juego",
                    MinijuegoNombre = "Juego de Memoria",
                    FechaInicio = _startTime.ToString("yyyy-MM-dd HH:mm:ss"),
                    FechaFin = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    TiempoTotalSegundos = (int)elapsed.TotalSeconds,
                    Intentos = _attempts,
                    ParesEncontrados = _foundPairs,
                    TotalPares = _totalPairs,
                    Completado = true,
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                };

                await _firebaseService.GuardarResultadoMinijuego(_userId, resultados);
                Console.WriteLine("✅ Resultados del juego guardados en Firebase");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error guardando resultados: {ex.Message}");
            }
        }

        private void InitializeGameUI()
        {
            LblTotalPares.Text = _totalPairs.ToString();

            if (Preferences.ContainsKey(BestTimeKey))
            {
                var bestSec = Preferences.Get(BestTimeKey, int.MaxValue);
            }
            else
            {

            }

            UpdateUI();
        }

        private async void StartGame()
        {
            _foundPairs = 0;
            _attempts = 0;
            _elapsedPaused = TimeSpan.Zero;
            _startTime = DateTime.UtcNow;
            _isRunning = true;

            GenerarCartas(_rows, _cols);

            Device.StartTimer(TimeSpan.FromSeconds(1), () =>
            {
                if (!_isRunning) return true;
                UpdateTimeUI();
                return true;
            });

            UpdateUI();
        }

        private void GenerarCartas(int rows, int cols)
        {
            var pool = new List<string> { "🍎", "🍌", "🍇", "🍉", "🍓", "🍒", "🍑", "🍍", "🥝", "🍐" };
            var neededPairs = (rows * cols) / 2;
            var selected = pool.Take(neededPairs).ToList();
            var deckSymbols = selected.Concat(selected).OrderBy(_ => _rng.Next()).ToList();

            _cards = deckSymbols.Select(s => new Card { Symbol = s }).ToList();

            GridCartas.Children.Clear();
            GridCartas.RowDefinitions.Clear();
            GridCartas.ColumnDefinitions.Clear();
            _buttons.Clear();
            _firstBtn = _secondBtn = null;
            _lockInput = false;

            for (int r = 0; r < rows; r++)
                GridCartas.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int c = 0; c < cols; c++)
                GridCartas.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            double cardSize = Math.Min(GridCartas.WidthRequest / cols - 10, GridCartas.HeightRequest / rows - 10);
            if (double.IsNaN(cardSize) || cardSize <= 0) cardSize = 72;

            var colBack = (Color)Application.Current.Resources["ColSecundary"];
            var colFlipped = (Color)Application.Current.Resources["ColPrimary"];
            var colText = (Color)Application.Current.Resources["ColPrimaryDark"];

            for (int i = 0; i < rows * cols; i++)
            {
                var btn = new Button
                {
                    Text = "", // Inicialmente vacío (carta volteada)
                    WidthRequest = cardSize,
                    HeightRequest = cardSize,
                    CornerRadius = 12,
                    BackgroundColor = colBack, // Color por defecto (ColSecundary)
                    TextColor = colText,
                    FontAttributes = FontAttributes.Bold,
                    FontSize = 28
                };

                btn.CommandParameter = i;
                btn.Clicked += OnCardClicked;

                int r = i / cols;
                int c = i % cols;
                Grid.SetRow(btn, r);
                Grid.SetColumn(btn, c);
                GridCartas.Children.Add(btn);
                _buttons.Add(btn);
            }

            SetTotalPairs(neededPairs);
            // No llamar a PintarTodas() aquí para que empiecen volteadas
        }

        private async void OnCardClicked(object sender, EventArgs e)
        {
            if (_lockInput) return;

            var btn = (Button)sender;
            int idx = (int)btn.CommandParameter;
            var card = _cards[idx];

            if (card.IsMatched || card.IsRevealed) return;

            // Revelar la carta y cambiar color
            card.IsRevealed = true;
            Pintar(btn, card);

            if (_firstBtn == null)
            {
                _firstBtn = btn;
                return;
            }

            _secondBtn = btn;
            _lockInput = true;
            RecordAttempt();

            var idx1 = (int)_firstBtn.CommandParameter;
            var idx2 = (int)_secondBtn.CommandParameter;
            var c1 = _cards[idx1];
            var c2 = _cards[idx2];

            if (c1.Symbol == c2.Symbol)
            {
                // Cartas emparejadas - mantener el color de volteado
                c1.IsMatched = c2.IsMatched = true;
                _firstBtn = _secondBtn = null;
                _lockInput = false;
                RecordMatch();
            }
            else
            {
                await Task.Delay(600);

                // Voltear de nuevo las cartas no emparejadas
                c1.IsRevealed = c2.IsRevealed = false;
                Pintar(_firstBtn, c1);
                Pintar(_secondBtn, c2);

                _firstBtn = _secondBtn = null;
                _lockInput = false;
            }
        }

        private void Pintar(Button btn, Card card)
        {
            if (card.IsRevealed || card.IsMatched)
            {
                // Carta revelada o emparejada - usar ColPrimary
                btn.Text = card.Symbol;
                btn.BackgroundColor = (Color)Application.Current.Resources["ColPrimary"];
            }
            else
            {
                // Carta volteada - usar ColSecundary
                btn.Text = "";
                btn.BackgroundColor = (Color)Application.Current.Resources["ColSecundary"];
            }

            btn.Opacity = card.IsMatched ? 0.65 : 1;
        }

        private void PintarTodas()
        {
            for (int i = 0; i < _buttons.Count; i++)
            {
                Pintar(_buttons[i], _cards[i]);
            }
        }

        private void UpdateTimeUI()
        {
            var elapsed = GetElapsed();
            LblTiempo.Text = $"{elapsed.Minutes:D2}:{elapsed.Seconds:D2}";
        }

        private TimeSpan GetElapsed()
        {
            if (!_isRunning)
                return _elapsedPaused;

            return DateTime.UtcNow - _startTime + _elapsedPaused;
        }

        private void UpdateUI()
        {
            LblParesEncontradas.Text = _foundPairs.ToString();
            LblIntentos.Text = _attempts.ToString();
            LblTotalPares.Text = _totalPairs.ToString();

            double progress = _totalPairs == 0 ? 0 : (double)_foundPairs / _totalPairs;

            if (_foundPairs >= _totalPairs && _totalPairs > 0)
            {
                LblEstado.Text = "¡Completado!";
                StopAndEvaluateBestTime();

                // Mostrar resultados después de un pequeño delay
                Device.StartTimer(TimeSpan.FromMilliseconds(500), () =>
                {
                    MostrarResultados();
                    return false;
                });

                _ = LogGameCompletionAsync();
            }
            else
            {
                LblEstado.Text = "Encuentra las parejas";
            }

            UpdateTimeUI();
        }

        private void StopAndEvaluateBestTime()
        {
            if (_isRunning)
            {
                _isRunning = false;
                _elapsedPaused = GetElapsed();
            }

            int elapsedSec = (int)Math.Round(_elapsedPaused.TotalSeconds);
            int currentBest = Preferences.Get(BestTimeKey, int.MaxValue);

            if (elapsedSec > 0 && elapsedSec < currentBest)
            {
                Preferences.Set(BestTimeKey, elapsedSec);
            }
        }

        private static string FormatSeconds(int seconds)
        {
            int m = seconds / 60;
            int s = seconds % 60;
            return $"{m:D2}:{s:D2}";
        }

        public void RecordAttempt()
        {
            _attempts++;
            UpdateUI();
        }

        public void RecordMatch()
        {
            _foundPairs++;
            UpdateUI();
        }

        public void SetTotalPairs(int totalPairs)
        {
            _totalPairs = Math.Max(0, totalPairs);
            LblTotalPares.Text = _totalPairs.ToString();
            UpdateUI();
        }

        private async void OnReiniciarJuego(object sender, EventArgs e)
        {
            if (OverlayResultados.IsVisible)
            {
                OcultarResultados();
            }

            await ReiniciarJuego();
        }

        private void OnPausarReanudar(object sender, EventArgs e)
        {
            if (_isRunning)
            {
                _elapsedPaused = GetElapsed();
                _isRunning = false;
                BtnPausarReanudar.Text = "Reanudar";
                LblEstado.Text = "Pausado";
            }
            else
            {
                _startTime = DateTime.UtcNow;
                _isRunning = true;
                BtnPausarReanudar.Text = "Pausar";
                LblEstado.Text = "Encuentra las parejas";
            }
            UpdateTimeUI();
        }

        private void MostrarResultados()
        {
            var elapsed = GetElapsed();
            LblResultadoTiempo.Text = $"{elapsed.Minutes:D2}:{elapsed.Seconds:D2}";
            LblResultadoParejas.Text = $"{_foundPairs}/{_totalPairs}";
            LblResultadoIntentos.Text = _attempts.ToString();

            OverlayResultados.IsVisible = true;
        }

        private void OcultarResultados()
        {
            OverlayResultados.IsVisible = false;
        }

        private async void OnVolverAJugar(object sender, EventArgs e)
        {
            OcultarResultados();
            await ReiniciarJuego();
        }

        private async void OnJugarOtroMinijuego(object sender, EventArgs e)
        {
            OcultarResultados();
            await Navigation.PushAsync(new MinijuegosPage());
        }

        private async void OnVolverAInicio(object sender, EventArgs e)
        {
            OcultarResultados();
            await Navigation.PushAsync(new HomePage());
        }

        private async Task ReiniciarJuego()
        {
            _isRunning = false;
            _elapsedPaused = TimeSpan.Zero;
            LblEstado.Text = "Nuevo juego: ¡a por todas!";

            await LogGameStartAsync();

            GridCartas.Children.Clear();
            StartGame();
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

        private async Task OnFabPlusTapped(object sender, TappedEventArgs e)
        {
            await Navigation.PushAsync(new SuperFocusPage());
        }

        private async Task IrAMiPerfil(object sender, TappedEventArgs e)
        {
            await Navigation.PushAsync(new PerfilPage());
        }
    }
}