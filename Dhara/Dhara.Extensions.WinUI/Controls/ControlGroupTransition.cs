using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;
using Windows.UI.ViewManagement;

namespace Dhara.Extensions.WinUI.Controls;

/// <summary>Morphs a common prefix of controls and unfolds additional controls from its trailing edge.</summary>
/// <remarks>Call on the UI thread after measuring both groups. This helper owns temporary sizes, corners and clips,
/// but leaves group visibility and connected movement to the caller. Shared children correspond by index.
/// It does not scale text or icons. The groups must have the same orientation, with at least one shared child.</remarks>
public sealed class ControlGroupTransition : IDisposable
{
    private readonly ControlGroup _compact;
    private readonly ControlGroup _expanded;
    private readonly List<Action> _restore = new();
    private Storyboard? _storyboard;
    private TaskCompletionSource? _completion;
    private int _version;

    /// <summary>Creates a transition from a smaller group to a group with the same leading controls and additional trailing controls.</summary>
    /// <param name="compact">The group with fewer children.</param>
    /// <param name="expanded">The group with more children.</param>
    public ControlGroupTransition(ControlGroup compact, ControlGroup expanded)
    {
        _compact = compact ?? throw new ArgumentNullException(nameof(compact));
        _expanded = expanded ?? throw new ArgumentNullException(nameof(expanded));
    }

    /// <summary>Changes shared sizes/corners while unfolding trailing children, or folds them when reversing.</summary>
    /// <param name="expanding">True unfolds into the expanded presentation; false reverses the same motion.</param>
    /// <param name="duration">Duration shared with the caller's connected animation.</param>
    /// <param name="cancellationToken">Cancels and restores all temporary properties.</param>
    /// <returns>Completion of the decorative transition.</returns>
    /// <exception cref="InvalidOperationException">The groups have incompatible orientations or child counts, or unmeasured children.</exception>
    /// <exception cref="OperationCanceledException">Cancellation or Reset interrupted the transition.</exception>
    public async Task AnimateAsync(bool expanding, TimeSpan duration, CancellationToken cancellationToken = default)
    {
        Reset();
        cancellationToken.ThrowIfCancellationRequested();
        var compact = _compact.Children.OfType<FrameworkElement>().Where(child => child.Visibility == Visibility.Visible).ToArray();
        var expanded = _expanded.Children.OfType<FrameworkElement>().Where(child => child.Visibility == Visibility.Visible).ToArray();
        if (_compact.Orientation != _expanded.Orientation || compact.Length == 0 || expanded.Length < compact.Length)
            throw new InvalidOperationException("Group transitions require matching orientations and a nonempty shared prefix.");
        if (duration <= TimeSpan.Zero || !new UISettings().AnimationsEnabled) return;

        var version = _version;
        var storyboard = new Storyboard();
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _storyboard = storyboard; _completion = completion;
        var horizontal = _compact.Orientation == Orientation.Horizontal;
        try
        {
            for (var i = 0; i < compact.Length; i++)
            {
                var small = horizontal ? compact[i].ActualWidth : compact[i].ActualHeight;
                var large = horizontal ? expanded[i].ActualWidth : expanded[i].ActualHeight;
                if (small <= 0 || large <= 0) throw new InvalidOperationException("Measure both groups before starting their transition.");
                var from = expanding ? small : large;
                var to = expanding ? large : small;
                // Both versions change geometry together while the connected helper
                // crossfades their labels and moves the group between page positions.
                AnimateSize(compact[i], horizontal, from, to, duration, storyboard);
                AnimateSize(expanded[i], horizontal, from, to, duration, storyboard);
                if (compact[i] is Control source && expanded[i] is Control target)
                {
                    var start = expanding ? source.CornerRadius : target.CornerRadius;
                    var end = expanding ? target.CornerRadius : source.CornerRadius;
                    AnimateCorners(source, start, end, duration, storyboard);
                    AnimateCorners(target, start, end, duration, storyboard);
                }
            }
            for (var i = compact.Length; i < expanded.Length; i++)
            {
                var child = expanded[i];
                var fullSize = horizontal ? child.ActualWidth : child.ActualHeight;
                var original = child.Clip;
                _restore.Add(() => child.Clip = original);
                var scale = new ScaleTransform();
                var axis = horizontal ? "ScaleX" : "ScaleY";
                if (horizontal && _expanded.FlowDirection == FlowDirection.RightToLeft) scale.CenterX = child.ActualWidth;
                child.Clip = new RectangleGeometry { Rect = new Rect(0, 0, child.ActualWidth, child.ActualHeight), Transform = scale };
                // Each new child grows from its leading seam, following the last
                // shared child's changing size. Later additions unfold in order.
                var order = i - compact.Length;
                var count = expanded.Length - compact.Length;
                var index = expanding ? order : count - order - 1;
                var delay = TimeSpan.FromTicks(duration.Ticks * index / (count * 3));
                var minimum = horizontal ? FrameworkElement.MinWidthProperty : FrameworkElement.MinHeightProperty;
                Save(child, minimum); child.SetValue(minimum, 0d);
                // Collapse layout space too, so additional trailing controls stay
                // attached to the unfolding edge instead of appearing across gaps.
                AnimateSize(child, horizontal, expanding ? 0 : fullSize, expanding ? fullSize : 0,
                    duration - delay, storyboard, delay);
                var reveal = new DoubleAnimation
                {
                    From = expanding ? 0 : 1, To = expanding ? 1 : 0,
                    BeginTime = delay, Duration = duration - delay, EnableDependentAnimation = true,
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
                };
                scale.SetValue(horizontal ? ScaleTransform.ScaleXProperty : ScaleTransform.ScaleYProperty, expanding ? 0d : 1d);
                Add(storyboard, scale, axis, reveal);
            }
            storyboard.Completed += (_, _) => completion.TrySetResult();
            using var registration = cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
            storyboard.Begin();
            await completion.Task;
        }
        finally
        {
            // A recycled view may already be running another transition.
            if (version == _version) Reset();
        }
    }

