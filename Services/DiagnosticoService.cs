using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using MoneyTrackApp.Helpers;

namespace MoneyTrackApp.Services;

public class DiagnosticoService
{
    private readonly HttpClient _http;

    public DiagnosticoService(HttpClient http) => _http = http;

    public async Task<string> GenerarAsync(
        decimal ingresos,
        decimal gastos,
        decimal ahorros,
        double tasaAhorro,
        string? categoriaMayor,
        decimal montoCategoriaMayor,
        IReadOnlyList<string> alertas,
        CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(ApiConstants.OpenAiApiKey))
        {
            try
            {
                return await ConsultarOpenAiAsync(
                    ingresos, gastos, ahorros, tasaAhorro, categoriaMayor, montoCategoriaMayor, alertas, ct);
            }
            catch
            {
                // Continúa con diagnóstico local
            }
        }

        return GenerarLocal(ingresos, gastos, ahorros, tasaAhorro, categoriaMayor, montoCategoriaMayor, alertas);
    }

    private static string GenerarLocal(
        decimal ingresos,
        decimal gastos,
        decimal ahorros,
        double tasaAhorro,
        string? categoriaMayor,
        decimal montoCategoriaMayor,
        IReadOnlyList<string> alertas)
    {
        var balanceDisponible = ingresos - gastos - ahorros;
        var sb = new StringBuilder();

        if (ingresos <= 0)
        {
            sb.Append("Aún no hay ingresos registrados en el periodo. Registra tus entradas para medir la salud financiera con precisión. ");
        }
        else if (tasaAhorro >= 20)
        {
            sb.Append($"Tu salud financiera es sólida: apartaste el {tasaAhorro:0.0}% de tus ingresos (${ahorros:N2}) y te quedan ${balanceDisponible:N2} disponibles. ");
        }
        else if (tasaAhorro >= 5)
        {
            sb.Append($"Vas en buen camino: tasa de ahorro {tasaAhorro:0.0}% (${ahorros:N2} apartados). Te quedan ${balanceDisponible:N2} disponibles; aún puedes mejorar. ");
        }
        else if (tasaAhorro >= 0 && balanceDisponible >= 0)
        {
            sb.Append($"Estás cerca del equilibrio (tasa {tasaAhorro:0.0}%, disponible ${balanceDisponible:N2}). Prioriza apartar más o recortar gastos variables. ");
        }
        else
        {
            sb.Append($"Atención: el balance disponible cierra en ${balanceDisponible:N2} (ingresos menos gastos y ahorros). Revisa egresos no esenciales. ");
        }

        if (!string.IsNullOrWhiteSpace(categoriaMayor) && gastos > 0)
        {
            var pct = gastos <= 0 ? 0 : (double)(montoCategoriaMayor / gastos) * 100;
            sb.Append($"La categoría dominante es {categoriaMayor} (${montoCategoriaMayor:N2}, {pct:0.#}% del gasto). ");
        }

        if (alertas.Count > 0)
            sb.Append($"Hay {alertas.Count} alerta(s) de presupuesto por encima del 80%. Ajusta límites o reduce ese gasto esta semana.");
        else
            sb.Append("Ninguna categoría supera el 80% de su presupuesto: buen control de límites.");

        return sb.ToString().Trim();
    }

    private async Task<string> ConsultarOpenAiAsync(
        decimal ingresos,
        decimal gastos,
        decimal ahorros,
        double tasaAhorro,
        string? categoriaMayor,
        decimal montoCategoriaMayor,
        IReadOnlyList<string> alertas,
        CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ApiConstants.OpenAiApiKey);

        var balanceDisponible = ingresos - gastos - ahorros;
        var prompt =
            $"Eres un asesor financiero breve en español. " +
            $"Ingresos ${ingresos:N2}, gastos ${gastos:N2}, ahorros ${ahorros:N2}, " +
            $"balance disponible ${balanceDisponible:N2}, tasa de ahorro {tasaAhorro:0.0}%, " +
            $"categoría mayor {categoriaMayor ?? "N/A"} (${montoCategoriaMayor:N2}). " +
            $"Alertas: {(alertas.Count == 0 ? "ninguna" : string.Join("; ", alertas))}. " +
            "Devuelve 2-3 oraciones: salud general y una recomendación concreta. " +
            "Distingue tasa de ahorro (dinero apartado) de balance disponible.";

        request.Content = JsonContent.Create(new
        {
            model = "gpt-4o-mini",
            messages = new[]
            {
                new { role = "system", content = "Responde solo con el diagnóstico, sin markdown." },
                new { role = "user", content = prompt }
            },
            temperature = 0.4,
            max_tokens = 180
        });

        using var response = await _http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        return doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString()
            ?.Trim()
            ?? GenerarLocal(ingresos, gastos, ahorros, tasaAhorro, categoriaMayor, montoCategoriaMayor, alertas);
    }
}
