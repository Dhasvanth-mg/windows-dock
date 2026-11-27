using System.Windows;
using System.Windows.Media.Animation;

namespace WindowsDock;

internal sealed class CasinoMotion
{
    private readonly FrameworkElement owner;
    private CasinoTableVisual? current;
    private Action? finished;
    internal bool Busy => current != null;
    internal CasinoMotion(FrameworkElement owner)
    {
        this.owner = owner;
        owner.Unloaded += (_, _) => Stop();
        owner.IsVisibleChanged += (_, _) => { if (!owner.IsVisible) Stop(); };
        owner.IsHitTestVisibleChanged += (_, _) => { if (!owner.IsHitTestVisible) Stop(); };
    }

    internal void Play(CasinoTableVisual scene, CasinoFrame? before, bool instant, Action? done = null)
    {
        Stop();
        if (instant || !SystemParameters.ClientAreaAnimation || SystemParameters.HighContrast || !owner.IsVisible || !owner.IsHitTestVisible)
        { done?.Invoke(); return; }
        scene.Previous = before;
        current = scene;
        finished = done;
        var duration = scene.Frame.Game == CasinoGame.Slots ? 1450 : scene.Frame.Game is CasinoGame.EuropeanRoulette or CasinoGame.AmericanRoulette ? 1600 : 820;
        var animation = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(duration)) { FillBehavior = FillBehavior.Stop };
        animation.Completed += (_, _) => { if (current == scene) Stop(); };
        scene.BeginAnimation(CasinoTableVisual.ProgressProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }

    internal void Stop()
    {
        var scene = current;
        var done = finished;
        current = null;
        finished = null;
        scene?.BeginAnimation(CasinoTableVisual.ProgressProperty, null);
        if (scene != null) scene.Previous = null;
        done?.Invoke();
    }
}
