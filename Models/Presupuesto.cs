using MoneyTrackApp.Interfaces;

namespace MoneyTrackApp.Models;

public class Presupuesto : IValidable, IResumenFinanciero
{
    private int _idPresupuesto;
    private int _idCategoria;
    private decimal _limite;
    private int _mes;
    private int _anio;

    public int IdPresupuesto
    {
        get => _idPresupuesto;
        set => _idPresupuesto = value;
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

    public decimal Limite
    {
        get => _limite;
        set
        {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(nameof(Limite), "El límite debe ser mayor a cero.");
            _limite = value;
        }
    }

    public int Mes
    {
        get => _mes;
        set
        {
            if (value is < 1 or > 12)
                throw new ArgumentOutOfRangeException(nameof(Mes), "El mes debe estar entre 1 y 12.");
            _mes = value;
        }
    }

    public int Anio
    {
        get => _anio;
        set
        {
            if (value is < 2000 or > 2100)
                throw new ArgumentOutOfRangeException(nameof(Anio), "Año fuera de rango.");
            _anio = value;
        }
    }

    public string? NombreCategoria { get; set; }
    public decimal Gastado { get; set; }

    public decimal Diferencia => Limite - Gastado;
    public double PorcentajeUsado => Limite <= 0 ? 0 : (double)(Gastado / Limite) * 100;

    public bool Validar()
    {
        return _idCategoria > 0 && _limite > 0 && _mes is >= 1 and <= 12 && _anio is >= 2000 and <= 2100;
    }

    public string GenerarResumen()
    {
        return $"Presupuesto {NombreCategoria ?? $"#{IdCategoria}"} ({Mes}/{Anio}): " +
               $"límite ${Limite:N2}, gastado ${Gastado:N2}, disponible ${Diferencia:N2}";
    }
}
