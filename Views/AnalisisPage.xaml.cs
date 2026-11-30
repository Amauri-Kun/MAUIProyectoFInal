using MoneyTrackApp.Helpers;
using MoneyTrackApp.ViewModels;

namespace MoneyTrackApp.Views;

public partial class AnalisisPage : ContentPage
{
    public AnalisisPage() : this(ServiceHelper.GetService<AnalisisViewModel>())
    {
    }

    public AnalisisPage(AnalisisViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}