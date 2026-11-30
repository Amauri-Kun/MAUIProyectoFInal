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

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!_vm.EstaEjecutando && _vm.Progreso < 1)
            await _vm.EjecutarCommand.ExecuteAsync(null);
    }
}
