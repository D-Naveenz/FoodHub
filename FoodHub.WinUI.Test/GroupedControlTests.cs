using Dhara.Extensions.WinUI.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Windows.Foundation;

namespace FoodHub.WinUI.Test;

/// <summary>Exercises reusable controls on the native dispatcher without starting FoodHub or accessing SQL.</summary>
[TestClass]
[DoNotParallelize]
public sealed class GroupedControlTests
{
    /// <summary>Verifies joined geometry, stretch allocation, dynamic visibility, RTL and orientation.</summary>
    [TestMethod]
    public Task GroupJoinsMixedControlsAndRecalculates() => WinUITestSupport.OnDispatcher(() =>
    {
        var group = new ControlGroup { CornerRadius = new CornerRadius(8) };
        var first = new Button { Width = 40, Height = 32, BorderThickness = new Thickness(1) };
        var middle = new TextBox { BorderThickness = new Thickness(1) };
        var last = new ToggleButton { Width = 40, BorderThickness = new Thickness(1) };
        ControlGroup.SetIsStretch(middle, true);
        group.Children.Add(first); group.Children.Add(middle); group.Children.Add(last);
        Layout(group, 240, 40);
        Assert.AreEqual(new CornerRadius(8, 0, 0, 8), first.CornerRadius);
        Assert.AreEqual(new CornerRadius(0), middle.CornerRadius);
        Assert.AreEqual(new CornerRadius(0, 8, 8, 0), last.CornerRadius);
        Assert.AreEqual(162, middle.ActualWidth, 0.1);
        Assert.AreEqual(40, last.ActualHeight, 0.1);
        last.Visibility = Visibility.Collapsed;
        Layout(group, 240, 40);
        Assert.AreEqual(new CornerRadius(0, 8, 8, 0), middle.CornerRadius);
        group.FlowDirection = FlowDirection.RightToLeft;
        Layout(group, 240, 40);
        Assert.AreEqual(new CornerRadius(0, 8, 8, 0), first.CornerRadius);
        group.Orientation = Orientation.Vertical;
        Layout(group, 240, 160);
        Assert.AreEqual(new CornerRadius(8, 8, 0, 0), first.CornerRadius);
        Assert.AreEqual(new CornerRadius(0, 0, 8, 8), middle.CornerRadius);
        group.Children.Clear(); Layout(group, 240, 160);
        return Task.CompletedTask;
    });

    /// <summary>Verifies independent groups share remaining space and return removed controls with their binding intact.</summary>
    [TestMethod]
    public Task GroupRestoresBindingsAndSharesStretchSpace() => WinUITestSupport.OnDispatcher(() =>
    {
        var source = new Border { CornerRadius = new CornerRadius(11) };
        var first = new Button { VerticalAlignment = VerticalAlignment.Bottom };
        first.SetBinding(Control.CornerRadiusProperty, new Binding { Source = source, Path = new PropertyPath("CornerRadius") });
        var second = new TextBox();
        var group = new ControlGroup();
        ControlGroup.SetIsStretch(first, true); ControlGroup.SetIsStretch(second, true);
        group.Children.Add(first); group.Children.Add(second);
        Layout(group, 250, 40);
        Assert.AreEqual(first.ActualWidth, second.ActualWidth, 0.1);
        group.Children.Remove(first); Layout(group, 250, 40);
        Assert.IsNotNull(first.GetBindingExpression(Control.CornerRadiusProperty));
        Assert.AreEqual(new CornerRadius(11), first.CornerRadius);
        Assert.AreEqual(VerticalAlignment.Bottom, first.VerticalAlignment);
        group.Children.Clear(); Layout(group, 250, 40);
        return Task.CompletedTask;
    });

