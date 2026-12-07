# VisualEffects card

`Snowraph.VisualEffects`. No README.

- `IVisualEffectSystem.PlayVisualEffect(position, VisualEffectData, played)` spawns a pooled effect. `played` receives the `IVisualEffect` (`Play`, `Stop`, `Stopped` event, `RootTransform`, `GetModifiers<T>()`).
- `VisualEffectData` asset: `_id`, `_prefab` (with a `ParticleVisualEffect`), `_basePoolCount`.
- Modifiers on the prefab tweak a play: `IntensityVisualEffectModifier.Intensity` (scales rate, size, speed, alpha), `StartColorVisualEffectModifier`.

```csharp
_effects.PlayVisualEffect(hit.point, _sparks, effect =>
{
    effect.GetModifiers<IntensityVisualEffectModifier>().Intensity = force;
});
```
