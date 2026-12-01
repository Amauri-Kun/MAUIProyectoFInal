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

    public async Task<List<MovimientoConCategoriaDto>> GetConCategoriaAsync(CancellationToken ct = default)
    {
        var result = await _http.GetFromJsonAsync<List<MovimientoConCategoriaDto>>(
            _session.UsuarioPath("Movimientos/con-categoria"), JsonOptions, ct);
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
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<MovimientoDto>(JsonOptions, ct);
    }

    public async Task<MovimientoDto?> UpdateAsync(int id, MovimientoWriteDto dto, CancellationToken ct = default)
    {
        dto.FirebaseUid = _session.FirebaseUid;
        var response = await _http.PutAsJsonAsync($"api/Movimientos/{id}", dto, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<MovimientoDto>(JsonOptions, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var response = await _http.DeleteAsync($"api/Movimientos/{id}", ct);
        response.EnsureSuccessStatusCode();
    }
}
