namespace REKO;

public partial class QuizPage5 : ContentPage
{
	public QuizPage5()
	{
		InitializeComponent();
	}

    private void OnNextClicked(object sender, EventArgs e)
    {
        Navigation.PushAsync(new QuizPage6());
    }

    private void OnOptionSelected(object sender, EventArgs e)
    {

    }
}