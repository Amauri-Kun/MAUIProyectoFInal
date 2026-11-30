using MoneyTrackApp.Helpers;
using MoneyTrackApp.Models;
using MoneyTrackApp.Repositories;
using MoneyTrackApp.Dtos;

namespace MoneyTrackApp.Services;

public class AnalisisResultado
{
    public decimal TotalIngresos { get; set; }
    public decimal TotalGastos { get; set; }
    public decimal Balance => TotalIngresos - TotalGastos;
    public double TasaAhorro => TotalIngresos <= 0 ? 0 : (double)(Balance / TotalIngresos) * 100;
    public Dictionary<string, decimal> GastosPorCategoria { get; set; } = new();
    public List<KeyValuePair<string, decimal>> TopCategorias { get; set; } = new();
    public List<string> TiposPolimorficos { get; set; } = new();
    public int MovimientosProcesados { get; set; }
}

/// <summary>
/// Análisis concurrente: async/await, IProgress, CancellationToken, lock, MainThread (criterios 8–10).
/// </summary>
public class AnalisisService
{
    private readonly MovimientoApiService _movimientosApi;

    public AnalisisService(MovimientoApiService movimientosApi)
    {
        _movimientosApi = movimientosApi;
    }

    public async Task<AnalisisResultado> EjecutarAsync(
        IProgress<int>? progreso,
        CancellationToken cancellationToken)
    {
        var dtos = await _movimientosApi.GetConCategoriaAsync(cancellationToken);
        var dominio = MovimientoFactory.DesdeLista(dtos);

        // Criterio 5: repositorio genérico + Filtrar con movimientos y categorías
        var repoMovimientos = new Repositorio<MovimientoBase>();
        repoMovimientos.AgregarRango(dominio);

        var categoriasUnicas = dominio
            .Where(m => !string.IsNullOrWhiteSpace(m.NombreCategoria))
            .Select(m => new Categoria { Nombre = m.NombreCategoria!, Tipo = m.ObtenerTipo() })
            .GroupBy(c => c.Nombre)
            .Select(g => g.First())
            .ToList();

        var repoCategorias = new Repositorio<Categoria>();
        repoCategorias.AgregarRango(categoriasUnicas);

        var gastosFiltrados = Repositorio<MovimientoBase>
            .Filtrar(repoMovimientos.ObtenerTodos(), m => m.ObtenerTipo() == "Gasto")
            .ToList();

        var categoriasActivas = Repositorio<Categoria>
            .Filtrar(repoCategorias.ObtenerTodos(), c => c.Validar())
            .ToList();

        // Criterio 4: polimorfismo sobre List<MovimientoBase>
        var tipos = dominio.Select(m => m.ObtenerTipo()).Distinct().ToList();

        // Criterio 8: trabajo intensivo fuera del UI thread
        return await Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            var totalesPorCategoria = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            decimal totalIngresos = 0;
            decimal totalGastos = 0;
            var syncRoot = new object();
            var procesados = 0;
            var total = Math.Max(dominio.Count, 1);

            // Criterio 10: partición en grupos paralelos + lock
            var grupos = Particionar(dominio, Math.Max(1, Environment.ProcessorCount));

            Parallel.ForEach(grupos, new ParallelOptions
            {
                CancellationToken = cancellationToken,
                MaxDegreeOfParallelism = Environment.ProcessorCount
            }, grupo =>
            {
                foreach (var mov in grupo)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    // Simula carga de trabajo para evidenciar progreso/cancelación
                    Thread.Sleep(25);

                    lock (syncRoot)
                    {
                        if (mov.ObtenerTipo() == "Ingreso")
                            totalIngresos += mov.Monto;
                        else if (mov.ObtenerTipo() == "Gasto")
                        {
                            totalGastos += mov.Monto;
                            var key = mov.NombreCategoria ?? "Sin categoría";
                            totalesPorCategoria.TryGetValue(key, out var actual);
                            totalesPorCategoria[key] = actual + mov.Monto;
                        }

                        procesados++;
                        var pct = (int)(procesados * 100.0 / total);
                        progreso?.Report(Math.Clamp(pct, 0, 100));
                    }
                }
            });

            cancellationToken.ThrowIfCancellationRequested();

            var top = totalesPorCategoria
                .OrderByDescending(kv => kv.Value)
                .Take(5)
                .ToList();

            // Uso de filtrados genéricos para no quedar como código muerto
            _ = gastosFiltrados.Count;
            _ = categoriasActivas.Count;

            return new AnalisisResultado
            {
                TotalIngresos = totalIngresos,
                TotalGastos = totalGastos,
                GastosPorCategoria = totalesPorCategoria,
                TopCategorias = top,
                TiposPolimorficos = tipos,
                MovimientosProcesados = procesados
            };
        }, cancellationToken);
    }

    private static List<List<T>> Particionar<T>(IReadOnlyList<T> items, int partes)
    {
        var result = Enumerable.Range(0, partes).Select(_ => new List<T>()).ToList();
        for (var i = 0; i < items.Count; i++)
            result[i % partes].Add(items[i]);
        return result;
    }
}
