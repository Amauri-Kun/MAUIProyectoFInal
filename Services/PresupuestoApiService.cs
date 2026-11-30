using System.Net.Http.Json;
using System.Text.Json;
using MoneyTrackApp.Dtos;

namespace MoneyTrackApp.Services;

public class PresupuestoApiService
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public PresupuestoApiService(HttpClient http) => _http = http;

    public async Task<List<PresupuestoDto>> GetAllAsync(CancellationToken ct = default)
    {
        var result = await _http.GetFromJsonAsync<List<PresupuestoDto>>("api/Presupuestos", JsonOptions, ct);
        return result ?? new();
    }

    public async Task<List<PresupuestoVsGastoDto>> GetVsGastoAsync(int? mes = null, int? anio = null, CancellationToken ct = default)
    {
        var query = new List<string>();
        if (mes.HasValue) query.Add($"mes={mes}");
        if (anio.HasValue) query.Add($"anio={anio}");
        var url = "api/Presupuestos/vs-gasto" + (query.Count > 0 ? "?" + string.Join("&", query) : "");
        var result = await _http.GetFromJsonAsync<List<PresupuestoVsGastoDto>>(url, JsonOptions, ct);
        return result ?? new();
    }

    public async Task CreateAsync(PresupuestoDto dto, CancellationToken ct = default)
    {
        var body = new
        {
            dto.IdCategoria,
            dto.Limite,
            dto.Mes,
            dto.Anio
        };
        var response = await _http.PostAsJsonAsync("api/Presupuestos", body, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task UpdateAsync(int id, PresupuestoDto dto, CancellationToken ct = default)
    {
        var body = new
        {
            dto.IdCategoria,
            dto.Limite,
            dto.Mes,
            dto.Anio
        };
        var response = await _http.PutAsJsonAsync($"api/Presupuestos/{id}", body, ct);
        response.EnsureSuccessStatusCode();
    }
}
