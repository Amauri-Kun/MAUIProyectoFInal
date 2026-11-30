using MoneyTrackApp.Dtos;
using MoneyTrackApp.Models;

namespace MoneyTrackApp.Helpers;

/// <summary>
/// Mapea DTOs de API a jerarquía polimórfica MovimientoBase (Gasto, Ingreso, Ahorro).
/// </summary>
public static class MovimientoFactory
{
    public static MovimientoBase DesdeDto(MovimientoConCategoriaDto dto)
    {
        MovimientoBase movimiento = dto.Tipo.ToLowerInvariant() switch
        {
            "ingreso" => new Ingreso { FuenteIngreso = string.IsNullOrWhiteSpace(dto.NombreCategoria) ? "General" : dto.NombreCategoria },
            "ahorro" => new Ahorro { MetaDestino = string.IsNullOrWhiteSpace(dto.Descripcion) ? "Ahorro general" : dto.Descripcion },
            _ => new Gasto { EsRecurrente = false }
        };

        movimiento.IdMovimiento = dto.IdMovimiento;
        movimiento.IdCategoria = dto.IdCategoria;
        movimiento.IdCuenta = dto.IdCuenta;
        movimiento.Descripcion = dto.Descripcion;
        movimiento.Monto = dto.Monto;
        movimiento.Fecha = dto.Fecha;
        movimiento.NombreCategoria = dto.NombreCategoria;
        return movimiento;
    }

    public static List<MovimientoBase> DesdeLista(IEnumerable<MovimientoConCategoriaDto> dtos)
        => dtos.Select(DesdeDto).ToList();
}
