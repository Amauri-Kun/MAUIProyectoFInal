namespace MoneyTrackApp.Controls;

public partial class BottomNavBar : ContentView
{
    public static readonly BindableProperty ActiveTabProperty =
        BindableProperty.Create(nameof(ActiveTab), typeof(string), typeof(BottomNavBar), "Inicio", propertyChanged: OnActiveTabChanged);

    public string ActiveTab
    {
        get => (string)GetValue(ActiveTabProperty);
        set => SetValue(ActiveTabProperty, value);
    }

    public BottomNavBar()
    {
        InitializeComponent();
        UpdateTabColors("Inicio");
    }

    private static void OnActiveTabChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is BottomNavBar navBar && newValue is string tab)
            navBar.UpdateTabColors(tab);
    }

    private void UpdateTabColors(string activeTab)
    {
        var activeColor = Color.FromArgb("#046C4E");
        var inactiveColor = Color.FromArgb("#374151");

        SetStyle(IconInicio, TextInicio, activeTab == "Inicio", activeColor, inactiveColor);
        SetStyle(IconMovimientos, TextMovimientos, activeTab == "Movimientos", activeColor, inactiveColor);
        SetStyle(IconPresupuestos, TextPresupuestos, activeTab == "Presupuestos", activeColor, inactiveColor);
        SetStyle(IconAnalisis, TextAnalisis, activeTab == "Analisis", activeColor, inactiveColor);
    }

    private void SetStyle(Label icon, Label text, bool isActive, Color active, Color inactive)
    {
        icon.TextColor = isActive ? active : inactive;
        text.TextColor = isActive ? active : inactive;
        text.FontAttributes = isActive ? FontAttributes.Bold : FontAttributes.None;
    }

    private async void OnInicioTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("//DashboardPage");
    private async void OnMovimientosTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("//MovimientosPage");
    private async void OnPresupuestosTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("//PresupuestosPage");
    private async void OnAnalisisTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("//AnalisisPage");

    private async void OnAgregarTapped(object? sender, TappedEventArgs e)
    {
        // await Shell.Current.GoToAsync(nameof(Views.MovimientoFormPage));
        await Task.CompletedTask;
    }
}