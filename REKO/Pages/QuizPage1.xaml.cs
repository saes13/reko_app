using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using System.Collections.ObjectModel;
using REKO.Classes;

namespace REKO
{
    public partial class QuizPage1 : ContentPage
    {
        public ObservableCollection<CarouselPageItem> Items { get; set; }
        private int _currentPosition = 0;

        public QuizPage1()
        {
            InitializeComponent();
            InitializeCarousel();
        }

        private void InitializeCarousel()
        {
            Items = new ObservableCollection<CarouselPageItem>
            {
                new CarouselPageItem
                {
                    Question = "¿Qué sentís que te está costando últimamente?",
                    Options = new ObservableCollection<QuizOption>
                    {
                        new QuizOption { Text = "Me cuesta mantenerme productivo durante el día" },
                        new QuizOption { Text = "No llego a completar mis objetivos diarios" },
                        new QuizOption { Text = "Quiero ser más eficiente y aprovechar mejor mi tiempo" },
                        new QuizOption { Text = "No tomo descansos nunca" },
                        new QuizOption { Text = "Me distraigo fácilmente con las redes sociales" },
                        new QuizOption { Text = "Otro" }
                    }
                },
                new CarouselPageItem
                {
                    Question = "¿En qué momento del día te cuesta más concentrarte?",
                    Options = new ObservableCollection<QuizOption>
                    {
                        new QuizOption { Text = "A la mañana, ni bien empiezo" },
                        new QuizOption { Text = "Después del almuerzo" },
                        new QuizOption { Text = "A la tarde antes de terminar" },
                        new QuizOption { Text = "A la noche cuando sigo con tareas" },
                        new QuizOption { Text = "Otro" }
                    }
                },
                new CarouselPageItem
                {
                    Question = "¿Con qué frecuencia usas redes sociales durante tu jornada de trabajo o estudio?",
                    Options = new ObservableCollection<QuizOption>
                    {
                        new QuizOption { Text = "Una vez por hora" },
                        new QuizOption { Text = "Varias veces por hora" },
                        new QuizOption { Text = "Un par de veces al día" },
                        new QuizOption { Text = "Casi no las uso" }
                    }
                },
                new CarouselPageItem
                {
                    Question = "¿Cuál es tu situación actual?",
                    Options = new ObservableCollection<QuizOption>
                    {
                        new QuizOption { Text = "Trabajo full-time" },
                        new QuizOption { Text = "Trabajo part-time" },
                        new QuizOption { Text = "Estudio" },
                        new QuizOption { Text = "Estudio y trabajo" },
                        new QuizOption { Text = "Ninguna de las anteriores" }
                    }
                },
                new CarouselPageItem
                {
                    Question = "¿Qué esperas lograr usando Reko?",
                    Options = new ObservableCollection<QuizOption>
                    {
                        new QuizOption { Text = "Tener más foco en el estudio o trabajo" },
                        new QuizOption { Text = "Organizar mejor mis descansos" },
                        new QuizOption { Text = "Usar menos el celular por impulso" },
                        new QuizOption { Text = "Tener una rutina más saludable" },
                        new QuizOption { Text = "Otro" }
                    }
                },
                new CarouselPageItem
                {
                    Question = "¿Cómo conociste Reko?",
                    Options = new ObservableCollection<QuizOption>
                    {
                        new QuizOption { Text = "Instagram" },
                        new QuizOption { Text = "Tik Tok" },
                        new QuizOption { Text = "WhatsApp" },
                        new QuizOption { Text = "Recomendación de un amigo" },
                        new QuizOption { Text = "Otro" }
                    }
                }
            };

            BindingContext = this;
            MainCarousel.IndicatorView = CarouselIndicator;
        }

        private void OnOptionTapped(object sender, EventArgs e)
        {
            var frame = (Frame)sender;
            var selectedOption = (QuizOption)frame.BindingContext;
            var currentPage = Items[_currentPosition];

            // Deseleccionar todas las opciones
            foreach (var option in currentPage.Options)
            {
                option.IsSelected = false;
                option.BackgroundColor = Colors.White;
                option.TextColor = Colors.Black;
                option.BorderColor = Colors.LightGray;
            }

            // Seleccionar la opción tocada
            selectedOption.IsSelected = true;
            selectedOption.BackgroundColor = Color.FromArgb("#8e2f87");
            selectedOption.TextColor = Colors.White;
            selectedOption.BorderColor = Color.FromArgb("#8e2f87");

            // Actualizar estado del botón Continuar
            currentPage.CanContinue = true;
            currentPage.ContinueButtonColor = Color.FromArgb("#8e2f87");
        }

        private async void OnContinueClicked(object sender, EventArgs e)
        {
            var currentPage = Items[_currentPosition];

            var selectedOption = currentPage.Options.FirstOrDefault(o => o.IsSelected);

            if (selectedOption != null)
            {
                if (_currentPosition < Items.Count - 1)
                {
                    _currentPosition++;
                    MainCarousel.Position = _currentPosition;

                    var nextPage = Items[_currentPosition];
                    nextPage.CanContinue = false;
                    nextPage.ContinueButtonColor = Colors.LightGray;

                    foreach (var option in nextPage.Options)
                    {
                        option.IsSelected = false;
                        option.BackgroundColor = Colors.White;
                        option.TextColor = Colors.Black;
                        option.BorderColor = Colors.LightGray;
                    }
                }
                else
                {
                    Application.Current.MainPage = new FinalQuizPage();
                }
            }
            else
            {

            }
        }
    }
}