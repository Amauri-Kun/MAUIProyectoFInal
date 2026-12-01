using MoneyTrackApp.Helpers;
using MoneyTrackApp.ViewModels;

namespace MoneyTrackApp.Views;

public partial class AnalisisPage : ContentPage
{
    private readonly AnalisisViewModel _vm;

    public AnalisisPage() : this(ServiceHelper.GetService<AnalisisViewModel>())
    {
    }

    public AnalisisPage(AnalisisViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    // Sin auto-ejecutar: análisis y predicción solo por clic del usuario.
}
