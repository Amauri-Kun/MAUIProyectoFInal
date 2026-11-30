using MoneyTrackApp.Helpers;
using MoneyTrackApp.ViewModels;

namespace MoneyTrackApp.Views;

public partial class MovimientoFormPage : ContentPage, IQueryAttributable
{
    private readonly MovimientoFormViewModel _vm;

    public MovimientoFormPage() : this(ServiceHelper.GetService<MovimientoFormViewModel>())
    {
    }

    public MovimientoFormPage(MovimientoFormViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
        => _vm.ApplyQueryAttributes(query);

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CargarCommand.ExecuteAsync(null);
    }
}
