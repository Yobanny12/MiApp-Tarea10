using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace MiApp;   // <- cambia por el namespace de tu proyecto

public class ApiException : Exception
{
    public ApiException(string mensaje) : base(mensaje) { }
}

public class SesionExpiradaException : ApiException
{
    public SesionExpiradaException() : base("Tu sesión expiró. Inicia sesión de nuevo.") { }
}

public class Perfil
{
    public string Nombre { get; set; } = "";
    public string Usuario { get; set; } = "";
    public string Email { get; set; } = "";
    public string Imagen { get; set; } = "";
}

public static class AuthService
{
    const string BaseUrl = "https://dummyjson.com/auth";
    const string TokenKey = "access_token";
    const string UsuarioKey = "usuario";

    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };

    // Tarea 10, req. 1: verificar conexión antes de cada solicitud
    static void VerificarConexion()
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            throw new ApiException("No hay conexión a internet. Verifica tu red e intenta de nuevo.");
    }

    public static async Task LoginAsync(string usuario, string password)
    {
        VerificarConexion();
        try
        {
            var resp = await Http.PostAsJsonAsync($"{BaseUrl}/login",
                new { username = usuario, password = password });

            if (resp.StatusCode == HttpStatusCode.BadRequest)
                throw new ApiException("Usuario o contraseña incorrectos.");
            if (resp.StatusCode != HttpStatusCode.OK)
                throw new ApiException($"El servidor respondió con error {(int)resp.StatusCode} ({resp.ReasonPhrase}).");

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            var token = doc.RootElement.GetProperty("accessToken").GetString();
            if (string.IsNullOrEmpty(token))
                throw new ApiException("El servidor no devolvió un token.");

            // Token en SecureStorage, usuario en Preferences. La contraseña NUNCA se guarda.
            await SecureStorage.Default.SetAsync(TokenKey, token);
            Preferences.Default.Set(UsuarioKey, usuario);
        }
        catch (TaskCanceledException)
        {
            throw new ApiException("La solicitud tardó demasiado (tiempo de espera agotado).");
        }
        catch (HttpRequestException ex)
        {
            throw new ApiException($"Error de comunicación: {ex.Message}");
        }
    }

    public static async Task<Perfil> ObtenerPerfilAsync()
    {
        VerificarConexion();
        var token = await SecureStorage.Default.GetAsync(TokenKey);
        if (string.IsNullOrEmpty(token)) throw new SesionExpiradaException();

        try
        {
            var req = new HttpRequestMessage(HttpMethod.Get, $"{BaseUrl}/me");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var resp = await Http.SendAsync(req);

            if (resp.StatusCode == HttpStatusCode.Unauthorized || resp.StatusCode == HttpStatusCode.Forbidden)
                throw new SesionExpiradaException();
            if (resp.StatusCode != HttpStatusCode.OK)
                throw new ApiException($"El servidor respondió con error {(int)resp.StatusCode} ({resp.ReasonPhrase}).");

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            var r = doc.RootElement;
            string Get(string n) => r.TryGetProperty(n, out var p) ? p.GetString() ?? "" : "";

            return new Perfil
            {
                Nombre = $"{Get("firstName")} {Get("lastName")}".Trim(),
                Usuario = Get("username"),
                Email = Get("email"),
                Imagen = Get("image")
            };
        }
        catch (TaskCanceledException)
        {
            throw new ApiException("La solicitud tardó demasiado (tiempo de espera agotado).");
        }
        catch (HttpRequestException ex)
        {
            throw new ApiException($"Error de comunicación: {ex.Message}");
        }
    }

    public static bool TieneToken()
    {
        try { return !string.IsNullOrEmpty(SecureStorage.Default.GetAsync(TokenKey).GetAwaiter().GetResult()); }
        catch { return false; }
    }

    public static void CerrarSesion()
    {
        SecureStorage.Default.Remove(TokenKey);
        Preferences.Default.Remove(UsuarioKey);
    }
}
