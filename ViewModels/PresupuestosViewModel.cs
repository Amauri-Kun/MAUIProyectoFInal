using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MoneyTrackApp.Dtos;
using MoneyTrackApp.Services;

namespace MoneyTrackApp.ViewModels;

public partial class PresupuestosViewModel : BaseViewModel
{
    private readonly PresupuestoApiService _api;
    private List<PresupuestoVsGastoDto> _todos = new();

    [ObservableProperty] private decimal presupuestoTotal;
    [ObservableProperty] private decimal gastadoTotal;
    [ObservableProperty] private decimal disponibleTotal;
    [ObservableProperty] private double porcentajeUsado;
    [ObservableProperty] private string mesEtiqueta = DateTime.Now.ToString("MMMM yyyy");
    [ObservableProperty] private string filtro = "Todos";

    public ObservableCollection<PresupuestoVsGastoDto> Presupuestos { get; } = new();

    public PresupuestosViewModel(PresupuestoApiService api)
    {
        _api = api;
        Title = "Presupuestos";
        var m = DateTime.Now.ToString("MMMM yyyy");
        MesEtiqueta = char.ToUpper(m[0]) + m[1..];
    }

    [RelayCommand]
    public async Task CargarAsync()
    {
        await RunBusyAsync(async () =>
        {
            _todos = await _api.GetVsGastoAsync();
            PresupuestoTotal = _todos.Sum(p => p.Limite);
            GastadoTotal = _todos.Sum(p => p.Gastado);
            DisponibleTotal = PresupuestoTotal - GastadoTotal;
            PorcentajeUsado = PresupuestoTotal <= 0 ? 0 : (double)(GastadoTotal / PresupuestoTotal);
            AplicarFiltro();
        });
    }

    [RelayCommand]
    private void CambiarFiltro(string filtro)
    {
        Filtro = filtro;
        AplicarFiltro();
    }

    private void AplicarFiltro()
    {
        IEnumerable<PresupuestoVsGastoDto> query = _todos;
        if (Filtro.StartsWith("En rango", StringComparison.OrdinalIgnoreCase))
            query = query.Where(p => !p.EnAlerta);
        else if (Filtro.StartsWith("Por agotar", StringComparison.OrdinalIgnoreCase))
            query = query.Where(p => p.EnAlerta);

        Presupuestos.Clear();
        foreach (var p in query.OrderByDescending(x => x.PorcentajeUsado))
            Presupuestos.Add(p);
    }
}
