using MoneyTrackApp.Helpers;
using MoneyTrackApp.ViewModels;

namespace MoneyTrackApp.Views;

public partial class DashboardPage : ContentPage
{
    private readonly DashboardViewModel _vm;

    public DashboardPage() : this(ServiceHelper.GetService<DashboardViewModel>())
    {
    }

    public DashboardPage(DashboardViewModel vm)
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
