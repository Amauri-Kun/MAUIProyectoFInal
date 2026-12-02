using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using MoneyTrackApp.Dtos;
using MoneyTrackApp.Services;
using SkiaSharp;

namespace MoneyTrackApp.ViewModels;

public partial class AnalisisViewModel : BaseViewModel
{
    private readonly AnalisisService _analisisService;
    private readonly DiagnosticoService _diagnosticoService;
    private readonly PrediccionService _prediccionService;
    private CancellationTokenSource? _cts;
    private AnalisisResultado? _ultimoResultado;
    private PrediccionResultado? _ultimaPrediccion;

    [ObservableProperty] private PeriodoAnalisis periodoSeleccionado = PeriodoAnalisis.EsteMes;
    [ObservableProperty] private bool filtroEsteMes = true;
    [ObservableProperty] private bool filtroTresMeses;
    [ObservableProperty] private bool filtroAnio;

    [ObservableProperty] private double progreso;
    [ObservableProperty] private string progresoTexto = "0%";
    [ObservableProperty] private bool estaEjecutando;
    [ObservableProperty] private string estado = "Listo para analizar";
    [ObservableProperty] private decimal totalIngresos;
    [ObservableProperty] private decimal totalGastos;
    [ObservableProperty] private decimal totalAhorros;
    [ObservableProperty] private decimal balance;
    [ObservableProperty] private double tasaAhorro;
    [ObservableProperty] private string deltaTasaTexto = "0.0% vs mes anterior";
    [ObservableProperty] private bool deltaTasaPositivo = true;
    [ObservableProperty] private decimal promedioDiario;
    [ObservableProperty] private decimal metaDiaria;
    [ObservableProperty] private string categoriaMayorNombre = "—";
    [ObservableProperty] private string categoriaMayorDetalle = string.Empty;
    [ObservableProperty] private string resumenDiagnostico = "Ejecuta el análisis para obtener tu diagnóstico.";
    [ObservableProperty] private string tiposPolimorficos = string.Empty;
    [ObservableProperty] private string totalGastadoCentro = "$0";
    [ObservableProperty] private string flujoNetoTexto = "Sin datos";
    [ObservableProperty] private bool flujoEsSuperavit = true;
    [ObservableProperty] private bool hayAlertas;

    // Predicción
    [ObservableProperty] private bool hayPrediccion;
    [ObservableProperty] private string patrimonioPesimista = "$0";
    [ObservableProperty] private string patrimonioRealista = "$0";
    [ObservableProperty] private string patrimonioOptimista = "$0";
    [ObservableProperty] private string resumenPesimista = string.Empty;
    [ObservableProperty] private string resumenRealista = string.Empty;
    [ObservableProperty] private string resumenOptimista = string.Empty;
    [ObservableProperty] private string resumenPrediccion = string.Empty;
    [ObservableProperty] private string impactoCategoriaTexto = string.Empty;
    [ObservableProperty] private string? alertaQuiebre;
    [ObservableProperty] private bool hayAlertaQuiebre;

    public ObservableCollection<GastoCategoriaUiItem> DesgloseGastos { get; } = new();
    public ObservableCollection<AlertaPresupuestoItem> Alertas { get; } = new();

    [ObservableProperty] private ISeries[] pieSeries =
    [
        new PieSeries<double>
        {
            Values = [1],
            Name = "Sin datos",
            InnerRadius = 55,
            Fill = new SolidColorPaint(SKColor.Parse("#E2E8F0")),
            DataLabelsPaint = null
        }
    ];

    [ObservableProperty] private ISeries[] columnSeries =
    [
        new ColumnSeries<double>
        {
            Name = "Ingresos",
            Values = [0, 0, 0, 0],
            Fill = new SolidColorPaint(SKColor.Parse("#10B981"))
        },
        new ColumnSeries<double>
        {
            Name = "Gastos",
            Values = [0, 0, 0, 0],
            Fill = new SolidColorPaint(SKColor.Parse("#0F172A"))
        },
        new ColumnSeries<double>
        {
            Name = "Ahorros",
            Values = [0, 0, 0, 0],
            Fill = new SolidColorPaint(SKColor.Parse("#3B82F6"))
        }
    ];

