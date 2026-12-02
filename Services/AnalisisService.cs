using MoneyTrackApp.Dtos;
using MoneyTrackApp.Helpers;
using MoneyTrackApp.Models;
using MoneyTrackApp.Repositories;

namespace MoneyTrackApp.Services;

public class AnalisisResultado
{
    public decimal TotalIngresos { get; set; }
    public decimal TotalGastos { get; set; }
    public decimal TotalAhorros { get; set; }
    public decimal Balance => TotalIngresos - TotalGastos - TotalAhorros;
    public double TasaAhorro => TotalIngresos <= 0 ? 0 : (double)(TotalAhorros / TotalIngresos) * 100;
    public double TasaAhorroMesAnterior { get; set; }
    public double DeltaTasaVsMesAnterior => TasaAhorro - TasaAhorroMesAnterior;
    public decimal PromedioDiario { get; set; }
    public decimal MetaDiaria { get; set; }
    public string CategoriaMayorNombre { get; set; } = "—";
    public decimal CategoriaMayorMonto { get; set; }
    public double CategoriaMayorPorcentaje { get; set; }
    public Dictionary<string, decimal> GastosPorCategoria { get; set; } = new();
    public List<KeyValuePair<string, decimal>> TopCategorias { get; set; } = new();
    public List<(string Etiqueta, decimal Ingresos, decimal Gastos, decimal Ahorros)> FlujoMensual { get; set; } = new();
    public List<AlertaPresupuestoItem> AlertasPresupuesto { get; set; } = new();
    public List<string> TiposPolimorficos { get; set; } = new();
    public int MovimientosProcesados { get; set; }
    public string PeriodoEtiqueta { get; set; } = string.Empty;
}

public class AnalisisService
{
    private readonly MovimientoApiService _movimientosApi;
    private readonly PresupuestoApiService _presupuestoApi;

    private static readonly string[] Paleta =
    [
        "#046C4E", "#10B981", "#0F172A", "#3B82F6", "#F59E0B", "#EF4444", "#64748B", "#8B5CF6"
    ];

    public AnalisisService(MovimientoApiService movimientosApi, PresupuestoApiService presupuestoApi)
    {
        _movimientosApi = movimientosApi;
        _presupuestoApi = presupuestoApi;
    }

    public static string ColorParaIndice(int index) => Paleta[index % Paleta.Length];

