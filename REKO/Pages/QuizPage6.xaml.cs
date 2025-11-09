namespace REKO;

public partial class QuizPage6 : ContentPage
{
	public QuizPage6()
	{
		InitializeComponent();
	}

    private async void OnNextClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new QuizPage7());
    }

    private void OnOptionSelected(object sender, EventArgs e)
    {

    }
}