using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class UIManager
{
    private readonly Dictionary<UIBase, List<Action>> _release = new();

    // Only the screen's actual close ends a lifetime. Covered panels can be inactive.
    public void WhenClosed(UIBase owner, Action release)
    {
        if (owner == null) throw new ArgumentNullException(nameof(owner));
        if (release == null) throw new ArgumentNullException(nameof(release));
        if (!_release.TryGetValue(owner, out var actions))
            _release.Add(owner, actions = new List<Action>());
        actions.Add(release);
    }

    public void Bind<T>(T owner, Action<T> attach, Action<T> detach) where T : UIBase
    {
        if (owner == null) throw new ArgumentNullException(nameof(owner));
        if (detach == null) throw new ArgumentNullException(nameof(detach));
        attach(owner);
        WhenClosed(owner, () => detach(owner));
    }

    // Explicit rebinding and manager shutdown use the same path as navigation.
    public void ReleaseBindings(UIBase owner)
    {
        if (ReferenceEquals(owner, null)) return;
        _release.Remove(owner, out var actions);
        if (_captures.TryGetValue(owner, out var capture)) capture.Dispose();
        if (actions == null) return;
        for (int i = actions.Count - 1; i >= 0; i--)
        {
            try { actions[i](); }
            catch (Exception error) { Debug.LogException(error); }
        }
    }

    public void ReleaseAllBindings()
    {
        foreach (var owner in new List<UIBase>(_release.Keys)) ReleaseBindings(owner);
        foreach (var capture in new List<InputCapture>(_captures.Values)) capture.Dispose();
    }

    private void Closed(UIBase owner, Action<UIBase> callback)
    {
        ReleaseBindings(owner);
        callback?.Invoke(owner);
    }

    // A non-modal overlay does not steal input. Explicit captures take precedence
    // only while the owner is on top. Hiding a page releases its capture.
    private readonly Dictionary<UIBase, InputCapture> _captures = new();
    private int _consumedFrame = -1;
    public bool InputConsumed => _consumedFrame == Time.frameCount;
    public void ConsumeInput() => _consumedFrame = Time.frameCount;

    private UIBase PageOrSelf(UIBase owner) =>
        owner != null && _pagesByOwner.TryGetValue(owner, out var page) ? page.Page : owner;

    public UIBase InputOwner
    {
        get
        {
            for (int i = _shownOverlays.Count - 1; i >= 0; i--)
            {
                var overlay = _shownOverlays[i];
                var page = PageOrSelf(overlay);
                if (_captures.ContainsKey(page)) return page;
                if (_captures.ContainsKey(overlay)) return overlay;
            }
            var top = TopPanel ?? CurrentRoot;
            return top != null && _captures.ContainsKey(top) ? top : PageOrSelf(top);
        }
    }

    private InputCapture ActiveCapture =>
        InputOwner is { } view && _captures.TryGetValue(view, out var value) ? value : null;

    public bool HasInputCapture => ActiveCapture != null;

    public IDisposable CaptureInput(UIBase owner, Action cancel)
    {
        if (owner == null) throw new ArgumentNullException(nameof(owner));
        if (cancel == null) throw new ArgumentNullException(nameof(cancel));
        if (InputOwner != owner && TopPanel != owner && !_shownOverlays.Exists(o => o == owner || PageOrSelf(o) == owner))
            throw new InvalidOperationException("Input capture requires a foreground view.");
        if (_captures.ContainsKey(owner))
            throw new InvalidOperationException("Release the previous input capture before acquiring another.");
        var capture = new InputCapture(this, owner, cancel);
        _captures.Add(owner, capture);
        return capture;
    }

    public bool CancelCapturedInput()
    {
        var capture = ActiveCapture;
        if (capture == null) return false;
        ConsumeInput();
        capture.Dispose();
        capture.Cancel();
        return true;
    }

    private sealed class InputCapture : IDisposable
    {
        private UIManager _manager;
        private readonly UIBase _owner;
        internal readonly Action Cancel;

        internal InputCapture(UIManager manager, UIBase owner, Action cancel)
        {
            _manager = manager;
            _owner = owner;
            Cancel = cancel;
        }

        public void Dispose()
        {
            _manager?._captures.Remove(_owner);
            _manager = null;
        }
    }
}
