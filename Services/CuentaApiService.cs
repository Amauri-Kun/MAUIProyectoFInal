using System.Net.Http.Json;
using System.Text.Json;
using MoneyTrackApp.Dtos;

namespace MoneyTrackApp.Services;

public class CuentaApiService
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public CuentaApiService(HttpClient http) => _http = http;

    public async Task<List<CuentaDto>> GetAllAsync(CancellationToken ct = default)
    {
        var result = await _http.GetFromJsonAsync<List<CuentaDto>>("api/Cuentas", JsonOptions, ct);
        return result ?? new();
    }
}
