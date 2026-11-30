using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Dhara.Extensions.WinUI.Controls;

/// <summary>Joins direct control children into a horizontal or vertical strip with shared border seams.</summary>
/// <remarks>The group temporarily owns child corner radii and cross-axis alignment. Removed children regain their original values and bindings.</remarks>
public sealed class ControlGroup : Panel
{
    private readonly Dictionary<Control, ChildState> _managed = new();

    /// <summary>Identifies the group's layout direction.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation), typeof(Orientation), typeof(ControlGroup), new PropertyMetadata(Orientation.Horizontal, LayoutChanged));
    /// <summary>Identifies the outer corner radii. The default follows WinUI's ControlCornerRadius resource.</summary>
    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
        nameof(CornerRadius), typeof(CornerRadius), typeof(ControlGroup), new PropertyMetadata(new CornerRadius(4), LayoutChanged));
    /// <summary>Identifies children that share the space remaining after content-sized children.</summary>
    public static readonly DependencyProperty IsStretchProperty = DependencyProperty.RegisterAttached(
        "IsStretch", typeof(bool), typeof(ControlGroup), new PropertyMetadata(false, StretchChanged));

    /// <summary>Creates a group without introducing another keyboard focus stop.</summary>
    public ControlGroup()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        ActualThemeChanged += (_, _) => InvalidateMeasure();
        RegisterPropertyChangedCallback(FlowDirectionProperty, (_, _) => InvalidateMeasure());
        // Refresh after focus transitions as well as during layout.
        GotFocus += (_, _) => DispatcherQueue.TryEnqueue(UpdateInputBorders);
        LostFocus += (_, _) => DispatcherQueue.TryEnqueue(UpdateInputBorders);
    }

    /// <summary>Gets or sets the main layout axis.</summary>
    public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }
    /// <summary>Gets or sets the physical outer corner radii.</summary>
    public CornerRadius CornerRadius { get => (CornerRadius)GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
    /// <summary>Gets whether a child shares remaining main-axis space.</summary>
    public static bool GetIsStretch(DependencyObject child) => (bool)child.GetValue(IsStretchProperty);
    /// <summary>Sets whether a child shares remaining main-axis space.</summary>
    public static void SetIsStretch(DependencyObject child, bool value) => child.SetValue(IsStretchProperty, value);

    private static void LayoutChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((ControlGroup)sender).InvalidateMeasure();
    private static void StretchChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(sender) is ControlGroup group) group.InvalidateMeasure();
    }
    private void OnLoaded(object sender, RoutedEventArgs args) { LayoutUpdated += OnLayoutUpdated; InvalidateMeasure(); }
    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        LayoutUpdated -= OnLayoutUpdated;
        foreach (var state in _managed.Values) state.Restore();
        _managed.Clear();
    }
    // UIElementCollection has no collection-changed notification. Measure handles additions;
    // LayoutUpdated also releases removed children when the last child leaves the panel.
    private void OnLayoutUpdated(object? sender, object args)
    {
        ReleaseRemoved();
        UpdateInputBorders();
    }
    private void ReleaseRemoved()
    {
        foreach (var child in _managed.Keys.Where(child => !Children.Contains(child)).ToArray())
        {
            _managed[child].Restore();
            _managed.Remove(child);
        }
    }
    private UIElement[] VisibleChildren() => Children.Where(child => child.Visibility == Visibility.Visible).ToArray();
    private bool Horizontal => Orientation == Orientation.Horizontal;
    private double Main(Size size) => Horizontal ? size.Width : size.Height;
    private double Cross(Size size) => Horizontal ? size.Height : size.Width;
    private Size Dimensions(double main, double cross) => Horizontal ? new(main, cross) : new(cross, main);

    /// <summary>Shares text-input border treatment only with buttons in the same group.</summary>
    private void UpdateInputBorders()
    {
        var inputs = Children.Where(child => child.Visibility == Visibility.Visible && child is TextBox or NumberBox).ToArray();
        var focused = inputs.Any(HasFocusWithin);
        foreach (var state in _managed.Values) state.UpdateInputBorder(inputs.Length > 0, focused, ActualTheme);
    }

    // NumberBox delegates focus to an inner TextBox. Query its own subtree so
    // another window's focus cannot affect this group's border presentation.
    private static bool HasFocusWithin(DependencyObject element)
    {
        if (element is Control control && control.FocusState != FocusState.Unfocused) return true;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
            if (HasFocusWithin(VisualTreeHelper.GetChild(element, i))) return true;
        return false;
    }

    private void Join(UIElement[] children)
    {
        ReleaseRemoved();
        var radius = CornerRadius;
        if (ReadLocalValue(CornerRadiusProperty) == DependencyProperty.UnsetValue &&
            Application.Current.Resources.TryGetValue("ControlCornerRadius", out var themeRadius) && themeRadius is CornerRadius themed)
            radius = themed;
        for (var i = 0; i < children.Length; i++)
        {
            if (children[i] is not Control control) continue;
            if (!_managed.TryGetValue(control, out var state)) _managed.Add(control, state = new ChildState(control));
            var first = i == 0;
            var last = i == children.Length - 1;
            if (Horizontal && FlowDirection == FlowDirection.RightToLeft) (first, last) = (last, first);
            var corners = Horizontal
                ? new CornerRadius(first ? radius.TopLeft : 0, last ? radius.TopRight : 0, last ? radius.BottomRight : 0, first ? radius.BottomLeft : 0)
                : new CornerRadius(first ? radius.TopLeft : 0, first ? radius.TopRight : 0, last ? radius.BottomRight : 0, last ? radius.BottomLeft : 0);
            state.Apply(corners, Horizontal, GetIsStretch(control));
        }
        UpdateInputBorders();
    }

    // Overlap only the common border, not the contents. Native hover/focus drawings remain intact.
    private double Seam(UIElement previous, UIElement next)
    {
        if (previous is not Control a || next is not Control b) return 0;
        if (!Horizontal) return Math.Min(a.BorderThickness.Bottom, b.BorderThickness.Top);
        return FlowDirection == FlowDirection.RightToLeft
            ? Math.Min(a.BorderThickness.Left, b.BorderThickness.Right)
            : Math.Min(a.BorderThickness.Right, b.BorderThickness.Left);
    }

    /// <summary>Measures content-sized children first and divides finite remaining space among stretch children.</summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        var children = VisibleChildren();
        Join(children);
        var seam = Enumerable.Range(1, Math.Max(0, children.Length - 1)).Sum(i => Seam(children[i - 1], children[i]));
        double fixedMain = 0, cross = 0;
        var stretchCount = children.Count(GetIsStretch);
        foreach (var child in children.Where(child => !GetIsStretch(child)))
        {
            child.Measure(Dimensions(double.PositiveInfinity, Cross(availableSize)));
            fixedMain += Main(child.DesiredSize);
            cross = Math.Max(cross, Cross(child.DesiredSize));
        }
        var remaining = double.IsFinite(Main(availableSize)) ? Math.Max(0, Main(availableSize) - fixedMain + seam) : double.PositiveInfinity;
        double stretchMain = 0;
        foreach (var child in children.Where(GetIsStretch))
        {
            child.Measure(Dimensions(remaining / stretchCount, Cross(availableSize)));
            stretchMain += Main(child.DesiredSize);
            cross = Math.Max(cross, Cross(child.DesiredSize));
        }
        return Dimensions(Math.Max(0, fixedMain + stretchMain - seam), cross);
    }

    /// <summary>Arranges joined children without clipping their native focus indicators.</summary>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var children = VisibleChildren();
        var seams = Enumerable.Range(1, Math.Max(0, children.Length - 1)).Sum(i => Seam(children[i - 1], children[i]));
        var fixedMain = children.Where(child => !GetIsStretch(child)).Sum(child => Main(child.DesiredSize));
        var stretchCount = children.Count(GetIsStretch);
        var share = stretchCount == 0 ? 0 : Math.Max(0, Main(finalSize) - fixedMain + seams) / stretchCount;
        double position = 0;
        for (var i = 0; i < children.Length; i++)
        {
            var child = children[i];
            if (i > 0) position -= Seam(children[i - 1], child);
            var length = GetIsStretch(child) ? share : Main(child.DesiredSize);
            child.Arrange(Horizontal ? new Rect(position, 0, length, finalSize.Height) : new Rect(0, position, finalSize.Width, length));
            position += length;
        }
        // WinUI mirrors horizontal arrangement for FlowDirection automatically.
        return finalSize;
    }

    /// <summary>Exposes a named group while leaving interaction and selection to its children.</summary>
    protected override AutomationPeer OnCreateAutomationPeer() => new GroupAutomationPeer(this);

    /// <summary>Announces grouping without inventing selection or input behavior.</summary>
    private sealed class GroupAutomationPeer(ControlGroup owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetClassNameCore() => nameof(ControlGroup);
    }

    /// <summary>Owns temporary grouping values and releases each child with its original bindings and handlers.</summary>
    private sealed class ChildState
    {
        private readonly Control _child;
        private readonly Dictionary<DependencyProperty, (object Local, BindingBase? Binding)> _original = new();
        private readonly long _visibilityToken;
        private readonly long _focusToken;
        private bool? _horizontal;
        private bool _mainStretched;
        private InputBorderState? _inputBorder;
        public ChildState(Control child)
        {
            _child = child;
            foreach (var property in new[] { Control.CornerRadiusProperty, HorizontalAlignmentProperty, VerticalAlignmentProperty, Canvas.ZIndexProperty })
                _original.Add(property, (child.ReadLocalValue(property), child.GetBindingExpression(property)?.ParentBinding));
            _visibilityToken = child.RegisterPropertyChangedCallback(VisibilityProperty, (_, _) =>
            {
                if (Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(child) is ControlGroup group) group.InvalidateMeasure();
            });
            _focusToken = child.RegisterPropertyChangedCallback(Control.FocusStateProperty, (_, _) =>
            {
                if (VisualTreeHelper.GetParent(child) is ControlGroup group) group.UpdateInputBorders();
            });
            child.GotFocus += OnGotFocus;
            child.LostFocus += OnLostFocus;
        }
        public void Apply(CornerRadius radius, bool horizontal, bool stretch)
        {
            if (_child.CornerRadius != radius) _child.CornerRadius = radius;
            if (_horizontal != horizontal || _mainStretched != stretch)
            {
                if (_horizontal.HasValue)
                {
                    RestoreProperty(HorizontalAlignmentProperty);
                    RestoreProperty(VerticalAlignmentProperty);
                }
                _child.SetValue(horizontal ? VerticalAlignmentProperty : HorizontalAlignmentProperty,
                    horizontal ? (object)VerticalAlignment.Stretch : HorizontalAlignment.Stretch);
                // Native Button styles align to the leading edge after loading.
                // A stretch slot must stretch the control too, not merely allocate space.
                if (stretch)
                    _child.SetValue(horizontal ? HorizontalAlignmentProperty : VerticalAlignmentProperty,
                        horizontal ? (object)HorizontalAlignment.Stretch : VerticalAlignment.Stretch);
                _horizontal = horizontal; _mainStretched = stretch;
            }
        }
        private void OnGotFocus(object sender, RoutedEventArgs args)
        {
            if (Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(_child) is ControlGroup group)
            {
                var highest = group.Children.Max(Canvas.GetZIndex);
                Canvas.SetZIndex(_child, highest == int.MaxValue ? highest : highest + 1);
            }
        }
        private void OnLostFocus(object sender, RoutedEventArgs args) => RestoreProperty(Canvas.ZIndexProperty);
        public void UpdateInputBorder(bool hasInput, bool focused, ElementTheme theme)
        {
            if (_child is not ButtonBase button) return;
            if (hasInput)
            {
                _inputBorder ??= new InputBorderState(button);
                _inputBorder.Apply(focused, theme);
            }
            else if (_inputBorder is not null)
            {
                _inputBorder.Restore();
                _inputBorder = null;
            }
        }
        private void RestoreProperty(DependencyProperty property)
        {
            var saved = _original[property];
            if (saved.Binding is not null) _child.SetBinding(property, saved.Binding);
            else if (saved.Local == DependencyProperty.UnsetValue) _child.ClearValue(property);
            else _child.SetValue(property, saved.Local);
        }
        public void Restore()
        {
            _inputBorder?.Restore();
            _child.UnregisterPropertyChangedCallback(VisibilityProperty, _visibilityToken);
            _child.UnregisterPropertyChangedCallback(Control.FocusStateProperty, _focusToken);
            _child.GotFocus -= OnGotFocus;
            _child.LostFocus -= OnLostFocus;
            foreach (var property in _original.Keys) RestoreProperty(property);
        }
    }

    /// <summary>Scopes native input border brushes to adjacent buttons without replacing their styles or backgrounds.</summary>
    private sealed class InputBorderState
    {
        private readonly ButtonBase _button;
        private readonly Dictionary<DependencyProperty, (object Local, BindingBase? Binding)> _properties = new();
        private readonly Dictionary<string, (bool Exists, object? Value)> _resources = new();
        private bool? _focused;
        private ElementTheme _theme;

        public InputBorderState(ButtonBase button)
        {
            _button = button;
            foreach (var property in new[] { Control.BorderBrushProperty, Control.BorderThicknessProperty })
                _properties[property] = (button.ReadLocalValue(property), button.GetBindingExpression(property)?.ParentBinding);
            var prefix = button is RepeatButton ? "RepeatButton" : "Button";
            // ContainsKey also resolves inherited theme resources. Enumerate only
            // local entries so restoration cannot pin a global brush onto a button.
            var localResources = button.Resources.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var suffix in new[] { "", "PointerOver", "Pressed", "Disabled" })
            {
                var key = prefix + "BorderBrush" + suffix;
                var exists = localResources.TryGetValue(key, out var original);
                _resources[key] = (exists, original);
            }
        }

        public void Apply(bool focused, ElementTheme theme)
        {
            if (_focused == focused && _theme == theme) return;
            _focused = focused; _theme = theme;
            var resources = Application.Current.Resources;
            var brush = (Brush)resources[focused ? "TextControlBorderBrushFocused" : "TextControlBorderBrush"];
            _button.BorderBrush = brush;
            _button.BorderThickness = (Thickness)resources[focused ? "TextControlBorderThemeThicknessFocused" : "TextControlBorderThemeThickness"];
            // Native button templates use different brushes on hover/press. Scope
            // all of those states so hovering a stepper cannot break the underline.
            foreach (var key in _resources.Keys) _button.Resources[key] = brush;
        }

        public void Restore()
        {
            foreach (var (key, saved) in _resources)
            {
                if (saved.Exists) _button.Resources[key] = saved.Value;
                else _button.Resources.Remove(key);
            }
            foreach (var (property, saved) in _properties)
            {
                if (saved.Binding is not null) _button.SetBinding(property, saved.Binding);
                else if (saved.Local == DependencyProperty.UnsetValue) _button.ClearValue(property);
                else _button.SetValue(property, saved.Local);
            }
        }
    }
}
