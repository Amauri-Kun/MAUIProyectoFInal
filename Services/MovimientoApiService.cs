using System.Net.Http.Json;
using System.Text.Json;
using MoneyTrackApp.Dtos;

namespace MoneyTrackApp.Services;

public class MovimientoApiService
{
    private readonly HttpClient _http;
    private readonly SessionService _session;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public MovimientoApiService(HttpClient http, SessionService session)
    {
        _http = http;
        _session = session;
    }

    public async Task<List<MovimientoDto>> GetAllAsync(CancellationToken ct = default)
    {
        var result = await _http.GetFromJsonAsync<List<MovimientoDto>>(
            _session.UsuarioPath("Movimientos"), JsonOptions, ct);
        return result ?? new();
    }

    public async Task<List<MovimientoConCategoriaDto>> GetConCategoriaAsync(
        string? nombre = null,
        CancellationToken ct = default)
    {
        var path = _session.UsuarioPath("Movimientos/con-categoria");
        if (!string.IsNullOrWhiteSpace(nombre))
            path += $"?nombre={Uri.EscapeDataString(nombre.Trim())}";

        var result = await _http.GetFromJsonAsync<List<MovimientoConCategoriaDto>>(
            path, JsonOptions, ct);
        return result ?? new();
    }

    public async Task<MovimientoDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<MovimientoDto>(
            _session.UsuarioPath($"Movimientos/{id}"), JsonOptions, ct);
    }

    public async Task<MovimientoDto?> CreateAsync(MovimientoWriteDto dto, CancellationToken ct = default)
    {
        dto.FirebaseUid = _session.FirebaseUid;
        var response = await _http.PostAsJsonAsync("api/Movimientos", dto, ct);
        await EnsureSuccessOrThrowAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<MovimientoDto>(JsonOptions, ct);
    }

    public async Task<MovimientoDto?> UpdateAsync(int id, MovimientoWriteDto dto, CancellationToken ct = default)
    {
        dto.FirebaseUid = _session.FirebaseUid;
        var response = await _http.PutAsJsonAsync($"api/Movimientos/{id}", dto, ct);
        await EnsureSuccessOrThrowAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<MovimientoDto>(JsonOptions, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var uid = Uri.EscapeDataString(_session.FirebaseUid);
        var response = await _http.DeleteAsync($"api/Movimientos/{id}?firebaseUid={uid}", ct);
        await EnsureSuccessOrThrowAsync(response, ct);
    }

    private static async Task EnsureSuccessOrThrowAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        var body = await response.Content.ReadAsStringAsync(ct);
        var message = TryReadApiMessage(body)
            ?? $"Error HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).";

        throw new HttpRequestException(message);
    }

    private static string? TryReadApiMessage(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("message", out var msg) &&
                msg.ValueKind == JsonValueKind.String)
            {
                var text = msg.GetString();
                if (!string.IsNullOrWhiteSpace(text))
                    return text;
            }
        }
        catch (JsonException)
        {
            // body no JSON
        }

        return body.Length <= 300 ? body : body[..300];
    }
}
