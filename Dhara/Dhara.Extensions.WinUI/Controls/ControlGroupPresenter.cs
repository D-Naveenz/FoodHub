using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;

namespace Dhara.Extensions.WinUI.Controls;

/// <summary>Declaratively selects connected ControlGroup presentations and owns their transition lifecycle.</summary>
[ContentProperty(Name = nameof(States))]
public sealed partial class ControlGroupPresenter : Control
{
    private Grid? _host;
    private ControlGroup? _current;
    private GroupFrame? _before;
    private GroupMotion? _motion;
    private TaskCompletionSource? _completion;
    private CancellationToken _token;
    private bool _queued, _resetting;
    private int _queueEpoch;
    private int _version;
    private readonly Dictionary<ControlGroup, Action> _restoreVisibility = new();

    /// <summary>Identifies a group's name inside its presenter.</summary>
    public static readonly DependencyProperty StateKeyProperty = DependencyProperty.RegisterAttached("StateKey", typeof(string), typeof(ControlGroupPresenter), new PropertyMetadata(null));
    /// <summary>Identifies the requested state. Null selects the first declared state.</summary>
    public static readonly DependencyProperty ActiveStateProperty = DependencyProperty.Register(nameof(ActiveState), typeof(string), typeof(ControlGroupPresenter), new PropertyMetadata(null, ActiveChanged));
    /// <summary>Identifies whether a state transition is in progress.</summary>
    public static readonly DependencyProperty IsTransitioningProperty = DependencyProperty.Register(nameof(IsTransitioning), typeof(bool), typeof(ControlGroupPresenter), new PropertyMetadata(false));

    /// <summary>Creates a non-focusable presenter with a declarative state collection.</summary>
    public ControlGroupPresenter()
    {
        DefaultStyleKey = typeof(ControlGroupPresenter);
        DefaultStyleResourceUri = new Uri("ms-appx:///Dhara.Extensions.WinUI/Themes/Generic.xaml");
        IsTabStop = false;
        States.CollectionChanged += (_, _) => Synchronize();
        Unloaded += (_, _) => Reset(ActiveState);
    }

    /// <summary>Gets the groups declared in XAML; state keys must be unique.</summary>
    public ObservableCollection<ControlGroup> States { get; } = new();
    /// <summary>Gets or sets the selected state. Changing it uses default group motion.</summary>
    public string? ActiveState
    {
        get => (string?)GetValue(ActiveStateProperty);
        set
        {
            if (value is not null && States.Count > 0 && !States.Any(group => GetStateKey(group) == value))
                throw new ArgumentException("The state key must identify a declared group.", nameof(value));
            SetValue(ActiveStateProperty, value);
        }
    }
    /// <summary>Gets whether a state transition is running.</summary>
    public bool IsTransitioning => (bool)GetValue(IsTransitioningProperty);
    /// <summary>Gets a group's state name.</summary>
    public static string? GetStateKey(DependencyObject group) => (string?)group.GetValue(StateKeyProperty);
    /// <summary>Sets a group's state name.</summary>
    public static void SetStateKey(DependencyObject group, string value) => group.SetValue(StateKeyProperty, value);

    /// <summary>Connects state groups to their overlapping visual host.</summary>
    protected override void OnApplyTemplate()
    {
        _motion?.Stop();
        if (_host is not null)
        {
            foreach (var group in _host.Children.OfType<ControlGroup>()) group.PresentationInvalidated -= ChildChanged;
            _host.Children.Clear();
        }
        base.OnApplyTemplate(); _host = GetTemplateChild("PART_StatesHost") as Grid;
        Synchronize(); Reset(ActiveState);
    }

