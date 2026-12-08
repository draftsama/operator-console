# OperatorConsole (OC)

A small settings store for Unity: tweakable settings of an installed app (values an on-site
technician adjusts), not player progress. Every Entry has a typed Default defined in a Config
asset; only the Overrides an operator sets are persisted, in a single hand-editable JSON Save
File.

## Install

Add via Package Manager → Add package from git URL:

```
https://github.com/draftsama/operator-console.git
```

Dependencies (installed automatically, see `package.json`):

- [UniTask](https://github.com/Cysharp/UniTask) — async/await and `IUniTaskAsyncEnumerable`
- [Newtonsoft Json for Unity](https://docs.unity3d.com/Packages/com.unity.nuget.newtonsoft-json@3.0/manual/index.html) (`com.unity.nuget.newtonsoft-json`)

The Runtime Panel is drawn with UI Toolkit (`com.unity.modules.uielements`). It still uses uGUI's
`EventSystem` (`com.unity.ugui`) to receive input. The Input System
package is optional — OC falls back to the legacy Input Manager, or to no hotkey at all, if it
isn't installed.

## Quick start

1. **Draft › Operator Console** — click **Create Config Asset** (creates `Assets/Resources/OperatorConsoleConfig.asset`), then add Entries (key, type, default, label, exposed flag).
2. Read and write values from code:

```csharp
using OperatorConsole;

// Read: Override if one was set, else the Entry's Default, else default(T)
var speed = OC.Get<float>("speed");

// Read with an explicit fallback, used only when there's neither an Override nor a Default
var gravity = OC.Get("gravity", -9.81f);

// Write an Override
OC.Set("speed", 7f);

// Persist Overrides to the Save File
OC.Save();
```

Watch a value for every change (initial value, then every subsequent Set/Load/Reset):

```csharp
using Cysharp.Threading.Tasks;
using Cysharp.Threading.Tasks.Linq;
using OperatorConsole;

OC.WatchAsync<float>("speed")
    .ForEachAsync(v => moveSpeed = v, destroyCancellationToken)
    .Forget();
```

## Concepts

- **Value** — the current value of an Entry: its **Override** if one exists, otherwise its
  **Default**, otherwise `default(T)`.
- **Override** — a Value explicitly set for an Entry. Only Overrides are persisted; an Entry
  that was never set keeps following its Default, even if the Default later changes.
- `Get(key, fallback)` — resolution is still Override → Default; `fallback` is only used when
  there is neither an Override nor a Default (i.e. no Entry Definition, or the Entry Definition's
  default JSON is empty/unparsable).
- **Ad-hoc key** — a key used in code with no matching Entry Definition in the Config. It works
  and persists like any Override, but OC logs one warning the first time it's touched and never
  adds it to the Config automatically.

## API reference

All members are synchronous and must be called from the main thread.

| Member | Description |
|---|---|
| `OC.Store` | The active `OCStore`, created lazily from `Resources/OperatorConsoleConfig.asset` on first access. |
| `OC.Configure(OCConfig config)` | Saves and disposes the current store (if dirty), then creates and loads a new store for `config`. Runtime Panels already created are destroyed and created again from `config`. |
| `OC.Get<T>(string key)` | Returns the Value for `key`, or `default(T)` if there is neither an Override nor a usable Default. |
| `OC.Get<T>(string key, T fallback)` | Returns the Value for `key`, or `fallback` if there is neither an Override nor a usable Default. |
| `OC.Set<T>(string key, T value)` | Sets an Override for `key`. Triggers the AutoSave debounce if AutoSave is enabled. |
| `OC.HasOverride(string key)` | Returns true if `key` has an explicit Override. |
| `OC.Reset(string key)` | Removes the Override for `key`, falling back to its Default. |
| `OC.ResetAll()` | Removes every Override, falling back to Defaults. |
| `OC.ResetExposedEntries()` | Removes the Overrides of Exposed Entries only, as the Runtime Panel's Reset does. |
| `OC.Save()` | Synchronously writes all Overrides to the Save File. |
| `OC.Load()` | Synchronously reads Overrides from the Save File, replacing the in-memory set. |
| `OC.WatchAsync<T>(string key)` | Returns an `IUniTaskAsyncEnumerable<T>` that emits the current Value immediately, then again on every subsequent change. |
| `OC.Config` | The active `OCConfig`. |
| `OC.SaveFilePath` | The resolved absolute path of the Save File. |
| `OC.Log` | The Log the Runtime Panel's Log tab shows. See [Log and Performance](#log-and-performance). |
| `OC.Performance` | The measurements the Performance tab shows. See [Log and Performance](#log-and-performance). |

## Supported types

| Type | JSON shape |
|---|---|
| Int | `0` |
| Float | `0.0` |
| Bool | `false` |
| String | `""` |
| Vector2 | `{"x":0.0,"y":0.0}` |
| Vector3 | `{"x":0.0,"y":0.0,"z":0.0}` |
| Color | `{"r":1.0,"g":1.0,"b":1.0,"a":1.0}` |

## Config settings

Set on the `OCConfig` asset (`Assets/Resources/OperatorConsoleConfig.asset`), either in the Inspector or via
**Draft › Operator Console**:

| Field | Default | Description |
|---|---|---|
| Auto Save | `true` | Automatically saves shortly after any Override changes. |
| Auto Save Debounce | `1` second | Delay after the last change before AutoSave writes the Save File. |
| Save Directory | empty | See path resolution below. |
| File Name | `save.json` | Name of the Save File. |
| Log Capacity | `1000` | Log Entries kept for the Runtime Panel's Log tab. |

Saving also happens once on `Application.quitting` if there are unsaved changes, regardless of
AutoSave.

### Save path resolution

- **Save Directory empty** → `Application.persistentDataPath/OperatorConsole/`.
- **Save Directory relative** → resolved from the folder containing `Application.dataPath` (next
  to the executable in a build, the project root in the Editor).
- **Save Directory absolute** → used as-is.

The full Save File path is `<resolved directory>/<File Name>`.

If the Save File is missing, OC starts with no Overrides (every Entry reads its Default). If the
Save File exists but fails to parse, OC logs a warning and falls back to no Overrides rather than
throwing.

Example Save File — a flat JSON object of only the Overrides that have been set:

```json
{
  "speed": 7.0,
  "playerName": "Alice",
  "spawnPoint": { "x": 0.0, "y": 1.0, "z": 0.0 }
}
```

## Editor

### Operator Console window (**Draft › Operator Console**)

A UI Toolkit window with a sidebar for its four sections. It follows the Editor's dark or light skin.

- **Entries** — one row per Entry Definition: type, key and label, default value, current value
  (a dot marks an Override), and Reset. Click a row's key to show its settings: key, type, label,
  Exposed, Description, Icon, Slider (Int/Float), Dropdown Options (Int), Header and Tag, plus Remove Entry.
  Duplicate keys are highlighted and reported. Drag a row by its handle to reorder it — that order
  is the Runtime Panel order (reordering is off while searching). **Search** filters by key or
  label; **View as** dims the Entries that Tag's Runtime Panel would not show.
- **Add Entry** (bottom bar) — key and type for a new Entry Definition, next to Reset All Values
  and a live count of current Overrides.
- **Runtime Panels** — one card per Panel Definition (see below).
- **Commands** — in Play mode, every Registered Command with its status and a Run button (it asks first
  when the Command has `Confirm`). **View as** dims the Commands that Tag's Runtime Panel would not show.
- **Settings** — edits AutoSave, AutoSave Debounce, Save Directory, and File Name on the Config
  asset; shows the resolved Save File path with buttons to open its folder or delete the file; and
  lists the Config's Tags.

In Edit mode, changing an Entry's current value saves the Save File immediately. In Play mode,
value edits are live on the running `OC.Store` and persisted whenever AutoSave next fires (or on
quit).

## Runtime Panel

An in-game UI for an operator to view and edit Exposed Entries while the app runs.

The Color widget takes a hex code (`#RGB`, `#RRGGBB`, or `#RRGGBBAA`; the leading `#` is optional).
Clicking its swatch opens a colour picker over the panel: a saturation/value square, hue and alpha
bars, a code field, and the last eight colours applied this session. The Value changes only on
**Apply**; Cancel, Esc or a tap outside leave it alone.

1. In the Operator Console window, open **Runtime Panels** and press **+ Add Panel**. Each enabled
   **Panel Definition** becomes one Runtime Panel when the app starts; nothing goes in a scene.
2. Mark the Entries you want visible as **Exposed**.
3. Press the toggle key (default `F1`, via the Input System if installed, otherwise the legacy
   Input Manager) to show/hide the panel. The footer has Save, Reset to Defaults, and Close buttons.

A Runtime Panel is created after the first scene loads and lives until the app quits, across scene
loads. It brings its own UI Toolkit panel (**Sort Order**, default 1000, drawn over the app's
Screen Space Overlay canvases in this project), scales from a 1920×1080 reference like a
`CanvasScaler`, and adds an `EventSystem` to any scene that has none. Several Panel Definitions give several panels, e.g. an open Technician panel on `F1`
beside a locked Admin panel on a Corner Tap; two that share an Open Trigger both open on it, but only one Lock Screen shows at a time: of
the locked ones, only the first in the Manager's list opens (the Manager warns). **Enabled** off keeps a Panel Definition, Passcode included, without creating its panel.
The panel's UI is built in code when the panel is created, so there is no prefab to assign or
rebuild. Its look lives in `Runtime/Resources/OperatorConsole/OCRuntimePanel.uss`, loaded through the
`OCRuntimeTheme.tss` theme next to it. See [ADR 0005](docs/adr/0005-runtime-panels-from-panel-definitions.md) and
[ADR 0008](docs/adr/0008-runtime-panel-in-ui-toolkit.md).

Code finds a panel by its Panel Definition's **Name**: `OC.Panels.Get("Admin")` (null and one
warning when no panel has that name), `OC.Panels.TryGet`, `OC.Panels.All`, `OC.Panels.HideAll()`.
Renaming a Panel Definition breaks code that used the old name. `OCRuntimePanel.IsOpen` is true while
any panel or its Lock Screen is open.

### Tags

Each Exposed Entry and Command may name **Tags**; one naming none is shared and shows on every panel.
A panel starts with its Panel Definition's **Default Tags** and filters by its **Active Tags**, which
code can replace while the app runs (e.g. per app, or per layout the app shows). Active Tags are
never saved; the panel rebuilds at once if it is open. See [ADR 0010](docs/adr/0010-tags-replace-audiences.md).

```csharp
var panel = OC.Panels.Get("Main");
panel.SetActiveTags("Display", "Profile4"); // by name; false and an error for none or an undeclared Tag
panel.ResetActiveTags();                    // back to the Default Tags
panel.ShowAllTags();                        // show every Exposed Entry, on purpose
panel.ActiveTagsChanged += p => { };
```

Without code, add **Operator Console › Active Tags** (`OCActiveTags`) to a scene: it sets the named
panel's Active Tags while it is enabled and returns them to the Default Tags when it is disabled,
unless something else changed them since.

Panel Definition edits made in the Manager during Play mode apply at once and, because the Config is
an asset, are kept after Play mode ends. Adding or removing a Panel Definition takes effect the next time
Play mode starts.

**Moving from a scene-placed panel:** a `OCRuntimePanel` placed in a scene now stays hidden and logs
a warning. Add a Panel Definition for it under Runtime Panels with the same settings, then remove
the panel from the scene and save it. Replace Inspector references to the panel with `OC.Panels`.

- **Reset to Defaults** asks for confirmation in a popup, then resets only the Exposed Entries.
  Overrides of non-exposed Entries and of ad-hoc keys (keys used in code without an Entry Definition)
  are left alone. Code gets the same Reset from `OC.ResetExposedEntries()`; `OC.ResetAll()` still clears every Override.
- **Save Button** (on the Panel Definition) controls the Save button: `Auto` shows it only
  when AutoSave is off, `Always` always shows it, `Never` hides it.
- **Close** (and the toggle key) cancels an open reset confirmation. With AutoSave on, it also saves any
  pending changes immediately instead of waiting for the debounce; with AutoSave off it does not save.

### Open Triggers and Panel Lock

An operator opens the panel by hand with its **Open Triggers**, set on its Panel Definition:

- **Hotkey** + **Toggle Key** — the key opens and closes the panel. Pick the key from the list,
  which holds only keyboard keys and searches as you type, or click **Press key…** and press it.
  The key does nothing while a text field has focus: one of the panel's own, or a uGUI
  `TMP_InputField` or `InputField` when the uGUI package is installed.
- **Corner Tap** — tapping (or clicking) one screen **Corner** **Tap Count** times, each within
  **Max Interval** seconds of the last, opens the panel. The zone is a square whose side is **Size
  Percent** of the screen's shorter side. It only opens; close the panel with Close or the hotkey.
  Taps on the app's own UI in that corner still reach it.

Both can be on at once. Under **Panel Lock**, type 4–8 digits into **New Passcode** and press **Set
Passcode** to lock the panel: every Open Trigger then shows the full-screen **Lock Screen** keypad first.
The panel opens as soon as the right digits are entered; a wrong code shakes, shows "Wrong passcode",
and can be retried. Cancel, Esc, or the hotkey closes the Lock Screen. The keyboard's digit keys and
Backspace work too. Only a salted hash of the Passcode is stored, in the Config, so changing it
needs a new build. See [ADR 0004](docs/adr/0004-passcode-is-build-time-per-panel.md).

Code chooses whether to ask: `RequestOpen()` and `Toggle()` go through the Lock Screen, `Show()`
opens at once. `IsOpen` is true while a Lock Screen is up.

### Layout

Each Panel Definition has a **Layout** group. Changes made in the Manager during Play mode apply to the
open panel immediately.

- **Label Width**, **Row Height**, **Row Spacing**, **Font Size** — row metrics; the font size applies to
  every text in a row.
- **Size Mode** — `Fixed` uses Panel Size, Anchor and Offset; `Full Screen` stretches the panel over the
  whole screen, inset by **Full Screen Padding**. New Panel Definitions start in `Full Screen`.
- **Panel Size**, **Anchor** (Center, Left, Right, Top, Bottom, or a corner), **Offset** — where the panel
  sits on screen in `Fixed` mode. Anchor sets both the anchor and the pivot; Offset is relative to it.
- **Background Color** — the panel's background.
- **Label Overflow** — `Ellipsis` keeps each label on one line at Row Height; `Wrap` lets a row grow
  taller than Row Height to fit its wrapped label (Row Height becomes the minimum).
- **Float Decimals** (0-6) — decimals shown by float sliders and used to round slider commits.
- **Scrollbar Width**, **Scroll Sensitivity** — width of the vertical scrollbar and mouse-wheel speed.
  The scrollbar hides itself when all rows fit; the list scrolls with the wheel or by dragging.
- **Header Font Size**, **Header Spacing** — size of Entry headers (shown in small capitals at 62% of it)
  and the extra space above each one.
- **Tab Height**, **Command Description Font Size**, **Command Button Width** — the Settings / Commands
  tabs, and the Description, error line and Run button of each Command row.
- **Lock Key Size**, **Lock Key Spacing**, **Lock Key Font Size**, **Lock Dot Size**, **Lock Background
  Alpha** — the Lock Screen keypad, its passcode dots, and how much of the app shows through behind it.
- **Entry Action Button Width**, **Entry Action Error Font Size** — each Entry Action button beside a
  widget (longer Titles end in an ellipsis) and the error line under a row whose Entry Action failed.
- **Log Preview Lines** — the most lines of a Log Entry's message a row shows before it is expanded.
- **Log Stack Trace Font Size** — the full message and stack trace of an expanded Log Entry.
- **Performance Graph Height**, **Frame Budget (ms)** — the frame time graph on the Performance tab, and
  the dashed budget line drawn on it (16.67 ms is 60 fps). Frames over the budget are drawn in amber.

### Descriptions and icons

An Exposed Entry can carry a **Description**, shown under its label, and an **Icon** (a `Texture2D`)
shown left of it. With **Tint** on, the icon is drawn in the label colour, which suits white glyphs;
with it off, the icon keeps its own colours. **Height** sets the icon height in panel pixels; 0 sizes
it at 1.4× the panel font size. When any row on a Runtime Panel has an icon, every row gets an icon
column as wide as the tallest icon, so labels line up. Both are presentation only.

### Headers

In the Operator Console, an Exposed Entry of any type gets a **Header** line: a toggle plus a text field.
When the toggle is on and the text is not blank, the Runtime Panel shows the text as a title row
directly above that Entry's row, to start a visual group. Turning the toggle off keeps the text. A
header is presentation only and has no effect on the Value.

### Range sliders

In the Operator Console, an Exposed Entry of type Int or Float gets a **Range** line: a toggle plus Min and
Max. With a Range the Runtime Panel shows the Entry as `Label | Slider | InputField`; without one it
shows the plain input. Min must be less than Max — otherwise the fields are tinted red and the panel
logs a warning and falls back to the plain input.

A Range is a presentation hint only and never clamps the Value: the slider handle sits at the clamped
position, while the input box shows the real Value and accepts anything typed. Int sliders step in whole
numbers; float sliders round committed values to **Float Decimals**.

Number, text and Color inputs commit on Enter or when they lose focus. Close blurs the focused input
first, so an edit still being typed is kept.

### Widgets

The panel builds one row per Exposed Entry from its built-in widgets: one per Data Type, plus Int and
Float sliders for Entries with a valid Range and a dropdown for Entries with Options. Bool shows as a
switch. The widgets are internal UI Toolkit elements (`OCWidget<T>`: `Show(T value)` renders,
`Commit(value)` writes), so a project can't swap in its own; restyle through **Layout**, or change the
USS in this package.

### Commands

A Command is an action an operator runs from the panel's **Commands** tab, such as reconnecting a
device or clearing a cache. Mark a method with `[OCCommand]` and have its owner register while it is
enabled:

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using OperatorConsole;
using UnityEngine;

public sealed class Projector : MonoBehaviour
{
    void OnEnable()  => OC.Commands.Register(this);
    void OnDisable() => OC.Commands.Unregister(this);

    [OCCommand("Reconnect", Description = "Drops the link and opens it again.", Header = "Projectors")]
    private async UniTask Reconnect(CancellationToken ct) { /* ... */ }

    [OCCommand("Show test pattern", Confirm = true, Tags = new[] { "Display" }, Order = 10)]
    private void ShowTestPattern() { /* ... */ }
}
```

- **Signature** — no parameters, or a single `CancellationToken`; returns `void` or `UniTask`. Any
  access level. Other methods are skipped with an error at `Register`, and the Editor warns about them
  after each script reload.
- **Static methods** — `OC.Commands.Register(typeof(Maintenance))` / `Unregister(typeof(Maintenance))`.
  `Register(this)` reads instance methods only.
- **From code** — `OC.Commands.Register(owner, "Title", ct => ..., new OCCommandOptions { ... })`;
  `Unregister(owner)` removes it too.
- **Running** — a dot beside the Run button turns amber while it runs (the button reads `Running…` and is
  disabled), then green, or red with the exception message under the Description; the exception is also logged. The outcome stays with the Command, so it is still
  there when the panel reopens. A Command keeps running when the panel closes. `Unregister` cancels the
  token; a cancelled run isn't a failure.
- **Header** — starts a visual group; consecutive Commands with the same Header show it once.
- **Same Title twice** — two owners that register the same Title (two projectors) show as
  `Reconnect (Projector L)` and `Reconnect (Projector R)`, from the owners' GameObject names.
- **Tags** — named by **name** (not id) because an attribute can't hold an id. Renaming a Tag
  in the Config drops it from Commands that named the old name; an unknown name is warned about at
  `Register` and matches no Runtime Panel. Same rule as Entries otherwise.
- **Confirm** — reuses the panel's confirm popup (`Run "<Title>"?`).
- **Tabs** — the tab bar appears only when the panel has a tab besides Settings (Commands to show, or
  the Log or Performance tab), so a project without them sees no change. The panel first opens on
  Settings, or on the first other tab when it shows no Exposed Entry, and after that on the tab it was
  last closed on.

`[OCCommand]` derives from Unity's `PreserveAttribute`, so IL2CPP code stripping keeps the methods.

### Entry Actions

An Entry Action is a button beside one Exposed Entry whose result becomes that Entry's Value — browse
for a folder, fetch a token. It registers with the same `OC.Commands.Register(this)` call as Commands:

```csharp
public sealed class ContentFolders : MonoBehaviour
{
    void OnEnable()  => OC.Commands.Register(this);
    void OnDisable() => OC.Commands.Unregister(this);

    [OCEntryAction("contentFolderPath", "Browse…")]
    UniTask<string> Browse(string current, CancellationToken ct) => MyFileDialog.PickFolder(current, ct);

    [OCEntryAction("apiToken", "Fetch", Confirm = true)]
    async UniTask<string> Fetch(CancellationToken ct)
    {
        using var request = UnityWebRequest.Get(OC.Get<string>("apiUrl") + "/token");
        await request.SendWebRequest().WithCancellation(ct);
        if (request.result != UnityWebRequest.Result.Success)
            throw new InvalidOperationException(request.error);
        return request.downloadHandler.text.Trim();
    }
}
```

- **Signature** — takes nothing, a `CancellationToken`, the current Value, or the current Value then a
  token; returns the new Value as `T` or `UniTask<T>`. `T` must match the Entry's Data Type (int, float,
  bool, string, Vector2, Vector3, Color), or `Register` logs an error and skips it.
- **Leave the Value alone** — throw `OperationCanceledException` (e.g. the operator closed the dialog).
- **Result** — set exactly as if the operator typed it: an Override at once, saved by the usual rules.
  It is set even if the Value changed while the action ran (last write wins).
- **Where it shows** — wherever its Entry shows; it has no Tags or Header of its own. An unknown
  Key or a non-Exposed Entry is warned about at `Register`.
- **While running** — the whole row is locked (input and its other actions) and the button reads
  `Running…`. A failure shows its message on a line under the row.
- **From code** — `OC.Commands.Register<string>(owner, "contentFolderPath", "Browse…", (current, ct) => ..., new OCEntryActionOptions { Confirm = true, Order = 1 })`.
- **Order**, **Confirm**, **Same Title twice** — as for Commands.

### Log and Performance

Two optional tabs for on-site diagnostics. Turn them on per Panel Definition with **Show Log** and
**Show Performance** (under **Tabs & Buttons**). See [ADR 0009](docs/adr/0009-log-and-performance-on-the-runtime-panel.md).

- **When it runs** — the Log is kept from app start, and Performance is measured from the first scene,
  but only when an enabled Panel Definition shows that tab. That is decided when the app starts (and on
  `OC.Configure`), so turning a tab on in Play mode shows it but keeps nothing until the next run.
- **Builds** — both work in release builds.

**Log tab** — every message written to Unity's log (`Debug.Log*`, exceptions, from any thread):

- Search, type filters with counts (Info, Warning, Error), **Collapse**, **Copy all** and **Clear**.
- **Collapse** shows identical messages logged back to back as one row with a `×N` count. Identical
  messages further apart stay separate, so the order is kept.
- **Search** matches messages and stack traces, ignoring case, and marks every match. A row that
  matches only in its stack trace carries an `in stack trace` tag.
- Each row shows the first lines of its message (**Log Preview Lines**, default 3).
- Click a row to show its full message and stack trace under it, with **Copy entry**.
- **Clear** empties the one Log every panel shares.
- The tab shows a red count of errors logged since its operator last looked at the Log.
- **Log Capacity** (Config, default 1000) is how many Log Entries are kept; the oldest is dropped when
  full.
- Release builds record no stack trace for Log and Warning messages by default; those rows say so.
  Change it in **Player Settings › Other Settings › Stack Trace**. Exceptions always have one.

**Performance tab** — frame rate (current, average and 1% low over the last 300 frames, worst frame
since the last **Reset min/max**), a frame time graph, and Metrics:

- **Frame** — frame time, CPU main thread, GPU, GC alloc per frame.
- **Memory** — total allocated of reserved, Mono heap used, and **Force GC**.
- **Rendering** — batches, SetPass calls, triangles.

A Metric the build can't measure shows `n/a`. GPU and the most accurate main-thread time come from
`FrameTimingManager`, which needs **Player Settings › Other Settings › Frame Timing Stats** outside the
Editor. **Pause** freezes the tab's display; measuring goes on.

**Spikes** — under the graph, every frame longer than twice the **Frame Budget** (33.3 ms at 60 fps)
is recorded, newest first, up to 100. The graph draws them red over a dashed threshold line.

- Each row shows the time, frame time, likeliest cause, scene and frame number. Chips above the list
  filter by cause. **Stop** / **Record** pauses recording; **Clear** empties the list.
- Pick a row (or click a red bar in the graph) to see beside the list where the time went, the frame's
  CPU, GPU, GC alloc, whether a GC ran, memory change, batches, and the Log lines from one second
  before to one second after. **Copy Spike** copies it as text.
- **Save to file** writes every Spike to `<persistentDataPath>/Spikes/spikes-<date>-<time>.csv`.
- **Cause** — in the Editor and Development builds the frame is split by Unity's own Profiler markers
  (Scripts, Physics, Animation, Rendering, UI, Loading, GC, Wait GPU), and the biggest slice names the
  cause; a GC or Loading slice over a quarter of the frame wins. Work outside those markers, such as
  Editor hitches, shows as **Other**. Release builds strip the markers, so the cause falls back to GC
  (a collection ran), Loading (a scene loaded), GPU (GPU time above CPU time), or CPU.
- **Your own code** — wrap a block in `OC.Mark` to have it named on the Spike, in any build:

  ```csharp
  using (OC.Mark("ProductCardSpawner.SpawnAll"))
  {
      SpawnAll();
  }
  ```

  Main thread only. Pass a constant string; up to 32 names are tracked.
- After a Spike, the next 3 frames are skipped so one slow load doesn't fill the list.

From code: `OC.Log` (`CopyTo`, `InfoCount` / `WarningCount` / `ErrorCount`, `Clear()`, and `Changed`,
raised on the main thread) and `OC.Performance` (`CurrentFps`, `AverageFps`, `OnePercentLowFps`,
`LatestFrameMs`, memory and render counters, and `Spikes`, an `OCSpikeRecorder` with `ThresholdMs`,
`IsRecording`, `Spikes` and `Clear()`). `OCRuntimePanel.SelectLog()` / `SelectPerformance()` /
`SelectTab(OCPanelTab)` switch tabs. A panel remembers its last tab while the app runs.

### Graphics

An optional tab, turned on per Panel Definition with **Show Graphics**, where an operator tunes how
the app renders on this machine. See [ADR 0012](docs/adr/0012-graphics-with-optional-urp.md).

- Every change applies at once and becomes an Override, so it is applied again on the next start.
  **Reset** removes them and returns to how the app started.
- **Quality Level** lists the levels in **Project Settings › Quality** enabled for the current
  platform. Picking one drops the fine-tuning but keeps VSync and Target FPS.
- Image and Shadows settings need URP. In the Editor they change a runtime copy of the URP asset, so
  the project's own asset is never modified.

**Quality Level templates** — `QualityLevels/` holds a Low / Medium / High set of URP assets with
their own renderers. They reference nothing outside this package, so any URP project can use them:

| | Low | Medium | High |
|---|---|---|---|
| Render scale | 75% | 100% | 100% |
| HDR | off | on | on |
| Shadow distance / resolution / cascades | 25 m / 1024 / 1 | 40 m / 2048 / 2 | 50 m / 2048 / 4 |
| Soft and additional-light shadows | off | on | on |
| SSAO | off (`Low_Renderer`) | on (`Default_Renderer`) | on (`Default_Renderer`) |

To use them in a project:

1. Copy the three `*_RPAsset` files into the project's own settings folder (for example with
   **Edit › Duplicate**), so tuning them doesn't change this package. Assign a Volume Profile or
   renderer there if the project needs its own post-processing or renderer features.
2. In **Project Settings › Quality**, add a Low, Medium and High level, set each level's
   **Render Pipeline Asset** to its copy, and tick only the platforms that should offer it.
3. Pick the platform's default level in the same table.

Texture Quality, Anisotropic Filtering and LOD Bias live on the Quality level itself, not in these
assets; set them per level in step 2.

## Binding

A no-code, one-way link from an Entry's Value to one or more members of components on the same GameObject —
no widget or hand-written code needed.

1. Add an `OC Binding` component to the GameObject.
2. Pick **Key** (an Entry from the Config), then add a **Link** per member to drive. Each Link has a
   **Component** (any component on the same GameObject), a **Member** (a public property, field, or
   single-argument method on that component whose type exactly matches the Entry's type), and its own **Format**
   for string members.
3. Every member updates live whenever the Entry's Value changes, and once immediately when the
   binding is enabled.

Binding is one-way (OC → component) and requires an exact type match — no implicit conversions — except for formatted `string` members, below.

A `string` member (for example `TMP_Text.text`) can be bound to an Entry of any type: pick a member listed as
`OC_Set…` (e.g. `OC_SetText (format → text)`), then set **Format**, a .NET composite format where `{0}` is the value (invariant culture; empty
means `{0}`). The Inspector previews the result with the current Value. Examples:

- `Speed: {0:0.0} m/s` for a Float
- `{0:N0} pts` for an Int
- `{0:F2}` for a Vector3, giving `(1.00, 2.00, 3.00)`

An invalid format logs one error at runtime and falls back to the plain value.

IL2CPP builds strip members referenced only by name through reflection, so OC generates a `link.xml` at
build time that preserves every bound member found in the built scenes and in the project's prefabs. A
binding created from code, or on a prefab outside `Assets/`, isn't covered — add `[Preserve]` to that
member yourself.

## Not a secure store

The Save File is plain, readable, hand-editable JSON — anyone with file access can read or change
it. Do not store secrets or player progression you need to protect from tampering; see
[ADR 0001](docs/adr/0001-scope-to-on-site-settings.md) for the reasoning behind this scope.

## Migrating to 7.0

7.0 drops the last `DSM` names from the defaults. Existing data keeps working:

- The Config is loaded from `Resources/OperatorConsoleConfig.asset`. A Config still named
  `DSMConfig` loads, with a warning; rename it in the Project window (the GUID, and every
  reference to it, stays). The old name stops loading in 8.0.
- With Save Directory empty, the Save File lives in `persistentDataPath/OperatorConsole/`. On first
  start, a Save File in the old `persistentDataPath/DSM/` folder is moved there, unless one is
  already there. Tools or people that open the Save File by path need the new folder.
- A Config with Save Directory set is unaffected.

## Migrating from DataSaveManager 3.x

4.0 renames the package; nothing about the Save File or the Config changes.

- Package id `com.draftsama.datasavemanager` → `com.draftsama.operatorconsole`; the repository is
  now `operator-console`.
- Namespace `DataSaveManager` → `OperatorConsole`, assemblies `DSM.*` → `OperatorConsole.*`.
  An asmdef that references the package by name (`"DSM.Runtime"`) needs the new name; one that
  references it by GUID keeps working.
- Every `DSM*` type is now `OC*` (`DSMConfig` → `OCConfig`, `[DSMCommand]` → `[OCCommand]`,
  `IDSMWidget` → `IOCWidget`). Scenes, prefabs and assets keep their references: the scripts kept
  their GUIDs.
- The facade `DSM` is now `OC`. `DSM` still compiles, marked `[Obsolete]`, and is removed in 5.0.
- Menus moved from **Draft › DSM** to **Draft › Operator Console**; the DSM Manager window is now
  the Operator Console window.
- Unchanged: the Config is still loaded from `Resources/DSMConfig.asset`, and the default Save File
  is still `persistentDataPath/DSM/save.json`.

## Migrating from 1.x

v2 is a from-scratch rewrite around a single settings store. Removed, with no migration path:

- Save slots (`DSM.UseSlot`, `GetSlot`, `GetAllSlots`, `DeleteSlot`) — there is one Save File.
- AES encryption and the encryption key API.
- Save versioning/migration and the envelope/schema format.
- The `DSMConstant` code generator — Entry keys are plain strings, defaults live in the Config.
- `Double`, `Long`, `Vector4` data types.
- Transform/RectTransform snapshot helpers (`DSMTransformData`, `DSMRectData`).
- `SaveAsync` / `LoadAsync` — the API is synchronous now.

Old save files (slots, `.enc`, `DSMConstant`-based) are not read by v2. Existing Overrides for a
renamed or removed key become ad-hoc keys and must be cleaned up by hand.

## Tests

EditMode tests live in the `OperatorConsole.Tests.Editor` assembly (`Tests/Editor/`). Run them from
**Window › General › Test Runner** (EditMode tab).
