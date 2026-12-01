using System.Net.Http.Json;
using System.Text.Json;
using MoneyTrackApp.Dtos;

namespace MoneyTrackApp.Services;

public class DashboardApiService
{
    private readonly HttpClient _http;
    private readonly SessionService _session;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public DashboardApiService(HttpClient http, SessionService session)
    {
        _http = http;
        _session = session;
    }

    public async Task<DashboardResumenDto?> GetResumenAsync(CancellationToken ct = default)
    {
        return await _http.GetFromJsonAsync<DashboardResumenDto>(
            _session.UsuarioPath("Dashboard/resumen"), JsonOptions, ct);
    }
}