    public async Task<AnalisisResultado> EjecutarAsync(
        PeriodoAnalisis periodo,
        IProgress<int>? progreso,
        CancellationToken cancellationToken)
    {
        var dtos = await _movimientosApi.GetConCategoriaAsync(ct: cancellationToken);
        var ahora = DateTime.Now;
        var (desde, hasta, etiqueta) = ResolverRango(periodo, ahora);

        var dominio = MovimientoFactory.DesdeLista(dtos);
        var filtrados = dominio
            .Where(m => m.Fecha.Date >= desde.Date && m.Fecha.Date <= hasta.Date)
            .ToList();

        var repoMovimientos = new Repositorio<MovimientoBase>();
        repoMovimientos.AgregarRango(filtrados);

        var categoriasUnicas = filtrados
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

        var tipos = filtrados.Select(m => m.ObtenerTipo()).Distinct().ToList();

        var presupuestosMes = await _presupuestoApi.GetVsGastoAsync(ahora.Month, ahora.Year, cancellationToken);
        var diasMes = DateTime.DaysInMonth(ahora.Year, ahora.Month);
        var diasTranscurridos = Math.Max(1, (hasta.Date - desde.Date).Days + 1);
        if (periodo == PeriodoAnalisis.EsteMes)
            diasTranscurridos = Math.Max(1, ahora.Day);

        var metaDiaria = diasMes <= 0
            ? 0
            : presupuestosMes.Sum(p => p.Limite) / diasMes;

        var mesAnterior = ahora.AddMonths(-1);
        var tasaMesAnterior = CalcularTasaPeriodo(
            dominio,
            new DateTime(mesAnterior.Year, mesAnterior.Month, 1),
            new DateTime(mesAnterior.Year, mesAnterior.Month, DateTime.DaysInMonth(mesAnterior.Year, mesAnterior.Month)));

        var flujo = ConstruirFlujoMensual(dominio, ahora, 4);

        return await Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            var totalesPorCategoria = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            decimal totalIngresos = 0;
            decimal totalGastos = 0;
            decimal totalAhorros = 0;
            var syncRoot = new object();
            var procesados = 0;
            var total = Math.Max(filtrados.Count, 1);

            var grupos = Particionar(filtrados, Math.Max(1, Environment.ProcessorCount));

            Parallel.ForEach(grupos, new ParallelOptions
            {
                CancellationToken = cancellationToken,
                MaxDegreeOfParallelism = Environment.ProcessorCount
            }, grupo =>
            {
                foreach (var mov in grupo)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Thread.Sleep(8);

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
                        else if (mov.ObtenerTipo() == "Ahorro")
                            totalAhorros += mov.Monto;

                        procesados++;
                        progreso?.Report(Math.Clamp((int)(procesados * 100.0 / total), 0, 100));
                    }
                }
            });

            cancellationToken.ThrowIfCancellationRequested();

            var top = totalesPorCategoria
                .OrderByDescending(kv => kv.Value)
                .Take(5)
                .ToList();

            var mayor = top.FirstOrDefault();
            var alertas = presupuestosMes
                .Where(p => p.Limite > 0 && (double)(p.Gastado / p.Limite) >= 0.8)
                .Select(p => new AlertaPresupuestoItem
                {
                    NombreCategoria = p.NombreCategoria,
                    Gastado = p.Gastado,
                    Limite = p.Limite,
                    PorcentajeUsado = (double)(p.Gastado / p.Limite)
                })
                .OrderByDescending(a => a.PorcentajeUsado)
                .ToList();

            _ = gastosFiltrados.Count;
            _ = categoriasActivas.Count;

            return new AnalisisResultado
            {
                TotalIngresos = totalIngresos,
                TotalGastos = totalGastos,
                TotalAhorros = totalAhorros,
                TasaAhorroMesAnterior = tasaMesAnterior,
                PromedioDiario = totalGastos / diasTranscurridos,
                MetaDiaria = metaDiaria,
                CategoriaMayorNombre = string.IsNullOrWhiteSpace(mayor.Key) ? "—" : mayor.Key,
                CategoriaMayorMonto = mayor.Value,
                CategoriaMayorPorcentaje = totalGastos <= 0 ? 0 : (double)(mayor.Value / totalGastos),
                GastosPorCategoria = totalesPorCategoria,
                TopCategorias = top,
                FlujoMensual = flujo,
                AlertasPresupuesto = alertas,
                TiposPolimorficos = tipos,
                MovimientosProcesados = procesados,
                PeriodoEtiqueta = etiqueta
            };
        }, cancellationToken);
    }

    private static (DateTime Desde, DateTime Hasta, string Etiqueta) ResolverRango(PeriodoAnalisis periodo, DateTime ahora)
        => periodo switch
        {
            PeriodoAnalisis.TresMeses => (
                ahora.Date.AddMonths(-2).AddDays(1 - ahora.Day),
                ahora,
                "Últimos 3 meses"),
            PeriodoAnalisis.Anio => (
                new DateTime(ahora.Year, 1, 1),
                ahora,
                $"Año {ahora.Year}"),
            _ => (
                new DateTime(ahora.Year, ahora.Month, 1),
                ahora,
                ahora.ToString("MMMM yyyy"))
        };

    private static double CalcularTasaPeriodo(IEnumerable<MovimientoBase> movimientos, DateTime desde, DateTime hasta)
    {
        decimal ingresos = 0;
        decimal ahorros = 0;
        foreach (var m in movimientos.Where(x => x.Fecha.Date >= desde.Date && x.Fecha.Date <= hasta.Date))
        {
            if (m.ObtenerTipo() == "Ingreso") ingresos += m.Monto;
            else if (m.ObtenerTipo() == "Ahorro") ahorros += m.Monto;
        }

        if (ingresos <= 0) return 0;
        return (double)(ahorros / ingresos) * 100;
    }

    private static List<(string Etiqueta, decimal Ingresos, decimal Gastos, decimal Ahorros)> ConstruirFlujoMensual(
        IEnumerable<MovimientoBase> movimientos,
        DateTime ahora,
        int meses)
    {
        var lista = new List<(string, decimal, decimal, decimal)>();
        for (var i = meses - 1; i >= 0; i--)
        {
            var fecha = ahora.AddMonths(-i);
            var inicio = new DateTime(fecha.Year, fecha.Month, 1);
            var fin = new DateTime(fecha.Year, fecha.Month, DateTime.DaysInMonth(fecha.Year, fecha.Month));
            decimal ingresos = 0;
            decimal gastos = 0;
            decimal ahorros = 0;
            foreach (var m in movimientos.Where(x => x.Fecha.Date >= inicio && x.Fecha.Date <= fin))
            {
                if (m.ObtenerTipo() == "Ingreso") ingresos += m.Monto;
                else if (m.ObtenerTipo() == "Gasto") gastos += m.Monto;
                else if (m.ObtenerTipo() == "Ahorro") ahorros += m.Monto;
            }

            lista.Add((inicio.ToString("MMM"), ingresos, gastos, ahorros));
        }

        return lista;
    }

    private static List<List<T>> Particionar<T>(IReadOnlyList<T> items, int partes)
    {
        var result = Enumerable.Range(0, partes).Select(_ => new List<T>()).ToList();
        for (var i = 0; i < items.Count; i++)
            result[i % partes].Add(items[i]);
        return result;
    }
}
