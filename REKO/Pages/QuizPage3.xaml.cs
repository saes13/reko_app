namespace REKO;

public partial class QuizPage3 : ContentPage
{
	public QuizPage3()
	{
		InitializeComponent();
	}

    private async void OnNextClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new QuizPage4());
    }

    private void OnOptionSelected(object sender, EventArgs e)
    {
        // Aquí puedes guardar la opción seleccionada
    }
}