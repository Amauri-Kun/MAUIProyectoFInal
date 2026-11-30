using System.Net.Http.Json;
using System.Text.Json;
using MoneyTrackApp.Dtos;

namespace MoneyTrackApp.Services;

public class CategoriaApiService
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public CategoriaApiService(HttpClient http) => _http = http;

    public async Task<List<CategoriaDto>> GetAllAsync(CancellationToken ct = default)
    {
        var result = await _http.GetFromJsonAsync<List<CategoriaDto>>("api/Categorias", JsonOptions, ct);
        return result ?? new();
    }
}