    /// <summary>Verifies the real default template, native numeric engine, accessible steppers and clear-button removal.</summary>
    [TestMethod]
    public Task NumberFieldUsesNativePartsWithoutClearButton() => WinUITestSupport.OnDispatcher(async () =>
    {
        var field = new NumberField { Width = 240, Minimum = 0, Maximum = 10, Value = 4.5, SmallChange = 0.5 };
        AutomationProperties.SetName(field, "Amount");
        var resourceErrors = new List<string>();
        void ResourceFailed(DebugSettings sender, XamlResourceReferenceFailedEventArgs args) => resourceErrors.Add(args.Message);
        Application.Current.DebugSettings.IsXamlResourceReferenceTracingEnabled = true;
        Application.Current.DebugSettings.XamlResourceReferenceFailed += ResourceFailed;
        var window = new Window { Content = field };
        try
        {
            window.Activate(); await WinUITestSupport.NextTurn();
            field.ApplyTemplate(); field.UpdateLayout();
            var input = Find<TextBox>(field, "InputBox");
            Assert.IsNotNull(input, "Dhara's default template must load automatically from Generic.xaml.");
            input.ApplyTemplate();
            Assert.IsNull(Find<Button>(input, "DeleteButton"));
            Assert.AreEqual(1, Find<Grid>(input, "")!.ColumnDefinitions.Count, "The clear button must not leave an empty layout column.");
            var up = Find<RepeatButton>(field, "UpSpinButton");
            var down = Find<RepeatButton>(field, "DownSpinButton");
            Assert.IsNotNull(up); Assert.IsNotNull(down);
            Assert.IsFalse(string.IsNullOrEmpty(AutomationProperties.GetName(up)));
            Assert.IsInstanceOfType<NumberBoxAutomationPeer>(FrameworkElementAutomationPeer.CreatePeerForElement(field));
            Invoke(up); Assert.AreEqual(5, field.Value);
            Invoke(down); Assert.AreEqual(4.5, field.Value);
            field.NumberFormatter = new Windows.Globalization.NumberFormatting.DecimalFormatter { FractionDigits = 2 };
            Assert.AreEqual(field.NumberFormatter.FormatDouble(field.Value), input.Text);
            input.Text = "invalid"; Invoke(up); Assert.AreEqual(5, field.Value);
            field.AcceptsExpression = true;
            input.Text = "2 + 3"; Invoke(up); Assert.AreEqual(5.5, field.Value);
            var source = new NumberBox { Value = 6 };
            field.SetBinding(NumberBox.ValueProperty, new Binding { Source = source, Path = new PropertyPath("Value"), Mode = BindingMode.TwoWay });
            Invoke(up); Assert.AreEqual(6.5, source.Value);
            field.Value = 10; Assert.IsFalse(up.IsEnabled);
            field.Value = 0; Assert.IsFalse(down.IsEnabled);
            field.Value = double.NaN; Assert.IsTrue(double.IsNaN(field.Value));
            foreach (var mode in Enum.GetValues<NumberBoxSpinButtonPlacementMode>())
            {
                field.SpinButtonPlacementMode = mode;
                field.Value = 3;
                input.Focus(FocusState.Programmatic); input.Text = "7";
                field.UpdateLayout();
                Assert.IsNull(Find<Button>(input, "DeleteButton"));
            }
            field.SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline;
            field.IsEnabled = false; Assert.IsFalse(up.IsEnabled);
            field.IsEnabled = true;
            // A newly applied template must reconnect native handlers exactly once.
            var template = field.Template;
            field.Template = null; field.ApplyTemplate();
            await WinUITestSupport.NextTurn();
            field.Template = template; field.ApplyTemplate();
            field.Value = 2; Invoke(Find<RepeatButton>(field, "UpSpinButton")!); Assert.AreEqual(2.5, field.Value);
        }
        catch (Exception error)
        {
            throw new AssertFailedException($"Native NumberField failed: {error}\nResource diagnostics: {string.Join("; ", resourceErrors)}");
        }
        finally
        {
            Application.Current.DebugSettings.XamlResourceReferenceFailed -= ResourceFailed;
            Application.Current.DebugSettings.IsXamlResourceReferenceTracingEnabled = false;
            window.Close();
        }
    });

    private static void Layout(ControlGroup group, double width, double height)
    {
        group.InvalidateMeasure(); group.Measure(new Size(width, height)); group.Arrange(new Rect(0, 0, width, height));
    }
    private static void Invoke(RepeatButton button)
    {
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(button);
        ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)).Invoke();
    }
    private static T? Find<T>(DependencyObject root, string name) where T : FrameworkElement
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match && match.Name == name) return match;
            if (Find<T>(child, name) is { } found) return found;
        }
        return null;
    }
}