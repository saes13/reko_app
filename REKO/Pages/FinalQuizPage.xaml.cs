using Microcharts;

namespace REKO;

public partial class FinalQuizPage : ContentPage
{
	public FinalQuizPage()
	{
		InitializeComponent();
		IrAlHomePage();
	}

	private async void IrAlHomePage()
	{
        await Task.Delay(3500);
        Preferences.Set("quiz_completed", true);
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            Application.Current.MainPage = new NavigationPage(new HomePage());
        });
    }
}