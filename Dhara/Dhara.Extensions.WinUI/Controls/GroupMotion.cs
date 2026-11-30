using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;
using Windows.UI.ViewManagement;

namespace Dhara.Extensions.WinUI.Controls;

/// <summary>A measured presentation, captured before a logical mutation or state selection.</summary>
internal sealed record GroupFrame(ControlGroup Group, IReadOnlyList<GroupItemFrame> Items, Point Origin)
{
    internal static GroupFrame Capture(ControlGroup group)
    {
        var items = group.LayoutHost?.LayoutFrames.Select(pair => new GroupItemFrame(pair.Key, pair.Value,
            pair.Key is Control control ? control.CornerRadius : new CornerRadius(), pair.Key.Opacity)).ToArray() ?? [];
        Point origin = default;
        if (group.XamlRoot is not null) origin = group.TransformToVisual(null).TransformPoint(default);
        return new GroupFrame(group, items, origin);
    }
}

/// <summary>A child's unscaled bounds, corners and current opacity.</summary>
internal sealed record GroupItemFrame(FrameworkElement Element, Rect Bounds, CornerRadius Corners, double Opacity);

/// <summary>Shared engine for live collection changes, declarative states and the legacy façade.</summary>
internal sealed class GroupMotion
{
    private readonly GroupFrame _before, _after;
    private readonly bool _connected;
    private readonly TimeSpan? _duration;
    private readonly List<Actor> _actors = new();
    private readonly List<Action> _restore = new();
    private readonly HashSet<UIElement> _visibilityOwners = new();
    private readonly Dictionary<ControlGroup, Dictionary<FrameworkElement, Rect>> _frames = new();
    private Storyboard? _storyboard;
    private TaskCompletionSource? _completion;
    private bool _stopped;

    internal GroupMotion(GroupFrame before, GroupFrame after, bool connected, TimeSpan? duration = null)
    { _before = before; _after = after; _connected = connected; _duration = duration; }

    // Keep ownership through Storyboard.Stop: native property callbacks fired
    // while animation precedence is removed are cleanup, not a new user edit.
    internal bool OwnsVisibility(UIElement child) => _visibilityOwners.Contains(child);

