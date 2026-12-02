using MoneyTrackApp.Dtos;

namespace MoneyTrackApp.Services;

/// <summary>
/// Simulación multi-escenario a 5 años (60 meses) con Task.Run, WhenAll, lock, Interlocked, IProgress y CancellationToken.
/// </summary>
public class PrediccionService
{
    private const int Meses = 60;
    private const int IteracionesMonteCarlo = 20;
    private const double InflacionPesimista = 0.06;
    private const double InflacionRealista = 0.045;
    private const double InflacionOptimista = 0.045;
    private const double RendimientoOptimista = 0.08;
    private const double RecorteCategoriaMayor = 0.15;

    /// <summary>
    /// Pausa por mes simulado para que el IProgress avance de forma lineal hasta 100%
    /// y dé tiempo a cancelar, hacer scroll o cambiar de vista (~20–25 s en total).
    /// </summary>
    private const int DelayMsPorPaso = 20;

    // 20*60 + 60 + 60
    private const int TotalPasos = IteracionesMonteCarlo * Meses + Meses + Meses;

    public async Task<PrediccionResultado> SimularAsync(
        decimal ingresoBaseMensual,
        decimal gastoBaseMensual,
        decimal ahorroInicial,
        string categoriaMayor,
        decimal gastoCategoriaMayorMensual,
        IProgress<int>? progreso,
        CancellationToken ct)
    {
        return await Task.Run(async () =>
        {
            ct.ThrowIfCancellationRequested();

            var sync = new object();
            var proyecciones = new Dictionary<string, List<ProyeccionAnual>>(StringComparer.OrdinalIgnoreCase);
            var resultadosEscenario = new Dictionary<string, EscenarioPrediccionResultado>(StringComparer.OrdinalIgnoreCase);
            var pasosCompletados = 0;

            void ReportarPaso()
            {
                var pasos = Interlocked.Increment(ref pasosCompletados);
                var pct = (int)(pasos * 100.0 / TotalPasos);
                progreso?.Report(Math.Clamp(pct, 0, 100));
            }

            void Guardar(string clave, EscenarioPrediccionResultado escenario, List<ProyeccionAnual> anual)
            {
                lock (sync)
                {
                    proyecciones[clave] = anual;
                    resultadosEscenario[clave] = escenario;
                }
            }

            var gastoOptimistaBase = CalcularGastoBaseOptimista(
                gastoBaseMensual, gastoCategoriaMayorMensual);

            var tareaPesimista = SimularPesimistaAsync(
                ingresoBaseMensual, gastoBaseMensual, ahorroInicial,
                categoriaMayor, gastoCategoriaMayorMensual,
                ReportarPaso, Guardar, ct);

            var tareaRealista = SimularEscenarioSimpleAsync(
                "Realista",
                ingresoBaseMensual, gastoBaseMensual, ahorroInicial,
                InflacionRealista, rendimientoMensual: 0,
                categoriaMayor, gastoCategoriaMayorMensual,
                ReportarPaso, Guardar, ct);

            var tareaOptimista = SimularEscenarioSimpleAsync(
                "Optimista",
                ingresoBaseMensual, gastoOptimistaBase, ahorroInicial,
                InflacionOptimista, RendimientoOptimista / 12.0,
                categoriaMayor, gastoCategoriaMayorMensual * (1m - (decimal)RecorteCategoriaMayor),
                ReportarPaso, Guardar, ct);

            await Task.WhenAll(tareaPesimista, tareaRealista, tareaOptimista);

            ct.ThrowIfCancellationRequested();

            EscenarioPrediccionResultado Obtener(string key) =>
                resultadosEscenario.TryGetValue(key, out var e) ? e : new EscenarioPrediccionResultado { Nombre = key };

            var pesimista = Obtener("Pesimista");
            var realista = Obtener("Realista");
            var optimista = Obtener("Optimista");

            pesimista.ResumenCorto =
                $"Con inflación alta e imprevistos: ${pesimista.PatrimonioFinal:N0} en 5 años.";
            realista.ResumenCorto =
                $"Si sigues igual: ${realista.PatrimonioFinal:N0} en 5 años.";
            optimista.ResumenCorto =
                $"Recortando 15% en {categoriaMayor} + rendimiento 8%: ${optimista.PatrimonioFinal:N0}.";

            string? alertaQuiebre = null;
            var quiebre = new[] { pesimista, realista }
                .Where(e => e.MesQuiebre.HasValue)
                .OrderBy(e => e.MesQuiebre)
                .FirstOrDefault();
            if (quiebre is not null && quiebre.MesQuiebre is int mesQ)
            {
                var anio = (mesQ - 1) / 12 + 1;
                var mesEnAnio = ((mesQ - 1) % 12) + 1;
                alertaQuiebre =
                    $"En el escenario {quiebre.Nombre}, los gastos superarían a los ingresos en el mes {mesEnAnio} del año {anio} (mes {mesQ} de 60).";
            }

            var impacto =
                $"En 5 años gastarías ~${realista.GastoCategoriaMayor5Anios:N0} solo en {categoriaMayor}" +
                (string.IsNullOrWhiteSpace(categoriaMayor) || categoriaMayor == "—"
                    ? "."
                    : $"; optimizando (−15%) serían ~${optimista.GastoCategoriaMayor5Anios:N0}.");

            return new PrediccionResultado
            {
                Pesimista = pesimista,
                Realista = realista,
                Optimista = optimista,
                ResumenGeneral =
                    $"Si sigues igual tendrás ${realista.PatrimonioFinal:N0}; " +
                    $"si recortas 15% en {categoriaMayor} tendrás ${optimista.PatrimonioFinal:N0}; " +
                    $"en el peor caso ${pesimista.PatrimonioFinal:N0}.",
                ImpactoCategoriaTexto = impacto,
                AlertaQuiebre = alertaQuiebre
            };
        }, ct);
    }

