# Captives Colonies

Players knock down cannibals, bind them with rope, lead them on a leash, tie them up, feed them and break their will. Broken captives become thralls that follow, guard, fight and work. At an altar a player founds a colony: thralls get beds, trades and hours of the day, and the place grows through five levels with twelve kinds of buildings, things to learn, sacrifices, journeys and graves. Up to four colonies per game, each with its own player leaders.

**Repo** [ChoqueCastroLD/sotf-captives](https://github.com/ChoqueCastroLD/sotf-captives) · **Version** 2.0.3 (called Captives until 2.0.1; the mod id, dll and repo still are) · **Multiplayer** every player needs it, and so does a dedicated server. Host-authoritative: the host (or the server) simulates everyone, clients mirror small packets and send requests.

It is a big mod (46 C# files, 16,000 lines): find the technique here, then open only that file.

## Contents

[Files](#files) · [NPC control](#npc-control) · [Fighting](#fighting) · [Work and routines](#work-and-routines) · [Colonies](#colonies) · [Buildings](#buildings) · [Interaction](#interaction) · [Menus](#menus) · [Rope and leash](#rope-and-leash) · [Looks and gear](#looks-and-gear) · [Companions](#companions) · [Networking](#networking) · [Saving](#saving) · [Sound (FMOD)](#sound-fmod) · [Other mods](#other-mods) · [Performance and debug](#performance-and-debug) · [Reusable lessons](#reusable-lessons)

## Files

**Core**
- [`Captives.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captives.cs): `SonsMod` entry point: patches one class at a time, idempotent setup, save hooks, ticks, the three "don't think" hooks, compiling ahead, debug commands.
- [`Camp.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Camp.cs): the static manager: everyone's list, who may command whom, orders, needs of the whole camp, what happens each tick.
- [`Captive.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captive.cs): one captive or thrall: its body in the world, poses, moods, beds, where the world simulation keeps it. Split over the files below (`partial`).
- [`Rec.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Rec.cs): the save record and the enums that are saved and sent as numbers (only add at the end), the kinds of body, ranks, traits, names. [`Config.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Config.cs): settings.

**The body**
- [`Moves.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Moves.cs): walking, following, getting unstuck. [`Native.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Native.cs): the game's own parts, copied and borrowed: path finding, sides, the fighting mind.
- [`Battle.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Battle.cs): fighting and hits. [`Body.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Body.cs): weapons, things carried, armour. [`Look.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Look.cs): clothes and paint. [`Voice.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Voice.cs): voices. [`Ropes.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Ropes.cs): rope physics and drawing.

**The day**
- [`Thrall.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Thrall.cs): plans (coroutine steps), eating, sleeping, ranks, going down and being helped up. [`Routine.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Routine.cs): a day in a colony.
- [`Work.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Work.cs): gathering, trees, logs, fish, building. [`Labour.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Labour.cs): fields, hunting, digging, the workshop, prayers, repairs. [`Life.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Life.cs): free time. [`Callings.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Callings.cs): which kind of cannibal can learn what. [`Heart.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Heart.cs): how one feels.

**The colony**
- [`Colony.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Colony.cs): `Town` (one colony), `Towns` (the rules), `Folk` (players by Steam id). [`Altar.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Altar.cs): its page. [`Lore.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Lore.cs): what it can learn. [`Goods.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Goods.cs), [`Stores.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Stores.cs): the storehouse and the game's storages. [`Trips.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Trips.cs): journeys. [`Graves.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Graves.cs): the dead.
- [`Design.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Design.cs): the twelve buildings as data. [`Shapes.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Shapes.cs): their meshes. [`Buildings.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Buildings.cs): blueprints, protection, restoring. [`Scenery.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Scenery.cs), [`Props.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Props.cs): pennants, offerings, food, graves, fires. [`Stock.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Stock.cs): what lies in the storehouse. [`Decor.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Decor.cs): furniture and lamps. [`Ground.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Ground.cs): trodden paths and torches.

**The player**
- [`Hands.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Hands.cs): prompts, every action, the give bag, traps, sleep. [`Pad.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Pad.cs), [`Pages.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Pages.cs): the notepad. [`Whistle.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Whistle.cs), [`Radio.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Radio.cs): calling them. [`Fx.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Fx.cs): prompts, item models, ground, sounds. [`Tones.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Tones.cs): sounds made in code.

**Everyone else**
- [`Net.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Net.cs): one `Packets.NetEvent`. [`Owner.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Owner.cs): chat commands. [`Links.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Links.cs), [`Truce.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Truce.cs): other mods. [`Api.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Api.cs): for other mods.

## NPC control

| Technique | Where | How it works |
|---|---|---|
| Hold a Vail actor's brain, on every build | [`Captives.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captives.cs) `Thinks`, `NoThink`, `NoThinkServer`, `NoAct`; [`Captive.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captive.cs) `Calm` | The same prefix on `VailActor.ChooseNextAction` (players' game) and `VailControllerBase.Run` (dedicated server, where the first is inlined), plus `VailActor.PerformAction` for actions that start without a choice. `Calm` stops whatever still slipped through, twice a second. On an error the original runs. |
| Find and keep the live actor | [`Captive.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captive.cs) `Acquire`, `Bones`, `Let`; [`Camp.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Camp.cs) `Of`, `Held` | The record holds `WorldSimActor.UniqueId`; `_alwaysRelevant = true` keeps the actor in the world, a dictionary by `VailActor.Pointer` answers "is this one ours?" in the hooks. `Let` undoes every change before the body goes back to the pool. |
| Walk with the game's path finding | [`Native.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Native.cs) `Go`, `Goal`, `Near`, `Part`, `On`; [`Moves.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Moves.cs) `Move`, `Travel` | A copy of the game's `WalkTo` sequence with its own speeds and stop distance, run towards a `GuardPointStimuli` that is taken off the game's lists. One copy per pace and stop distance. `Part` compares the connected areas of the A* graph to know if there is a way at all. |
| Get unstuck | [`Moves.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Moves.cs) `Check`, `Remaining`, `Unstick`, `Straight` | Every 3 s: has the *path left* become shorter (not the straight distance)? If not: 2 s straight ahead, then around it, then a teleport, out of sight unless it has failed five times (`Seen`, `Behind`, `Teleport`). |
| Follow a player anywhere | [`Moves.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Moves.cs) `Track`, `Spot`, `Follow`, `Yield` | A footstep every metre is walked along where the map has no way (a house, a boat). Followers stand in rows of three behind the leader and step aside when the leader walks into them. |
| Poses that fit every body | [`Captive.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captive.cs) `Pose`, `Act`, `Has`, `Set`; [`Rec.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Rec.cs) `Kind` | One animator bool at a time. `Kind.Ways` maps a pose to what that body has instead (women, muddies and giants lack some); a body's parameters are read once. |
| Beds and seats | [`Captive.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captive.cs) `Lay`, `Stay`, `Rest`; [`Routine.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Routine.cs) `Lie` | Character controller off, then placed every frame (in the tick on a server, where the mod skips its late handler) and eased back to the floor on getting up. |
| Hold them where they belong | [`Captive.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captive.cs) `Keep`, `Below` | Twice a second: no errands of the world simulation, the position of an unseen one, the cave or bunker of whoever it follows, and the matching navigation graph. |
| Head look-at | [`Captive.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captive.cs) `Late` | After the animator, the head bone turns towards the player with an eased weight, only close by. |
| Who can be captured | [`Camp.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Camp.cs) `Capturable`, `Subdued`, `Floored` | A cannibal whose animator has `Sit` (cached per pointer), down, stunned or shocked; women and giants when badly wounded. Clients can't see status effects: the host sends the list. |

How to use the same parts in your own mod: [npcs](../cookbook/npcs.md#ai-vail).

## Fighting

| Technique | Where | How it works |
|---|---|---|
| Whose side it is on | [`Native.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Native.cs) `Side`, `Ours`, `Hate`, `Undo` | A bound captive's stimulus is switched off: nobody's enemy. A thrall gets a `TimmyStimuli` (a kind the island never uses) and its own `StimuliGroupList`; that kind is added to the enemies of the cannibals' prefabs, or they never fight back. `Changed` remembers what to put back. |
| Let the game fight for you | [`Native.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Native.cs) `Mind`, `Stats`; [`Battle.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Battle.cs) `Engage`, `Battle`, `Disengage` | An edited copy of the actor's `VailController` without fleeing, climbing, eating or breaking walls, then `State.Combat`. Anger, morale, energy and fear are set by rank and by how the fight goes (`Courage`, `Strength`). |
| A fallback when that mind just stands there | [`Battle.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Battle.cs) `Brawl`, `Minds` | After 2.5 s without an action it fights by hand for 5 s: `AttackType`, `Attack`, `DamageActor` 0.45 s later. While we drive the body (a brawl, a charge at the one you whistled at) `Minds` is false and the "don't think" hooks hold the game's mind back, or both pull at it. |
| No friendly fire | [`Battle.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Battle.cs) `Friendly` | Prefix on `MeleeWeapon.OnTriggerEnter`, on every machine (the swing belongs to the one who runs it). |
| Down instead of dead | [`Battle.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Battle.cs) `Wounded`; [`Thrall.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Thrall.cs) `Wound`, `Fall`, `Fallen`, `GoHelp`, `HelpUp` | One prefix on `VailActor.DamageActor` is the only place harm comes through: it is scaled, and the last blow puts the thrall on the ground for a while, where a player, a friend or a healer can help it up. |
| Spare those about to be bound | [`Hands.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Hands.cs) `Struck`, `Mercy` | Whoever was hit lately and lies down is hidden from the others (`SetValid(false)` on its stimulus) only while someone near holds a rope or an armed Virginia is around. Hooking `IsValidStimuli` for this costs thousands of calls a second. |

## Work and routines

| Technique | Where | How it works |
|---|---|---|
| Behaviour as step-by-step plans | [`Thrall.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Thrall.cs) `Plan`, `Do`, `Join`, `Drop`, `Walk`, `Hold` | A plan is an `IEnumerator` on a small stack: `yield return null` waits for the next tick, `yield return Walk(...)` runs another plan first. A job reads from top to bottom ("walk there, kneel, take it, carry it home"), and `Drop` ends it at any point and puts back what it held. |
| A day | [`Routine.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Routine.cs) `Member`, `Homeward`, `Dine`, `Worship`, `Watch`, `Bedroom` | One method decides the next plan, most urgent first: wounded, carrying something, bedtime, hungry, prayers, the fire in the evening, work. |
| "Do whatever is needed" | [`Routine.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Routine.cs) `Needed` | Goes down a list of jobs and takes the first one that is needed and that not enough others are on. |
| Work on real things | [`Work.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Work.cs) `Chop`, `Haul`, `Fish`, `Build`; [`Labour.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Labour.cs) `Farm`, `Hunt`, `Dig`, `Craft` | Your planters, the island's deer, trees and logs, your blueprints, what lies in the storehouse. Things are claimed so that two never go for the same one. |
| Standing at the workbench, not in it | [`Thrall.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Thrall.cs) `At`, `Station` | A gesture's own movement carries a body about a metre away and up onto the table. While it works it is held on its spot like a sleeper, unless somebody else stands there. |
| Work nobody sees | [`Routine.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Routine.cs) `Unseen`; [`Trips.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Trips.cs) `Go`, `Hunt`, `Persuade` | Far from every player there are no bodies: an hour's work is worked out as numbers from the game clock, and journeys move a point on the map. Where a player can see them, they walk. |
| Who can do what | [`Callings.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Callings.cs) `Cap`, `Gifted`, `Refuses` | A table of kinds and trades: only muddies dig, a painted one is a born hunter, a gold mask leads the prayers. `Refuses` returns the reason in words, and the menu shows it. |
| Feelings | [`Heart.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Heart.cs) `Feels`, `Reflect`, `Now` | Events leave a feeling for some seconds; the rest follows from hunger, wounds, company and rank. It changes how fast one works and rises in rank, and is one line of the notepad. |

## Colonies

| Technique | Where | How it works |
|---|---|---|
| Rules as data | [`Colony.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Colony.cs) `Towns`, `Wants`, `Ready`, `Raise`; [`Lore.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Lore.cs) `Learning` | What each level needs (beds, buildings, gifts, sacrifices) is one record per level; the same list feeds the check, the altar's page and the item the prompt offers. |
| Founding, leaders, ending | [`Colony.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Colony.cs) `Refused`, `Found`, `Handle`, `Chief`, `End` | Every request is checked on the host: limit, distance to the next colony, whether this player leads it. The founder names other leaders. |
| Joined by place | [`Colony.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Colony.cs) `Has`, `At`, `Relink` | A building belongs to the colony whose circle it stands in, so nobody assigns anything: found again when something is built, falls or the circle grows. |
| What lives there shows | [`Scenery.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Scenery.cs) `Tick`, `Borders`, `Raise`, `Offer`, `Serve` | Every machine builds its own props from the synced state (pennants, offerings, food in the trough), two jobs per frame, only for colonies near enough. Nothing of it is sent or saved. |
| The stock lies there as real items | [`Stock.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Stock.cs) `Seen`, `Read`, `Lay`, `Stack`, `Pieces` | What an item looks like is read once from a hidden sample of its pickup (meshes, materials, box); the heaps are bare copies of that, laid by five rules: rows, a ring, leaning, standing in a pot, hanging. The first few can be counted, after that a heap grows with the square root. |
| Furniture that differs from hut to hut | [`Decor.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Decor.cs) `Things`, `Copy`, `Strip`, `Deck` | Tables of what stands where, several per building, picked by the building's position so that every player sees the same. The rugs, lamps and shrine are the game's own furniture, stripped to what is seen of it. |
| Trodden paths | [`Ground.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Ground.cs) `Ways`, `Tread`, `Earth`, `Street` | Each door is joined to the nearest way there already is, bent around what stands between. A piece of a way is a decal with soil made in code, and a copy of the game's grass remover. |

## Buildings

| Technique | Where | How it works |
|---|---|---|
| Buildings from the game's own meshes | [`Design.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Design.cs) `Design`, `Piece`; [`Shapes.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Shapes.cs) `Gather`, `Fetch`, `Borrow` | A building is a list of mesh names with positions, taken from the island's villages, caves and vanilla blueprints when the world is up. No asset bundle, no copied files. |
| Each stick you add is a stick of the finished hut | [`Shapes.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Shapes.cs) `Read`, `Apart`, `Deal`, `Prepare`, `Fill` | The meshes are read back from the graphics card, split into loose parts (connected triangles) on worker threads, told apart by shape and dealt out to the ingredients from the ground up. It starts when the blueprint book is opened. |
| Twelve blueprints, two to a page | [`Buildings.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Buildings.cs) `Register`, `Model`, `Finish`, `OnNode`, `Book` | `CustomBlueprintManager` with one part per ingredient, recipe ids two apart, templates hidden under an inactive holder, the SDK's freed list pinned. Registered again before structures load and when Bolt first asks for one of the prefabs (`OnLoadStructures`, `OnFind`). |
| Finished look, LODs, navigation | [`Buildings.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Buildings.cs) `Dress`, `Fence`, `Track` | The whole meshes replace the parts, with the island's own simpler ones further away; box colliders and a `NavmeshCut` on the host, 1.3 m around it and with `DontExpand`, so that everyone walks around it and still gets through the streets. |
| The second world of a session | [`Buildings.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Buildings.cs) `Register`, `Hide`; [`Shapes.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Shapes.cs) `Has` | The meshes found in one world are gone in the next: `Has` asks the mesh and not the dictionary, and they are looked up at every load. The templates' `hideFlags` are cleared, or everything built from them outlives its world. |
| Breaks into the sticks it was made of | [`Buildings.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Buildings.cs) `OnBreak` | Prefix on `ScrewStructureDestruction.BreakRenderersFX`: the whole goes, the parts come back a moment before the game throws them. |
| A structure nobody can break | [`Buildings.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Buildings.cs) `Sacred`, `OnImpact`, `OnRuin`, `OnTakeApart`, `OnTakenApart` | Four hooks: damage, destruction for any other reason, the player's dismantle check, and the same request arriving from a client. It goes only through `Raze`, after a question to its founder. |
| Unfinished blueprints survive a save | [`Buildings.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Buildings.cs) `OnPlaced`, `Link`, `Unfinished`, `Resume`, `Place` | The game doesn't restore half-built custom ones. Kind, pose and number of pieces are saved, placed again 5 s after loading, and matched 0.1 s after `StructureCraftingNode.Start` (it is announced before it is moved into place). |

## Interaction

| Technique | Where | How it works |
|---|---|---|
| Prompts that change with the situation | [`Hands.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Hands.cs) `Interact`, `Choose`, `Pick`; [`Fx.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Fx.cs) `Prompt`, `Words`, `Icon` | What is offered is worked out 12 times a second, where it floats every frame. A tap always means the same (the notepad), holding does what is needed most right now (feed, take the pile, hand over the better weapon, come along), and the words under the icon say which. Nothing is offered while the game's own keys are off (`Take.enabled`): chat, menus, dialogs. |
| Give-items bag for a custom NPC | [`Hands.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Hands.cs) `Give`, `OpenBag`, `Bag`, `Receive`, `ClientFeed` | A clone of `LocalPlayer/ControllerObjects/ReceiveItemsInteractionTrigger` with its own categories. Pages of the bag that show nothing useful are hidden while it is open. What the bag has no slot for (most weapons) is given from the hand. |
| Actions that cost an item | [`Hands.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Hands.cs) `Do`, `Undo`, `Handle`; [`Net.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Net.cs) `Ask`, `GiveTo` | The player's game takes the item at once and passes a `refund`; the host checks again and either does it or sends the item back. |
| Sticks and stakes as posts | [`Hands.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Hands.cs) `Post`, `FindPost`, `IsPost`; [`Captive.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captive.cs) `Tie`, `Staked` | Overlap spheres along the view, cached for 0.15 s, only while someone is tied or a rope is in the hand. A post that is gone sets the captive free, unless nobody is near (far colliders are unloaded). |
| Sleep next to your cannibals | [`Hands.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Hands.cs) `SleepNear`, `NotEnemies`, `NotMoved` | Three hooks on `SleepingManager`: held actors don't count as enemies near a bed and aren't moved away. |
| Point at something | [`Whistle.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Whistle.cs) `Pointing`, `Sic`, `Errand`, `Runs` | Whistling while you look at an enemy, at one of your blueprints or, with an axe in hand, at a tree sends your followers to it. Looked up once per whistle, never per frame. |

## Menus

| Technique | Where | How it works |
|---|---|---|
| Kelvin's notepad as a menu | [`Pad.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Pad.cs) `Raise`, `Layout`, `Turn`, `Write`, `Flow`, `Close` | The game's own pad and pen (`RobbyInteraction._tactiPad`) with columns of its own: who, what, for whom read as one sentence. Kelvin's columns are put back on closing. |
| Pages to read | [`Pad.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Pad.cs) `Info`, `List`, `Sheet`, `Put`, `Fit`; [`Pages.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Pages.cs) | Text over the paper, with the hidden column only for moving up and down and turning pages. `Trail` remembers the way back. |
| Big enough to read | [`Pad.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Pad.cs) `Gaze`, `Dip`, `Lean` | The view tilts down to the page and the field of view narrows, more for reading than for giving orders. |
| Names and questions | [`Pad.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Pad.cs) `Rename`, `Ask`; [`Altar.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Altar.cs) | The game's own modal dialogs, with a text field or yes/no. |
| GPS markers | [`Captive.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captive.cs) `Gps` | `VailWorldSimulation.SetActorGpsLocator`; saved and set again on loading. |

How to build one: [ui-localization](../cookbook/ui-localization.md#kelvins-notepad-as-a-menu).

## Rope and leash

| Technique | Where | How it works |
|---|---|---|
| A rope that hangs and swings | [`Ropes.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Ropes.cs) `Cord`, `Cord.Step`, `Hemp`, `Line` | 14 points, Verlet with 10 passes per frame on plain float arrays (every `Vector3` operation is a call into the game), pushed out of the wearer's body and off the ground, drawn by one `LineRenderer` with a small texture made in code. |
| Hands and wrists | [`Ropes.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Ropes.cs) `Ropes`, `Wrists`, `Coil`, `Hand`, `Ik` | The rope ends at the hand bone of whoever holds it, also of other players; the captive's wrists are tied with a coil. |
| Leash rules | [`Camp.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Camp.cs) `Leash`, `Roped`, `HoldsRope`; [`Net.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Net.cs) `HoldsRope` | Letting go of the rope gives the captive a second before it runs. A client says "I hold the rope" twice a second; silence for 1.5 s counts as letting go. |

## Looks and gear

| Technique | Where | How it works |
|---|---|---|
| Clothes | [`Look.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Look.cs) `Wardrobe`, `Look`, `Unlook` | Every cannibal body carries all outfits of its kind, switched off. An outfit is a list of child names to show, some with a print (the texture of one material). |
| Paint and armband | [`Look.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Look.cs) `Paint`; [`Fx.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Fx.cs) `Dyed`, `Band` | A tint over the body's own colour with property blocks, and a cloth band in the colony's colour on the arm. |
| Weapons and things carried | [`Body.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Body.cs) `Arm`, `Unarm`, `Carry`, `Shoulder`; [`Fx.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Fx.cs) `Model` | The item's pickup model on a hand bone with a pose per item id; the cannibal's own weapon is hidden, colliders that stream in later are removed. |
| Armour that breaks | [`Body.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Body.cs) `Dress`, `AddArmor`, `Pieces`, `PieceBroke` | Pieces shown one by one instead of `SetArmorLevel`; a hook on the armour system counts again when a piece breaks. |

## Companions

| Technique | Where | How it works |
|---|---|---|
| Kelvin, Virginia and wild ones leave captives alone | [`Native.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Native.cs) `Side`; [`Hands.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Hands.cs) `Mercy` | Nobody can notice an actor whose stimulus is off: no hook, no cost. (Up to 1.7 this was a postfix on `VailActor.IsValidStimuli`.) |
| Feeding through the game's own give | [`Hands.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Hands.cs) `Receive`, `ClientFeed` | Prefix on `GiveItemsController.TryGiveNpcItemOfflineOrServer`, and on `TryAddItem` for clients, which sends a request instead. |

## Networking

| Technique | Where | How it works |
|---|---|---|
| Slow and fast state in separate packets | [`Net.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Net.cs) `HostTick`, `SendRoster`, `SendState`, `Dirty` | *Roster* (what one is: name, clothes, orders, ~180 bytes) goes out when it changes, three times half a second apart, and again every 12 s, five to a packet. *State* (how it is doing: ~24 bytes each) goes out 4 times a second, only when a hash of it changed, in full every 2 s. |
| Packets that can get lost | [`Net.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Net.cs) `SendState`, `ReadState` | Each state packet speaks for a range of ids, so a lost one never makes anybody vanish. When the camp is empty, an empty state is sent 8 times. |
| Requests and items arrive once | [`Net.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Net.cs) `Ask`, `Resend`, `GiveTo`, `SendGrant`, `Join`, `Hellos` | Requests and grants carry an id and are repeated until answered; the other side remembers ids it has done. The hello on join is repeated until the first state arrives. `SdkPacketLostFix` guards the SDK's own error on lost packets. |
| The server runs everything | [`Captives.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captives.cs) `Setup`, `OnGameStart`; [`Camp.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Camp.cs) `Tick` | No local player and no materials: `Camp.Ds` guards what needs them, and the late handler (mostly visuals) is not subscribed there. `OnUpdate`, not the SDK's in-world update, drives the camp. |
| Rights by person, not by session | [`Colony.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Colony.cs) `Folk`, `Leads`, `Founded`; [`Net.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Net.cs) `SendPlayers`, `SayWho` | Bolt ids change every session: leaders are saved as Steam ids, and each client tells the host who it is until the host has it. |
| Commands for the server's owner | [`Owner.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Owner.cs) `Register`, `Console`, `HostSays` | `ServerCommands.RegisterCommand` with `PlayerRoles.Owner`, answers as chat lines to that player only. A game hosted by a player gives the host no role, so their own chat line is caught and run directly. |

The general rules behind these: [multiplayer](../07-multiplayer.md#packet-size-loss-and-bursts).

## Saving

| Technique | Where | How it works |
|---|---|---|
| Live objects are the save | [`Captives.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captives.cs) `Save`, `Load`; [`Camp.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Camp.cs) `Data`, `Pack`, `Reset` | `ICustomSaveable<Data>`: records, colonies, unfinished blueprints, troughs, the dead. `Pack` collects the parts that live in the world just before saving. Fields added later have defaults, so saves from 1.x load. |
| Found again by place | [`Buildings.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Buildings.cs) `Restock`, `Stocks`; [`Colony.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Colony.cs) `Relink` | Structures have no id that survives a load: what lies in a trough goes back to the trough at the same spot, and a colony finds its altar and buildings by position. |

## Sound (FMOD)

| Technique | Where | How it works |
|---|---|---|
| Voices | [`Voice.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Voice.cs) `Voice`, `PlayVoice`, `Speak`, `Hush` | The game's own voice events, one bank per captive, following the head and stopped when their time is up; cues a bank lacks have a stand-in. Clients get the path and the actor's entity id. |
| Sounds made in code | [`Tones.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Tones.cs) `Prepare`, `Make`, `Play`; [`Whistle.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Whistle.cs) `Wave`, `Wav` | A drum, a horn, a radio crackle and whistles, written as samples on a worker thread at the title screen and handed to FMOD Core from memory. |
| One-shots | [`Fx.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Fx.cs) `Sound`, `PlayLocal` | Only events that end by themselves: a looping one started as a one-shot never stops. |

## Other mods

| Technique | Where | How it works |
|---|---|---|
| Use another mod if it is there | [`Links.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Links.cs) `Wells`, `Atlas`, `Earth`, `Motors`, `Waters` | Types, fields and methods are looked up by name once, every one is checked, and without them the feature is simply absent. Thralls drink from Water Wells, water Garden Beds, refuel Joyride's vehicles, catch Gone Fishing's rare fish, and colonies show on Modern UI's map. |
| Be usable by others | [`Api.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Api.cs) | A small `public static` class with plain types (`IsOurs`, `IsThrall`, `IsDown`, `NameOf`), called by name without a reference. |
| Make peace with a mod that doesn't ask | [`Truce.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Truce.cs) | Reinforcements' soldiers shoot at every cannibal: after its scan ours are taken off its list. Applied only when that mod is loaded. |

## Performance and debug

| Technique | Where | How it works |
|---|---|---|
| Many thinkers | [`Captive.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captive.cs) `Tick`; [`Camp.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Camp.cs) `Tick`, `Society` | Each captive has its own next time (0.045 s, 0.1 s in a fight), looks around at most twice a second, and shared work (friends, places in line) runs every 3 s for everyone. 40 people cost ~0.75-1 ms per frame. |
| Nothing compiles during play | [`Captives.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captives.cs) `Ahead` | Every method of the mod and what it calls is prepared on the main thread, 3 ms of each frame while the title and loading screens are up ([how](../08-performance.md#first-use-stutter)). 2.0.0 did it on a thread, which could stop the game while it started ([why](../05-il2cpp-gotchas.md#threads-of-your-own)). |
| Errors once | [`Captives.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captives.cs) `Safe`, `Once` | Ticks and hooks are wrapped; each distinct error is logged once. |
| Debug commands | [`Captives.cs`](https://github.com/ChoqueCastroLD/sotf-captives/blob/main/Captives.cs) `Status`, `ColoniesCommand`, `RemoveColonyCommand` | `captives` prints every record; `colonies` and `removecolony` do what the chat commands do. |

## Reusable lessons

- **Borrow the game's behaviour instead of rebuilding it.** Its AI is data: copy a sequence (walking) or a controller (fighting), edit the copy, and give the original back when you let go.
- **A hook can be dead on a dedicated server.** It is another build with other methods inlined. Test every hook there; hook both methods when the two builds differ.
- **Switch off a cause rather than filter its effects.** Turning off an actor's stimulus replaced a hook that ran thousands of times a second.
- **Write behaviour as plans that can be dropped at any step**, and make dropping put things back: what it carried, what it claimed, the pose.
- **Data tables for rules** (buildings, levels, trades, outfits) keep the check, the menu text and the network code in step.
- **Belonging by place** (inside the colony's circle) needs no assigning, no ids and no screens.
- **Save people by Steam id, creatures by `UniqueId`, structures by position.** Bolt ids are only for this session.
- **Look at the second world.** Quit to the title, load again in the same session, and look around: what stands there that shouldn't, and what is missing? Two bugs of this mod lived there, and no log mentioned them.
- **What a state leaves behind must be cleared where the state ends**, not where the next one begins. A captive taken into a colony while still on the rope kept the rope's timer and ran away half a minute later.
- **Let a whole day run** (`Time.timeScale = 5`, everybody busy) before a release: timers, faith, hunger and bedtimes only meet each other there.
- **Give the reason with the refusal.** One function returns why something can't be done; the menu shows it, the host checks it.
- **Say it in the world**: a pennant, a heap of sticks, a grave with a name, a voice. The mod shows almost no HUD messages.
