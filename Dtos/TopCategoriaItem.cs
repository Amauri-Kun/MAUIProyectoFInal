namespace MoneyTrackApp.Dtos;

public class TopCategoriaItem
{
    public string Nombre { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public string TotalFormateado => $"${Total:N2}";
}
