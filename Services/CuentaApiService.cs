using System.Net.Http.Json;
using System.Text.Json;
using MoneyTrackApp.Dtos;

namespace MoneyTrackApp.Services;

public class CuentaApiService
{
    private readonly HttpClient _http;
    private readonly SessionService _session;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public CuentaApiService(HttpClient http, SessionService session)
    {
        _http = http;
        _session = session;
    }

    public async Task<List<CuentaDto>> GetAllAsync(CancellationToken ct = default)
    {
        var result = await _http.GetFromJsonAsync<List<CuentaDto>>(
            _session.UsuarioPath("Cuentas"), JsonOptions, ct);
        return result ?? new();
    }

    public async Task<CuentaDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<CuentaDto>(
            _session.UsuarioPath($"Cuentas/{id}"), JsonOptions, ct);
    }

    public async Task<CuentaDto?> CreateAsync(CuentaWriteDto dto, CancellationToken ct = default)
    {
        dto.FirebaseUid = _session.FirebaseUid;
        var response = await _http.PostAsJsonAsync("api/Cuentas", dto, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CuentaDto>(JsonOptions, ct);
    }

    public async Task<CuentaDto?> UpdateAsync(int id, CuentaWriteDto dto, CancellationToken ct = default)
    {
        dto.FirebaseUid = _session.FirebaseUid;
        var response = await _http.PutAsJsonAsync($"api/Cuentas/{id}", dto, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CuentaDto>(JsonOptions, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var response = await _http.DeleteAsync($"api/Cuentas/{id}", ct);
        response.EnsureSuccessStatusCode();
    }
}
