using Microsoft.UI.Xaml.Controls;

namespace Dhara.Extensions.WinUI.Controls;

/// <summary>A native NumberBox with joined decrement, editable value, and increment controls and no text-clear button.</summary>
/// <remarks>Numeric parsing, validation, keyboard input, formatting, and automation remain owned by NumberBox.</remarks>
public sealed partial class NumberField : NumberBox
{
    private TextBox? _input;

    /// <summary>Creates an inline stepper. Set SpinButtonPlacementMode to Hidden or Compact for the native alternatives.</summary>
    public NumberField()
    {
        DefaultStyleKey = typeof(NumberField);
        // NumberBox supplies a native resource URI. Point the derived control at
        // Dhara's dictionary as well as changing the style key, including unpackaged hosts.
        DefaultStyleResourceUri = new Uri("ms-appx:///Dhara.Extensions.WinUI/Themes/Generic.xaml");
        SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline;
        // InputScope is a single-parent WinRT object. Release the old template's
        // reference before another InputBox is constructed, even when callers
        // keep a reference to the old visual (for example accessibility tools).
        RegisterPropertyChangedCallback(TemplateProperty, (_, _) => _input?.ClearValue(TextBox.InputScopeProperty));
    }

    /// <summary>Lets NumberBox reconnect its native handlers and retains only its documented input template part.</summary>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _input = GetTemplateChild("InputBox") as TextBox;
    }
}