    internal async Task RunAsync(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        _before.Group.ValidateKeys(); _after.Group.ValidateKeys();
        if (!_before.Group.IsAnimationEnabled || !_after.Group.IsAnimationEnabled || !new UISettings().AnimationsEnabled) return;
        BuildActors();
        var total = _actors.Select(actor => actor.Delay + actor.Duration).DefaultIfEmpty(TimeSpan.Zero).Max();
        if (total <= TimeSpan.Zero) return;
        var storyboard = new Storyboard(); _storyboard = storyboard;
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); _completion = completion;
        // Rendering supplies a native frame clock without animating a custom CLR
        // dependency object (which has no generated XAML metadata).
        var clock = System.Diagnostics.Stopwatch.StartNew();
        EventHandler<object> rendering = (_, _) =>
        {
            if (_stopped) return;
            if (!_before.Group.IsAnimationEnabled || !_after.Group.IsAnimationEnabled || !new UISettings().AnimationsEnabled)
            { completion.TrySetResult(); Stop(); return; }
            _before.Group.CheckRequestedVisibility();
            if (_after.Group != _before.Group) _after.Group.CheckRequestedVisibility();
            Render(clock.Elapsed.TotalMilliseconds);
        };
        foreach (var group in new[] { _before.Group, _after.Group }.Distinct())
        {
            _frames[group] = new Dictionary<FrameworkElement, Rect>();
            if (group.LayoutHost is not null) group.LayoutHost.RenderFrames = _frames[group];
        }
        try
        {
            foreach (var actor in _actors)
            {
                _visibilityOwners.Add(actor.Item);
                Hold(storyboard, actor.Item, "Visibility", Visibility.Visible, total);
                Hold(storyboard, actor.Item, "MinWidth", 0d, total);
                Hold(storyboard, actor.Item, "MinHeight", 0d, total);
                Hold(storyboard, actor.Item, "MaxWidth", double.PositiveInfinity, total);
                Hold(storyboard, actor.Item, "MaxHeight", double.PositiveInfinity, total);
                Animate(storyboard, actor.Item, "Width", actor.From.Width, actor.To.Width, actor);
                Animate(storyboard, actor.Item, "Height", actor.From.Height, actor.To.Height, actor);
                Animate(storyboard, actor.Item, "Opacity", actor.FromOpacity, actor.ToOpacity, actor);
                Save(actor.Item, UIElement.ClipProperty);
                actor.Clip = new RectangleGeometry(); actor.Item.Clip = actor.Clip;
                if (actor.Item is Control control) Save(control, Control.CornerRadiusProperty);
                if (actor.Exiting)
                {
                    Hold(storyboard, actor.Item, "IsHitTestVisible", false, total);
                    if (actor.Item is Control) Hold(storyboard, actor.Item, "IsTabStop", false, total);
                    Save(actor.Item, AutomationProperties.AccessibilityViewProperty);
                    AutomationProperties.SetAccessibilityView(actor.Item, AccessibilityView.Raw);
                }
            }
            if (_actors.Any(actor => actor.Exiting && actor.Item is Control control && control.FocusState != FocusState.Unfocused))
                _after.Items.Select(item => item.Element).OfType<Control>().FirstOrDefault(control => control.IsEnabled)?.Focus(FocusState.Programmatic);
            if (_connected) PreparePlacement(storyboard, total);
            CompositionTarget.Rendering += rendering;
            storyboard.Completed += (_, _) => completion.TrySetResult();
            using var cancellation = token.Register(() => completion.TrySetCanceled(token));
            Render(0); storyboard.Begin();
            await completion.Task;
        }
        finally { CompositionTarget.Rendering -= rendering; Stop(); }
    }

    private void BuildActors()
    {
        var used = new HashSet<GroupItemFrame>();
        for (var i = 0; i < _after.Items.Count; i++)
        {
            var target = _after.Items[i];
            var key = ControlGroup.GetTransitionKey(target.Element);
            var source = _connected
                ? !string.IsNullOrEmpty(key) ? _before.Items.FirstOrDefault(item => ControlGroup.GetTransitionKey(item.Element) == key)
                    : i < _before.Items.Count && string.IsNullOrEmpty(ControlGroup.GetTransitionKey(_before.Items[i].Element)) ? _before.Items[i] : null
                : _before.Items.FirstOrDefault(item => ReferenceEquals(item.Element, target.Element));
            if (source is not null && !used.Add(source)) source = null;
            if (source is null)
            {
                var anchor = i > 0 ? _after.Items[i - 1].Bounds : target.Bounds;
                // The previous shared item's OLD edge is the unfolding origin.
                if (i > 0)
                {
                    var previous = _after.Items[i - 1];
                    var previousKey = ControlGroup.GetTransitionKey(previous.Element);
                    var old = _before.Items.FirstOrDefault(item => ReferenceEquals(item.Element, previous.Element) ||
                        (!string.IsNullOrEmpty(previousKey) && ControlGroup.GetTransitionKey(item.Element) == previousKey));
                    if (old is not null) anchor = old.Bounds;
                }
                var start = Fold(anchor, _after.Group.Orientation, i > 0);
                AddActor(target.Element, _after.Group, start, target.Bounds, target.Corners, target.Corners, 0, target.Opacity, null, false);
            }
            else if (ReferenceEquals(source.Element, target.Element))
                AddActor(target.Element, _after.Group, source.Bounds, target.Bounds, source.Corners, target.Corners, source.Opacity, target.Opacity, source.Element, false);
            else
            {
                AddActor(source.Element, _before.Group, source.Bounds, target.Bounds, source.Corners, target.Corners, source.Opacity, 0, target.Element, true);
                AddActor(target.Element, _after.Group, source.Bounds, target.Bounds, source.Corners, target.Corners, 0, target.Opacity, source.Element, false);
            }
        }
        foreach (var source in _before.Items.Where(item => !used.Contains(item)))
        {
            var index = _before.Items.ToList().IndexOf(source);
            var anchor = index > 0 ? _after.Items.ElementAtOrDefault(Math.Min(index - 1, _after.Items.Count - 1))?.Bounds ?? source.Bounds : source.Bounds;
            AddActor(source.Element, _before.Group, source.Bounds, Fold(anchor, _before.Group.Orientation, index > 0),
                source.Corners, source.Corners, source.Opacity, 0, null, true,
                TimeSpan.FromMilliseconds(Math.Min(60, 20 * (_before.Items.Count - index - 1))));
        }
    }

    private void AddActor(FrameworkElement item, ControlGroup group, Rect from, Rect to, CornerRadius start, CornerRadius end,
        double fromOpacity, double toOpacity, FrameworkElement? counterpart, bool exiting, TimeSpan? automaticDelay = null)
    {
        // Destination settings win; a source setting is inherited only if destination omits it.
        var destination = exiting && counterpart is not null ? counterpart : item;
        var source = exiting ? item : counterpart;
        var mode = ControlGroup.GetTransitionMode(destination);
        if (mode == GroupTransitionMode.Inherit && source is not null) mode = ControlGroup.GetTransitionMode(source);
        if (mode == GroupTransitionMode.Inherit) mode = GroupTransitionMode.Morph;
        var duration = ControlGroup.GetTransitionDuration(destination) ?? (source is null ? null : ControlGroup.GetTransitionDuration(source)) ?? _duration ?? _after.Group.TransitionDuration ?? TimeSpan.FromMilliseconds(300);
        var delay = destination.ReadLocalValue(ControlGroup.TransitionDelayProperty) != DependencyProperty.UnsetValue || ControlGroup.GetTransitionDelay(destination) != TimeSpan.Zero
            ? ControlGroup.GetTransitionDelay(destination)
            : source is not null && source.ReadLocalValue(ControlGroup.TransitionDelayProperty) != DependencyProperty.UnsetValue
                ? ControlGroup.GetTransitionDelay(source) : automaticDelay ?? TimeSpan.Zero;
        if (duration < TimeSpan.Zero || delay < TimeSpan.Zero) throw new InvalidOperationException("Transition timing cannot be negative.");
        if (mode == GroupTransitionMode.None) { duration = TimeSpan.Zero; delay = TimeSpan.Zero; }
        if (mode == GroupTransitionMode.Fade) { if (exiting) to = from; else from = to; start = end; }
        _actors.Add(new Actor(item, group, from, to, start, end, fromOpacity, toOpacity, duration, delay,
            _after.Group.TransitionEasing ?? new CubicEase { EasingMode = EasingMode.EaseInOut }, exiting));
    }

    private static Rect Fold(Rect anchor, Orientation orientation, bool trailing) => orientation == Orientation.Horizontal
        ? new Rect(trailing ? anchor.Right : anchor.Left, anchor.Top, 0, anchor.Height)
        : new Rect(anchor.Left, trailing ? anchor.Bottom : anchor.Top, anchor.Width, 0);

    private void Render(double elapsed)
    {
        if (_stopped) return;
        foreach (var frames in _frames.Values) frames.Clear();
        foreach (var actor in _actors)
        {
            var t = actor.Duration <= TimeSpan.Zero ? 1 : actor.Easing.Ease(Math.Clamp((elapsed - actor.Delay.TotalMilliseconds) / actor.Duration.TotalMilliseconds, 0, 1));
            double Mix(double a, double b) => a + (b - a) * t;
            var rect = new Rect(Mix(actor.From.X, actor.To.X), Mix(actor.From.Y, actor.To.Y),
                Math.Max(0, Mix(actor.From.Width, actor.To.Width)), Math.Max(0, Mix(actor.From.Height, actor.To.Height)));
            _frames[actor.Group][actor.Item] = rect;
            if (actor.Clip is not null) actor.Clip.Rect = new Rect(0, 0, rect.Width, rect.Height);
            if (actor.Item is Control control)
                control.CornerRadius = new CornerRadius(Mix(actor.Start.TopLeft, actor.End.TopLeft), Mix(actor.Start.TopRight, actor.End.TopRight),
                    Mix(actor.Start.BottomRight, actor.End.BottomRight), Mix(actor.Start.BottomLeft, actor.End.BottomLeft));
        }
        foreach (var group in _frames.Keys) { group.LayoutHost?.InvalidateMeasure(); group.LayoutHost?.InvalidateArrange(); }
    }

    private void PreparePlacement(Storyboard storyboard, TimeSpan duration)
    {
        foreach (var group in new[] { _before.Group, _after.Group }.Distinct())
        {
            Point current = group.TransformToVisual(null).TransformPoint(default);
            var delta = new Point(_before.Origin.X - current.X, _before.Origin.Y - current.Y);
            var transform = new TranslateTransform { X = delta.X, Y = delta.Y };
            var original = group.RenderTransform;
            Save(group, UIElement.RenderTransformProperty);
            var transforms = new TransformGroup();
            if (original is not null) transforms.Children.Add(original);
            transforms.Children.Add(transform); group.RenderTransform = transforms;
            Add(storyboard, transform, "X", new DoubleAnimation { From = delta.X, To = 0, Duration = duration, EasingFunction = _after.Group.TransitionEasing ?? new CubicEase { EasingMode = EasingMode.EaseInOut } });
            Add(storyboard, transform, "Y", new DoubleAnimation { From = delta.Y, To = 0, Duration = duration, EasingFunction = _after.Group.TransitionEasing ?? new CubicEase { EasingMode = EasingMode.EaseInOut } });
        }
    }

    private static void Animate(Storyboard storyboard, DependencyObject item, string property, double from, double to, Actor actor) =>
        Add(storyboard, item, property, new DoubleAnimation { From = from, To = to, Duration = actor.Duration,
            BeginTime = actor.Delay, EasingFunction = actor.Easing, EnableDependentAnimation = true });
    private static void Hold(Storyboard storyboard, DependencyObject item, string property, object value, TimeSpan duration)
    {
        var animation = new ObjectAnimationUsingKeyFrames { Duration = duration, EnableDependentAnimation = true };
        animation.KeyFrames.Add(new DiscreteObjectKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero), Value = value });
        Add(storyboard, item, property, animation);
    }
    private static void Add(Storyboard storyboard, DependencyObject target, string property, Timeline animation)
    { Storyboard.SetTarget(animation, target); Storyboard.SetTargetProperty(animation, property); storyboard.Children.Add(animation); }
    private void Save(FrameworkElement item, DependencyProperty property)
    {
        var local = item.ReadLocalValue(property); var binding = item.GetBindingExpression(property)?.ParentBinding;
        _restore.Add(() => { if (binding is not null) item.SetBinding(property, binding); else if (local == DependencyProperty.UnsetValue) item.ClearValue(property); else item.SetValue(property, local); });
    }

    internal void Stop()
    {
        if (_stopped) return;
        _stopped = true; _storyboard?.Stop(); _completion?.TrySetCanceled();
        foreach (var restore in _restore.AsEnumerable().Reverse()) restore();
        foreach (var group in _frames.Keys) { if (group.LayoutHost is not null) group.LayoutHost.RenderFrames = null; group.LayoutHost?.InvalidateMeasure(); }
        _restore.Clear();
    }

    private sealed record Actor(FrameworkElement Item, ControlGroup Group, Rect From, Rect To, CornerRadius Start, CornerRadius End,
        double FromOpacity, double ToOpacity, TimeSpan Duration, TimeSpan Delay, EasingFunctionBase Easing, bool Exiting)
    { internal RectangleGeometry? Clip { get; set; } }
}
