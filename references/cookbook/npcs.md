# NPCs and actors

Read when: you control or puppeteer actors, make them walk with the game's path finding, change whose side they fight on, dress or arm cannibals, use Kelvin and Virginia's give bag or the tactipad, or hide, hit or ragdoll actor bodies.

Sections: [AI (Vail)](#ai-vail) · [Walking with the game's path finding](#walking-with-the-games-path-finding) · [Sides and the fighting mind](#sides-and-the-fighting-mind) · [Keeping an actor where you want it](#keeping-an-actor-where-you-want-it) · [Other mods and your actors](#other-mods-and-your-actors) · [A new native creature](#a-new-native-creature) · [NPC armour and held weapons](#npc-armour-and-held-weapons) · [Kelvin, Virginia, grab bags and the tactipad](#kelvin-virginia-grab-bags-and-the-tactipad) · [Actors: hiding bodies, hitboxes and ragdolls](#actors-hiding-bodies-hitboxes-and-ragdolls)

## AI (Vail)

- **Take control of an actor**: the same prefix on three methods, skipping the original for your actors *(tested: SP, host + client, dedicated server; Captives 2.0, Joyride 1.0.14)*:
  - `VailActor.ChooseNextAction` (`__result = false; return false`): what the players' build calls.
  - `VailControllerBase.Run(VailActor vailActor, ...)` (same): **the dedicated server's build has `ChooseNextAction` inlined into `VailActor.Tick`**, so the hook above never fires there and the NPC walks off by itself. There the tick calls `Run`; in the players' build nobody calls it. Hook both.
  - `VailActor.PerformAction` (`return false`): actions also start without a choice (the next step of a sequence, a reaction to a hit).
  - Once, when you take it: `InterruptCurrentAction(InterruptReason.Unknown)`, `ClearActiveAction()`, `SetCurrentState(State.World, false)`, `VailWorldSimulation.RemoveActorFromFamily(ws)`, `ws._alwaysRelevant = true` (or it despawns when far).
- With the brain off, `SetupMoveToWorld/Target` barely moves. For anything beyond a few metres run the game's own walk ([below](#walking-with-the-games-path-finding)). For the last steps, and for places its map doesn't cover (a player's house, a boat), puppeteer it: `_goalRotation = LookRotation(dir)` + `Animator.SetFloat("Speed", 0.35 walk | 0.55 trot | 0.85 run)`; root motion moves it and it vaults small obstacles.
- **Turning on the spot**: outside its own actions the game resets `_goalRotation` every frame, and most bodies never turn while standing. Set it every frame and turn the body yourself: `var m = actor._moveState; m.AddYaw(Mathf.Clamp(Mathf.DeltaAngle(m.Yaw(), wanted) * 5, -190, 190) * Time.deltaTime)`.
- Animator parameters differ per body (women, muddies, giants): read `animator.parameters` once per body into a dictionary and set only what exists. A missing one logs a warning on every call.
- `_jumpMinHeight = 50` stops an actor from vaulting (0.15 is the game's value): with a pose bool on in front of a wall it jumps up and down for ever.
- **Walking an actor yourself knows no cliffs.** Before each step ray down from 1.8 m above a point 1.1 m ahead with `ProjectSettings.StandableLayerMask()`; nothing within 1.7 m below its feet = edge: stop, don't steer on. The game's own path walk also swings out in wide bends: check along `transform.forward`, halt, turn on the spot to `_pathNodes[_pathIndex]`, go on. And aim paths at a node of the actor's *own* area (`NNConstraint.constrainArea`): the nearest node to a goal over water or past an edge can lie at the foot of the cliff. (Tested: SP, dedicated server; 13 cliffs.)
- Poses by bool: `Sit`, `Pray`, `IdleFidget`, `CatchBreath`, `InvestigateBush`, `EatFood`, `Attack` + `AttackType`. Clearing the bool doesn't end the clip, and the body can't walk before it is over: [letting go of a gesture](#gestures-start-hold-let-go).
- Health: `DamageActor(d, preventDeath)` (negative heals; `preventDeath: true` never kills; after `DamageActor(500, false)` the actor counts as dead only a moment later), `GetHealth()`, `ForceDeath()`. Every hit the host receives ends in `VailActor.DamageActor(ref float damage, ...)`: a prefix there is the one place to scale or stop the harm an actor takes. State: `GetState()._id == State.Stunned._id`. Status: `HasStatusEffect(StatusEffectType.X)`, `StatusEffectCount`, `RemoveStatusEffect`; `StatusEffectType` = Unknown 0, Burning 1, Electrocute 2, Stun 3, KnockBack 4, KnockDown 5, Drown 6, Injured 7, Cold 8, Bleeding 9, Dragged 10, Poisoned 11, SkunkSpray 12. Muddies' claws stack poison on whoever they hit, and it runs on for a minute after the fight.
- `ClassId`: Cannibal 1, Creepy 2. Night spawns creepies that attack nearby actors.
- **Make others ignore an actor** (Kelvin, Virginia, cannibals): switch off what they see, the body's own stimulus: `actor._actorStimuli.enabled = false`, or `SetValid(false)` for a while. Nobody targets it any more and it costs nothing. The game never touches `_isValid` itself, so put it back before the body returns to the pool.
- **Don't hook `VailActor.IsValidStimuli(IStimuli)`** for that: every actor asks it about every stimulus. Measured: ~7 calls per frame in a calm village and 12,000 per second with a dozen wild cannibals around.
- Head look without patches: rotate the head bone (`C1:C_head0_SC`) in `GlobalEvents.OnLateUpdate`. Hand bone `C1:R_hand00_SC`.
- GPS: `GpsWorldActorLocators` / `SetActorGpsLocator(worldSimActor, true, iconIndex)`; icons in `GPSLocatorIcons._iconDataList`.
- GPS icons on every actor of a type, with your own icon set *(from Toni Macaroni's mods, not tested in game)*: ship a `GPSLocatorIcons` asset in a bundle (`LoadAsset("...").Cast<GPSLocatorIcons>()`, `HideAndDontSave`), and on `BeforeLoadSave` add a `Sons.Gameplay.GPS.GPSLocator` to each cannibal and creepy pool prefab ([08](../08-performance.md#pattern-change-the-prefab-not-every-instance)) with `_isActive`, `_pointOfInterestName`, `_locatorIcons`, `_currentLocatorIconId`, `_uiStyle = GPSLocator.Style.IconOnly`, `_iconScale`, `_pulseIcon`, `_deactivateTrackerOnDisable = true`, `_initialized = false`. To apply new settings to live actors, set the fields and toggle `enabled` off and on.
- Rewrite an actor type's behaviour through its AI data (Virginia's combat) *(from Toni Macaroni's mods, not tested in game)*: `ActorTools.GetPrefab(type)._controller.GetStateSet(State.Combat)` returns a `StateSet` whose `_groupsList` (Il2Cpp `List<GroupListItem>`, each with `.Name` and `._group`) holds the behaviour groups ("Point At Enemies", "Flee From Enemies", "Hide Behind Player", " Back Away" with a leading space...). Assign a new filtered list to `_groupsList`, then **call `stateSet.CacheRuntimeGroupList(true)`**. Per group: `_cooldownMin` / `_cooldownMax`, and `_conditionSet._conditions` (an empty Il2Cpp list drops a precondition). Keep the original list to restore. Edits on the prefab's controller apply to every copy; AI runs on the host, so this is a host-side change. Changing one actor instead of the whole type: [below](#sides-and-the-fighting-mind) *(tested)*.
- Stop an actor type from spawning: prefix `VailWorldSimulation.SpawnActor(VailActor prefab)`, null-check `prefab`, return false for `prefab.TypeId == VailActorTypeId.John2` (or your type). Spiders: prefix `PickUp.CheckSpiderChance` (false), and set `SpiderWeb._spiderSpawnChance = 0` in `SpiderWeb.OnEnable` *(from Toni Macaroni's mods, not tested in game)*, re-verify the targets.
- Turn or place an actor instantly: `A.SetPositionAndRotation(pos, rot, true)`. Setting `transform.rotation` alone is overwritten by the actor on the next frame.
- Regular women: their animator controller name starts with `FemaleCannibal` and has `Sit` but no `Limping` (men and muddy women have both). `VailActor._isFemale`. The biggest bodies (heavy, fat women) have neither; `FatFemale` also has no armour system. Every cannibal body carries **all** the outfits of its kind, switched off: turning child renderers on and off is enough to change its clothes.
- **Activation and culling** (names from the interop, logic not verified): the host's `VailWorldSimulation` keeps a `WorldSimActor` for every actor and decides which become real `VailActor`s. `UpdateRelevantSpawnZones(List<PlayerLocation.ViewerInfo>)` takes every player's view; `CheckShouldActivate(...)` with `WorldSimActor.IsRelevant` / `IsRelevantToAny` (`_relevantDistance`) and `VailActorManager.AtMaxActiveForType` pick what to activate (`ConvertToVailActor`); `DeactivateActors(List<VailActor>)` / `VailActorManager.DeactivateOrDestroyActors()` → `VailActor.Deactivate(destroyWorldActor)` turn them back (`ConvertFromVailActor`). Guests only mirror it: `VailActorNetworked.SendActivateEvent` → `OnActivateClient(ActivateVailActor)` → `VailActor.NetworkActivateClient(bool)`. `WorldSimActor._alwaysRelevant = true` keeps an actor out of the distance cull (verified for captives that follow a player far away). A guest-only mod cannot keep an actor alive or take its Bolt control: both are host decisions (`BoltEntity.AssignControl(connection)` on the host).
- Voices: `event:/mutants/mutant_jack/regular_male_01/regular_male_01_<idle_calm|feeding_on_meat|idle_praying|dying_to_recover|melee_attack|freakout>`.

## Gestures: start, hold, let go

*(Tested: SP, host + client, dedicated server; Captives 2.0.3 `Captive.cs` `Pose`, `Bend`, `Loose`, `Thrall.cs` `Hold`, `Rise`.)* An animator bool starts a gesture. Switched off again, the clip still plays to its end, and only then can the body walk: people "work" for ten seconds at a stick they pick up, whatever time you gave them.

| Bool (men's animator) | Clip |
|---|---|
| `InvestigateBush` (state 1483236673) | 10.0 s: bent a little from 1.2 s, lowest at 7.5 s, up again from 8.2 to 9.5 s |
| `DrinkWater` (-569014872), `MournBody` (654183460) | 8.4 s and 9.1 s: on the knees from 1.2 s, up again from ~6.7 s; `DrinkWater` moves the body 0.7 m forward |
| `LookAround`, `IdleLook`, `IdleFidget`, `EatFood` | 16.4 s, 10.7 s, 8.3 s (some variants 16.7 s), 17.5 s |
| `Sit`, `Crouch`, `Pray`, `CatchBreath` | hold as long as the bool is on, then a clip for getting up: 5.7, 3.7, 2.0, 1.8 s, upright after ~45 % of it |

- **Let go**: note `GetCurrentAnimatorStateInfo(0).fullPathHash`, clear the bool, wait 0.2 s and until `!IsInTransition(0)`. Still the same state: `CrossFadeInFixedTime("idleAggressive", 0.4f, 0)` (0.7 s from the knees). Another one shorter than 6.5 s: that is the clip for getting up, cross-fade at 45 % of it. Then walk. On its way 0.8 s after the gesture instead of 5 to 10 s, and nothing slides.
- **Start where the body bends**: right after setting the bool, `CrossFadeInFixedTime(1483236673, 0.35f, 0, Mathf.Clamp(7.6f - seconds, 1, 6.2f))` is lowest when `seconds` are over. Again with every blow of a hammer, and it dips with each. Bodies that kneel instead (women, muddies: `DrinkWater`): offset 1 s. `HasState(0, hash)` first, and never offset a real drink: its first second carries the body to the water.
- **Other players see none of it by themselves**: see "Your own clips on the other players' screens" below.
- Attacked in the middle of it: cross-fade to the idle at once (0.3 s), then hand over to the fight.
- Bodies outside the camera's view keep their state machine but not their bones (`CullUpdateTransforms`): set `cullingMode = AlwaysAnimate` before measuring a pose.

## Your own clips on the other players' screens

*(Tested: host + client, dedicated server; Captives 2.0.3 `Captive.cs` `Play`, `Mimic`.)* `CoopMecanimReplicator` (`Sons.dll`, global namespace, on the actor) sends an actor's animation. Clients get **neither the bools nor `Speed`**, only which state it is in, so `animator.GetBool` tells a client nothing, and there a body stays in its state until it is told of another one.

- With `_useEventBasedSync` (men, women, muddies) the owner sends one Bolt event per new state, but **only if that change is in the game's own list**: `FindTransitionData(from, to, anyState)`. A `CrossFade` from code always counts as "any state" (`GetAnimatorTransitionInfo(0).anyState` is true), and the list has next to none of those. So **no cross-fade of yours is ever sent**: the host sees it, everybody else sees a man standing upright in his bed.
- Giants (`HeavyMale`) don't use events and follow the synced state hash: your clips just work there.
- So after your own cross-fade, on the host, send it the game's way:

```csharp
an.CrossFadeInFixedTime(hash, blend, 0, seconds);
if (BoltNetwork.isServer && rep._useEventBasedSync && rep.isActiveAndEnabled && rep.entity.isAttached)
    rep.StartCoroutine(rep.SendTransitionEventDelayed(hash, 0, seconds / clipLength, rep.entity, false, rep._eventDelayFrames));
```

- On a client, `var told = rep._layersToSync[0]` ("Base Layer" on every body): `told.Hash_Recv` is the state the host's body is in. Read it for "is it asleep" and "are its hands busy".
- A body that missed its event (out of sight, inactive) stays wrong. The cure, on the client: when it is in another state than `Hash_Recv` three times in a row, 0.3 s apart, `told.Hash = told.Hash_Recv; rep.UpdateRemoteTargetAnimatorState(0);`.
- `GlobalEvents.OnLateUpdate` does fire on a dedicated server (tested: Joyride moves a creature hanging from an excavator there). If your late handler is only for visuals and you skip it on servers, a pose you start or hold must also run from `OnUpdate` there.
- `_logEvents` and `_logCrossFades` on the replicator make the game write every one of them to the player log.

## Walking with the game's path finding

*(Tested: SP, host + client, dedicated server; Captives 2.0 `Native.cs`, `Moves.cs`.)* The game's AI is data: `actor._controller._stateSets → _groupsList → ._group._thoughts → GetSequence()` gives `MaeSequence`s, and the one named `WalkTo` holds a single `MoveTo` action. Copy it, set your own pace and stop distance, and start it on an actor whose brain you hold:

```csharp
// once per pace and stop distance; bodies without a WalkTo: take it from _actorPools.GetPrefab(VailActorTypeId.Carl)
var seq = Object.Instantiate(walkTo);            // keep it in a static list, HideAndDontSave
var m = seq._actions[0].Cast<MoveTo>();
var speeds = new SpeedRangeSet { _threshold = 0.75f, _lastEvalDistance = -1 };
foreach (var (from, v) in new[] { (0f, 0.35f), (3f, 0.55f), (6f, 0.85f) })   // slower as it gets closer
{ var r = SpeedRangeSet.Convert(v)._ranges[0]; r._distance = from; speeds.Add(r); }
m._speeds = speeds; m._minDistance = 1; m._maxDistance = 1.5f; m._maxPathEndDistance = 4; m._stopIgnoreY = true;

// the goal: an object of yours (created inactive, _isValid = true, _positionType = Transform, then activated)
Stimuli.Unregister(goal);                        // GuardPointStimuli: so that wild ones never pick it
goal.transform.position = point;
actor.SetActiveStimuli(goal.Cast<IStimuli>());
actor.SetActiveAction(seq);
var mine = actor._activeActionInstance?.Pointer; // still walking while the actor's active action has this pointer
```

- Stop: `InterruptCurrentAction(InterruptReason.Unknown); ClearActiveAction()`. The walk sets the pace once when it starts: to change it, end it and start another copy. Moving the goal object while it walks works (do it when the target moved more than ~0.6 m).
- Your own walk goes through `SetActiveAction`, so the `PerformAction` hook above does not stop it.
- **Is there a way?** `AstarPath.active.GetNearest(p, nn)` with `nn = NNConstraint.Default; nn.graphMask = actor.GetNavGraphMask()`. Two points are connected when `node.Area` is the same; `nn.constrainArea = true; nn.area = part` gives the nearest point of that part. Ledges, roofs and islands are parts of their own.
- **The end of a walk**: a moment after its action is over, the game sets `Speed` to 0. If your own last steps have begun by then and you only send changes, the body stands still for seconds while you believe it walks: compare with `animator.GetFloat("Speed")`, not with the last value you set.
- **Muddies** run where others walk and turn in bends of ~2 m: they circle round and round a goal right beside them (10 s for 4 m). Closer than 3 m, more than 55 degrees off and nothing in between (path left < distance + 0.7 m): end the walk, turn on the spot, go straight.
- **Stuck check** every 3 s: compare the path left (`_pathNodes` from `_pathIndex` on), not the straight distance, or a detour around a lake counts as stuck. Not closer and not moved: walk straight for 2 s, then around the obstacle.
- Follow a player into places off the map by walking along their footsteps (a point every metre), and put followers in rows behind them, not all on one spot.
- Your own buildings: add a `Pathfinding.NavmeshCut` (rectangle, `useRotationAndScale`, [not wider than needed](crafting-structures.md#buildings-made-of-the-games-own-meshes)) on the host so that actors walk around them.
- Actors far from every player hardly move (their animation is culled): never wait for one to arrive somewhere out of sight. Move its record instead ([below](#keeping-an-actor-where-you-want-it)).

## Sides and the fighting mind

*(Tested: SP, host + client, dedicated server; Captives 2.0 `Native.cs`, `Battle.cs`.)* Whom an actor attacks depends on two things: the kind of stimulus its body carries (`_actorStimuli`) and its lists of friends and enemies (`_stimuliGroups`, a `StimuliGroupList` with `Groups/Enemy`, `Groups/Friend`, `Groups/Prey`, `Groups/Food`, each a list of stimulus type names).

- **Nobody's enemy**: disable the body's stimulus (above). **On your side**: give it another one, a child object with a `TimmyStimuli` (a type nobody uses on the island; `_parentActor`, `_isValid = true`, `_visibleRangeMultiplier = 1`, copy `_positionType` and the illumination fields from the old one) set as `actor._actorStimuli`, plus a `StimuliGroupList` of your own: enemies `Cannibal`, `Muddy`, `Creepy`; friends `Player`, `Robby`, `Virginia`, `Timmy`. Then add `"Timmy"` to `Groups/Enemy` on the cannibals' prefabs (`_actorPools.GetPrefab(VailActorTypeId.Carl)`, `Fingers`), or they never fight back. After every change: `list._cacheDirty = true; list.CacheTypes();`.
- **Let the game fight for you**: allow the brain again and give the actor an edited copy of its own `VailController`: `Object.Instantiate(actor._controller)`, remove the groups you don't want by name (fleeing, climbing, eating the dead, breaking structures, calling others), `stateSet.CacheRuntimeGroupList(true)`, `actor._controller = copy`. One copy per original controller, never edit the shared asset. Then animator bool `InCombat` and `SetCurrentState(State.Combat, false)`. It runs in, combos, dodges and blocks like any cannibal.
- Sometimes that mind just stands there (a body of another tribe, a foe it has no path to): after 2.5 s without an active action, fight by hand for a while (`AttackType` 2-3, `Attack`, `DamageActor` 0.45 s later).
- **Never both at once.** While you drive the body in a fight (your own blows, a charge at a target you chose), hold the game's mind back with the hooks above, or it turns the body away between two of your steps.
- **Courage**: stats decide between circling and attacking. `actor._statsManager._statsManager._stats`, by type name `AngerStat`, `MoraleStat`, `EnergyStat`, `FearStat` → `SetCurrentValue(v)`; set them again every ~2 s in a fight. How hard it hits: `_gameSettingsDamageMultiplier`.
- `_useNearbyInfluences = false` outside fights: cannibals work each other up (anger and fear spread to neighbours), and a camp full of them raged all day and cost far more than calm ones.
- **Friendly fire**: prefix `Sons.Gameplay.MeleeWeapon.OnTriggerEnter(Collider other)` and return false when `__instance._ownerActor` and what it hit are on the same side. It runs on the machine that owns the swing: patch it everywhere.
- Cannibals drag a dying friend out of a fight: disable the `RescueDragStimuli` on `actor._dyingObject` of the ones you hold.
- **Undo everything** when the body is let go or goes back to the pool (stimulus, groups, controller, multiplier, influences): the next wild cannibal gets the same body.

## Keeping an actor where you want it

- **The world simulation has its own plans.** Out of sight it sends its cannibals on errands (home, to a camp). For yours, twice a second: `ws._moveToDest = WorldSimActor.MoveToDest.None` and `ws.SetPosition(p)` when it is more than 2 m off. `ws._keepAboveTerrain = false`, or anything under an overhang or in a cave is put on top of the hill.
- **Caves and bunkers**: `ws.SetAreaMask(area)` and, on the live actor, `SetNavGraphMask(VailWorldSimulation.Instance().GetNavGraphMaskForArea(area, false))`. A player's own area is `Sons.Areas.CaveEntranceManager.CurrentAreaMask` (each client has to tell the host). **It can be stale**: it changes at cave mouths, and dying or a teleport skips those, so somebody on a meadow still counts as underground and actors with that area can't be seen. Check it against the ground: higher than 1.5 m below the terrain is outside.
- **It may refuse to bring one back** next to a player's base. After ~3 s in range without a body: `VailWorldSimulation.Instance().ConvertToRealActor(ws, out _, null, false, false)`.
- **Room for more**: held actors count towards how many the game keeps active. Raise `_actorPools._maxCannibals` / `_maxMuddies` / `_maxCreepies` by the number you hold (keep the originals), or the island gets emptier with every captive.
- **Beds and seats**: `EnableController(false)`, then `SetPositionAndRotation(at, turn, true)` + `_moveState.ClearFalling()` every `LateUpdate` (on a dedicated server too: if your late handler is skipped there, do it in the tick). `_visualRoot.localPosition = default` each frame, or the ground alignment pulls a sleeper down to the floor under the bed.
- **A gesture moves the body**: kneeling, hammering and stirring have root motion of their own, and after a minute the worker stands a metre away, or on the table. Hold it on its spot in the same way while it works. Not where somebody else stands already.
- **Traps** leave them alone: prefix `BaseTrapController.OnTrapTriggered`. **Never** hook `BaseTrapController.IgnoreActor`: its code is shared with hundreds of other methods ([05](../05-il2cpp-gotchas.md#merged-functions)).
- Lookups: `actor.GetWorldSimActor()` instead of `FindWorldActor(id)` (a search through everything on the island), `VailActorManager.FindActiveActor(type)` is cheap, `GetActiveActors()` is not ([08](../08-performance.md#measured-costs-redloader-086-a-normal-save)).

## Other mods and your actors

Mods with their own soldiers or turrets look for cannibals by class and shoot yours. Offer a tiny public static API that needs no reference to call (Captives: `Captives.Api.IsOurs(VailActor)`, `IsThrall`, `IsDown`, `NameOf`) and look it up on the other side with `AccessTools.Method("Captives.Api:IsOurs")?.CreateDelegate<Func<VailActor, bool>>()`; null means the mod isn't there.

## A new native creature

*(From userxtds's Brown Bears 1.0.0, read from its dll. Not tested by us. The mod is all rights reserved: use the approach, never its code or assets.)*

A creature the game treats as its own (spawners, save, pathfinding, other creatures reacting, network sync) instead of a GameObject you drive yourself. The steps, once the world's `VailWorldSimulation`, `CharacterManager.Instance` and `VailActorManager._instance` exist (retry every couple of seconds until they do), all undone on leaving the world:

- **Type id.** Pick an unused `VailActorTypeId` value and set its class in `VailTypes._typeToClass[id]` (`VailActorClassId` 3 is Animal). Call `VailTypes.GetActorClass` once first so the table exists, check the slot is free (class 0 or 3) and that `sim._actorPools.PoolExists(id)` is false, and keep the old value to restore. A postfix on `VailTypes.ToString(VailActorTypeId)` gives it a name. A fixed id clashes with any other mod that picked the same one: check before taking it.
- **Prefab, built in code**, kept inactive under a `DontDestroyOnLoad` holder. Root on layer 19, tag `enemyRoot`. On it or under it:
  - the bundle's model with its `Animator` (`applyRootMotion = true`), `VailActorAnimEvents`, a `RagdollManager` (lists may be empty);
  - `VailActorLods` (one `LodGroup` with the skinned renderers and distances) and `AlignToGround` on the visual root;
  - per bone, a trigger `SphereCollider` + kinematic `Rigidbody` on layer 14, tag `enemyCollide`, with a `DamageNode` (name from a `DamageNodeMap` such as `head`, `body`, `leg/left/lower`; multipliers per damage kind) and a `BallisticObject` using the game's `SonsCannibalFlesh` material (`Resources.FindObjectsOfTypeAll<BallisticMaterial>()`);
  - attack volumes on the paws and jaw: layer 15, tag `Weapon`, a `MeleeWeapon` with `_damage` and `_meleeWeaponData`, inactive until an attack animation switches them on;
  - `CharacterController`, `DamageController` (`_damageNodes`), `VailStatsManager` with every stat the brains read (Affection, Anger, Health, HeartRate, Energy, Fullness, Hydration, BloodAlcohol, Fear, Morale, Religious, Temperature, Clean), `Seeker` + `FunnelModifier` (A* pathfinding), `FallingTreeDamageReceiver`, `VailActorStateFX`, `GibSystem`, a bush pusher (layer 17, tag `enemyBlocker`), `LookAtIK` + `VailLookAt`, and the `VailActor` itself wired to all of them.
- **Register it.** A `CharacterDefinition` (`_id`, `_aliases`, one `CharacterVariation` whose `_prefab` is the root) added to `CharacterManager.Instance._definitions`, then `sim._actorPools.CreatePoolIfNeeded(id, actor)` and set the pool's `reusable`, `maxActive`, `powerLevel`. After that the game's own spawn command and spawners accept it.
- **Brain.** A `VailController` ScriptableObject made in code: `_stateSets` (one `StateSet` per `State`: World, Combat, Any, Dead...) → `Group` (priority, `StatDriver`s such as `Stats/Fullness` or `Traits/Anger`, `!` to invert, cooldown range) → `Thought` (`_stimuliTargetId` such as `Groups/Enemy`, `Groups/Prey`, `Creepy`; `_stimuliQueryType` `Near` / `Far`; `_maxDistance`; `_conditions`; the `State` to switch to) → `MaeSequence` of `ActionTemplate`s (move, face, circle, hold while an `AnimatorSetValue` sets a parameter). `Condition._conditionType` covers `Stat`, `Distance`, `PlayerDistance`, `VerticalOffset`, `State`, `IsSeason` / `NotSeason`, `TimeOfDay`, so sleeping at night or in winter is data, not code. Keep every Il2Cpp object you create in a static list or the GC takes it. They check season and night conditions once against the live game and flip the ones that read inverted.
- **Spawning.** `VailSpawner` components on your own objects: a `BoundsShape` volume, `_characterDefinition`, a `_uniqueId` of your own range, `_spawnRatePerDay`, `_maxPopulation`, `_spawnOnTerrain`, `_dontSpawnInVillages`, `_dontSpawnByPlayers`.
- **Save.** The creatures ride the game's own creature save. On load the type is not registered yet, so a prefix on `VailWorldSimulation.DeserializeSaveData(VailSaveData)` takes your `ActorData` (by `TypeId`) and your spawners' `VailSpawnerData` out of the lists, a postfix raises `VailWorldSimulation._currentUniqueId` / `_currentFamilyId` past them, and they are restored once registered (`spawner.Sons_Ai_Vail_ISpawner_OnLoad(data)`). A postfix on `ActorMemoryManager.Save(VailSaveData)` writes held records back, so nothing is lost if the world is saved before they were restored.
- **Seen by other creatures.** Your own `MonoBehaviourStimuli` subclass (injected), added to `Stimuli._stimuliTypeInfo` with a `StimuliInfo` copied from an existing type (moose) and a new `TypeId`, growing `Stimuli._stimuliByType` by one list. Then add it to the groups the other brains query.
- **Senses and character.** A postfix on `VailActor.DoVisionRaycast` can make a target count as seen (smell through cover); a prefix on `VailActor.SetWorldSimActor` is where per-individual traits are applied.
- **Multiplayer.** A `BoltEntity` on the prefab with a prefab id of your own and `_serializerGuid = BoltFactories.MecanimVailActorState`, using the game's `VailActorNetworked`. To keep players without the mod connected: clients say hello on a custom packet, the host remembers who did, and an injected component implementing `IEntityReplicationFilter.AllowReplicationTo(BoltConnection)` only replicates the creature to those. Theirs is `platform: Client`: nothing here was built for dedicated servers ([07](../07-multiplayer.md#dedicated-servers)).
- **Sound.** Their own FMOD bank: see [sound-vfx](sound-vfx.md#sound).

## NPC armour and held weapons

Verified on cannibals in Captives 1.6.x.

- Armour: `actor._armorSystem.TryCast<Sons.Wearable.Armour.NpcArmourSystem>()`. `_armourSlots` (10 on human cannibals: index 1 chest, 0 head, 4/5 forearms, 8/9 shins, 6/7 thighs, 2/3 upper arms) of `ArmourSlotInfo` (`_slot`, `_piece`); each slot has `_armorTierPieces`.
- To show exactly N pieces: for each missing slot take the **first tier that has an `ArmourPiece`** (regular cannibals keep an empty first tier), set `tp.Enabled = true` (a tier the body didn't roll stays off and spawns nothing), then `SpawnArmourPiece(tp)` + `SetupArmourPiece` + `SetActive(true)` / `ShowRenderer(true)`. Hide extras with `SetActive(false)` + `ShowRenderer(false)`. **Don't call `SetArmorLevel`** to reset first: it destroys the pieces already worn at the end of the frame, after your loop counted them as on. Each body keeps its own style (leaf or bone).
- Breaking: `NpcArmourSystem.Sons_Ai_Vail_IArmorSystem_BreakArmorSlot(int slotId, Vector3 velocity)`. A piece that soaks a whole hit breaks **with no health lost**, so a health-delta check misses it: postfix this method (match `__instance.Pointer`) to recount.
- A weapon in an NPC's hand: `Fx`-style item model (`ItemById(id)._heldPrefab` or the pickup model) parented to a grip under the hand bone. Item models stream in after you instantiate them, on layer 28, and **bring their colliders**: destroy the colliders ~1 s later (repeat until renderers exist). Long axes differ per model (Y, Z or X, and the golf putter points backwards): keep a per-item table of rotation and grip offset, and hide the NPC's own weapon renderers with `forceRenderingOff`.
- Sleep near NPCs: `SleepingManager.InCombat` counts nearby actors. Switch your actors' `VailActor.enabled` off in a prefix and back on in the postfix. While sleeping, `SleepingManager.NearEnemyCheck.ChooseClosestActor` (prefix: remove yours from `_actors`) and `MoveWorldActor` (prefix false) would otherwise pick and move them.

## Kelvin, Virginia, grab bags and the tactipad

- Shoulder tap menu: `Sons.Gameplay.ShoulderTapActor` (`_interactElements`, `StartInteract`/`EndInteract`).
- Give items: child `GiveItemInteraction` = `GrabBag.ReceiveItemsInteractionTrigger`. Categories (`GrabBagCategory`): Ammo, Armour, Cooking, Food, ForStorage, Medicine, MeleeWeapons, MensClothing, Plants, Seeds, Throwables, Tinker, VirginiaClothing, VirginiaWeapons, HeadTrophies.
- A "give" bag on any object: clone `LocalPlayer/ControllerObjects/ReceiveItemsInteractionTrigger` while inactive, remove its collider, `_isLocalPlayer = false`, `_mustBeFacing = false`, `_vailActor`, filter `_validGrabBagCategories` and `_validGrabBagCategoriesForGameModes`. `BeginInteraction()` opens it (fails silently beyond `_maxInteractionDistance` = 3 m, so place the trigger ~1.2 m in front of the camera). Items arrive through `GiveItemsController.TryGiveNpcItemOfflineOrServer(VailActor, ItemInstance)` / `TryAddItem` (prefix them). End with `GiveItemsController.EndInteraction()` (`GrabBagController.Close()` does not end it) and deactivate the clone. It does not begin while `LocalPlayer.IsInMidAction`.
- **A category only shows items that have a layout slot in the bag.** `MeleeWeapons` has slots only for the crafted axe (422) and crafted club (477); `Armour` has 472, 473, 494, 519, 553, 554, 593, 727. Any other weapon can't be given through the bag even if you allow it: hand it over from `LocalPlayer.Inventory.RightHandItem?._itemID` with your own prompt instead.
- Tactipad (`LocalPlayer.RobbyInteraction`): `CreatePadAndPenIfNeeded()`, `_tactiPad` (`Sons.Gui.RobbyWorldUi`): `ClearMenu`, `AddCarouselMenu(0)`, `AddMenuItem(0, i, text, -1)`, `SetOrderFinishedAction` + `GetSelection(0)`, `SetOrderCanceledAction`, `Show(true)`. Open: `ShowPadAndPen(true)`, `InputSystem.SetState(InputState.Menu, true)`, play the raise animation on the player and pad animators, and set the `fullBodyActions` layer weight to 1 (it is 0 outside Kelvin's use, which leaves the pad at the hip).
- Tactipad keys: hook `RobbyWorldUi.HandlePlayerInput`. `SelectNextCarousel`/`SelectPreviousCarousel` are inlined into it, so patches on those never run. Left with `_previousMenus.Count <= 1` calls the *cancelled* callback and closes the pad, and a held key repeats. A prefix that sets `_lastNextPressTime` to a huge value swallows the press; set it back to -1 on release. `FpCharacter.MovementLocked = true` keeps the player standing while W/S pick a line.

## Actors: hiding bodies, hitboxes and ragdolls

- Hide an actor's body without fighting LOD, culling or the death ragdoll: set `Renderer.forceRenderingOff` on every renderer. Nothing in the game touches that flag.
- Actor bodies are **pooled**. Restore a hidden body only once the game has taken it back (inactive, destroyed, or a new world `UniqueId` / Bolt id); restoring earlier shows the actor on clients and on corpses.
- `InstantSpawnActor` snaps to the navmesh: you cannot spawn a body out of sight under the ground.
- Hits on a custom model: **move the actor's own `DamageNode` objects** (`headCollision`, `BodyCollision`, ...) onto your model's bones, and put them back on release. DamageNodes you create yourself get melee hits but no bullets: bullets need the game's `BallisticObject` and its node map. Damage still arrives through the actor's `ServerProcessImpact` on the host. `IImpactData.IsPlayer` reads false in node callbacks, so don't filter on it.
- Never `SetRagdoll(true)` a living Kelvin or Virginia: `IsDead()` stays true for good. Carry them whole with their trigger colliders muted instead.
- **Re-skin a character with a bundle mesh** *(from Toni Macaroni's mods, not tested in game)*: give the mesh an `Endnight.Animation.SkinnedMeshBoneRemapCache` (`CachedBonePaths`, `CachedRootBonePath`) and re-bind it by path: `animatorRoot.Find(path)` for each bone into `smr.bones`, plus `smr.rootBone` (log missing bones). Instantiate it under the actor's `_animator.transform` (`SetParentAndZero`), hide the vanilla parts (`C1:Virginia_body`, eyes, lens...) and copy their materials and textures (`SetTexture(id, src.GetTexture(id))`). **Repoint the blood** too: `VailActor._bloodReveal._renderer` and every `_bloodSections[i]._renderSections[j]._renderer` that pointed at the old body, or blood and damage go to the hidden mesh. Our own approach (copy `bones`/`rootBone` from the vanilla mesh): [Cryptids](../examples/cryptids.md#npc).
- **Retexture NPCs and their clothes** *(from Toni Macaroni's mods, not tested in game)*, paths from 2023 builds, re-verify: per slot (actor type + transform path + material index) read `actor.transform.Find(path).GetComponent<Renderer>().sharedMaterials[i]` and set `_BaseColorMap`, on the prefab (`ActorTools.GetPrefab(VailActorTypeId.Robby | Virginia)`) and on every live actor (`ActorTools.GetActors(type)`). Paths look like `VisualRoot/RobbyRig/GEO/HoodieMesh`, `VisualRoot/VirginiaRig/C1:dress`; pyjamas and Virginia's body use material index 1. Keep the original texture to restore, and destroy loaded textures on reload.
- The game's ragdolls can be thrown: the real bones are the non-kinematic **active** rigidbodies; the hitboxes are kinematic and some idle at the origin. The deer ragdoll spawns far away, so move it first.