    [ObservableProperty] private Axis[] xAxes =
    [
        new Axis
        {
            Labels = ["—", "—", "—", "—"],
            LabelsPaint = new SolidColorPaint(SKColor.Parse("#64748B"))
        }
    ];

    [ObservableProperty] private Axis[] yAxes =
    [
        new Axis
        {
            Labeler = v => $"${v:N0}",
            LabelsPaint = new SolidColorPaint(SKColor.Parse("#64748B"))
        }
    ];

    [ObservableProperty] private ISeries[] lineSeriesPrediccion =
    [
        new LineSeries<double>
        {
            Name = "Pesimista",
            Values = [0, 0, 0, 0, 0],
            Fill = null,
            GeometrySize = 8,
            Stroke = new SolidColorPaint(SKColor.Parse("#EF4444")) { StrokeThickness = 3 }
        },
        new LineSeries<double>
        {
            Name = "Realista",
            Values = [0, 0, 0, 0, 0],
            Fill = null,
            GeometrySize = 8,
            Stroke = new SolidColorPaint(SKColor.Parse("#0F172A")) { StrokeThickness = 3 }
        },
        new LineSeries<double>
        {
            Name = "Optimista",
            Values = [0, 0, 0, 0, 0],
            Fill = null,
            GeometrySize = 8,
            Stroke = new SolidColorPaint(SKColor.Parse("#10B981")) { StrokeThickness = 3 }
        }
    ];

    [ObservableProperty] private Axis[] xAxesPrediccion =
    [
        new Axis
        {
            Labels = ["Año 1", "Año 2", "Año 3", "Año 4", "Año 5"],
            LabelsPaint = new SolidColorPaint(SKColor.Parse("#64748B")),
            SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#E2E8F0"))
        }
    ];

    [ObservableProperty] private Axis[] yAxesPrediccion =
    [
        new Axis
        {
            Labeler = v => $"${v:N0}",
            LabelsPaint = new SolidColorPaint(SKColor.Parse("#64748B")),
            SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#E2E8F0"))
        }
    ];

    public AnalisisViewModel(
        AnalisisService analisisService,
        DiagnosticoService diagnosticoService,
        PrediccionService prediccionService)
    {
        _analisisService = analisisService;
        _diagnosticoService = diagnosticoService;
        _prediccionService = prediccionService;
        Title = "Análisis";
    }

    [RelayCommand]
    private async Task SeleccionarPeriodoAsync(string periodo)
    {
        PeriodoSeleccionado = periodo switch
        {
            "3M" => PeriodoAnalisis.TresMeses,
            "Anio" => PeriodoAnalisis.Anio,
            _ => PeriodoAnalisis.EsteMes
        };

        FiltroEsteMes = PeriodoSeleccionado == PeriodoAnalisis.EsteMes;
        FiltroTresMeses = PeriodoSeleccionado == PeriodoAnalisis.TresMeses;
        FiltroAnio = PeriodoSeleccionado == PeriodoAnalisis.Anio;

        await EjecutarAsync();
    }

