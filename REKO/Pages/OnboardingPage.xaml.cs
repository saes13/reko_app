using System.Collections.ObjectModel;

namespace REKO;

public partial class OnboardingPage : ContentPage
{
    public ObservableCollection<OnboardSlide> Slides { get; } = new();

    private bool _initialPositionFixed = false;

    public OnboardingPage()
    {
        InitializeComponent();
        BindingContext = this;

        if (Slides.Count == 0)
        {
            Slides.Add(new OnboardSlide
            {
                Image = "tutorial_reko_1.png",
                Title = "Enfoque sin distracciones",
                Description = "Configura sesiones de enfoque y mantén las redes sociales bajo control."
            });
            Slides.Add(new OnboardSlide
            {
                Image = "tutorial_reko_2.png",
                Title = "Minijuegos para tu mente",
                Description = "Juegos cortos para activar tu cerebro mientras progresas."
            });
            Slides.Add(new OnboardSlide
            {
                Image = "tutorial_reko_3.png",
                Title = "Mide tu progreso",
                Description = "Consulta tu racha, minutos de concentración y descansos saludables."
            });
            Slides.Add(new OnboardSlide
            {
                Image = "tutorial_reko_4.png",
                Title = "Aprende y descansa mejor",
                Description = "Consejos de productividad y hábitos saludables."
            });
        }

        UpdateNextButton();

        this.SizeChanged += (_, __) =>
        {
            if (_initialPositionFixed) return;
            _initialPositionFixed = true;
            CvSlides.Position = 0;
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        
        await Task.Yield();
        CvSlides.Position = 0;
    }

    private void CvSlides_PositionChanged(object sender, PositionChangedEventArgs e)
    {
        UpdateNextButton();
    }

    private void UpdateNextButton()
    {
        BtnNext.Text = (CvSlides.Position >= Slides.Count - 1) ? "Comenzar" : "Siguiente";
    }

    private async void BtnNext_Clicked(object sender, EventArgs e)
    {
        var lastIndex = Slides.Count - 1;
        var next = Math.Min(CvSlides.Position + 1, lastIndex);

        if (next != CvSlides.Position)
        {
            CvSlides.ScrollTo(next, position: ScrollToPosition.Center, animate: true);
            return;
        }

        await FinishAndGoHomeAsync();
    }

    private async Task FinishAndGoHomeAsync()
    {
        Preferences.Default.Set("TutorialDone", true);
        Navigation.InsertPageBefore(new HomePage(), this);
        await Navigation.PopAsync();
    }
}

public class OnboardSlide
{
    public string Image { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
}
