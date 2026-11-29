using MoneyTrackApp.Interfaces;

namespace MoneyTrackApp.Models;

/// 
/// Clase abstracta base para movimientos financieros.
/// 
public abstract class MovimientoBase : IValidable
{
    private int _idMovimiento;
    private int _idCategoria;
    private int _idCuenta;
    private string? _descripcion;
    private decimal _monto;
    private DateTime _fecha;

    public int IdMovimiento
    {
        get => _idMovimiento;
        set => _idMovimiento = value;
    }

    public int IdCategoria
    {
        get => _idCategoria;
        set
        {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(nameof(IdCategoria), "La categoría es obligatoria.");
            _idCategoria = value;
        }
    }

    public int IdCuenta
    {
        get => _idCuenta;
        set
        {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(nameof(IdCuenta), "La cuenta es obligatoria.");
            _idCuenta = value;
        }
    }

    public string? Descripcion
    {
        get => _descripcion;
        set => _descripcion = value?.Trim();
    }

    public decimal Monto
    {
        get => _monto;
        set
        {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(nameof(Monto), "El monto debe ser mayor a cero.");
            _monto = value;
        }
    }

    public DateTime Fecha
    {
        get => _fecha;
        set => _fecha = value;
    }

    public string? NombreCategoria { get; set; }

    public abstract string ObtenerTipo();

    public virtual bool Validar()
    {
        return _monto > 0 && _idCategoria > 0 && _idCuenta > 0;
    }
}