using System.Net.Http.Json;
using System.Text.Json;
using MoneyTrackApp.Dtos;

namespace MoneyTrackApp.Services;

public class DashboardApiService
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public DashboardApiService(HttpClient http) => _http = http;

    public async Task<DashboardResumenDto?> GetResumenAsync(CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<DashboardResumenDto>("api/Dashboard/resumen", JsonOptions, ct);
    }
}