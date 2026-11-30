using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.UI.ViewManagement;

namespace FoodHub.Controls;

/// <summary>Native basket action with supplied artwork and labeled quantity and currency columns.</summary>
public sealed partial class BasketSummaryButton : UserControl
{
    private readonly AccessibilitySettings _accessibility = new();
    private readonly UISettings _uiSettings = new();
    private bool _sizing;
    private int _quantity;
    private decimal _total;
    private string _currency = "LKR";

    /// <summary>Raised when the native button is activated with pointer, keyboard or assistive technology.</summary>
    public event RoutedEventHandler? Click;

    /// <summary>Creates the artwork presentation and observes high-contrast preferences only while loaded.</summary>
    public BasketSummaryButton()
    {
        InitializeComponent();
        // AccessibilitySettings.HighContrastChanged requires a UWP event context in unpackaged desktop apps.
        // UISettings color notifications work in WinUI desktop windows and also cover contrast-theme changes.
        Loaded += (_, _) => { _uiSettings.ColorValuesChanged += ColorsChanged; ApplyAppearance(); };
        Unloaded += (_, _) => _uiSettings.ColorValuesChanged -= ColorsChanged;
    }

    /// <summary>Updates visible labels and the accessible action name without replacing the button's content tree.</summary>
    /// <param name="quantity">Total confirmed units in the basket.</param>
    /// <param name="total">The store-currency total, including the applicable delivery fee.</param>
    /// <param name="currency">The store currency code; null uses the demonstration default, LKR.</param>
    public void SetSummary(int quantity, decimal total, string? currency)
    {
        _quantity = quantity;
        _total = total;
        _currency = currency ?? "LKR";
        ItemCount.Text = $"{quantity:N0}";
        CurrencyLabel.Text = _currency;
        TotalPrice.Text = $"{total:N2}";
        var itemDescription = quantity == 1 ? "1 item" : $"{quantity:N0} items";
        var formattedTotal = $"{_currency} {total:N2}";
        AutomationProperties.SetName(ActionButton, $"View basket, {itemDescription}, total {formattedTotal}");
        ToolTipService.SetToolTip(ActionButton, $"View basket · {itemDescription} · {formattedTotal}");
        UpdateSize();
    }

    /// <summary>Marshals Windows color notifications back to the loaded control's UI thread.</summary>
    private void ColorsChanged(UISettings sender, object args) => DispatcherQueue.TryEnqueue(() =>
    {
        if (IsLoaded) ApplyAppearance();
    });

    /// <summary>Uses the standard system button and inherited text colors when decorative artwork would conflict with high contrast.</summary>
    private void ApplyAppearance()
    {
        var highContrast = _accessibility.HighContrast;
        ActionButton.Style = highContrast ? null : (Style)Resources["ArtworkButtonStyle"];
        BaseImage.Visibility = BasketImage.Visibility = highContrast ? Visibility.Collapsed : Visibility.Visible;
        foreach (var label in new[] { ItemsLabel, ItemCount, CurrencyLabel, TotalPrice })
        {
            if (highContrast) label.ClearValue(TextBlock.ForegroundProperty);
            else label.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 16, 16, 16));
        }
        // System text colors remain readable when the decorative green surface is removed.
        Divider.Background = highContrast ? (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"]
            : new SolidColorBrush(Windows.UI.Color.FromArgb(255, 56, 131, 45));
        SetSummary(_quantity, _total, _currency);
    }

    /// <summary>Remeasures the artwork when a value, currency label or Windows text scale changes.</summary>
    private void Caption_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateSize();

    /// <summary>Grows proportionally for long totals/text scaling, preserving the circle and leaving both labels untrimmed.</summary>
    private void UpdateSize()
    {
        if (_sizing || Artwork is null || CountColumn is null || PriceColumn is null) return;
        _sizing = true;
        try
        {
            if (_accessibility.HighContrast)
            {
                Artwork.Width = Artwork.Height = double.NaN; Caption.Margin = new Thickness(4);
                return;
            }
            // Measure both complete columns independently of the bar, including labels at the current text scale.
            CountColumn.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            PriceColumn.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var captionWidth = CountColumn.DesiredSize.Width + PriceColumn.DesiredSize.Width + 18;
            var captionHeight = Math.Max(CountColumn.DesiredSize.Height, PriceColumn.DesiredSize.Height);
            const double aspect = 1176.0 / 401.0;
            var width = Math.Ceiling(Math.Max(260, Math.Max(captionWidth / 0.58, captionHeight / 0.52 * aspect)));
            var height = width / aspect;
            Artwork.Width = width; Artwork.Height = height;
            Caption.Margin = new Thickness(width * 0.37, 0, width * 0.05, 0);
            BasketImage.Width = BasketImage.Height = height * 0.5;
            BasketImage.Margin = new Thickness(width * 200.0 / 1176.0 - BasketImage.Width / 2, height * 0.25, 0, 0);
        }
        finally { _sizing = false; }
    }

    /// <summary>Forwards the real button's accessible activation to the containing page.</summary>
    private void Action_Click(object sender, RoutedEventArgs e) => Click?.Invoke(this, e);
}