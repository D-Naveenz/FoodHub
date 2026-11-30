namespace Dhara.Extensions.WinUI.Controls;

/// <summary>Compatibility façade over the group's shared transition engine.</summary>
/// <remarks>New connected-state consumers should use ControlGroupPresenter. Both groups must be measured on the UI thread.</remarks>
public sealed partial class ControlGroupTransition : IDisposable
{
    private readonly ControlGroup _compact, _expanded;
    private GroupMotion? _motion;
    private int _version;
    /// <summary>Creates a transition between two presentations.</summary>
    public ControlGroupTransition(ControlGroup compact, ControlGroup expanded)
    { _compact = compact ?? throw new ArgumentNullException(nameof(compact)); _expanded = expanded ?? throw new ArgumentNullException(nameof(expanded)); }
    /// <summary>Runs the standard morph or its reverse, honoring group/child overrides.</summary>
    public async Task AnimateAsync(bool expanding, TimeSpan duration, CancellationToken cancellationToken = default)
    {
        Reset(); cancellationToken.ThrowIfCancellationRequested();
        if (_compact.Orientation != _expanded.Orientation) throw new InvalidOperationException("Group orientations must match.");
        if (duration <= TimeSpan.Zero) return;
        var version = _version;
        _compact.Suspend(); _expanded.Suspend();
        try
        {
            var source = expanding ? _compact : _expanded; var target = expanding ? _expanded : _compact;
            _motion = new GroupMotion(source.CaptureNatural(), target.CaptureNatural(), true, duration);
            await _motion.RunAsync(cancellationToken);
        }
        finally { _compact.Resume(); _expanded.Resume(); if (version == _version) _motion = null; }
    }
    /// <summary>Restores temporary presentation state immediately.</summary>
    public void Reset() { _version++; _motion?.Stop(); _motion = null; }
    /// <summary>Releases temporary motion state.</summary>
    public void Dispose() => Reset();
}
