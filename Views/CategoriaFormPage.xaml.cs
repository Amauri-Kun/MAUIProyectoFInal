using MoneyTrackApp.Helpers;
using MoneyTrackApp.ViewModels;

namespace MoneyTrackApp.Views;

public partial class CategoriaFormPage : ContentPage, IQueryAttributable
{
    private readonly CategoriaFormViewModel _vm;

    public CategoriaFormPage() : this(ServiceHelper.GetService<CategoriaFormViewModel>())
    {
    }

    public CategoriaFormPage(CategoriaFormViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
        => _vm.ApplyQueryAttributes(query);
}
