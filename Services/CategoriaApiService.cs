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

    public async Task<CategoriaDto?> CreateAsync(CategoriaWriteDto dto, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync("api/Categorias", dto, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CategoriaDto>(JsonOptions, ct);
    }

    public async Task<CategoriaDto?> UpdateAsync(int id, CategoriaWriteDto dto, CancellationToken ct = default)
    {
        var response = await _http.PutAsJsonAsync($"api/Categorias/{id}", dto, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CategoriaDto>(JsonOptions, ct);
    }
}
