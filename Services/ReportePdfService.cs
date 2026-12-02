using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using MoneyTrackApp.Dtos;
using PdfSharpCore.Drawing;
using PdfSharpCore.Fonts;
using PdfSharpCore.Pdf;
using SkiaSharp;

namespace MoneyTrackApp.Services;

public class ReportePdfService
{
    private static int _fontResolverReady;

    public async Task<string> GenerarYCompartirAsync(
        AnalisisResultado resultado,
        ISeries[] pieSeries,
        ISeries[] columnSeries,
        Axis[] xAxes,
        PrediccionResultado? prediccion = null,
        ISeries[]? lineSeriesPrediccion = null,
        Axis[]? xAxesPrediccion = null,
        CancellationToken ct = default)
    {
        await EnsureFontResolverAsync();

        var path = await Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            var imagenDona = RenderPie(pieSeries);
            var imagenBarras = RenderCartesian(columnSeries, xAxes);
            var imagenPrediccion = prediccion is not null && lineSeriesPrediccion is { Length: > 0 }
                ? RenderCartesian(
                    lineSeriesPrediccion,
                    xAxesPrediccion ??
                    [
                        new Axis
                        {
                            Labels = ["Año 1", "Año 2", "Año 3", "Año 4", "Año 5"]
                        }
                    ])
                : [];

            var filePath = Path.Combine(
                FileSystem.CacheDirectory,
                $"MoneyTrack_Reporte_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");

            using var document = new PdfDocument();

            var page1 = document.AddPage();
            page1.Size = PdfSharpCore.PageSize.A4;
            using (var gfx = XGraphics.FromPdfPage(page1))
            {
                var fontTitle = new XFont("OpenSans", 18, XFontStyle.Bold);
                var fontH = new XFont("OpenSans", 13, XFontStyle.Bold);
                var font = new XFont("OpenSans", 10, XFontStyle.Regular);
                var fontSmall = new XFont("OpenSans", 9, XFontStyle.Regular);
                var brand = XColor.FromArgb(0x04, 0x6C, 0x4E);
                var muted = XColor.FromArgb(0x64, 0x74, 0x8B);

                double y = 40;
                gfx.DrawString("MoneyTrack · Reporte financiero", fontTitle, new XSolidBrush(brand), 40, y);
                y += 24;
                gfx.DrawString(
                    $"Periodo: {resultado.PeriodoEtiqueta} · {DateTime.Now:dd MMM yyyy HH:mm}",
                    fontSmall, new XSolidBrush(muted), 40, y);
                y += 28;

                gfx.DrawString("Resumen", fontH, XBrushes.Black, 40, y);
                y += 20;
                y = DrawLine(gfx, font, 40, y, $"Tasa de ahorro: {resultado.TasaAhorro:0.0}%");
                y = DrawLine(gfx, font, 40, y, $"Ingresos: ${resultado.TotalIngresos:N2}");
                y = DrawLine(gfx, font, 40, y, $"Gastos: ${resultado.TotalGastos:N2}");
                y = DrawLine(gfx, font, 40, y, $"Ahorros: ${resultado.TotalAhorros:N2}");
                y = DrawLine(gfx, font, 40, y, $"Balance disponible: ${resultado.Balance:N2}");
                y = DrawLine(gfx, font, 40, y, $"Promedio diario: ${resultado.PromedioDiario:N2}");
                y = DrawLine(gfx, font, 40, y, $"Meta diaria: ${resultado.MetaDiaria:N2}");
                y += 10;

                gfx.DrawString("Desglose de gastos", fontH, XBrushes.Black, 40, y);
                y += 16;
                y = DrawImage(gfx, page1, imagenDona, 40, y, 280);

                foreach (var kv in resultado.GastosPorCategoria.OrderByDescending(x => x.Value).Take(12))
                {
                    var pct = resultado.TotalGastos <= 0 ? 0 : (double)(kv.Value / resultado.TotalGastos) * 100;
                    y = DrawLine(gfx, font, 40, y, $"{kv.Key}: ${kv.Value:N2} ({pct:0.#}%)");
                }
            }

            var page2 = document.AddPage();
            page2.Size = PdfSharpCore.PageSize.A4;
            using (var gfx = XGraphics.FromPdfPage(page2))
            {
                var fontH = new XFont("OpenSans", 13, XFontStyle.Bold);
                var font = new XFont("OpenSans", 10, XFontStyle.Regular);

                double y = 40;
                gfx.DrawString("Flujo neto mensual", fontH, XBrushes.Black, 40, y);
                y += 16;
                y = DrawImage(gfx, page2, imagenBarras, 40, y, 360);

                var flujo = resultado.FlujoMensual.LastOrDefault();
                var neto = flujo.Ingresos - flujo.Gastos - flujo.Ahorros;
                y = DrawLine(gfx, font, 40, y,
                    neto >= 0
                        ? $"Disponible del mes reciente: ${neto:N2}"
                        : $"Déficit del mes reciente: ${Math.Abs(neto):N2}");

                if (resultado.AlertasPresupuesto.Count > 0)
                {
                    y += 12;
                    gfx.DrawString(
                        "Alertas de presupuesto",
                        fontH,
                        new XSolidBrush(XColor.FromArgb(0xB9, 0x1C, 0x1C)),
                        40, y);
                    y += 18;
                    foreach (var a in resultado.AlertasPresupuesto)
                        y = DrawLine(gfx, font, 40, y, $"• {a.Mensaje}");
                }
            }

            if (prediccion is not null)
            {
                var page3 = document.AddPage();
                page3.Size = PdfSharpCore.PageSize.A4;
                using var gfx = XGraphics.FromPdfPage(page3);
                var fontH = new XFont("OpenSans", 13, XFontStyle.Bold);
                var font = new XFont("OpenSans", 10, XFontStyle.Regular);
                var brand = XColor.FromArgb(0x04, 0x6C, 0x4E);

                double y = 40;
                gfx.DrawString("Predicción multi-escenario (5 años)", fontH, new XSolidBrush(brand), 40, y);
                y += 22;
                y = DrawLine(gfx, font, 40, y, prediccion.ResumenGeneral);
                y += 8;
                y = DrawLine(gfx, font, 40, y, $"Pesimista: {prediccion.Pesimista.PatrimonioFormateado}");
                y = DrawLine(gfx, font, 40, y, prediccion.Pesimista.ResumenCorto);
                y = DrawLine(gfx, font, 40, y, $"Realista: {prediccion.Realista.PatrimonioFormateado}");
                y = DrawLine(gfx, font, 40, y, prediccion.Realista.ResumenCorto);
                y = DrawLine(gfx, font, 40, y, $"Optimista: {prediccion.Optimista.PatrimonioFormateado}");
                y = DrawLine(gfx, font, 40, y, prediccion.Optimista.ResumenCorto);
                y += 8;
                y = DrawLine(gfx, font, 40, y, prediccion.ImpactoCategoriaTexto);

                if (!string.IsNullOrWhiteSpace(prediccion.AlertaQuiebre))
                {
                    y += 10;
                    gfx.DrawString(
                        "Punto de quiebre",
                        fontH,
                        new XSolidBrush(XColor.FromArgb(0xB9, 0x1C, 0x1C)),
                        40, y);
                    y += 18;
                    y = DrawLine(gfx, font, 40, y, prediccion.AlertaQuiebre!);
                }

                y += 10;
                gfx.DrawString("Patrimonio proyectado por año", fontH, XBrushes.Black, 40, y);
                y += 16;
                DrawImage(gfx, page3, imagenPrediccion, 40, y, 480);
            }

            document.Save(filePath);
            return filePath;
        }, ct);

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "Reporte MoneyTrack",
            File = new ShareFile(path)
        });

        return path;
    }

    private static double DrawLine(XGraphics gfx, XFont font, double x, double y, string text)
    {
        // Envolver texto largo básico
        if (text.Length > 95)
        {
            var corte = text.LastIndexOf(' ', 95);
            if (corte < 40) corte = 95;
            gfx.DrawString(text[..corte].Trim(), font, XBrushes.Black, x, y);
            gfx.DrawString(text[corte..].Trim(), font, XBrushes.Black, x, y + 14);
            return y + 30;
        }

        gfx.DrawString(text, font, XBrushes.Black, x, y);
        return y + 16;
    }

    private static double DrawImage(XGraphics gfx, PdfPage page, byte[] png, double x, double y, double width)
    {
        if (png.Length == 0) return y;

        using var img = XImage.FromStream(() => new MemoryStream(png));
        var ratio = img.PixelHeight / (double)Math.Max(img.PixelWidth, 1);
        var height = width * ratio;
        var maxHeight = page.Height - 40 - y;
        if (height > maxHeight)
            height = Math.Max(60, maxHeight);

        gfx.DrawImage(img, x, y, width, height);
        return y + height + 12;
    }

    private static async Task EnsureFontResolverAsync()
    {
        if (Interlocked.Exchange(ref _fontResolverReady, 1) == 1)
            return;

        await using var fontStream = await FileSystem.OpenAppPackageFileAsync("OpenSans-Regular.ttf");
        using var ms = new MemoryStream();
        await fontStream.CopyToAsync(ms);
        GlobalFontSettings.FontResolver = new AppFontResolver(ms.ToArray());
    }

    private static byte[] RenderPie(ISeries[] series)
    {
        if (series.Length == 0) return [];

        var chart = new SKPieChart
        {
            Width = 600,
            Height = 400,
            Series = series
        };

        using var image = chart.GetImage();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data?.ToArray() ?? [];
    }

    private static byte[] RenderCartesian(ISeries[] series, Axis[] xAxes)
    {
        if (series.Length == 0) return [];

        var chart = new SKCartesianChart
        {
            Width = 800,
            Height = 420,
            Series = series,
            XAxes = xAxes,
            YAxes =
            [
                new Axis
                {
                    Labeler = v => $"${v:N0}",
                    LabelsPaint = new SolidColorPaint(SKColors.Gray)
                }
            ]
        };

        using var image = chart.GetImage();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data?.ToArray() ?? [];
    }

    private sealed class AppFontResolver : IFontResolver
    {
        private readonly byte[] _font;

        public AppFontResolver(byte[] font) => _font = font;

        public string DefaultFontName => "OpenSans";

        public byte[] GetFont(string faceName) => _font;

        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
            => new("OpenSans");
    }
}
