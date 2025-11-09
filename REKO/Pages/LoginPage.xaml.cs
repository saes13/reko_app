using System.Text;
using Firebase.Auth;
using Microsoft.Maui.Authentication;
using Microsoft.Maui.Controls;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;

namespace REKO;

public partial class LoginPage : ContentPage
{
    //REKO SAES
    //private const string ApiKey = "AIzaSyA17d62eXzPwDnMtuCWbUNdw-9YvRcImIE";
    //REKO SANTI
    private const string ApiKey = "AIzaSyDN-FPEOz6kzTotEjylVSEo-r2tjuJal7w";
    private FirebaseAuthProvider _authProvider;

    const string GoogleClientId = "851892678254-vbv1i663tk2lh9fkr9dm953uso3r9vqr.apps.googleusercontent.com";
    static readonly Uri GoogleCallbackUri = new($"com.googleusercontent.apps.{GoogleClientId}:/oauth2redirect");

    public LoginPage()
    {
        InitializeComponent();

        _authProvider = new FirebaseAuthProvider(new FirebaseConfig(ApiKey));
        VerificarSesionActiva();
    }

    private void VerificarSesionActiva()
    {
        var firebaseToken = Preferences.Get("firebase_token", string.Empty);
        if (!string.IsNullOrEmpty(firebaseToken))
        {
            _ = Navigation.PushAsync(new HomePage());
        }
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        string email = EntryLoginUsername.Text;
        string password = EntryLoginPassword.Text;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            //await DisplayAlert("Error", "Debes completar todos los campos", "OK");
            return;
        }

