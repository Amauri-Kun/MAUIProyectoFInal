using MoneyTrackApp.Helpers;
using MoneyTrackApp.ViewModels;

namespace MoneyTrackApp.Views;

public partial class PresupuestosPage : ContentPage
{
    private readonly PresupuestosViewModel _vm;

    public PresupuestosPage() : this(ServiceHelper.GetService<PresupuestosViewModel>())
    {
    }

    public PresupuestosPage(PresupuestosViewModel vm)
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