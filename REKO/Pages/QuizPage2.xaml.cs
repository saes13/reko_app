namespace REKO;

public partial class QuizPage2 : ContentPage
{
    public QuizPage2()
    {
        InitializeComponent();
    }

    private async void OnNextClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new QuizPage3());

    }
}