using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.ViewManagement;

namespace Dhara.Extensions.WinUI.Controls;

/// <summary>Selects a child's effect during a group transition.</summary>
public enum GroupTransitionMode
{
    /// <summary>Uses the default morph.</summary>
    Inherit,
    /// <summary>Morphs geometry and unfolds content.</summary>
    Morph,
    /// <summary>Crossfades without morphing geometry.</summary>
    Fade,
    /// <summary>Applies final geometry immediately.</summary>
    None
}

/// <summary>Joins controls, animates live changes and participates in connected presentations.</summary>
/// <remarks>Children is logical: removed visuals remain noninteractive until their fold finishes.</remarks>
[ContentProperty(Name = nameof(Children))]
public sealed partial class ControlGroup : Control
{
    private ControlGroupLayoutPanel? _panel;
    private readonly Dictionary<UIElement, long> _visibilityTokens = new();
    private readonly Dictionary<UIElement, Visibility> _visibility = new();
    private readonly Dictionary<UIElement, Action> _outgoing = new();
    private GroupFrame? _lastFrame, _pendingBefore;
    private GroupMotion? _motion;
    private bool _queued, _synchronizing;
    private int _external, _generation;
    /// <summary>Identifies the layout axis.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(ControlGroup), new PropertyMetadata(Orientation.Horizontal, LayoutChanged));
    /// <summary>Identifies child stretch eligibility, true by default.</summary>
    public static readonly DependencyProperty IsStretchProperty = DependencyProperty.RegisterAttached("IsStretch", typeof(bool), typeof(ControlGroup), new PropertyMetadata(true, ChildPolicyChanged));
    /// <summary>Identifies the animation switch.</summary>
    public static readonly DependencyProperty IsAnimationEnabledProperty = DependencyProperty.Register(nameof(IsAnimationEnabled), typeof(bool), typeof(ControlGroup), new PropertyMetadata(true));
    /// <summary>Identifies optional group/child timing; null inherits.</summary>
    public static readonly DependencyProperty TransitionDurationProperty = DependencyProperty.RegisterAttached("TransitionDuration", typeof(TimeSpan?), typeof(ControlGroup), new PropertyMetadata(null));
    /// <summary>Identifies easing; null uses cubic ease-in-out.</summary>
    public static readonly DependencyProperty TransitionEasingProperty = DependencyProperty.Register(nameof(TransitionEasing), typeof(EasingFunctionBase), typeof(ControlGroup), new PropertyMetadata(null));
    /// <summary>Identifies a child across states.</summary>
    public static readonly DependencyProperty TransitionKeyProperty = DependencyProperty.RegisterAttached("TransitionKey", typeof(string), typeof(ControlGroup), new PropertyMetadata(null));
    /// <summary>Identifies a child's effect override.</summary>
    public static readonly DependencyProperty TransitionModeProperty = DependencyProperty.RegisterAttached("TransitionMode", typeof(GroupTransitionMode), typeof(ControlGroup), new PropertyMetadata(GroupTransitionMode.Inherit));
    /// <summary>Identifies a child's delay.</summary>
    public static readonly DependencyProperty TransitionDelayProperty = DependencyProperty.RegisterAttached("TransitionDelay", typeof(TimeSpan), typeof(ControlGroup), new PropertyMetadata(TimeSpan.Zero));
    /// <summary>Creates a managed, non-focusable group.</summary>
    public ControlGroup()
    {
        DefaultStyleKey = typeof(ControlGroup);
        DefaultStyleResourceUri = new Uri("ms-appx:///Dhara.Extensions.WinUI/Themes/Generic.xaml");
        IsTabStop = false; Children = new GroupChildren(this);
        Loaded += (_, _) => { LayoutUpdated += LayoutUpdatedHandler; Synchronize(false); };
        Unloaded += (_, _) =>
        {
            LayoutUpdated -= LayoutUpdatedHandler; ResetMotion(); _lastFrame = null;
            foreach (var (child, token) in _visibilityTokens) child.UnregisterPropertyChangedCallback(VisibilityProperty, token);
            _visibilityTokens.Clear(); _visibility.Clear();
        };
    }
    /// <summary>Gets logical children with automatic add/remove/replace/move/clear motion.</summary>
    public ObservableCollection<UIElement> Children { get; }
    /// <summary>Gets or sets the layout axis.</summary>
    public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }
    /// <summary>Gets or sets the animation switch.</summary>
    public bool IsAnimationEnabled { get => (bool)GetValue(IsAnimationEnabledProperty); set => SetValue(IsAnimationEnabledProperty, value); }
    /// <summary>Gets whether a batched live change or its animation is pending.</summary>
    public bool IsTransitioning => _motion is not null || _queued || _pendingBefore is not null;
    /// <summary>Gets or sets timing; null uses 300 ms.</summary>
    public TimeSpan? TransitionDuration { get => GetTransitionDuration(this); set => SetTransitionDuration(this, value); }
    /// <summary>Gets or sets easing; null uses cubic ease-in-out.</summary>
    public EasingFunctionBase? TransitionEasing { get => (EasingFunctionBase?)GetValue(TransitionEasingProperty); set => SetValue(TransitionEasingProperty, value); }
    /// <summary>Gets stretch eligibility.</summary>
    public static bool GetIsStretch(DependencyObject child) => (bool)child.GetValue(IsStretchProperty);
    /// <summary>Sets stretch eligibility, preserving explicit dimensions.</summary>
    public static void SetIsStretch(DependencyObject child, bool value) => child.SetValue(IsStretchProperty, value);
    /// <summary>Gets a matching key.</summary>
    public static string? GetTransitionKey(DependencyObject child) => (string?)child.GetValue(TransitionKeyProperty);
    /// <summary>Sets a key unique within the group.</summary>
    public static void SetTransitionKey(DependencyObject child, string? value) => child.SetValue(TransitionKeyProperty, value);
    /// <summary>Gets an effect override.</summary>
    public static GroupTransitionMode GetTransitionMode(DependencyObject child) => (GroupTransitionMode)child.GetValue(TransitionModeProperty);
    /// <summary>Sets an effect override.</summary>
    public static void SetTransitionMode(DependencyObject child, GroupTransitionMode value) => child.SetValue(TransitionModeProperty, value);
    /// <summary>Gets optional group/child timing.</summary>
    public static TimeSpan? GetTransitionDuration(DependencyObject child) => (TimeSpan?)child.GetValue(TransitionDurationProperty);
    /// <summary>Sets optional group/child timing.</summary>
    public static void SetTransitionDuration(DependencyObject child, TimeSpan? value) => child.SetValue(TransitionDurationProperty, value);
    /// <summary>Gets a child's delay.</summary>
    public static TimeSpan GetTransitionDelay(DependencyObject child) => (TimeSpan)child.GetValue(TransitionDelayProperty);
    /// <summary>Sets a child's delay.</summary>
    public static void SetTransitionDelay(DependencyObject child, TimeSpan value) => child.SetValue(TransitionDelayProperty, value);
    internal event Action? PresentationInvalidated;
    internal IEnumerable<UIElement> VisibleChildren => Children.Where(child => !_visibility.TryGetValue(child, out var value) ? child.Visibility == Visibility.Visible : value == Visibility.Visible);
    internal bool CanAnimate => IsLoaded && _lastFrame is not null && IsAnimationEnabled && new UISettings().AnimationsEnabled;
    internal ControlGroupLayoutPanel? LayoutHost => _panel;
    internal bool IsExternal => _external > 0;
    internal static bool CanStretch(UIElement child, bool horizontal) => GetIsStretch(child) && child is FrameworkElement element && double.IsNaN((double)element.GetAnimationBaseValue(horizontal ? WidthProperty : HeightProperty));
    private static void LayoutChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((ControlGroup)sender)._panel?.InvalidateMeasure();
    private static void ChildPolicyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    { if (VisualTreeHelper.GetParent(sender) is ControlGroupLayoutPanel panel) panel.InvalidateMeasure(); }
    /// <summary>Connects logical children to their layout host without replacing their namescopes.</summary>
    protected override void OnApplyTemplate()
    {
        ResetMotion();
        if (_panel is not null) { _panel.Owner = null; _panel.Children.Clear(); }
        base.OnApplyTemplate(); _panel = GetTemplateChild("PART_LayoutHost") as ControlGroupLayoutPanel;
        if (_panel is not null) { _panel.Owner = this; Synchronize(false); }
    }
    internal void BeforeChange()
    {
        if (_synchronizing) return;
        if (_pendingBefore is null && CanAnimate) _pendingBefore = Capture();
        if (_motion is not null) { _generation++; _motion.Stop(); _motion = null; }
    }
    internal void AfterChange()
    {
        ValidateKeys(); Synchronize(CanAnimate || IsExternal); PresentationInvalidated?.Invoke();
        if (IsExternal || _queued || _pendingBefore is null) return;
        _queued = true;
        DispatcherQueue.TryEnqueue(async () =>
        {
            _queued = false;
            if (_pendingBefore is null || IsExternal || !IsLoaded) return;
            var before = _pendingBefore; _pendingBefore = null; var version = ++_generation;
            try { _motion = new GroupMotion(before, CaptureNatural(), false); await _motion.RunAsync(); }
            catch (Exception error) when (error is OperationCanceledException or InvalidOperationException or System.Runtime.InteropServices.COMException)
            { /* Logical state wins when decorative motion cannot run. */ }
            finally { if (version == _generation) { _motion = null; Synchronize(false); _lastFrame = Capture(); } }
        });
    }
    internal void Synchronize(bool retainOutgoing)
    {
        if (_panel is null) return;
        _synchronizing = true;
        try
        {
            foreach (var child in Children)
            {
                if (_outgoing.Remove(child, out var restore)) restore();
                if (!_visibilityTokens.ContainsKey(child))
                {
                    _visibility[child] = child.Visibility;
                    _visibilityTokens[child] = child.RegisterPropertyChangedCallback(VisibilityProperty, (_, _) => VisibilityChanged(child));
                }
                if (!_panel.Children.Contains(child)) _panel.Children.Add(child);
            }
            foreach (var child in _panel.Children.Where(child => !Children.Contains(child)).ToArray())
                if (!_outgoing.ContainsKey(child)) ShieldOutgoing(child);
            if (!retainOutgoing)
            {
                foreach (var child in _panel.Children.Where(child => !Children.Contains(child)).ToArray())
                {
                    if (_outgoing.Remove(child, out var restore)) restore();
                    _panel.Children.Remove(child);
                    if (_visibilityTokens.Remove(child, out var token)) child.UnregisterPropertyChangedCallback(VisibilityProperty, token);
                    _visibility.Remove(child);
                }
                // Keep native traversal order aligned with logical Move/Insert,
                // after retained exit visuals no longer occupy physical slots.
                var focused = XamlRoot is null ? null : FocusManager.GetFocusedElement(XamlRoot) as Control;
                var reordered = false;
                for (var index = 0; index < Children.Count; index++)
                    if (!ReferenceEquals(_panel.Children[index], Children[index]))
                    {
                        var child = Children[index]; _panel.Children.Remove(child); _panel.Children.Insert(index, child); reordered = true;
                    }
                if (reordered && focused?.IsLoaded == true) focused.Focus(FocusState.Programmatic);
            }
            _panel.InvalidateMeasure();
        }
        finally { _synchronizing = false; }
    }
    // A logical removal takes effect immediately for input/automation, even
    // though its old visual remains parented for the exit animation.
    private void ShieldOutgoing(UIElement child)
    {
        var restores = new List<Action>();
        void Override(DependencyProperty property, object value)
        {
            var original = child.ReadLocalValue(property);
            var binding = (child as FrameworkElement)?.GetBindingExpression(property)?.ParentBinding;
            restores.Add(() =>
            {
                if (binding is not null && child is FrameworkElement element) element.SetBinding(property, binding);
                else if (original == DependencyProperty.UnsetValue) child.ClearValue(property);
                else child.SetValue(property, original);
            });
            child.SetValue(property, value);
        }
        var focused = XamlRoot is null ? null : FocusManager.GetFocusedElement(XamlRoot) as DependencyObject;
        for (var ancestor = focused; ancestor is not null; ancestor = VisualTreeHelper.GetParent(ancestor))
            if (ReferenceEquals(ancestor, child))
            {
                Children.OfType<Control>().FirstOrDefault(control => control.IsEnabled && control.Visibility == Visibility.Visible)?.Focus(FocusState.Programmatic);
                break;
            }
        Override(IsHitTestVisibleProperty, false);
        if (child is Control) Override(IsTabStopProperty, false);
        Override(Microsoft.UI.Xaml.Automation.AutomationProperties.AccessibilityViewProperty, AccessibilityView.Raw);
        _outgoing[child] = () => { foreach (var restore in restores.AsEnumerable().Reverse()) restore(); };
    }
    private void VisibilityChanged(UIElement child)
    {
        if (_synchronizing || _motion?.OwnsVisibility(child) == true) return;
        BeforeChange(); _visibility[child] = child.Visibility; AfterChange();
    }
    // Animated Visibility can hide a new binding value. Sample the unanimated
    // value each render frame, then supersede the old presentation if it changed.
    internal void CheckRequestedVisibility()
    {
        foreach (var child in Children.ToArray())
        {
            var requested = (Visibility)child.GetAnimationBaseValue(VisibilityProperty);
            if (_visibility.TryGetValue(child, out var previous) && requested != previous)
            { BeforeChange(); _visibility[child] = requested; AfterChange(); return; }
        }
    }
    private void LayoutUpdatedHandler(object? sender, object args)
    { if (_motion is null && !IsExternal && _pendingBefore is null) _lastFrame = Capture(); }
    internal GroupFrame Capture() => GroupFrame.Capture(this);
    internal GroupFrame CaptureNatural()
    { if (_panel is not null) _panel.RenderFrames = null; _panel?.InvalidateMeasure(); UpdateLayout(); return Capture(); }
    internal void ValidateKeys()
    {
        var keys = Children.Select(GetTransitionKey).Where(key => !string.IsNullOrEmpty(key)).ToArray();
        if (keys.Distinct(StringComparer.Ordinal).Count() != keys.Length) throw new InvalidOperationException("Transition keys must be unique within a ControlGroup.");
    }
    /// <summary>Stops live motion and applies logical children immediately.</summary>
    public void ResetMotion()
    {
        _generation++; _queued = false; _pendingBefore = null; _motion?.Stop(); _motion = null;
        if (_panel is not null) _panel.RenderFrames = null;
        Synchronize(false);
    }
    internal void Suspend() { _external++; _pendingBefore = null; _motion?.Stop(); _motion = null; }
    internal void Resume() { _external = Math.Max(0, _external - 1); if (_external == 0) { _pendingBefore = null; Synchronize(false); _lastFrame = Capture(); } }
    /// <summary>Exposes grouping without selection semantics.</summary>
    protected override AutomationPeer OnCreateAutomationPeer() => new GroupPeer(this);
    private sealed class GroupPeer(ControlGroup owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetClassNameCore() => nameof(ControlGroup);
    }
    // Capture geometry before mutation, while outgoing controls are still parented.
    private sealed class GroupChildren(ControlGroup owner) : ObservableCollection<UIElement>
    {
        private void Validate(UIElement item, int replacing = -1)
        {
            ArgumentNullException.ThrowIfNull(item);
            var key = GetTransitionKey(item);
            if (this.Where((_, index) => index != replacing).Any(other => ReferenceEquals(other, item) ||
                (!string.IsNullOrEmpty(key) && GetTransitionKey(other) == key)))
                throw new InvalidOperationException("Children and nonempty transition keys must be unique within a ControlGroup.");
        }
        protected override void InsertItem(int index, UIElement item)
        { Validate(item); owner.BeforeChange(); base.InsertItem(index, item); owner.AfterChange(); }
        protected override void RemoveItem(int index) { owner.BeforeChange(); base.RemoveItem(index); owner.AfterChange(); }
        protected override void SetItem(int index, UIElement item) { Validate(item, index); owner.BeforeChange(); base.SetItem(index, item); owner.AfterChange(); }
        protected override void ClearItems() { owner.BeforeChange(); base.ClearItems(); owner.AfterChange(); }
        protected override void MoveItem(int oldIndex, int newIndex) { owner.BeforeChange(); base.MoveItem(oldIndex, newIndex); owner.AfterChange(); }
    }
}
