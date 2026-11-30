using MoneyTrackApp.Interfaces;

namespace MoneyTrackApp.Models;

public class Ingreso : MovimientoBase, IResumenFinanciero
{
    private string _fuenteIngreso = string.Empty;

    public string FuenteIngreso
    {
        get => _fuenteIngreso;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("La fuente de ingreso no puede estar vacía.", nameof(FuenteIngreso));
            _fuenteIngreso = value.Trim();
        }
    }

    public override string ObtenerTipo() => "Ingreso";

    public override bool Validar()
    {
        return base.Validar() && !string.IsNullOrWhiteSpace(_fuenteIngreso);
    }

    public string GenerarResumen()
    {
        return $"Ingreso desde {FuenteIngreso}: {Descripcion ?? "Sin descripción"} — ${Monto:N2}";
    }
}
