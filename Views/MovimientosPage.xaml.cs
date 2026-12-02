using MoneyTrackApp.Helpers;
using MoneyTrackApp.ViewModels;

namespace MoneyTrackApp.Views;

public partial class MovimientosPage : ContentPage
{
    private readonly MovimientosViewModel _vm;

    public MovimientosPage() : this(ServiceHelper.GetService<MovimientosViewModel>())
    {
    }

    public MovimientosPage(MovimientosViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CargarCommand.ExecuteAsync(null);
    }
}
