namespace MoneyTrackApp.Dtos;

public class DashboardResumenDto
{
    public decimal Balance { get; set; }
    public decimal TotalIngresos { get; set; }
    public decimal TotalGastos { get; set; }
    public decimal SaldoInicialCuentas { get; set; }
    public List<GastoPorCategoriaDto> GastosPorCategoria { get; set; } = new();
}

public class GastoPorCategoriaDto
{
    public int IdCategoria { get; set; }
    public string NombreCategoria { get; set; } = string.Empty;
    public decimal Total { get; set; }
}

public class MovimientoDto
{
    public int IdMovimiento { get; set; }
    public int IdCategoria { get; set; }
    public int IdCuenta { get; set; }
    public string? Descripcion { get; set; }
    public decimal Monto { get; set; }
    public DateTime Fecha { get; set; }
    public string Tipo { get; set; } = string.Empty;
}


public class MovimientoConCategoriaDto
{
    public int IdMovimiento { get; set; }
    public int IdCategoria { get; set; }
    public string NombreCategoria { get; set; } = string.Empty;
    public int IdCuenta { get; set; }
    public string? Descripcion { get; set; }
    public decimal Monto { get; set; }
    public DateTime Fecha { get; set; }
    public string Tipo { get; set; } = string.Empty;

    public bool EsIngreso =>
        string.Equals(Tipo, "Ingreso", StringComparison.OrdinalIgnoreCase);

    public bool EsGasto =>
        string.Equals(Tipo, "Gasto", StringComparison.OrdinalIgnoreCase);

    public bool EsAhorro =>
        string.Equals(Tipo, "Ahorro", StringComparison.OrdinalIgnoreCase);

    public string MontoFormateado =>
        EsIngreso ? $"+${Monto:N2}" :
        EsGasto ? $"-${Monto:N2}" :
        EsAhorro ? $"${Monto:N2}" :
        $"${Monto:N2}";

    public string FechaCorta => Fecha.ToString("dd MMM · HH:mm");
}


public class MovimientoWriteDto
{
    public string FirebaseUid { get; set; } = string.Empty;
    public int IdCategoria { get; set; }
    public int IdCuenta { get; set; }
    public string? Descripcion { get; set; }
    public decimal Monto { get; set; }
    public DateTime Fecha { get; set; }
    public string Tipo { get; set; } = string.Empty;
}

public class CategoriaDto
{
    public int IdCategoria { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activa { get; set; }
}

public class CategoriaWriteDto
{
    public string FirebaseUid { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activa { get; set; } = true;
}

public class CuentaDto
{
    public int IdCuenta { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string TipoCuenta { get; set; } = string.Empty;
    public decimal SaldoInicial { get; set; }

    public string SaldoFormateado => $"${SaldoInicial:N2}";
}

public class CuentaWriteDto
{
    public string FirebaseUid { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string TipoCuenta { get; set; } = string.Empty;
    public decimal SaldoInicial { get; set; }
}


public class PresupuestoDto
{
    public int IdPresupuesto { get; set; }
    public string FirebaseUid { get; set; } = string.Empty;
    public int IdCategoria { get; set; }
    public decimal Limite { get; set; }
    public int Mes { get; set; }
    public int Anio { get; set; }
}

public class GoogleAuthDto
{
    public string FirebaseUid { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("fotoUrl")]
    public string? FotoUrl { get; set; }
}

public class UsuarioResponseDto
{
    public string? FirebaseUid { get; set; }
    public string? Nombre { get; set; }
    public string? Email { get; set; }
    /// <summary>Acepta fotoUrl / foto_url vía AuthApiService.</summary>
    public string? FotoUrl { get; set; }
    public DateTime FechaRegistro { get; set; }
}

public class PresupuestoVsGastoDto
{
    public int IdPresupuesto { get; set; }
    public int IdCategoria { get; set; }
    public string NombreCategoria { get; set; } = string.Empty;
    public decimal Limite { get; set; }
    public decimal Gastado { get; set; }
    public decimal Diferencia { get; set; }
    public int Mes { get; set; }
    public int Anio { get; set; }

    public double PorcentajeUsado => Limite <= 0 ? 0 : (double)(Gastado / Limite);
    public string PorcentajeTexto => $"{PorcentajeUsado * 100:0.#}%";
    public bool EnAlerta => PorcentajeUsado >= 0.9;
    public string ResumenGasto => $"${Gastado:N2} gastado de ${Limite:N2}";
}
