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

## Light pool

`ILightPoolSystem` (`LightPoolSystem`, a scene or global system) lets many small sources cast real light for the price of a few: `Register(ILightSource)` / `Unregister` (a source gives `LightPosition`, `LightColor`, `LightIntensity`, `LightRange`; read live, so a moving or dimmed source just works), `SetViewer(camera)` (else `_viewer`, else `Camera.main`), `MaxLights` (get/set at run time, for a graphics option; 0 turns the pool off), `SourceCount`, `ActiveLights`.

- It owns `_maxLights` (16) shadowless point lights. Every `_refreshInterval` (0.15 s) it drops sources beyond `_maxDistance` or whose light can't reach the view frustum, groups the rest by grid cell (one light per cell, at the intensity-weighted centre, colour averaged, intensity the sum capped at `_clusterBoost` (2) × the brightest), scores cells by intensity / (1 + distance²) and gives the best ones a light. Cells are `_cellSize` (0.75 m) near the viewer and double past 1, 3, 7… × `_detailDistance` (8 m); while there are more cells than lights, every cell grows by √2 (up to `_maxLevel` 8 steps) and shrinks back a step once the finer cells would fit in `_relaxShare` (0.6) of the lights, so every visible source gets some light, shared more coarsely far away.
- A lit light carries on to the nearest chosen cell within one cell size and glides there (`_followSharpness`); one with none fades out over `_fadeTime`, and a cell that comes into view or range fades in on a dark light. A newly registered source doesn't wait: it is grouped in the same frame (the pool runs in `LateUpdate`) and starts at full brightness, taking the dimmest fading light if none is dark; a source whose cell splits keeps the brightness it had. Positions follow their sources every frame.
- Give sources a glowing material too (emission or similar, with bloom): sources without a light still read as lit from afar.
