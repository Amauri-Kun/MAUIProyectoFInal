using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MoneyTrackApp.Dtos;
using MoneyTrackApp.Services;
using MoneyTrackApp.Views;

namespace MoneyTrackApp.ViewModels;

public partial class PresupuestosViewModel : BaseViewModel
{
    private readonly PresupuestoApiService _api;
    private readonly CuentaApiService _cuentaApi;
    private readonly CategoriaApiService _categoriaApi;
    private List<PresupuestoVsGastoDto> _todos = new();

    [ObservableProperty] private decimal presupuestoTotal;
    [ObservableProperty] private decimal gastadoTotal;
    [ObservableProperty] private decimal disponibleTotal;
    [ObservableProperty] private double porcentajeUsado;
    [ObservableProperty] private string filtro = "Todos";
    [ObservableProperty] private string tituloLista = "Gasto por categoría";
    [ObservableProperty] private bool esMensual = true;
    [ObservableProperty] private DateTime fechaReferencia = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    [ObservableProperty] private string periodoEtiqueta = string.Empty;
    [ObservableProperty] private string tituloPresupuesto = "PRESUPUESTO MENSUAL";
    [ObservableProperty] private Color colorMensual = Color.FromArgb("#046C4E");
    [ObservableProperty] private Color colorAnual = Color.FromArgb("#64748B");
    [ObservableProperty] private FontAttributes attrMensual = FontAttributes.Bold;
    [ObservableProperty] private FontAttributes attrAnual = FontAttributes.None;

    public ObservableCollection<PresupuestoVsGastoDto> Presupuestos { get; } = new();
    public ObservableCollection<CategoriaDto> Categorias { get; } = new();
    public ObservableCollection<CuentaDto> Cuentas { get; } = new();

    public bool VistaCategorias =>
        Filtro.Equals("Categorías", StringComparison.OrdinalIgnoreCase);

    public bool VistaPresupuestos => !VistaCategorias;

    public PresupuestosViewModel(
        PresupuestoApiService api,
        CuentaApiService cuentaApi,
        CategoriaApiService categoriaApi)
    {
        _api = api;
        _cuentaApi = cuentaApi;
        _categoriaApi = categoriaApi;
        Title = "Presupuesto";
        ActualizarEstilosPeriodo();
        ActualizarEtiquetaPeriodo();
    }

    partial void OnFiltroChanged(string value)
    {
        OnPropertyChanged(nameof(VistaCategorias));
        OnPropertyChanged(nameof(VistaPresupuestos));
        TituloLista = VistaCategorias ? "Tus categorías" : "Gasto por categoría";
    }

    [RelayCommand]
    public async Task CargarAsync()
    {
        await RunBusyAsync(async () =>
        {
            await CargarPresupuestosAsync();

            var categorias = await _categoriaApi.GetAllAsync();
            Categorias.Clear();
            foreach (var c in categorias.OrderBy(x => x.Nombre))
                Categorias.Add(c);

            var cuentas = await _cuentaApi.GetAllAsync();
            Cuentas.Clear();
            foreach (var c in cuentas.OrderBy(x => x.Nombre))
                Cuentas.Add(c);
        });
    }

    [RelayCommand]
    private async Task SeleccionarMensualAsync()
    {
        if (EsMensual) return;
        EsMensual = true;
        ActualizarEstilosPeriodo();
        ActualizarEtiquetaPeriodo();
        await RecargarPresupuestosAsync();
    }

    [RelayCommand]
    private async Task SeleccionarAnualAsync()
    {
        if (!EsMensual) return;
        EsMensual = false;
        ActualizarEstilosPeriodo();
        ActualizarEtiquetaPeriodo();
        await RecargarPresupuestosAsync();
    }

    [RelayCommand]
    private async Task PeriodoAnteriorAsync()
    {
        FechaReferencia = EsMensual
            ? FechaReferencia.AddMonths(-1)
            : FechaReferencia.AddYears(-1);
        ActualizarEtiquetaPeriodo();
        await RecargarPresupuestosAsync();
    }

    [RelayCommand]
    private async Task PeriodoSiguienteAsync()
    {
        FechaReferencia = EsMensual
            ? FechaReferencia.AddMonths(1)
            : FechaReferencia.AddYears(1);
        ActualizarEtiquetaPeriodo();
        await RecargarPresupuestosAsync();
    }

    private async Task RecargarPresupuestosAsync()
    {
        await RunBusyAsync(CargarPresupuestosAsync);
    }

