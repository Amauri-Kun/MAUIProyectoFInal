using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MoneyTrackApp.Dtos;
using MoneyTrackApp.Services;

namespace MoneyTrackApp.ViewModels;

public partial class AnalisisViewModel : BaseViewModel
{
    private readonly AnalisisService _analisisService;
    private CancellationTokenSource? _cts;

    [ObservableProperty] private double progreso;
    [ObservableProperty] private string progresoTexto = "0%";
    [ObservableProperty] private bool estaEjecutando;
    [ObservableProperty] private string estado = "Listo para analizar";
    [ObservableProperty] private decimal totalIngresos;
    [ObservableProperty] private decimal totalGastos;
    [ObservableProperty] private decimal balance;
    [ObservableProperty] private double tasaAhorro;
    [ObservableProperty] private string resumenDiagnostico = string.Empty;
    [ObservableProperty] private string tiposPolimorficos = string.Empty;

    public ObservableCollection<TopCategoriaItem> TopCategorias { get; } = new();
    public ObservableCollection<string> LineasDetalle { get; } = new();

    public AnalisisViewModel(AnalisisService analisisService)
    {
        _analisisService = analisisService;
        Title = "Análisis";
    }

    [RelayCommand]
    private async Task EjecutarAsync()
    {
        if (EstaEjecutando) return;

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();

        EstaEjecutando = true;
        Progreso = 0;
        ProgresoTexto = "0%";
        Estado = "Analizando movimientos...";
        TopCategorias.Clear();
        LineasDetalle.Clear();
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
            var resultado = await _analisisService.EjecutarAsync(progress, _cts.Token);

            // Criterio 10: actualizar UI en hilo principal
            MainThread.BeginInvokeOnMainThread(() =>
            {
                TotalIngresos = resultado.TotalIngresos;
                TotalGastos = resultado.TotalGastos;
                Balance = resultado.Balance;
                TasaAhorro = resultado.TasaAhorro;
                TiposPolimorficos = string.Join(", ", resultado.TiposPolimorficos);

                TopCategorias.Clear();
                foreach (var item in resultado.TopCategorias)
                    TopCategorias.Add(new TopCategoriaItem { Nombre = item.Key, Total = item.Value });

                LineasDetalle.Clear();
                foreach (var kv in resultado.GastosPorCategoria.OrderByDescending(x => x.Value))
                    LineasDetalle.Add($"{kv.Key}: ${kv.Value:N2}");

                ResumenDiagnostico = resultado.TasaAhorro >= 20
                    ? $"Excelente control de gasto. Retuviste ${resultado.Balance:N2} de ${resultado.TotalIngresos:N2}."
                    : $"Revisa tus categorías top. Balance del periodo: ${resultado.Balance:N2}.";

                Estado = $"Completado · {resultado.MovimientosProcesados} movimientos";
                Progreso = 1;
                ProgresoTexto = "100%";
            });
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
    private void Cancelar()
    {
        if (!EstaEjecutando) return;
        _cts?.Cancel();
        Estado = "Cancelando...";
    }

    [RelayCommand]
    private async Task GenerarReporteAsync()
    {
        var cuerpo =
            $"Tasa de ahorro: {TasaAhorro:0.0}%\n" +
            $"Ingresos: ${TotalIngresos:N2}\n" +
            $"Gastos: ${TotalGastos:N2}\n" +
            $"Balance: ${Balance:N2}\n" +
            $"Estado: {Estado}";

        await Shell.Current.DisplayAlertAsync("Reporte financiero", cuerpo, "OK");
    }
}