    private static decimal CalcularGastoBaseOptimista(decimal gastoBase, decimal gastoCategoriaMayor)
    {
        var resto = Math.Max(0, gastoBase - gastoCategoriaMayor);
        var catRecortada = gastoCategoriaMayor * (1m - (decimal)RecorteCategoriaMayor);
        return resto + catRecortada;
    }

    private static async Task SimularPesimistaAsync(
        decimal ingresoBase,
        decimal gastoBase,
        decimal ahorroInicial,
        string categoriaMayor,
        decimal gastoCategoriaMayorMensual,
        Action reportarPaso,
        Action<string, EscenarioPrediccionResultado, List<ProyeccionAnual>> guardar,
        CancellationToken ct)
    {
        var acumuladoPatrimonioMensual = new double[Meses];
        var acumuladoIngresosAnuales = new decimal[5];
        var acumuladoGastosAnuales = new decimal[5];
        int? mesQuiebrePromedio = null;
        var quiebres = new List<int>();

        for (var iter = 0; iter < IteracionesMonteCarlo; iter++)
        {
            ct.ThrowIfCancellationRequested();
            var rng = new Random(unchecked(Environment.TickCount * 31 + iter * 997));
            var ahorro = (double)ahorroInicial;
            int? quiebreIter = null;

            for (var m = 1; m <= Meses; m++)
            {
                ct.ThrowIfCancellationRequested();

                var factor = Math.Pow(1 + InflacionPesimista / 12.0, m);
                var gastoMes = (double)gastoBase * factor;
                // Imprevisto: ~18% de probabilidad, hasta 8% del gasto base
                if (rng.NextDouble() < 0.18)
                    gastoMes += (double)gastoBase * rng.NextDouble() * 0.08;

                var flujo = (double)ingresoBase - gastoMes;
                ahorro += flujo;

                if (quiebreIter is null && gastoMes > (double)ingresoBase)
                    quiebreIter = m;

                acumuladoPatrimonioMensual[m - 1] += ahorro;
                var anioIdx = (m - 1) / 12;
                acumuladoIngresosAnuales[anioIdx] += ingresoBase;
                acumuladoGastosAnuales[anioIdx] += (decimal)gastoMes;

                // Delay en todas las iteraciones: el % acompaña el 100% sin saltos.
                await Task.Delay(DelayMsPorPaso, ct);
                reportarPaso();
            }

            if (quiebreIter.HasValue)
                quiebres.Add(quiebreIter.Value);
        }

        if (quiebres.Count > 0)
            mesQuiebrePromedio = (int)Math.Round(quiebres.Average());

        var proyeccion = new List<ProyeccionAnual>();
        for (var a = 0; a < 5; a++)
        {
            var mesFin = (a + 1) * 12 - 1;
            proyeccion.Add(new ProyeccionAnual
            {
                Anio = a + 1,
                PatrimonioFinAnio = (decimal)(acumuladoPatrimonioMensual[mesFin] / IteracionesMonteCarlo),
                IngresosAnio = acumuladoIngresosAnuales[a] / IteracionesMonteCarlo,
                GastosAnio = acumuladoGastosAnuales[a] / IteracionesMonteCarlo
            });
        }

        var escenario = new EscenarioPrediccionResultado
        {
            Nombre = "Pesimista",
            PatrimonioFinal = proyeccion[^1].PatrimonioFinAnio,
            MesQuiebre = mesQuiebrePromedio,
            ProyeccionAnual = proyeccion,
            NombreCategoriaMayor = categoriaMayor,
            GastoCategoriaMayor5Anios = gastoCategoriaMayorMensual * Meses
        };

        guardar("Pesimista", escenario, proyeccion);
    }