    [RelayCommand]
    public async Task EjecutarAsync()
    {
        if (EstaEjecutando) return;

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();

        EstaEjecutando = true;
        Progreso = 0;
        ProgresoTexto = "0%";
        Estado = "Analizando movimientos...";
        DesgloseGastos.Clear();
        Alertas.Clear();
        HasError = false;

        var progress = new Progress<int>(pct =>
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                Progreso = pct / 100.0;
                ProgresoTexto = $"{pct}%";
                Estado = $"Procesando... {pct}%";
            });
        });

        try
        {
            var resultado = await _analisisService.EjecutarAsync(PeriodoSeleccionado, progress, _cts.Token);
            _ultimoResultado = resultado;

            var diagnostico = await _diagnosticoService.GenerarAsync(
                resultado.TotalIngresos,
                resultado.TotalGastos,
                resultado.TotalAhorros,
                resultado.TasaAhorro,
                resultado.CategoriaMayorNombre,
                resultado.CategoriaMayorMonto,
                resultado.AlertasPresupuesto.Select(a => a.Mensaje).ToList(),
                _cts.Token);

            MainThread.BeginInvokeOnMainThread(() => AplicarResultado(resultado, diagnostico));
        }
        catch (OperationCanceledException)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                Estado = "Análisis cancelado";
                ResumenDiagnostico = "La operación se detuvo correctamente con CancellationToken.";
            });
        }
        catch (Exception ex)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                HasError = true;
                ErrorMessage = ex.Message;
                Estado = "Error en el análisis";
            });
        }
        finally
        {
            EstaEjecutando = false;
        }
    }

    [RelayCommand]
    private async Task PrediccionAsync()
    {
        if (EstaEjecutando) return;

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();

        EstaEjecutando = true;
        Progreso = 0;
        ProgresoTexto = "0%";
        Estado = "Preparando bases para predicción...";
        HasError = false;
        HayPrediccion = false;

        var progress = new Progress<int>(pct =>
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                Progreso = pct / 100.0;
                ProgresoTexto = $"{pct}%";
                Estado = $"Simulando escenarios... {pct}%";
            });
        });

        try
        {
            if (_ultimoResultado is null)
            {
                Estado = "Calculando hábitos actuales...";
                var baseAnalisis = await _analisisService.EjecutarAsync(
                    PeriodoAnalisis.EsteMes,
                    new Progress<int>(_ => { }),
                    _cts.Token);
                _ultimoResultado = baseAnalisis;
                MainThread.BeginInvokeOnMainThread(() =>
                    AplicarResultado(baseAnalisis, "Bases listas para la predicción a 5 años."));
            }

            var (ingreso, gasto, ahorro, cat, gastoCat) = ResolverBasesMensuales(_ultimoResultado);

            Estado = "Simulando 3 escenarios a 5 años...";
            var prediccion = await _prediccionService.SimularAsync(
                ingreso, gasto, ahorro, cat, gastoCat, progress, _cts.Token);

            _ultimaPrediccion = prediccion;

            MainThread.BeginInvokeOnMainThread(() => AplicarPrediccion(prediccion));
        }
        catch (OperationCanceledException)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                Estado = "Predicción cancelada";
                HayPrediccion = false;
            });
        }
        catch (Exception ex)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                HasError = true;
                ErrorMessage = ex.Message;
                Estado = "Error en la predicción";
            });
        }
        finally
        {
            EstaEjecutando = false;
        }
    }

    private static (decimal Ingreso, decimal Gasto, decimal Ahorro, string Categoria, decimal GastoCat)
        ResolverBasesMensuales(AnalisisResultado r)
    {
        var meses = Math.Max(1, r.PeriodoEtiqueta.Contains("3", StringComparison.OrdinalIgnoreCase)
            ? 3
            : r.PeriodoEtiqueta.StartsWith("Año", StringComparison.OrdinalIgnoreCase)
                ? Math.Max(1, DateTime.Now.Month)
                : 1);

        // Remanente contable (ingresos − gastos) como semilla de patrimonio;
        // no usar r.Balance (disponible = ingresos − gastos − ahorros).
        var ahorroInicial = Math.Max(0, r.TotalIngresos - r.TotalGastos);

        if (r.FlujoMensual.Count > 0)
        {
            var ultimo = r.FlujoMensual[^1];
            var ingreso = ultimo.Ingresos > 0 ? ultimo.Ingresos : r.TotalIngresos / meses;
            var gasto = ultimo.Gastos > 0 ? ultimo.Gastos : r.TotalGastos / meses;
            var gastoCat = r.CategoriaMayorMonto / meses;
            var cat = string.IsNullOrWhiteSpace(r.CategoriaMayorNombre) ? "—" : r.CategoriaMayorNombre;
            return (ingreso, gasto, ahorroInicial, cat, gastoCat);
        }

        return (
            r.TotalIngresos / meses,
            r.TotalGastos / meses,
            ahorroInicial,
            string.IsNullOrWhiteSpace(r.CategoriaMayorNombre) ? "—" : r.CategoriaMayorNombre,
            r.CategoriaMayorMonto / meses);
    }

    private void AplicarPrediccion(PrediccionResultado prediccion)
    {
        PatrimonioPesimista = prediccion.Pesimista.PatrimonioFormateado;
        PatrimonioRealista = prediccion.Realista.PatrimonioFormateado;
        PatrimonioOptimista = prediccion.Optimista.PatrimonioFormateado;
        ResumenPesimista = prediccion.Pesimista.ResumenCorto;
        ResumenRealista = prediccion.Realista.ResumenCorto;
        ResumenOptimista = prediccion.Optimista.ResumenCorto;
        ResumenPrediccion = prediccion.ResumenGeneral;
        ImpactoCategoriaTexto = prediccion.ImpactoCategoriaTexto;
        AlertaQuiebre = prediccion.AlertaQuiebre;
        HayAlertaQuiebre = !string.IsNullOrWhiteSpace(prediccion.AlertaQuiebre);
        HayPrediccion = true;

        LineSeriesPrediccion =
        [
            CrearLinea("Pesimista", prediccion.Pesimista, "#EF4444"),
            CrearLinea("Realista", prediccion.Realista, "#0F172A"),
            CrearLinea("Optimista", prediccion.Optimista, "#10B981")
        ];

        Estado = "Predicción a 5 años completada";
        Progreso = 1;
        ProgresoTexto = "100%";
    }

    private static LineSeries<double> CrearLinea(string nombre, EscenarioPrediccionResultado escenario, string colorHex)
    {
        var valores = escenario.ProyeccionAnual
            .OrderBy(p => p.Anio)
            .Select(p => (double)p.PatrimonioFinAnio)
            .ToArray();

        if (valores.Length == 0)
            valores = [0, 0, 0, 0, 0];

        return new LineSeries<double>
        {
            Name = nombre,
            Values = valores,
            Fill = null,
            GeometrySize = 10,
            LineSmoothness = 0.35,
            Stroke = new SolidColorPaint(SKColor.Parse(colorHex)) { StrokeThickness = 3 },
            GeometryStroke = new SolidColorPaint(SKColor.Parse(colorHex)) { StrokeThickness = 2 },
            GeometryFill = new SolidColorPaint(SKColors.White)
        };
    }

    private void AplicarResultado(AnalisisResultado resultado, string diagnostico)
    {
        TotalIngresos = resultado.TotalIngresos;
        TotalGastos = resultado.TotalGastos;
        TotalAhorros = resultado.TotalAhorros;
        Balance = resultado.Balance;
        TasaAhorro = resultado.TasaAhorro;
        var delta = resultado.DeltaTasaVsMesAnterior;
        DeltaTasaPositivo = delta >= 0;
        DeltaTasaTexto = $"{(delta >= 0 ? "+" : string.Empty)}{delta:0.0}% vs mes anterior";
        PromedioDiario = resultado.PromedioDiario;
        MetaDiaria = resultado.MetaDiaria;
        CategoriaMayorNombre = resultado.CategoriaMayorNombre;
        CategoriaMayorDetalle = resultado.CategoriaMayorMonto <= 0
            ? "Sin gastos en el periodo"
            : $"{resultado.CategoriaMayorMonto:C} · {resultado.CategoriaMayorPorcentaje * 100:0.#}% del gasto";
        TotalGastadoCentro = $"${resultado.TotalGastos:N0}";
        TiposPolimorficos = string.Join(", ", resultado.TiposPolimorficos);
        ResumenDiagnostico = diagnostico;

        DesgloseGastos.Clear();
        var i = 0;
        foreach (var kv in resultado.GastosPorCategoria.OrderByDescending(x => x.Value))
        {
            var pct = resultado.TotalGastos <= 0 ? 0 : (double)(kv.Value / resultado.TotalGastos);
            DesgloseGastos.Add(new GastoCategoriaUiItem
            {
                Nombre = kv.Key,
                Total = kv.Value,
                Porcentaje = pct,
                ColorHex = AnalisisService.ColorParaIndice(i++)
            });
        }

        Alertas.Clear();
        foreach (var a in resultado.AlertasPresupuesto)
            Alertas.Add(a);
        HayAlertas = Alertas.Count > 0;

        ConstruirSeries(resultado);

        var flujo = resultado.FlujoMensual.LastOrDefault();
        var neto = flujo.Ingresos - flujo.Gastos - flujo.Ahorros;
        FlujoEsSuperavit = neto >= 0;
        FlujoNetoTexto = neto >= 0
            ? $"Disponible · ${neto:N2}"
            : $"Déficit · ${Math.Abs(neto):N2}";

        Estado = $"Completado · {resultado.MovimientosProcesados} movimientos · {resultado.PeriodoEtiqueta}";
        Progreso = 1;
        ProgresoTexto = "100%";
    }

    private void ConstruirSeries(AnalisisResultado resultado)
    {
        if (resultado.GastosPorCategoria.Count == 0)
        {
            PieSeries =
            [
                new PieSeries<double>
                {
                    Values = [1],
                    Name = "Sin datos",
                    InnerRadius = 55,
                    Fill = new SolidColorPaint(SKColor.Parse("#E2E8F0")),
                    DataLabelsPaint = null
                }
            ];
        }
        else
        {
            var idx = 0;
            PieSeries = resultado.GastosPorCategoria
                .OrderByDescending(x => x.Value)
                .Select(kv =>
                {
                    var color = SKColor.Parse(AnalisisService.ColorParaIndice(idx++));
                    return (ISeries)new PieSeries<double>
                    {
                        Values = [(double)kv.Value],
                        Name = kv.Key,
                        InnerRadius = 55,
                        MaxRadialColumnWidth = 40,
                        Fill = new SolidColorPaint(color),
                        DataLabelsPaint = null,
                        ToolTipLabelFormatter = p => $"{kv.Key}: ${kv.Value:N2}"
                    };
                })
                .ToArray();
        }

        var labels = resultado.FlujoMensual.Select(f => f.Etiqueta).ToArray();
        var ingresos = resultado.FlujoMensual.Select(f => (double)f.Ingresos).ToArray();
        var gastos = resultado.FlujoMensual.Select(f => (double)f.Gastos).ToArray();
        var ahorros = resultado.FlujoMensual.Select(f => (double)f.Ahorros).ToArray();

        ColumnSeries =
        [
            new ColumnSeries<double>
            {
                Name = "Ingresos",
                Values = ingresos,
                Fill = new SolidColorPaint(SKColor.Parse("#10B981")),
                MaxBarWidth = 28,
                Rx = 6,
                Ry = 6
            },
            new ColumnSeries<double>
            {
                Name = "Gastos",
                Values = gastos,
                Fill = new SolidColorPaint(SKColor.Parse("#0F172A")),
                MaxBarWidth = 28,
                Rx = 6,
                Ry = 6
            },
            new ColumnSeries<double>
            {
                Name = "Ahorros",
                Values = ahorros,
                Fill = new SolidColorPaint(SKColor.Parse("#3B82F6")),
                MaxBarWidth = 28,
                Rx = 6,
                Ry = 6
            }
        ];

        XAxes =
        [
            new Axis
            {
                Labels = labels,
                LabelsPaint = new SolidColorPaint(SKColor.Parse("#64748B")),
                LabelsRotation = 0,
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#E2E8F0"))
            }
        ];

        YAxes =
        [
            new Axis
            {
                Labeler = v => $"${v:N0}",
                LabelsPaint = new SolidColorPaint(SKColor.Parse("#64748B")),
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#E2E8F0"))
            }
        ];
    }

    [RelayCommand]
    private void Cancelar()
    {
        if (!EstaEjecutando) return;
        _cts?.Cancel();
        Estado = "Cancelando...";
    }

    [RelayCommand]
    private async Task ExportarReporteAsync()
    {
        if (_ultimoResultado is null)
        {
            await Shell.Current.DisplayAlertAsync("Reporte", "Primero ejecuta el análisis.", "OK");
            return;
        }

        try
        {
            Estado = "Generando PDF en segundo plano...";
            var reporte = Helpers.ServiceHelper.GetService<ReportePdfService>();
            await reporte.GenerarYCompartirAsync(
                _ultimoResultado,
                PieSeries,
                ColumnSeries,
                XAxes,
                _ultimaPrediccion,
                LineSeriesPrediccion,
                XAxesPrediccion);
            Estado = "Reporte generado y listo para compartir";
        }
        catch (Exception ex)
        {
            HasError = true;
            ErrorMessage = ex.Message;
            Estado = "Error al exportar";
        }
    }

    [RelayCommand]
    private async Task CompartirAsync() => await ExportarReporteAsync();
}
