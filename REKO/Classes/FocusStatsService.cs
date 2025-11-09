using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;

namespace REKO
{
    public static class FocusStatsService
    {
        private static readonly HttpClient _http = new()
        {
            BaseAddress = new Uri("https://rekoapi.pacientix.com/api/")
        };

        /// <summary>
        /// Registra una entrada a minijuego como "descanso saludable" en el API.
        /// Suma breaksTaken +1 y miniGamesPlayed +1 para la fecha de hoy.
        /// </summary>
        public static async Task LogMiniGameEntryAsync()
        {
            int userId = Preferences.Default.Get("UserId", 0);
            if (userId == 0) return; // no logueado, no registramos

            var payload = new
            {
                userId = userId,
                focusDate = DateTime.Today,
                focusMinutes = 0,
                breaksTaken = 1,
                miniGamesPlayed = 1,
                screenUnlocks = 0
            };

            try
            {
                await _http.PostAsJsonAsync("FocusStats", payload);
            }
            catch
            {
                // Silencioso: no interrumpir UX del juego si no hay red.
            }
        }
    }
}
