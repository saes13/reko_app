using REKO.Services;

namespace REKO;

public partial class IntroQuiz : ContentPage
{
    private bool _yaAnimado = false;

    public IntroQuiz()
	{
		InitializeComponent();
	}

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_yaAnimado) return;
        _yaAnimado = true;

        try
        {
            await LogoImage.FadeTo(1, 1000, Easing.CubicIn);
            //await LblNombre.FadeTo(1, 800, Easing.CubicInOut);
            await LblSaludo.FadeTo(1, 800, Easing.CubicInOut);
            await LblEslogan.FadeTo(1, 2500, Easing.CubicInOut);

            await Task.Delay(1500);

            await LblEslogan.FadeTo(0, 500, Easing.CubicOut);
            LblEslogan.Text = "Pero primero, respondé estas preguntas así puedo conocerte mejor.";
            await LblEslogan.FadeTo(1, 500, Easing.CubicIn);

            await Task.Delay(700);

            Application.Current.MainPage = new QuizPage1();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error en animación: {ex.Message}");
        }
    }
}