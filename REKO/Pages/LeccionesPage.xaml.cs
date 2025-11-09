namespace REKO;

public partial class LeccionesPage : ContentPage
{
    public LeccionesPage(string categoria)
    {
        InitializeComponent();
        LblCategoria.Text = categoria;

        var lecciones = new List<Leccion>
        {
            new Leccion { Titulo = $"{categoria} - Introducción", Descripcion="Aprende los fundamentos", Duracion="5 min" },
            new Leccion { Titulo = $"{categoria} - Estrategias", Descripcion="Mejora tus hábitos", Duracion="7 min" },
            new Leccion { Titulo = $"{categoria} - Avanzado", Descripcion="Optimiza tu concentración", Duracion="10 min" }
        };

        LeccionesCollection.ItemsSource = lecciones;
    }

    private async void OnLeccionTapped(object sender, EventArgs e)
    {
        if (sender is Frame frame && frame.BindingContext is Leccion leccion)
        {
            await Navigation.PushAsync(new DetalleLeccionPage(
                leccion.Titulo,
                leccion.Duracion,
                leccion.Descripcion,
                "lesson_placeholder.png"
            ));
        }
    }

    private void OnHomeIconTapped(object sender, TappedEventArgs e)
    {

    }

    private void IrAEstablecerEnfoque(object sender, TappedEventArgs e)
    {

    }

    private void OnFabPlusTapped(object sender, TappedEventArgs e)
    {

    }

    private void IrAMinijuegos(object sender, TappedEventArgs e)
    {

    }

    private void IrAMiPerfil(object sender, TappedEventArgs e)
    {

    }
}

public class Leccion
{
    public string Titulo { get; set; }
    public string Descripcion { get; set; }
    public string Duracion { get; set; }
}
