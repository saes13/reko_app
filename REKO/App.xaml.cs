using REKO.Classes;
using REKO.Pages;
using REKO.Services;

namespace REKO
{
    public partial class App : Application
    {
        public static IServiceProvider Services { get; private set; }

        public App()
        {
            InitializeComponent();
        }

        public App(IServiceProvider services) : this()
        {
            Services = services;
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await CheckSessionAndNavigate();
                await FocusAutoScheduler.EvaluateNowAsync();
            });
        }

        private async Task CheckSessionAndNavigate()
        {
            SessionService.DebugSessionState();

            var isLoggedIn = SessionService.IsLoggedIn();

            var quizCompleted = Preferences.Get("quiz_completed", false);

            Page destinationPage;

            if (isLoggedIn)
            {
                if (!quizCompleted)
                {
                    destinationPage = new IntroCarusel();
                }
                else
                {
                    destinationPage = new HomePage();
                }
            }
            else
            {
                destinationPage = new IntroPage();
            }

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                MainPage = new NavigationPage(destinationPage);
            });

            FocusAutoScheduler.Start();
            await FocusAutoScheduler.EvaluateNowAsync();

            Console.WriteLine($"NAVEGACIÓN FINAL → {destinationPage.GetType().Name}");
        }

        protected override void OnResume()
        {
            base.OnResume();
            FocusAutoScheduler.Start();
        }

        protected override void OnSleep()
        {
            FocusAutoScheduler.Stop();
            base.OnSleep();
        }
    }
}