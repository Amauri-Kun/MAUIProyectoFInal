using MoneyTrackApp.Helpers;
using MoneyTrackApp.ViewModels;

namespace MoneyTrackApp.Views;

public partial class CuentaFormPage : ContentPage, IQueryAttributable
{
    private readonly CuentaFormViewModel _vm;

    public CuentaFormPage() : this(ServiceHelper.GetService<CuentaFormViewModel>())
    {
    }

    public CuentaFormPage(CuentaFormViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
        => _vm.ApplyQueryAttributes(query);
}