    private static void ActiveChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var presenter = (ControlGroupPresenter)sender;
        if (!presenter._resetting) presenter.Queue();
    }

    private void Synchronize()
    {
        var keys = States.Select(GetStateKey).Where(key => key is not null).ToArray();
        if (keys.Distinct(StringComparer.Ordinal).Count() != keys.Length) throw new InvalidOperationException("Presenter state keys must be unique.");
        if (_host is null) return;
        foreach (var group in _host.Children.OfType<ControlGroup>().Where(group => !States.Contains(group)).ToArray())
        {
            group.PresentationInvalidated -= ChildChanged; group.ResetMotion(); _host.Children.Remove(group);
            if (_restoreVisibility.Remove(group, out var restore)) restore();
        }
        foreach (var group in States)
        {
            if (!_host.Children.Contains(group))
            {
                if (!_restoreVisibility.ContainsKey(group))
                {
                    var original = group.ReadLocalValue(VisibilityProperty);
                    var binding = group.GetBindingExpression(VisibilityProperty)?.ParentBinding;
                    _restoreVisibility[group] = () =>
                    {
                        if (binding is not null) group.SetBinding(VisibilityProperty, binding);
                        else if (original == DependencyProperty.UnsetValue) group.ClearValue(VisibilityProperty);
                        else group.SetValue(VisibilityProperty, original);
                    };
                }
                _host.Children.Add(group); group.PresentationInvalidated += ChildChanged;
            }
            if (group != _current) group.Visibility = Visibility.Collapsed;
        }
        if (_current is not null && !States.Contains(_current)) _current = null;
        if (_current is null && States.Count > 0) { _current = Resolve(); if (_current is not null) _current.Visibility = Visibility.Visible; }
    }

    private ControlGroup? Resolve()
    {
        if (States.Count == 0) return null;
        if (ActiveState is null) return States[0];
        return States.FirstOrDefault(group => GetStateKey(group) == ActiveState)
            ?? throw new InvalidOperationException($"Unknown ControlGroup state '{ActiveState}'.");
    }
    private void ChildChanged() { if (IsTransitioning) Queue(); }

    private void Queue()
    {
        _before = _current?.Capture();
        _motion?.Stop(); _motion = null; _version++;
        _completion?.TrySetCanceled(); _completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (_current is not null) ShowOnly(_current);
        if (_queued) return;
        _queued = true;
        var epoch = _queueEpoch;
        DispatcherQueue.TryEnqueue(async () =>
        {
            if (epoch != _queueEpoch) return;
            _queued = false;
            var version = _version; var completion = _completion!;
            var token = _token; _token = default;
            var target = Resolve(); var source = _current;
            if (_host is null || target is null || source is null || !IsLoaded)
            { _current = target; ShowOnly(target); completion.TrySetResult(); return; }
            var groups = new[] { source, target }.Distinct().ToArray();
            foreach (var group in groups) group.Suspend();
            SetValue(IsTransitioningProperty, true);
            try
            {
                var before = _before ?? source.Capture();
                source.Visibility = Visibility.Visible; target.Visibility = Visibility.Visible;
                _current = target;
                UpdateLayout(); target.ApplyTemplate();
                var after = target.CaptureNatural();
                _motion = new GroupMotion(before, after, true);
                await _motion.RunAsync(token);
                completion.TrySetResult();
            }
            catch (OperationCanceledException) { completion.TrySetCanceled(); }
            catch (Exception error) when (error is InvalidOperationException or ArgumentException or System.Runtime.InteropServices.COMException)
            { /* A missing render context must never prevent the requested state. */ completion.TrySetResult(); }
            finally
            {
                foreach (var group in groups) group.Resume();
                if (version == _version)
                { _motion = null; ShowOnly(target); SetValue(IsTransitioningProperty, false); }
            }
        });
    }

    /// <summary>Selects a named state and awaits its motion, coordinating with a surrounding layout animation.</summary>
    /// <param name="stateKey">A declared StateKey.</param>
    /// <param name="token">Cancels decorative motion and commits the selected state.</param>
    /// <returns>Completion of this selection, or cancellation if superseded.</returns>
    public Task SetActiveStateAsync(string stateKey, CancellationToken token = default)
    {
        if (!States.Any(group => GetStateKey(group) == stateKey)) throw new ArgumentException("The state key must identify a declared group.", nameof(stateKey));
        token.ThrowIfCancellationRequested(); _token = token;
        if (ActiveState == stateKey && !IsTransitioning && _current == Resolve()) return Task.CompletedTask;
        ActiveState = stateKey;
        return _completion?.Task ?? Task.CompletedTask;
    }

    /// <summary>Stops all motion and applies the selected state immediately, for recycling and navigation.</summary>
    /// <param name="stateKey">State to apply; null keeps the selected state.</param>
    public void Reset(string? stateKey = null)
    {
        _version++; _queueEpoch++; _queued = false; _motion?.Stop(); _motion = null; _completion?.TrySetCanceled();
        _resetting = true;
        try { if (stateKey is not null) ActiveState = stateKey; _current = Resolve(); }
        finally { _resetting = false; }
        foreach (var group in States) group.ResetMotion();
        ShowOnly(_current); SetValue(IsTransitioningProperty, false);
    }
    private void ShowOnly(ControlGroup? active)
    { foreach (var group in States) group.Visibility = group == active ? Visibility.Visible : Visibility.Collapsed; }
}
