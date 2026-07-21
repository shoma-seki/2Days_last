# Hammer Game Core contracts

`HammerGame.Core` is a runtime-only assembly that deliberately contains no enemy, player, stage, UI, camera, prefab, or scene implementation.

## Integration

- Hammer collision code creates `DamageInfo` and calls `IDamageReceiver.ReceiveDamage`. Bosses and future targets implement that interface in their own assemblies.
- Player code owns a `LifeState`. On `Died`, call `RespawnService.RequestRespawn`; a Stage listener reloads or rebuilds the request's `StageId`, then calls `LifeState.Revive` after spawning.
- Store the active stage in a `StageRuntimeState` asset. Its `initialStageId` is Inspector-adjustable.
- Create event-channel assets through **Create > Hammer Game > Core > Events**. Producers call `Raise`; listeners subscribe/unsubscribe to `Raised` in `OnEnable`/`OnDisable`.
- Embed `RespawnSettings` as a `[SerializeField]` in the downstream player/stage component so restart delay and checkpoint use remain Inspector-adjustable.

Event channels carry data only. Scene loading, fades, hammer movement, damage calculation, and enemy behavior stay in their owning modules.
