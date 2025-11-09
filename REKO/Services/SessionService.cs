using Microsoft.Maui.Storage;

namespace REKO.Services
{
    public static class SessionService
    {
        public static bool IsLoggedIn()
        {
            try
            {
                var secureToken = SecureStorage.GetAsync("firebase_token_secure").Result;
                if (!string.IsNullOrEmpty(secureToken))
                {
                    Console.WriteLine("SESSION: Detectado token en SecureStorage → USUARIO AUTENTICADO");
                    return true;
                }

                var firebaseToken = Preferences.Get("firebase_token", string.Empty);
                var isLoggedIn = Preferences.Get("is_logged_in", false);

                Console.WriteLine($"=== SESSION SERVICE DEBUG ===");
                Console.WriteLine($"SecureStorage token: {!string.IsNullOrEmpty(secureToken)}");
                Console.WriteLine($"Preferences token: {!string.IsNullOrEmpty(firebaseToken)}");
                Console.WriteLine($"is_logged_in flag: {isLoggedIn}");
                Console.WriteLine($"FINAL DECISION: {!string.IsNullOrEmpty(firebaseToken) && isLoggedIn}");

                return !string.IsNullOrEmpty(firebaseToken) && isLoggedIn;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error checking login status: {ex.Message}");
                return false;
            }
        }

        public static async Task SignOutAsync()
        {
            try
            {
                Preferences.Remove("firebase_token");
                Preferences.Remove("user_email");
                Preferences.Remove("user_id");
                Preferences.Remove("is_logged_in");
                Preferences.Remove("user_name");
                
                Preferences.Remove("IsLoggedIn");
                Preferences.Remove("UserId");
                Preferences.Remove("Username");
                Preferences.Remove("Email");
                
                SecureStorage.Remove("firebase_token_secure");
                SecureStorage.Remove("auth_token");

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during sign out: {ex.Message}");
            }
        }

        public static void DebugSessionState()
        {
            Console.WriteLine("=== COMPLETE SESSION DEBUG ===");
            Console.WriteLine($"firebase_token: {!string.IsNullOrEmpty(Preferences.Get("firebase_token", ""))}");
            Console.WriteLine($"is_logged_in: {Preferences.Get("is_logged_in", false)}");
            Console.WriteLine($"user_email: {Preferences.Get("user_email", "")}");
            Console.WriteLine($"user_id: {Preferences.Get("user_id", "")}");
            Console.WriteLine($"user_name: {Preferences.Get("user_name", "")}");
            Console.WriteLine($"IsLoggedIn (old): {Preferences.Get("IsLoggedIn", false)}");
            Console.WriteLine($"UserId (old): {Preferences.Get("UserId", 0)}");
            Console.WriteLine($"SessionService.IsLoggedIn(): {IsLoggedIn()}");
            Console.WriteLine("=== END COMPLETE DEBUG ===");
        }
    }
}