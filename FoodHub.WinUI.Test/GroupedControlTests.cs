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
    /// <summary>Verifies trailing reveals, natural sizing restoration, reverse motion and interrupted reuse.</summary>
    [TestMethod]
    public Task GroupTransitionRestoresGeometryAfterForwardReverseAndReset() => WinUITestSupport.OnDispatcher(async () =>
    {
        var add = new Button { Content = "Add to cart", Width = 120, Height = 32 };
        var confirm = new Button { Content = "Confirm", Width = 80, Height = 32 };
        var cancel = new Button { Content = "Cancel", Width = 48, Height = 32 };
        var compact = new ControlGroup(); compact.Children.Add(add);
        var expanded = new ControlGroup(); expanded.Children.Add(confirm); expanded.Children.Add(cancel);
        var root = new StackPanel(); root.Children.Add(compact); root.Children.Add(expanded);
        var window = new Window { Content = root };
        using var transition = new ControlGroupTransition(compact, expanded);
        try
        {
            window.Activate(); await WinUITestSupport.NextTurn(); root.UpdateLayout();
            var original = new RectangleGeometry { Rect = new Rect(0, 0, 48, 32) };
            cancel.Clip = original;
            var pending = transition.AnimateAsync(true, TimeSpan.FromMilliseconds(400));
            if (new Windows.UI.ViewManagement.UISettings().AnimationsEnabled)
            {
                Assert.AreEqual(120, confirm.Width);
                Assert.AreEqual(0, cancel.Width);
                Assert.AreEqual(0, ((ScaleTransform)((RectangleGeometry)cancel.Clip).Transform).ScaleX);
                await Task.Delay(100); root.UpdateLayout();
                Assert.IsTrue(cancel.ActualWidth > 0 && cancel.ActualWidth < 48, "The trailing button must unfold through intermediate sizes.");
                Assert.IsTrue(confirm.ActualWidth > 80 && confirm.ActualWidth < 120, "The shared button must morph while the new button unfolds.");
            }
            await pending;
            Assert.AreEqual(120, add.Width); Assert.AreEqual(80, confirm.Width);
            Assert.AreEqual(48, cancel.Width);
            Assert.AreSame(original, cancel.Clip);
            await transition.AnimateAsync(false, TimeSpan.FromMilliseconds(100));
            Assert.AreEqual(120, add.Width); Assert.AreEqual(80, confirm.Width);
            Assert.AreSame(original, cancel.Clip);
            pending = transition.AnimateAsync(true, TimeSpan.FromSeconds(1));
            transition.Reset();
            try { await pending; } catch (OperationCanceledException) { /* Reset is an expected interruption. */ }
            Assert.AreEqual(120, add.Width); Assert.AreEqual(80, confirm.Width);
            Assert.AreSame(original, cancel.Clip);
            await transition.AnimateAsync(true, TimeSpan.Zero);
            Assert.AreSame(original, cancel.Clip);
        }
        finally { window.Close(); }
    });

    /// <summary>Verifies joined geometry, stretch allocation, dynamic visibility, RTL and orientation.</summary>
    [TestMethod]
    public Task GroupJoinsMixedControlsAndRecalculates() => WinUITestSupport.OnDispatcher(async () =>
    {
        var group = new ControlGroup { CornerRadius = new CornerRadius(8) };
        var first = new Button { Width = 40, Height = 32, BorderThickness = new Thickness(1) };
        var middle = new TextBox { BorderThickness = new Thickness(1) };
        var last = new ToggleButton { Width = 40, BorderThickness = new Thickness(1) };
        ControlGroup.SetIsStretch(middle, true);
        group.Children.Add(first); group.Children.Add(middle); group.Children.Add(last);
        var window = new Window { Content = group };
        try
        {
            window.Activate(); await WinUITestSupport.NextTurn();
            Layout(group, 240, 40);
            Assert.AreEqual(new CornerRadius(8, 0, 0, 8), first.CornerRadius);
            Assert.AreEqual(new CornerRadius(0), middle.CornerRadius);
            Assert.AreEqual(new CornerRadius(0, 8, 8, 0), last.CornerRadius);
            // Loaded controls round their edges to physical pixels at the display scale.
            Assert.AreEqual(162, middle.ActualWidth, 1);
            Assert.AreEqual(40, last.ActualHeight, 1);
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
        }
        finally { window.Close(); }
    });

    /// <summary>Verifies independent groups share remaining space and return removed controls with their binding intact.</summary>
    [TestMethod]
    public Task GroupRestoresBindingsAndSharesStretchSpace() => WinUITestSupport.OnDispatcher(async () =>
    {
        var source = new Border { CornerRadius = new CornerRadius(11) };
        var first = new Button { VerticalAlignment = VerticalAlignment.Bottom };
        first.SetBinding(Control.CornerRadiusProperty, new Binding { Source = source, Path = new PropertyPath("CornerRadius") });
        var second = new TextBox();
        var group = new ControlGroup();
        ControlGroup.SetIsStretch(first, true); ControlGroup.SetIsStretch(second, true);
        group.Children.Add(first); group.Children.Add(second);
        var window = new Window { Content = group };
        try
        {
            window.Activate(); await WinUITestSupport.NextTurn();
            Layout(group, 250, 40);
            Assert.AreEqual(first.ActualWidth, second.ActualWidth, 1);
            group.Children.Remove(first); Layout(group, 250, 40);
            Assert.IsNotNull(first.GetBindingExpression(Control.CornerRadiusProperty));
            Assert.AreEqual(new CornerRadius(11), first.CornerRadius);
            Assert.AreEqual(VerticalAlignment.Bottom, first.VerticalAlignment);
            group.Children.Clear(); Layout(group, 250, 40);
        }
        finally { window.Close(); }
    });

    /// <summary>Shares input focus borders, restores removed inputs' neighbors, and leaves action-only groups native.</summary>
    [TestMethod]
    public Task InputFocusBordersStayInsideInputGroups() => WinUITestSupport.OnDispatcher(async () =>
    {
        var customBrush = new SolidColorBrush(Microsoft.UI.Colors.Blue);
        var action = new Button { Content = "Action", BorderBrush = customBrush, BorderThickness = new Thickness(3) };
        var hoverBrush = new SolidColorBrush(Microsoft.UI.Colors.Green);
        action.Resources["ButtonBorderBrushPointerOver"] = hoverBrush;
        var input = new TextBox { Text = "5" };
        var group = new ControlGroup(); group.Children.Add(action); group.Children.Add(input);
        var confirm = new Button { Content = "Confirm" };
        var cancel = new Button { Content = "Cancel" };
        var actions = new ControlGroup(); actions.Children.Add(confirm); actions.Children.Add(cancel);
        var root = new StackPanel(); root.Children.Add(group); root.Children.Add(actions);
        var window = new Window { Content = root };
        try
        {
            window.Activate(); await WinUITestSupport.NextTurn(); root.UpdateLayout();
            Assert.IsTrue(input.Focus(FocusState.Programmatic)); await WinUITestSupport.NextTurn();
            Assert.AreEqual((Thickness)Application.Current.Resources["TextControlBorderThemeThicknessFocused"], action.BorderThickness, FocusTrace(input));
            AssertBrushMatches((Brush)Application.Current.Resources["TextControlBorderBrushFocused"], action.BorderBrush);
            Assert.AreEqual(DependencyProperty.UnsetValue, confirm.ReadLocalValue(Control.BorderBrushProperty));
            Assert.AreEqual(DependencyProperty.UnsetValue, cancel.ReadLocalValue(Control.BorderThicknessProperty));
            confirm.Focus(FocusState.Programmatic); await WinUITestSupport.NextTurn();
            AssertBrushMatches((Brush)Application.Current.Resources["TextControlBorderBrush"], action.BorderBrush);
            group.Children.Remove(input); root.UpdateLayout();
            Assert.AreSame(customBrush, action.BorderBrush);
            Assert.AreEqual(new Thickness(3), action.BorderThickness);
            Assert.IsFalse(action.Resources.Any(pair => Equals(pair.Key, "ButtonBorderBrush")));
            AssertBrushMatches(hoverBrush, (Brush)action.Resources["ButtonBorderBrushPointerOver"]);
        }
        finally { window.Close(); }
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
            Assert.IsInstanceOfType<SymbolIcon>(up.Content);
            Assert.AreEqual(Symbol.Add, ((SymbolIcon)up.Content).Symbol);
            Assert.AreEqual(Symbol.Remove, ((SymbolIcon)down.Content).Symbol);
            input.Focus(FocusState.Programmatic); await WinUITestSupport.NextTurn();
            Assert.AreEqual(2, down.BorderThickness.Bottom, FocusTrace(input));
            AssertBrushMatches((Brush)Application.Current.Resources["TextControlBorderBrushFocused"], up.BorderBrush);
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
        // A real XamlRoot is required for reliable ActualWidth after another test
        // closes a window. Explicit extents keep the host from replacing this constraint.
        group.Width = width; group.Height = height;
        group.InvalidateMeasure(); group.Measure(new Size(width, height)); group.Arrange(new Rect(0, 0, width, height)); group.UpdateLayout();
    }
    private static void Invoke(RepeatButton button)
    {
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(button);
        ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)).Invoke();
    }
    private static void AssertBrushMatches(Brush expected, Brush actual)
    {
        if (expected is LinearGradientBrush gradient)
        {
            Assert.IsInstanceOfType<LinearGradientBrush>(actual);
            var result = (LinearGradientBrush)actual;
            CollectionAssert.AreEqual(gradient.GradientStops.Select(stop => stop.Color).ToArray(), result.GradientStops.Select(stop => stop.Color).ToArray());
        }
        else Assert.AreEqual(((SolidColorBrush)expected).Color, ((SolidColorBrush)actual).Color);
    }
    private static string FocusTrace(TextBox input)
    {
        var nodes = new List<string> { $"Input focus: {input.FocusState}; loaded: {input.IsLoaded}" };
        var node = Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(input.XamlRoot) as DependencyObject;
        while (node is not null)
        {
            nodes.Add(node.GetType().FullName!);
            node = VisualTreeHelper.GetParent(node);
        }
        return string.Join(" -> ", nodes);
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
