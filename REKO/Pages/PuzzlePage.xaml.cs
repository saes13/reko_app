using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace REKO
{
    public partial class PuzzlePage : ContentPage
    {
        private int _rows = 3, _cols = 3;

        private List<int> _tiles = new();
        private Dictionary<int, Button> _btns = new();
        private int _movs = 0;

        private bool _running = false;
        private DateTime _start;
        private TimeSpan _paused = TimeSpan.Zero;

        private string BestKey => $"BestPuzzleTime_{_rows}x{_cols}";
        private const int Blank = 0;

        private bool _loggedEntry;


        public PuzzlePage()
        {
            InitializeComponent();
            CargarPreferencias();
        }

        protected async override void OnAppearing()
        {
            base.OnAppearing();

            if (!_loggedEntry)
            {
                _loggedEntry = true;
                await FocusStatsService.LogMiniGameEntryAsync();
            }

            if (GridPuzzle.Children.Count == 0)
                NuevaPartida();
        }

        private void CargarPreferencias()
        {
            //TxtJugador.Text = Preferences.Default.Get("PlayerName", string.Empty);
            var size = Preferences.Default.Get("PuzzleSize", "3x3");
            //PickerDificultad.SelectedIndex = size == "4x4" ? 1 : 0;

            if (Preferences.Default.ContainsKey(BestKey))
            {
                var sec = Preferences.Default.Get(BestKey, int.MaxValue);
                LblMejorTiempo.Text = sec == int.MaxValue ? "—" : FormatSeconds(sec);
            }
        }

        private void GuardarPreferencias()
        {
           // Preferences.Default.Set("PlayerName", TxtJugador.Text ?? "");
            Preferences.Default.Set("PuzzleSize", _rows == 4 ? "4x4" : "3x3");
        }

        private void OnAplicarConfig(object sender, EventArgs e)
        {
            //_rows = (PickerDificultad.SelectedIndex == 1) ? 4 : 3;
            _cols = _rows;
            GridPuzzle.WidthRequest = _rows == 4 ? 320 : 300;
            GridPuzzle.HeightRequest = _rows == 4 ? 320 : 300;

            if (Preferences.Default.ContainsKey(BestKey))
            {
                var sec = Preferences.Default.Get(BestKey, int.MaxValue);
                LblMejorTiempo.Text = sec == int.MaxValue ? "—" : FormatSeconds(sec);
            }
            else
            {
                LblMejorTiempo.Text = "—";
            }

            GuardarPreferencias();
            NuevaPartida();
        }

        private void NuevaPartida()
        {
            _running = false;
            _paused = TimeSpan.Zero;
            _movs = 0;
            LblMovimientos.Text = "0";
            LblTiempo.Text = "00:00";
            LblEstado.Text = _rows == 4 ? "Ordena del 1 al 15" : "Ordena del 1 al 8";

            GenerarTablero(_rows, _cols);
            EmpezarTiempo();
        }

        private void EmpezarTiempo()
        {
            _start = DateTime.UtcNow;
            _running = true;

            Device.StartTimer(TimeSpan.FromSeconds(1), () =>
            {
                if (!_running) return true;
                var elapsed = GetElapsed();
                LblTiempo.Text = $"{elapsed.Minutes:D2}:{elapsed.Seconds:D2}";
                return true;
            });
        }

        private TimeSpan GetElapsed()
        {
            if (!_running) return _paused;
            return DateTime.UtcNow - _start + _paused;
        }

        private void GenerarTablero(int rows, int cols)
        {
            var n = rows * cols;
            var list = Enumerable.Range(1, n - 1).ToList();
            list.Add(Blank);

            var rnd = new Random();
            do
            {
                list = list.OrderBy(_ => rnd.Next()).ToList();
            } while (!EsResoluble(list, rows, cols));

            _tiles = list;
            PintarGrid(rows, cols);
        }

        private void PintarGrid(int rows, int cols)
        {
            GridPuzzle.Children.Clear();
            GridPuzzle.RowDefinitions.Clear();
            GridPuzzle.ColumnDefinitions.Clear();
            _btns.Clear();

            for (int r = 0; r < rows; r++)
                GridPuzzle.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int c = 0; c < cols; c++)
                GridPuzzle.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            double cell = Math.Min(GridPuzzle.WidthRequest / cols - 6, GridPuzzle.HeightRequest / rows - 6);
            if (double.IsNaN(cell) || cell <= 0) cell = _rows == 4 ? 72 : 84;

            var colBack = (Color)Application.Current.Resources["ColSecundary"];
            var colText = (Color)Application.Current.Resources["ColPrimaryDark"];

            for (int i = 0; i < rows * cols; i++)
            {
                int r = i / cols;
                int c = i % cols;
                var val = _tiles[i];

                var btn = new Button
                {
                    Text = val == Blank ? "" : val.ToString(),
                    WidthRequest = cell,
                    HeightRequest = cell,
                    CornerRadius = 12,
                    BackgroundColor = colBack,
                    TextColor = colText,
                    FontAttributes = FontAttributes.Bold,
                    FontSize = 18
                };
                btn.CommandParameter = i;
                btn.Clicked += OnTileClicked;

                Grid.SetRow(btn, r);
                Grid.SetColumn(btn, c);
                GridPuzzle.Children.Add(btn);
                _btns[i] = btn;
            }
        }

        private void OnTileClicked(object sender, EventArgs e)
        {
            if (!_running) return;

            var btn = (Button)sender;
            int idx = (int)btn.CommandParameter;

            int blankIdx = _tiles.FindIndex(x => x == Blank);
            if (!EsAdyacente(idx, blankIdx)) return;

            (_tiles[idx], _tiles[blankIdx]) = (_tiles[blankIdx], _tiles[idx]);
            _btns[idx].Text = _tiles[idx] == Blank ? "" : _tiles[idx].ToString();
            _btns[blankIdx].Text = _tiles[blankIdx] == Blank ? "" : _tiles[blankIdx].ToString();

            _movs++;
            LblMovimientos.Text = _movs.ToString();

            if (EstaResuelto())
                FinalizarYEvaluarMejorTiempo();
        }

        private bool EsAdyacente(int a, int b)
        {
            int ar = a / _cols, ac = a % _cols;
            int br = b / _cols, bc = b % _cols;
            return (ar == br && Math.Abs(ac - bc) == 1) || (ac == bc && Math.Abs(ar - br) == 1);
        }

        private bool EstaResuelto()
        {
            for (int i = 0; i < _tiles.Count - 1; i++)
                if (_tiles[i] != i + 1) return false;
            return _tiles[^1] == Blank;
        }

        private static bool EsResoluble(List<int> perm, int rows, int cols)
        {
            int inv = 0;
            var flat = perm.Where(x => x != Blank).ToList();
            for (int i = 0; i < flat.Count; i++)
                for (int j = i + 1; j < flat.Count; j++)
                    if (flat[i] > flat[j]) inv++;

            if (cols % 2 == 1)
            {
                return inv % 2 == 0;
            }
            else
            {
                int blankIdx = perm.IndexOf(Blank);
                int blankRowFromBottom = rows - (blankIdx / cols);
                if (blankRowFromBottom % 2 == 0)
                    return inv % 2 == 1;
                else
                    return inv % 2 == 0;
            }
        }

        private void FinalizarYEvaluarMejorTiempo()
        {
            _running = false;
            _paused = GetElapsed();
            LblEstado.Text = "¡Completado!";

            int sec = (int)Math.Round(_paused.TotalSeconds);
            int best = Preferences.Default.Get(BestKey, int.MaxValue);
            if (sec > 0 && sec < best)
            {
                Preferences.Default.Set(BestKey, sec);
                LblMejorTiempo.Text = FormatSeconds(sec);
            }
        }

        private static string FormatSeconds(int seconds)
        {
            int m = seconds / 60;
            int s = seconds % 60;
            return $"{m:D2}:{s:D2}";
        }

        private void OnReiniciarJuego(object sender, EventArgs e)
        {
            NuevaPartida();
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

        private void OnFabPlusTapped(object sender, TappedEventArgs e)
        {

        }

        private void IrAMiPerfil(object sender, TappedEventArgs e)
        {

        }

        private async void IrAEstadisticasDeJuegos(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new EstadisticasMemoriaPage());
        }
    }
}
