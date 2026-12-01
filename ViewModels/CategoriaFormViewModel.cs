using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MoneyTrackApp.Dtos;
using MoneyTrackApp.Services;

namespace MoneyTrackApp.ViewModels;

public partial class CategoriaFormViewModel : BaseViewModel, IQueryAttributable
{
    private readonly CategoriaApiService _categoriaApi;
    private readonly PresupuestoApiService _presupuestoApi;

    [ObservableProperty] private int idCategoria;
    [ObservableProperty] private int idPresupuesto;
    [ObservableProperty] private int mes = DateTime.Now.Month;
    [ObservableProperty] private int anio = DateTime.Now.Year;
    [ObservableProperty] private string nombre = string.Empty;
    [ObservableProperty] private string tipoSeleccionado = "Gasto";
    [ObservableProperty] private string limiteTexto = string.Empty;
    [ObservableProperty] private bool esEdicion;
    [ObservableProperty] private bool puedeEditarTipo = true;
    [ObservableProperty] private string mesEtiqueta = string.Empty;

    public ObservableCollection<string> Tipos { get; } = new() { "Gasto", "Ingreso", "Ahorro" };

    public CategoriaFormViewModel(CategoriaApiService categoriaApi, PresupuestoApiService presupuestoApi)
    {
        _categoriaApi = categoriaApi;
        _presupuestoApi = presupuestoApi;
        Title = "Nueva categoría";
        ActualizarEtiquetaMes();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        var editarCategoria = false;
        if (query.TryGetValue("editarCategoria", out var editCatObj) &&
            bool.TryParse(editCatObj?.ToString(), out var editCat))
        {
            editarCategoria = editCat;
        }

        if (query.TryGetValue("idPresupuesto", out var idPresObj) &&
            int.TryParse(idPresObj?.ToString(), out var idPres) && idPres > 0)
        {
            IdPresupuesto = idPres;
            EsEdicion = true;
            Title = "Editar presupuesto";
        }

        if (query.TryGetValue("idCategoria", out var idCatObj) &&
            int.TryParse(idCatObj?.ToString(), out var idCat) && idCat > 0)
        {
            IdCategoria = idCat;
            if (editarCategoria)
            {
                EsEdicion = true;
                Title = "Editar categoría";
            }
        }

        if (query.TryGetValue("nombre", out var nombreObj))
            Nombre = Uri.UnescapeDataString(nombreObj?.ToString() ?? string.Empty);

        if (query.TryGetValue("tipo", out var tipoObj))
        {
            var tipo = Uri.UnescapeDataString(tipoObj?.ToString() ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(tipo))
                TipoSeleccionado = tipo;
        }

        if (query.TryGetValue("limite", out var limiteObj))
            LimiteTexto = Uri.UnescapeDataString(limiteObj?.ToString() ?? string.Empty);

        if (query.TryGetValue("mes", out var mesObj) && int.TryParse(mesObj?.ToString(), out var mesVal))
            Mes = mesVal;

        if (query.TryGetValue("anio", out var anioObj) && int.TryParse(anioObj?.ToString(), out var anioVal))
            Anio = anioVal;

        // Desde vs-gasto se edita solo el límite; desde catálogo se puede cambiar nombre/tipo.
        PuedeEditarTipo = editarCategoria || IdPresupuesto <= 0;

        ActualizarEtiquetaMes();
    }

    private void ActualizarEtiquetaMes()
    {
        var fecha = new DateTime(Anio, Mes, 1);
        var etiqueta = fecha.ToString("MMMM yyyy");
        MesEtiqueta = char.ToUpper(etiqueta[0]) + etiqueta[1..];
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (string.IsNullOrWhiteSpace(Nombre))
        {
            await Shell.Current.DisplayAlertAsync("Validación", "Ingresa el nombre de la categoría.", "OK");
            return;
        }

        if (!decimal.TryParse(LimiteTexto, out var limite) || limite <= 0)
        {
            await Shell.Current.DisplayAlertAsync("Validación", "Ingresa un límite válido mayor a 0.", "OK");
            return;
        }

        await RunBusyAsync(async () =>
        {
            if (IdCategoria > 0)
            {
                // Categoría existente: actualizar datos y crear/actualizar su presupuesto del mes.
                if (PuedeEditarTipo)
                {
                    await _categoriaApi.UpdateAsync(IdCategoria, new CategoriaWriteDto
                    {
                        Nombre = Nombre.Trim(),
                        Tipo = TipoSeleccionado,
                        Activa = true
                    });
                }

                var presupuestoDto = new PresupuestoDto
                {
                    IdCategoria = IdCategoria,
                    Limite = limite,
                    Mes = Mes,
                    Anio = Anio
                };

                if (IdPresupuesto > 0)
                    await _presupuestoApi.UpdateAsync(IdPresupuesto, presupuestoDto);
                else
                    await _presupuestoApi.CreateAsync(presupuestoDto);
            }
            else
            {
                var creada = await _categoriaApi.CreateAsync(new CategoriaWriteDto
                {
                    Nombre = Nombre.Trim(),
                    Tipo = TipoSeleccionado,
                    Activa = true
                });

                if (creada is null)
                    throw new InvalidOperationException("No se pudo crear la categoría.");

                await _presupuestoApi.CreateAsync(new PresupuestoDto
                {
                    IdCategoria = creada.IdCategoria,
                    Limite = limite,
                    Mes = Mes,
                    Anio = Anio
                });
            }

            await Shell.Current.GoToAsync("..");
        });
    }

    [RelayCommand]
    private async Task CancelarAsync() => await Shell.Current.GoToAsync("..");
}
