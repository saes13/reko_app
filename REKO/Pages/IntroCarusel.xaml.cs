using Microsoft.Maui;
using System.Collections.ObjectModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace REKO;

public partial class IntroCarusel : ContentPage
{
    public ObservableCollection<CarouselItem> Items { get; set; }
    private int _currentPosition = 0;

    public IntroCarusel()
    {
        InitializeComponent();
        InitializeCarousel();
        UpdateNavigationButtons();
    }

    private void InitializeCarousel()
    {
        Items = new ObservableCollection<CarouselItem>
        {
            new CarouselItem
            {
                Title = "Enfocate",
                SubTitle = "sin distracciones",
                Description = "Establecé tiempos de enfoque y bloqueó las apps que te interrumpen. Tu atención es tu mejor recurso.",
                TextColor = Colors.White,
                BackgroundColor = Color.FromArgb("#8e2f87"),
                Image = "reko012.png",
                IsLastItem = false
            },
            new CarouselItem
            {
                Title = "Pausa para",
                SubTitle = "recargar energías",
                Description = "Hacé pausas con descansos guiados: respiración, estiramientos o mindfulness. Tu cuerpo y tu mente lo agradecen.",
                TextColor = Colors.White,
                BackgroundColor = Color.FromArgb("#199399"),
                Image = "reko013.png",
                IsLastItem = false
            },
            new CarouselItem
            {
                Title = "Entrená tu",
                SubTitle = "mente jugando",
                Description = "Desafiate con minijuegos de memoria, puzzles y cultura general. Aprender también puede ser parte de tu descanso.",
                TextColor = Color.FromArgb("#8e2f87"),
                BackgroundColor = Color.FromArgb("#ebb700"),
                Image = "reko004.png",
                IsLastItem = true  // Este es el último slide
            }
        };

        BindingContext = this;
        MainCarousel.IndicatorView = CarouselIndicator;
    }

    private void OnNextClicked(object sender, EventArgs e)
    {
        if (_currentPosition < Items.Count - 1)
        {
            _currentPosition++;
            MainCarousel.Position = _currentPosition;
            UpdateNavigationButtons();
        }
    }

    private void OnPrevClicked(object sender, EventArgs e)
    {
        if (_currentPosition > 0)
        {
            _currentPosition--;
            MainCarousel.Position = _currentPosition;
            UpdateNavigationButtons();
        }
    }

    private void UpdateNavigationButtons()
    {
        PrevButton.IsVisible = _currentPosition > 0;
        NextButton.IsVisible = _currentPosition < Items.Count - 1;
    }

    private async void OnComenzarClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new IntroQuiz());
    }

    private void MainCarousel_CurrentItemChanged(object sender, CurrentItemChangedEventArgs e)
    {
        _currentPosition = MainCarousel.Position;
        UpdateNavigationButtons();
    }
}

public class CarouselItem : INotifyPropertyChanged
{
    public string Title { get; set; }
    public string SubTitle { get; set; }
    public string Description { get; set; }
    public Color TextColor { get; set; }
    public Color BackgroundColor { get; set; }
    public string Image { get; set; }

    private bool _isLastItem;
    public bool IsLastItem
    {
        get => _isLastItem;
        set
        {
            if (_isLastItem != value)
            {
                _isLastItem = value;
                OnPropertyChanged();
            }
        }
    }

    public event PropertyChangedEventHandler PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}