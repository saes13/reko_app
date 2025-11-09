using Firebase.Auth;
using Microsoft.Maui.Controls;
using System.Net.Http.Json;

namespace REKO;

public partial class RegistroPage : ContentPage
{
    //REKO SAES
    //private const string ApiKey = "AIzaSyA17d62eXzPwDnMtuCWbUNdw-9YvRcImIE";
    //REKO SANTI
    private const string ApiKey = "AIzaSyDN-FPEOz6kzTotEjylVSEo-r2tjuJal7w";
    private FirebaseAuthProvider _authProvider;

    public RegistroPage()
    {
        InitializeComponent();

        _authProvider = new FirebaseAuthProvider(new FirebaseConfig(ApiKey));
    }

    private async void OnCrearCuentaClicked(object sender, EventArgs e)
    {
        string username = EntryUsername.Text;
        string email = EntryEmail.Text;
        string password = EntryPassword.Text;

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            //await DisplayAlert("Error", "Todos los campos son obligatorios", "OK");
            return;
        }

        if (password.Length < 6)
        {
            //await DisplayAlert("Error", "La contraseña debe tener al menos 6 caracteres", "OK");
            return;
        }

        await RegistrarUsuario(email, password, username);
    }

    public async Task RegistrarUsuario(string email, string password, string username)
    {
        try
        {
            var auth = await _authProvider.CreateUserWithEmailAndPasswordAsync(email, password);

            var user = auth.User;

            //await DisplayAlert("Éxito", $"Usuario {username} creado con éxito", "OK");
            Console.WriteLine($"Usuario registrado: {user.Email}");
            Console.WriteLine($"Token: {auth.FirebaseToken}");

            await Navigation.PopAsync();
        }
        catch (FirebaseAuthException ex)
        {
            string errorMessage = ex.Reason.ToString() switch
            {
                "EmailExists" => "El correo electrónico ya está registrado",
                "WeakPassword" => "La contraseña es muy débil",
                "InvalidEmail" => "El formato del correo electrónico no es válido",
                "MissingPassword" => "La contraseña es requerida",
                _ => $"Error de autenticación: {ex.Message}"
            };

            //await DisplayAlert("Error", errorMessage, "OK");
        }
        catch (Exception ex)
        {
            //await DisplayAlert("Error", $"Error inesperado: {ex.Message}", "OK");
        }
    }

    private async void OnVolverBienvenido(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}