# UI and localization

Read when: you show native interaction icons or prompts, use Kelvin's notepad as a menu, ask a yes/no question, change the field of view, build panels, sprites or icons, or translate item and blueprint names.

Sections: [Native interaction icons (LinkUi)](#native-interaction-icons-linkui) · [Kelvin's notepad as a menu](#kelvins-notepad-as-a-menu) · [The game's own dialogs](#the-games-own-dialogs) · [Field of view](#field-of-view) · [UI](#ui) · [Localization](#localization)

## Native interaction icons (LinkUi)

- `SonsUiTools.CreateLinkUi(parent, "screen.take", distance, refresh: true)` / `AddLinkUi(go, id, distance, true)` shows the game's own key icon on an object.
- Ids (from `UiManager._instance._elements`): `screen.take`, `screen.use`, `screen.open`, `screen.interact`, `screen.storageInteract`, `screen.takeAndUse`, `screen.iconOnly`, `screen.swapAmmo` (swap icon + R), `screen.shoulderTapOption`. There is no vanilla id for a plain R; a custom prompt can show any key ([below](#custom-prompts-with-text)).
- E is two actions: `Take` (press) for `screen.take`, `Open` (hold) for `screen.open`. Read the one that matches the icon.
- Change the icon: `LinkUiElement.GetUiGameObject()` → child `RawImage`s (`Icon`, `IconOutlline`) `.texture`. The element comes from a pool shared with the game: restore the texture before hiding. `screen.interact` without a texture shows a rock; native textures include `PushHandIcon`, `GrabIcon`, `DropHandIcon`.
- The vanilla prompts show only icon + key, no text. To show text, register your own prompt ([below](#custom-prompts-with-text)): that is the show-don't-tell way. `HudGui._instance.DisplayGeneralMessage(text, s, ItemUiData)` also shows text, but use it sparingly ([10](../10-quality-and-design.md)).
- **Words under the icon, without a prompt of your own** *(tested; Captives 2.0 `Fx.Words`)*: one `TextMeshProUGUI` on a `ScreenSpaceOverlay` canvas (`sortingOrder = -1`), placed every frame ~52 px (times its scale) under `LinkUiElement.GetUiGameObject()`, with the prompt's own font and a soft dark edge (`UNDERLAY_ON`) so that it reads over snow and sand. Offer a switch for it in the settings.
- **Offer nothing while the player is busy elsewhere**: `InputSystem.InputMapping.@default.Take.enabled` is false while the chat, a menu, a dialog, the notepad or the backpack is open.
- If prompts never show at all, the player may have turned the GUI off: `SonsGameSettings.cfg` `Gui.Gui` false → `UiManager.IsUiActive == false`.

### Custom prompts with text

From Toni Macaroni's mods, not tested in game; the registration internals were checked in the SDK.

- Build an SUI container with a label (and room for a key glyph), e.g. `SContainer.Background(...).Size(200, 60) - SLabel.RichText("Change colour <color=#dfcd36>[scroll]</color>")`.
- **World space** (like the E prompt on an object): `SonsUiTools.RegisterCustomLinkUi(container, "mymod.use", UiElement.UiElementTransformType.Auto, maxPooled: 4)`, then `SonsUiTools.CreateLinkUi(transform, "mymod.use", 3f, refresh: true)` per object. Centre it on the object's renderer bounds; `LinkUiElement._worldSpaceOffset` moves it.
- **HUD** (like the build-mode hints): `SonsUiTools.RegisterCustom2DUi(container, "mymod.prompt")`, then show or hide it with `Sons.Gui.UiManager.SetActive("mymod.prompt", bool)`, the same call that toggles vanilla prompts such as `construction.Place` and `screen.rotate`.
- Register once, from `OnSdkInitialized`: on every `OnGameActivated` the SDK clones the template of `construction.Place` (2D) or `screen.use` (world) for each registered id and adds it to `UiManager._instance._elements`; duplicate ids are ignored *(checked in the SDK)*.
- The key glyph: `SonsSdk.InputIconManager.AddInputIcon(keybind.FullPath, parent)` adds the game's glyph for an input path (rebuild it when settings close, the key may have changed); or `Resources.FindObjectsOfTypeAll<Sons.Gui.Input.IconAssetDatabase>()` once, then `.GetIcon("<Keyboard>/escape", out _)` and instantiate it under `container.Root`.
- Don't copy his per-object `Update` that turns each shelf's prompt on and off by camera angle: that is a per-frame tick on every shelf in the world. Rely on the LinkUi's own distance, or one manager with a throttled tick ([08](../08-performance.md#performance-rules)).

## Kelvin's notepad as a menu

*(Tested: SP, host + client; Captives 2.0 `Pad.cs`.)* The tactipad (`LocalPlayer.RobbyInteraction._tactiPad`, `Sons.Gui.RobbyWorldUi`) is a ready-made diegetic menu, held in the player's hands, with keyboard and gamepad support. How to open and close it: [npcs](npcs.md#kelvin-virginia-grab-bags-and-the-tactipad). For more than one short list:

- `AddMenuItem(column, id, text, next)`: `next` is the column shown to the right while this line is selected (-1: none), so one call per line builds a tree of up to three columns that read as a sentence ("Work", "cut down trees", "everyone"). A column has to be linked from an earlier one when it is made. `GetSelection(column)` gives the chosen id, `_selectedCarousel` the column the player is on, `_carouselMenus[column]._carousel.TrySetCurrentOptionId(id)` preselects.
- The columns are pooled and shared with Kelvin's menu: give yours their own `_carouselMenus` dictionary while the pad is yours, and put his back on closing.
- **Reading pages**: hide the column with a `CanvasGroup`, clone `_andText` as a `TMP_Text` over the paper, and use the hidden column only to move up and down. Its `SelectNextCarousel` / `SelectPreviousCarousel` (prefixes) turn pages.
- The paper is about 474 canvas units wide: ~34 characters in three columns. `GetPreferredValues` (0 until the text was shown once) tells what fits; `preferredWidth` includes the margin.
- A column with **one** line has no copies above and below it (they are for wrapping around) and sits a line too high: `grid.padding.top = lineHeight` for that case only.
- The game reaches for things behind the page (a stone on the ground shows its E on top of the text): `Grabber.FocusedTargetProvider.DeselectTarget()`, and a prefix on `Grabber.Update` returning false while the pad is open. Don't switch the `Grabber` component off: it stays blind afterwards.
- It is small in the hand. Tilt the view down (`LocalPlayer.CamRotator.SetTargetAngles(pitch, yaw)`) and narrow the field of view ([below](#field-of-view)) while it is open.
- Close it when the player is knocked down, and don't open it in water, in the air or while sitting.

## The game's own dialogs

`ModalDialogManager.Show(dialog, text)` returns the game's modal box, with its sounds, input lock and gamepad support. `Dialog.DeleteSaveConfirm` is a yes/no question, `Dialog.CreateSaveConfirm` has a text field (`d.UserInput`, `d._gui.InputField.characterLimit`). Replace the texts on `d._gui` (`TitleTextString`, `ContentTextString`, `Option1TextString`, `BackTextString`, `InputLabelString`: disable each `LocalizeStringEvent`, then set the `TMP_Text` under it) and add `d.AddOnOption1ClickedCallback((Action)(...))`. The key that opened the box may still be down: ignore an answer within the first 0.6 s.

**In the world these boxes don't take the mouse by themselves.** Their event system mode is `NONE`: they count on the one of the menu they belong to, and out in the world `EventSystem.current` is null. Only Esc works. After `Show`: `if (!EventSystem.current) { d._gui.EventSystem.gameObject.SetActive(true); d.AddOnClosedCallback((Action<DynamicModalDialogController.Options>)(_ => d._gui.EventSystem.gameObject.SetActive(false))); }`. A test that calls `d.OnOption1()` hides this: press through `EventSystem.current.RaycastAll` and `ExecuteEvents` instead. *(Captives 2.0.3 `Pad.cs` `Clickable`; host, client, dedicated server client.)*

## Field of view

`Sons.FieldOfView.FovManager` (on the main camera) blends everybody's wishes: `RegisterAbsolute(key, fov, speed, curve)`, `RegisterOffset(key, degrees, speed, curve)`, `Unregister(key, speed, curve)`, with a `GameObject` of your own as the key. **It multiplies the speed by the frame time twice**, so an ordinary speed (degrees per second) does nothing visible. Either pass `degreesPerSecond / Time.smoothDeltaTime`, or ease the value yourself and register it every frame with a huge speed (`1e6f`) and `AnimationCurve.Constant(0, 1, 1)` ([Wingsuit](../examples/wingsuit.md#feedback) 1.1.6). Unregister when done, and never set `Camera.fieldOfView` directly: it is overwritten.

## UI

- **SUI input-lock bug**: `RegisterNewPanel(id, true)` under an active parent (the default `SUI.SUIViewport`) runs `OnEnable` with the default state `Locked` and calls `InputSystem.SetState(Locked, true)`, which nothing clears: after the first close every key stays locked. Fix: register under an inactive holder, then `p.Root.SetActive(false)`, `p.Root.transform.SetParent(SUI.SUIViewport.transform, false)`, destroy the holder. Toni Macaroni's mods call `RegisterNewPanel(id, true)` plainly (then `.Active(false)`), built for loader 0.6, so the bug may depend on the loader version *(unverified)*. Keep the fix on 0.8.6.
- Menu mode with a cursor: an empty `RegisterNewPanel(id, true)` shown with `TogglePanel`. `InputSystem.SetState(Menu)` alone leaves the cursor locked. `SonsTools.MenuMode(bool)` exists too.
- `EventTrigger` swallows scroll events even without a Scroll entry: add an `EventTriggerType.Scroll` entry that forwards to `scrollRect.OnScroll(e.Cast<PointerEventData>())`.
- `GameObject.Find` misses inactive objects: keep references.
- The UI renders in **linear color space**: alpha 0.97 lets bright content shine through. Use alpha 1 for opaque panels.
- Moving elements (tooltips, spinning icons) go on their own nested `Canvas` (+ `GraphicRaycaster` if clickable), so the window doesn't rebuild every frame.
- Runtime 9-sliced sprites: fill a `Texture2D` with `SetPixels32`, `Apply(false, true)`, `Sprite.Create(tex, rect, pivot, 100, 0, SpriteMeshType.FullRect, border)`, `Image.type = Sliced`.
- Embedded PNG atlas: `<EmbeddedResource Include="Assets\icons.png" />` (name `Namespace.Assets.icons.png`), `new Texture2D(2, 2, TextureFormat.RGBA32, true)` + `ImageConversion.LoadImage(tex, bytes, true)` (needs `UnityEngine.ImageConversionModule`). Show a cell with `RawImage.uvRect`; v starts at the bottom (`y = 1 - (row + 1) * size / height`). Bleed colors into transparent pixels or mipmaps get dark halos.
- Item icons: `ItemData._uiData._icon` is a non-readable `Texture`; `Graphics.Blit` into a RenderTexture + `ReadPixels` to copy it.
- Tactipad-style world UI and grab bags: see [below](npcs.md#kelvin-virginia-grab-bags-and-the-tactipad).

### SUI idioms

How the SDK author writes SUI *(type names checked in the SDK; usage from Toni Macaroni's mods, not tested in game)*:

- Composition: the `-` operator adds children (`SContainer - SLabel - SImage`). Layout: `Vertical(spacing, "EC")`, `Grid(cols, spacing).CellSize(w, h)`, `Dock(EDockType.Fill).Margin(...)`, `FlexHeight(1)`, `PWidth`/`PHeight`, `Padding`, `Anchor(AnchorType.BottomCenter).Pivot(0.5f, 0).Position(x, y).Size(w, h)`.
- Panels: `RegisterNewPanel(id, true).BindKeyConfig(Config.ToggleKey)` (a keybind entry toggles the panel), `.OverrideSorting(200)`, `.Material(PanelBlur.GetForShade(0.35f))` (blurred backdrop), `.Background(color, EBackground.Round10)`, `SUI.GetBackgroundSprite(EBackground.ShadowPanel | Round8 | Round28)`, `Panel.Active(bool)`. Mind the input-lock bug above.
- Reactive values: `Observable<T>` (`Value`, `OnValueChanged`, `Set`, `SetNoNotify`, `RegisterAndCall`). Widgets bind to them: `SLabel.Bind(obs)`, `STextbox.Bind(obs)` (two-way), `SImage.Bind(Observable<Texture>)`, `SSlider.Range(a, b).Bind(obs)`, `SColorWheel.Bind(Observable<Color>)`, `.BindVisibility(obs)` / `BindVisibilityInverted`. Setting `obs.Value` updates the widget with no reference to it. `configEntry.ToObservable(twoWay: true)` links a setting and a widget both ways.
- Lists: build a fixed pool of cells once (8-12), each bound to a small view model of observables; filtering, search and paging only reassign the view models. Nothing is rebuilt.
- Find a child: `.Id("SearchBox")`, then `panel["SearchBox"].As<STextboxOptions>()`; `.InputFieldObject.Select()` focuses it, `.InputFieldObject.lineType = MultiLineNewline` makes it multiline.
- Slide in and out: `new PanelPosAnimator(...)` with `AnimIn(panel)` / `AnimOut(panel)`; presets `FromLeft`, `FromRight`, `FromTop`, `FromBottom`.
- Small parts: `SScrollContainer` (`.ContainerObject`), `SLabelDivider`, `SSlider.Options(SSliderOptions.VisibilityMask.Readout).Format("0.00")`, reusable button styles with `new SUI.BackgroundDefinition(color, sprite, Image.Type.Sliced)`, FontAwesome glyphs in `RichText`.

### Screen-space markers that follow bones

From Toni Macaroni's RedCensor, not tested in game. Fits nameplates and markers.

- One `ScreenSpaceOverlay` canvas (high `sortingOrder`, `DontDestroyOnLoad().HideAndDontSave()`) with a pool of pre-made `Image`s, enabled only in `ESonsScene.Game`.
- A component on each actor (added to the actor prefab, [08](../08-performance.md#pattern-change-the-prefab-not-every-instance)) finds its bones by path once in `Awake` and in `LateUpdate` places an image at `camera.WorldToScreenPoint(bone.position + bone.TransformDirection(offset))`, sized `clamp(maxSize / distance, min, max)`, shown only when the bone is in front of the camera and `LocalPlayer.CurrentView == PlayerInventory.PlayerViews.World`. Cache `Camera.main`.
- Outfits are applied after `OnEnable`: decide about the actor a second later (a short coroutine), not in `Awake`.

### Restyling the game's own menus

From Modern UI (mod 363), tested in game. Keep the game's buttons, dropdowns and fields doing the work; only change how they look, so the gamepad, the launcher and other mods that press them keep working.

- **When**: hook the moment the game enables a screen, not a poll. `InputActionMapState.OnEnable` with `name == "TitleMenu"` (title menu), `InputGamepadMenuHelper.OnEnable` (every title pop-up and sub-page), `OptionsGuiManager.OnEnable` / `CustomGameSetupGuiManager.OnEnable`, `GameServerBrowserGui.OnEnable` (servers), `LoadMenu.SetupSlots` (save slots made). Postfixes run before the frame is drawn, so the vanilla look never flashes.
- **In a world?** `LocalPlayer.IsInWorld` can be false while the pause menu is open; also check `PauseMenu.IsActive` or `LocalPlayer.Transform`, or the pause menu's settings get half-restyled.
- **Values set quietly**: the options pages fill dropdown values without firing `onValueChanged`. Read every value again when a tab opens (`OptionsGuiManager.SetActive` postfix) and once the page has faded in.
- **Stand-in options**: some dropdowns hold placeholders ("A", "B", "C" for the server browser's source) and the game writes the real text on its label; the host dialog's player count lists 8 down to 2. Show the label, not `options[value]` or a "1 / 7" count, for those.
- **Pooled list rows** (`ServerInfoGuiItem`): the game restyles nothing per row, it clones a template. Style the template once; the clones come out styled (including your added children), so per clone only record your handles. A row's buttons stay active with only their `_content` toggled: give them layout width only while shown (postfix `ApplyButtonsActiveState`), or they eat the name column.
- **Buttons shrink to their text** once the torn art (`ContentPanel/ButtonPanel`) is hidden: disable the button's and `ContentPanel`'s `HorizontalLayoutGroup` and `ContentSizeFitter`, stretch `ContentPanel`, then size the button with a `LayoutElement`.
- **Glitch text**: the hologram letters are a `HologramLetteringCanvas` child (not always a `Canvas` component): find it by transform name and deactivate it.
- **The one pop-up** (`DynamicModalDialogGui`, all title and pause confirmations): its backing `BlurredTitleScreenBackground` and its card use their own materials (a blur and `DarkGreyBackgroundTransparent`): set `material = null` before giving them plain colours. The game resets the backing's colour on every show (transparent in a world), so reapply it each time it opens.
- **Linear colour space**: UI alpha blends in linear, so 0.03-0.07 white already reads as a grey plate, and 0.97-opaque cards still let bright text behind show through. Use 1 for cards.
- **Loading screen**: the game's `TitleGui` canvas (logo that fills red, `Panel/HintPanel` tips). Its progress is `Sons.Gui.SceneLoadingIndicator` (`_image.fillAmount`, `_invert`), on a separate DDOL object `LoadingIndictor` that points at `TitleGui`'s images, so `GetComponentInParent<Canvas>` on the indicator finds nothing: use `_image.canvas.rootCanvas`. Its `OnEnable` can run before your patch; postfix `UpdateProgress` too. Which save: `GameSetupManager.GameLoadedFromSave()`, `GetSelectedSaveId()`, `GetSaveGameType()`. The tips are written in capitals.
- **Highlight one thing**: follow the input used last (mouse moved → the row under the mouse; selection moved without the mouse → the selected row), not both, or a gamepad-selected row and a hovered row light up together.

## Localization

- 16 locales: `cs de en es fi fr it ja ko pl pt ru sv tr zh zh-Hant`. Current: `LocalizationSettings.SelectedLocale?.Identifier.Code`. Look up the exact code, then `code.Split('-')[0]`, then English.
- Titles set with `LocalizationTools.ItemsTable.AddEntry` must be set again when the language changes. Keep `_name` in English.
- **Setting `LocalizationSettings.SelectedLocale` writes a PlayerPref shared by every copy of the game on the PC** (`HKCU\Software\Endnight\SonsOfTheForest\selected-locale_h3890535593`). A test that switches language must switch it back and call `PlayerPrefs.Save()`.

### Translating a whole mod

Worked example: Captives Colonies 2.1.0, `Lang.cs` + `Assets/Words.txt` (https://github.com/ChoqueCastroLD/sotf-captives).

- **Translate only on the way to the screen.** Saves, network messages and comparisons stay English, so players with different languages share a world, and each client translates what the server sends. Give messages with names or numbers a pattern (`{1} is hungry`) instead of building sentences from translated parts.
- **Language change while playing**: `LocalizationSettings.Instance.add_OnSelectedLocaleChanged(...)`. Apply it a couple of frames later, then set every text the game copied: prompts, blueprint titles, settings page. A dedicated server has no use for any of it.
- **Settings page**: call `SettingsRegistry.CreateSettings(...)` again to rebuild it with translated labels.
- **Names of the game's items**: take the key from `ItemById(id)._uiData._translationKey` and look it up in `ItemsTable`. A guessed `I_<id>` misses weapons, among others. Use the same official names in your own sentences.
- **Blueprints**: the SDK derives the localization key from `_displayName`. A translated name changes the key (a Chinese one gives an empty key). Keep `_displayName` English and set the table entry instead.
- **Fonts**: Kelvin's handwriting font has Chinese characters in its table with blank glyphs, so `HasCharacter` says yes and nothing shows. Switch the notepad to the game's NotoSans SC/TC fonts for `zh`/`zh-Hant`, and look at a screenshot.
- **Length**: French, Spanish and Portuguese run longer than English. Check the longest row of every page and button in each language.
- **Find what is missing**: in a debug build, collect every text that had no translation, then run all the texts the mod can produce through the translator.
