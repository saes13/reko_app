namespace REKO;

public partial class QuizPage7 : ContentPage
{
	public QuizPage7()
	{
		InitializeComponent();
	}

    private async void OnFinalizarClicked(object sender, EventArgs e)
    {
        Preferences.Default.Set("QuizCompleted", true);

        if (!Preferences.Default.Get("TutorialDone", false))
            await Navigation.PushAsync(new OnboardingPage());
        else
            await Navigation.PushAsync(new HomePage());
    }

    private void OnOptionSelected(object sender, EventArgs e)
    {

    }
}