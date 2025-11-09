namespace REKO;

public partial class QuizPage4 : ContentPage
{
	public QuizPage4()
	{
		InitializeComponent();
	}

    private async void OnNextClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new QuizPage5());
    }

    private void OnOptionSelected(object sender, EventArgs e)
    {
        
    }
}