    private async Task CargarPresupuestosAsync()
    {
        int? mes = EsMensual ? FechaReferencia.Month : null;
        int? anio = FechaReferencia.Year;

        _todos = await _api.GetVsGastoAsync(mes, anio);
        PresupuestoTotal = _todos.Sum(p => p.Limite);
        GastadoTotal = _todos.Sum(p => p.Gastado);
        DisponibleTotal = PresupuestoTotal - GastadoTotal;
        PorcentajeUsado = PresupuestoTotal <= 0 ? 0 : (double)(GastadoTotal / PresupuestoTotal);

        if (!VistaCategorias)
            AplicarFiltro();
    }

    private void ActualizarEstilosPeriodo()
    {
        var activo = Color.FromArgb("#046C4E");
        var inactivo = Color.FromArgb("#64748B");
        ColorMensual = EsMensual ? activo : inactivo;
        ColorAnual = EsMensual ? inactivo : activo;
        AttrMensual = EsMensual ? FontAttributes.Bold : FontAttributes.None;
        AttrAnual = EsMensual ? FontAttributes.None : FontAttributes.Bold;
        TituloPresupuesto = EsMensual ? "PRESUPUESTO MENSUAL" : "PRESUPUESTO ANUAL";
    }

    private void ActualizarEtiquetaPeriodo()
    {
        var culture = new CultureInfo("es-ES");
        if (EsMensual)
        {
            var mes = FechaReferencia.ToString("MMMM yyyy", culture);
            PeriodoEtiqueta = char.ToUpper(mes[0]) + mes[1..];
        }
        else
        {
            PeriodoEtiqueta = FechaReferencia.Year.ToString();
        }
    }

    [RelayCommand]
    private void CambiarFiltro(string filtro)
    {
        Filtro = filtro;
        if (!VistaCategorias)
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

    [RelayCommand]
    private async Task NuevaCategoriaAsync()
    {
        await Shell.Current.GoToAsync(nameof(CategoriaFormPage));
    }

    [RelayCommand]
    private async Task EditarCategoriaAsync(PresupuestoVsGastoDto? item)
    {
        if (item is null) return;

        var nombre = Uri.EscapeDataString(item.NombreCategoria ?? string.Empty);
        var limite = Uri.EscapeDataString(item.Limite.ToString(CultureInfo.InvariantCulture));
        var ruta =
            $"{nameof(CategoriaFormPage)}" +
            $"?idPresupuesto={item.IdPresupuesto}" +
            $"&idCategoria={item.IdCategoria}" +
            $"&nombre={nombre}" +
            $"&limite={limite}" +
            $"&mes={item.Mes}" +
            $"&anio={item.Anio}";

        await Shell.Current.GoToAsync(ruta);
    }

    [RelayCommand]
    private async Task EditarCategoriaCatalogoAsync(CategoriaDto? item)
    {
        if (item is null) return;

        var presupuesto = _todos.FirstOrDefault(p => p.IdCategoria == item.IdCategoria);

        var nombre = Uri.EscapeDataString(item.Nombre ?? string.Empty);
        var tipo = Uri.EscapeDataString(item.Tipo ?? string.Empty);
        var ruta =
            $"{nameof(CategoriaFormPage)}" +
            $"?idCategoria={item.IdCategoria}" +
            $"&nombre={nombre}" +
            $"&tipo={tipo}" +
            $"&mes={FechaReferencia.Month}" +
            $"&anio={FechaReferencia.Year}" +
            $"&editarCategoria=true";

        if (presupuesto is not null)
        {
            var limite = Uri.EscapeDataString(presupuesto.Limite.ToString(CultureInfo.InvariantCulture));
            ruta += $"&idPresupuesto={presupuesto.IdPresupuesto}&limite={limite}";
        }

        await Shell.Current.GoToAsync(ruta);
    }

    [RelayCommand]
    private async Task NuevaCuentaAsync()
    {
        await Shell.Current.GoToAsync(nameof(CuentaFormPage));
    }

    [RelayCommand]
    private async Task EditarCuentaAsync(CuentaDto? item)
    {
        if (item is null) return;

        var nombre = Uri.EscapeDataString(item.Nombre ?? string.Empty);
        var tipo = Uri.EscapeDataString(item.TipoCuenta ?? string.Empty);
        var saldo = Uri.EscapeDataString(item.SaldoInicial.ToString(CultureInfo.InvariantCulture));
        var ruta =
            $"{nameof(CuentaFormPage)}" +
            $"?idCuenta={item.IdCuenta}" +
            $"&nombre={nombre}" +
            $"&tipo={tipo}" +
            $"&saldo={saldo}";

        await Shell.Current.GoToAsync(ruta);
    }
}
