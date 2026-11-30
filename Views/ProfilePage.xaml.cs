using MoneyTrackApp.Helpers;
using MoneyTrackApp.ViewModels;

namespace MoneyTrackApp.Views;

public partial class ProfilePage : ContentPage
{
    public ProfilePage() : this(ServiceHelper.GetService<ProfileViewModel>())
    {
    }

    public ProfilePage(ProfileViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