    private static async Task SimularEscenarioSimpleAsync(
        string nombre,
        decimal ingresoBase,
        decimal gastoBase,
        decimal ahorroInicial,
        double inflacionAnual,
        double rendimientoMensual,
        string categoriaMayor,
        decimal gastoCategoriaMayorMensualProyectado,
        Action reportarPaso,
        Action<string, EscenarioPrediccionResultado, List<ProyeccionAnual>> guardar,
        CancellationToken ct)
    {
        var ahorro = (double)ahorroInicial;
        int? mesQuiebre = null;
        var ingresosAnuales = new decimal[5];
        var gastosAnuales = new decimal[5];
        var patrimonioFinAnio = new decimal[5];

        for (var m = 1; m <= Meses; m++)
        {
            ct.ThrowIfCancellationRequested();

            var factor = Math.Pow(1 + inflacionAnual / 12.0, m);
            var gastoMes = (double)gastoBase * factor;
            var flujo = (double)ingresoBase - gastoMes;

            if (rendimientoMensual > 0)
                ahorro = (ahorro + flujo) * (1 + rendimientoMensual);
            else
                ahorro += flujo;

            if (mesQuiebre is null && gastoMes > (double)ingresoBase)
                mesQuiebre = m;

            var anioIdx = (m - 1) / 12;
            ingresosAnuales[anioIdx] += ingresoBase;
            gastosAnuales[anioIdx] += (decimal)gastoMes;

            if (m % 12 == 0)
                patrimonioFinAnio[anioIdx] = (decimal)ahorro;

            await Task.Delay(DelayMsPorPaso, ct);
            reportarPaso();
        }

        var proyeccion = Enumerable.Range(0, 5)
            .Select(a => new ProyeccionAnual
            {
                Anio = a + 1,
                PatrimonioFinAnio = patrimonioFinAnio[a],
                IngresosAnio = ingresosAnuales[a],
                GastosAnio = gastosAnuales[a]
            })
            .ToList();

        var escenario = new EscenarioPrediccionResultado
        {
            Nombre = nombre,
            PatrimonioFinal = (decimal)ahorro,
            MesQuiebre = mesQuiebre,
            ProyeccionAnual = proyeccion,
            NombreCategoriaMayor = categoriaMayor,
            GastoCategoriaMayor5Anios = gastoCategoriaMayorMensualProyectado * Meses
        };

        guardar(nombre, escenario, proyeccion);
    }
}