        try
        {
            var auth = await _authProvider.SignInWithEmailAndPasswordAsync(email, password);

            await ManejarLoginExitoso(auth);
        }
        catch (FirebaseAuthException ex)
        {
            string errorMessage = ex.Reason.ToString() switch
            {
                "UnknownEmailAddress" => "El correo electrónico no está registrado",
                "WrongPassword" => "Contraseña incorrecta",
                "InvalidEmail" => "Formato de correo electrónico inválido",
                "UserDisabled" => "Esta cuenta ha sido deshabilitada",
                "TooManyAttempts" => "Demasiados intentos fallidos. Intenta más tarde",
                _ => $"Error de autenticación: {ex.Message}"
            };

            //await DisplayAlert("Error", errorMessage, "OK");
        }
        catch (Exception ex)
        {
            //await DisplayAlert("Error", $"Error inesperado: {ex.Message}", "OK");
        }
    }

    private async Task ManejarLoginExitoso(FirebaseAuthLink auth)
    {
        try
        {
            string displayName = auth.User.DisplayName?.Trim() ?? "";
            string email = auth.User.Email?.Trim() ?? "";
            string localId = auth.User.LocalId ?? "";
            string photoUrl = auth.User.PhotoUrl ?? "";

            string nombreFinal = !string.IsNullOrEmpty(displayName) ? displayName :
                                 !string.IsNullOrEmpty(email) ? email.Split('@')[0] :
                                 "Usuario REKO";

            Preferences.Set("DisplayName", displayName);
            Preferences.Set("user_name", nombreFinal);
            Preferences.Set("user_email", email);
            Preferences.Set("user_id", localId);
            Preferences.Set("is_logged_in", true);
            Preferences.Set("photo_url", photoUrl);

            Preferences.Set("firebase_token", auth.FirebaseToken);
            await SecureStorage.SetAsync("firebase_token_secure", auth.FirebaseToken);

            Console.WriteLine($"BIENVENIDO: {nombreFinal} ({email})");

            await NavegarAPaginaDestino();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error en login: {ex.Message}");
            await Application.Current.MainPage.DisplayAlert("Error", "No se pudo iniciar sesión", "OK");
        }
    }

    private async Task NavegarAPaginaDestino()
    {
        bool quizRespondido = Preferences.Get("quiz_completed", false);

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (!quizRespondido)
            {
                Application.Current.MainPage = new NavigationPage(new IntroCarusel());
            }
            else
            {
                Application.Current.MainPage = new NavigationPage(new HomePage());
            }
        });
    }

    private async void OnGoogleSignInClicked(object sender, EventArgs e)
    {
        try
        {
            var codeVerifier = GenerateCodeVerifier();
            var codeChallenge = ToCodeChallenge(codeVerifier);

            var scope = Uri.EscapeDataString("openid email profile");
            var redirect = Uri.EscapeDataString(GoogleCallbackUri.ToString());
            var authUrl = new Uri(
                "https://accounts.google.com/o/oauth2/v2/auth" +
                $"?client_id={Uri.EscapeDataString(GoogleClientId)}" +
                $"&redirect_uri={redirect}" +
                "&response_type=code" +
                $"&scope={scope}" +
                "&access_type=offline" +
                "&prompt=consent" +
                $"&code_challenge={codeChallenge}" +
                "&code_challenge_method=S256");

            var result = await WebAuthenticator.Default.AuthenticateAsync(
                new WebAuthenticatorOptions
                {
                    Url = authUrl,
                    CallbackUrl = GoogleCallbackUri,
                    PrefersEphemeralWebBrowserSession = false
                });

            if (!result.Properties.TryGetValue("code", out var authCode))
                throw new Exception("No se recibió el código de autorización.");

            using var http = new HttpClient();
            var tokenResp = await http.PostAsync(
                "https://oauth2.googleapis.com/token",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = GoogleClientId,
                    ["grant_type"] = "authorization_code",
                    ["code"] = authCode,
                    ["redirect_uri"] = GoogleCallbackUri.ToString(),
                    ["code_verifier"] = codeVerifier
                }));
            tokenResp.EnsureSuccessStatusCode();

            var tokens = await tokenResp.Content.ReadFromJsonAsync<TokenResponse>();
            if (tokens == null || string.IsNullOrEmpty(tokens.access_token))
                throw new Exception("No se pudieron obtener los tokens de Google.");

            var auth = await _authProvider.SignInWithOAuthAsync(FirebaseAuthType.Google, tokens.id_token);

            await ManejarLoginExitoso(auth);

        }
        catch (TaskCanceledException)
        {
            
        }
        catch (FirebaseAuthException ex)
        {
            //await DisplayAlert("Error Google Sign-In", $"Error de Firebase: {ex.Message}", "OK");
        }
        catch (Exception ex)
        {
            //await DisplayAlert("Google Sign-In", ex.Message, "OK");
        }
    }

    public static void CerrarSesion()
    {
        Preferences.Remove("firebase_token");
        Preferences.Remove("user_email");
        Preferences.Remove("user_id");
        Preferences.Remove("is_logged_in");
        Preferences.Remove("user_name");
        SecureStorage.Remove("firebase_token_secure");
    }

    public static bool EstaAutenticado()
    {
        var token = Preferences.Get("firebase_token", string.Empty);
        return !string.IsNullOrEmpty(token);
    }

    public static (string email, string userId) GetUsuarioActual()
    {
        var email = Preferences.Get("user_email", string.Empty);
        var userId = Preferences.Get("user_id", string.Empty);
        return (email, userId);
    }

    private async void OnVolverBienvenido(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new MainPage());
    }

    private async void OnRegistrarseClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new RegistroPage());
    }

    static string GenerateCodeVerifier()
    {
        var bytes = new byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Base64UrlNoPad(bytes);
    }

    static string ToCodeChallenge(string codeVerifier)
    {
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.ASCII.GetBytes(codeVerifier));
        return Base64UrlNoPad(bytes);
    }

    static string Base64UrlNoPad(byte[] buffer)
    {
        return Convert.ToBase64String(buffer)
            .Replace("+", "-").Replace("/", "_").Replace("=", "");
    }

    private record TokenResponse(
        string access_token,
        string token_type,
        int expires_in,
        string scope,
        string id_token,
        string refresh_token
    );

    private async void OnBackTapped(object sender, EventArgs e)
    {
        await Navigation.PopToRootAsync();
    }

    private class ApiUserResponse
    {
        public string Username { get; set; }
        public int UserId { get; set; }
    }
}