    /// <summary>Stops an in-flight transition and restores sizes, bindings, corners and clips immediately.</summary>
    public void Reset()
    {
        _version++;
        _storyboard?.Stop(); _storyboard = null;
        _completion?.TrySetCanceled(); _completion = null;
        foreach (var restore in _restore.AsEnumerable().Reverse()) restore();
        _restore.Clear();
    }

    /// <summary>Releases all temporary presentation state.</summary>
    public void Dispose() => Reset();

    private void Save(FrameworkElement element, DependencyProperty property)
    {
        var local = element.ReadLocalValue(property);
        var binding = element.GetBindingExpression(property)?.ParentBinding;
        _restore.Add(() =>
        {
            if (binding is not null) element.SetBinding(property, binding);
            else if (local == DependencyProperty.UnsetValue) element.ClearValue(property);
            else element.SetValue(property, local);
        });
    }

    private void AnimateSize(FrameworkElement element, bool horizontal, double from, double to, TimeSpan duration, Storyboard storyboard, TimeSpan? delay = null)
    {
        var property = horizontal ? FrameworkElement.WidthProperty : FrameworkElement.HeightProperty;
        Save(element, property);
        element.SetValue(property, from);
        Add(storyboard, element, horizontal ? "Width" : "Height", new DoubleAnimation
        {
            From = from, To = to, Duration = duration, BeginTime = delay ?? TimeSpan.Zero, EnableDependentAnimation = true,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        });
    }

    private void AnimateCorners(Control control, CornerRadius from, CornerRadius to, TimeSpan duration, Storyboard storyboard)
    {
        Save(control, Control.CornerRadiusProperty);
        // WinUI has no CornerRadiusAnimation. Small discrete radius steps retain
        // native button templates while the width and reveal remain continuous.
        var corners = new ObjectAnimationUsingKeyFrames { Duration = duration, EnableDependentAnimation = true };
        for (var i = 0; i <= 12; i++)
        {
            var progress = (double)i / 12;
            double Mix(double a, double b) => a + (b - a) * progress;
            corners.KeyFrames.Add(new DiscreteObjectKeyFrame
            {
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromTicks(duration.Ticks * i / 12)),
                Value = new CornerRadius(Mix(from.TopLeft, to.TopLeft), Mix(from.TopRight, to.TopRight),
                    Mix(from.BottomRight, to.BottomRight), Mix(from.BottomLeft, to.BottomLeft))
            });
        }
        Add(storyboard, control, "CornerRadius", corners);
    }

    private static void Add(Storyboard storyboard, DependencyObject target, string property, Timeline animation)
    {
        Storyboard.SetTarget(animation, target); Storyboard.SetTargetProperty(animation, property);
        storyboard.Children.Add(animation);
    }
}
