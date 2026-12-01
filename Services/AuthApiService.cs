using System.Net.Http.Json;
using System.Text.Json;
using MoneyTrackApp.Dtos;

namespace MoneyTrackApp.Services;

public class AuthApiService
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public AuthApiService(HttpClient http) => _http = http;

    /// <summary>
    /// Registra/sincroniza el usuario en el backend tras Google Sign-In.
    /// Debe responder 200 para considerar el login completo.
    /// </summary>
    public async Task<UsuarioResponseDto> LoginWithGoogleAsync(GoogleAuthDto dto, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync("api/auth/google", dto, ct);
        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException(
                $"La API rechazó el login ({(int)response.StatusCode}): {detail}");
        }

        var raw = await response.Content.ReadAsStringAsync(ct);
        var usuario = JsonSerializer.Deserialize<UsuarioResponseDto>(raw, JsonOptions)
            ?? throw new InvalidOperationException("La API no devolvió un usuario válido.");

        // El backend puede mandar camelCase o snake_case.
        if (string.IsNullOrWhiteSpace(usuario.FirebaseUid))
            usuario.FirebaseUid = LeerPropiedadFlexible(raw, "firebaseUid", "firebase_uid");

        if (string.IsNullOrWhiteSpace(usuario.FotoUrl))
            usuario.FotoUrl = LeerPropiedadFlexible(raw, "fotoUrl", "foto_url", "FotoUrl");

        if (string.IsNullOrWhiteSpace(usuario.FirebaseUid))
            throw new InvalidOperationException("La API no devolvió un firebaseUid válido.");

        return usuario;
    }

    private static string? LeerPropiedadFlexible(string json, params string[] nombres)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                var keyNorm = prop.Name.Replace("_", "", StringComparison.Ordinal);
                foreach (var nombre in nombres)
                {
                    var nombreNorm = nombre.Replace("_", "", StringComparison.Ordinal);
                    if (string.Equals(prop.Name, nombre, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(keyNorm, nombreNorm, StringComparison.OrdinalIgnoreCase))
                    {
                        return prop.Value.ValueKind == JsonValueKind.String
                            ? prop.Value.GetString()
                            : prop.Value.ToString();
                    }
                }
            }
        }
        catch
        {
            // ignore parse errors
        }

        return null;
    }
}
