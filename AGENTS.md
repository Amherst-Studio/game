# Agent rules for game

Four agents work here at the same time, each in its own worktree and on its own branch. These rules keep them fast and out of each other's way. `CLAUDE.md` only points here, so this is the one file to edit.

This is the Unity game: C# gameplay, shaders, scenes and import settings. The map data and most large binaries come from the [workspace](https://github.com/Amherst-Studio/workspace) repository, which holds this one as its `Unity/` submodule.

## Who does what

| Agent | Branch | Model | Work |
| --- | --- | --- | --- |
| Claude-Code | `agent/claude` | `claude-opus-5-6` | Primary architect, manager and reviewer: plans, splits work, sets contracts between files, reviews and lands. |
| Claude-Code subagents | `agent/claude` | `claude-sonnet-5-6`, as the `builder` agent | Important work that uses a lot of tokens, inside the Claude-Code lane. |
| Antigravity | `agent/antigravity` | `gemini-4-neon-high` | Usage-heavy work: bulk edits, wide reading, large generation jobs. |
| Grok-Build | `agent/grok` | `grok-4.7`, `xhigh` effort | Self-contained jobs with checkable numbers, inside the limits below. |
| Codex | `agent/codex` | `gpt-6.3-astra`, medium effort | Small, well-defined jobs: checks, targeted fixes, second opinions. Its allowance is tight. |

**Spend Opus on judgement, not volume.** Opus plans, delegates and reviews. Before starting anything large, split it and hand the pieces out, many at once when they are independent:

1. Bulk or read-heavy work goes to Antigravity. Grok-Build takes what fits its limits.
2. High-volume work where a mistake is costly goes to Sonnet.
3. A small, sharp job goes to Codex at medium effort. When Codex has no usage left, Claude-Code claims the files it needs from the Codex lane and hands them to Sonnet.
4. Opus keeps design, cross-lane changes and final review, and reads diffs and summaries rather than whole files.

**Limits for Grok-Build.** Its data and economy work held up in review; its controls and street scenes did not.

- **Yes:** self-contained systems and data whose results are numbers a script can check.
- **No:** player input, physics, meshes and geometry, or anything judged by how it looks. Such work in its lane goes to Sonnet, which claims the files first.
- Another agent writes or checks the tests for its work, and Opus or Sonnet reviews all of it before it is merged.

The `builder` agent is defined in `.claude/agents/builder.md` with the exact model ID, because the plain `sonnet` shortcut can still mean an older version.

Every hand-off names the files, the lane, what done looks like and the check to run. Two agents never get the same file. From a terminal:

```sh
agy --model gemini-4-neon-high -p "<brief>"                          # in ../game-antigravity
grok -m grok-4.7 --effort xhigh -p "<brief>"                                   # in ../game-grok
codex exec -m gpt-6.3-astra -c model_reasoning_effort=medium "<brief>"   # in ../game-codex
```

Run this way, `agy` and `grok` refuse shell commands that you have not allowed in their own settings, so put any file lists or command output they need in the brief.

## Unity first

**Use Unity's own feature. Do not write our own system for something Unity already does, and do not keep an old way next to the new one.** Read the 6000.7 manual page before you start and follow its defaults. This holds for people and agents alike, and `scripts/check-rules.py` checks it on every pull request.

| For | Use | Not |
| --- | --- | --- |
| Rendering | URP, with URP Lit or Shader Graph | HDRP, copies of Unity's shaders, a second renderer |
| Bounced light, contact shade, fog | Surface Cache GI, SSAO and Volume settings | our own passes, tints or light grids |
| Things in the world | GameObjects with a MeshRenderer | new `Graphics.RenderMesh…` calls |
| Menus and everything on screen | UI Toolkit: UXML and USS in `Assets/Amherst/UI/Resources`, opened as in `Screens.cs` | `OnGUI`, `GUI.*` |
| Input | a command from `Actions` in `Assets/Amherst/Input`, which players can rebind | `Keyboard.current`, key codes |
| Progress | `ProgressFile` in `Assets/Amherst/Activities/Save.cs` | `PlayerPrefs`, except for graphics, controller and key settings |
| Physics | `FixedUpdate`, forces on the Rigidbody, interpolation | `Physics.Simulate`, own smoothing |
| Sound | an `AudioClip` on an `AudioSource` | `OnAudioFilterRead` |
| Heavy work while driving | Unity's job system | long work in one frame |
| Trees, plants and street props | free ready-made models (Poly Haven, CC0) | modelling our own |

- **One way stays.** No new `-no…` switch, fallback or "old look". When you replace something, delete the old version in the same change.
- **If Unity has no answer,** write "not documented" in the pull request, with the page you read, and ask the owner before you build your own.
- **What is left of the old ways** is counted per file in `scripts/rules.json`. The numbers may only go down. After removing some, commit, run `python3 scripts/check-rules.py --lower` and commit the file.
- **Hand-made buildings** are never replaced, covered or hidden.
- **No camera shake,** and crash damage stays mild.
- **Raw files from Fab or the Unity Asset Store never go into Git.** This repository is public.

### Driving changes

- Keep one shared controller. Register each body in `*WheelDrive.cs` and include it in `FleetRaceCheck`. Differentiate cars with parts, mass, gearing, tyres, suspension and profile settings. Avoid model-specific control loops.
- Read Unity 6000.7 [WheelCollider](https://docs.unity3d.com/6000.7/Documentation/ScriptReference/WheelCollider.html), [wheel friction](https://docs.unity3d.com/6000.7/Documentation/Manual/wheel-colliders-friction.html) and [Rigidbody velocity](https://docs.unity3d.com/6000.7/Documentation/ScriptReference/Rigidbody-linearVelocity.html). Set steer angle and motor/brake torque in the existing fixed step. Let Unity calculate tyre forces, suspension and contacts. Use each wheel's ground hit and set both slip curves from absolute values in `NativeTyreSurface.Apply`. Preserve wetness, mixed surfaces, damaged wheels and rally soil. Never stack a second traction solver, zero native friction or steer by writing velocity or pose.
- Keep cornering in the steering rack, brake bias and tyre curves. Never add yaw torque, steering-dependent rear grip loss, slide corrections, automatic speed or power cuts in a slide, or a second wheel controller. Brake burnouts through wheel inputs and hold the grid with temporary constraints. Never write a target speed or heading. The automated driver belongs in Editor checks only. Explain any new force with the specific Unity limitation and get owner agreement first.
- For handling changes, compare before and after with the same cars, builds, inputs and traffic. Include high-speed turn-in, lift-off, handbrake recovery, braking and split-grip checks. Report yaw, slip and corrections for Arcade and Simulation. Run `AmherstEditor.FleetRaceCheckRunner.Run` in a batch Editor with the restored town. Keep the same attempt count on both Night lantern run and Pleasant Street sprint. Report finishes, DNFs, impacts, median and best completed averages. Use `-fleetRoutes 0` for the isolated 440 m and 670 m asphalt runs and the Club Hatch turn check. These controls never count as race finishes. Treat 60 mph as a reference. Drive powered corners on gravel and asphalt with release and countersteer. Report driver control and recovery separately from speed. Preserve meaningful differences between vehicles.
- Keep the signed pedal decision in `DrivePedals.Sample`. A rollback under held throttle must not become a brake request. Preserve explicit service braking, deliberate reversals, engine braking on lift, rally left-foot braking and handbrake behavior. Take braking slip from the same WheelHit used for the surface.
- Follow [the driving audit and replay instructions](DRIVING.md). The required `unity-rules` job compiles the C# pedal tests and checks source-matched Play Mode evidence. For measured driving changes stage the tested sources, run `python3 scripts/driving-evidence.py --record "$UNITY_EDITOR" "$DRIVE_LOG_DIR"` with a fresh log directory, then stage `scripts/driving-evidence.txt`. Keep raw logs outside Git. Never hand-edit results, raise a driving allowance or weaken a fixture to pass.
- Run `python3 scripts/check-rules.py "$(git write-tree)"` on staged changes and `python3 scripts/test-driving-rules.py "$(git write-tree)"` for lint changes. The checks flag suspect source patterns. Review changes inside existing force calls and slider values by hand and verify handling in Play Mode.

## File lanes

Read top to bottom: **the first entry that matches a file owns it.** In a pattern `*` also matches `/`. A `.meta` file always goes with its asset.

1. **Shared, claim first.** Settings, scene and the central wiring.
   `AGENTS.md`, `CLAUDE.md`, `TASKS.md`, `.git*`, `.claude/*`, `scripts/*`, `tools/*`, `*.md`, `ProjectSettings/*`, `Packages/*`, `Assets/Amherst.unity*`, `Assets/Town/Settings/*`, `Assets/Amherst/Homecoming.cs*`, `Assets/Amherst/Neighborhood.cs*`, `Assets/Amherst/Hooks.cs*`, `Assets/Amherst/NeighborhoodHooks.cs*`, `Assets/Amherst/Valley.cs*`, `Assets/Amherst/WorldData.cs*`, `Assets/Amherst/Screens.cs*`, `Assets/Amherst/Input/*`, `Assets/Amherst/UI/*`
2. **Codex.** Checks, probes, scripted test runs, editor and build scripts.
   `Assets/Amherst/*Check.cs*`, `Assets/Amherst/*Probe.cs*`, `Assets/Amherst/*[a-z]Walk.cs*`, `Assets/Amherst/*[a-z]Drive.cs*`, `Assets/Amherst/ShotTour*`, `Assets/Amherst/FrameHistory*`, `Assets/Amherst/DisplayPacing*`, `Assets/Editor*`
3. **Claude-Code.** Streaming, vehicles, crashes, player movement, collision and cameras.
   `Assets/Amherst/Streaming*`, `Assets/Amherst/BlockUpload*`, `Assets/Amherst/MeshStaging*`, `Assets/Amherst/Car*`, `Assets/Amherst/Cabin*`, `Assets/Amherst/Drive*`, `Assets/Amherst/Crash8*`, `Assets/Amherst/Handling*`, `Assets/Amherst/BodySway*`, `Assets/Amherst/MotorPool*`, `Assets/Amherst/Roadster*`, `Assets/Amherst/Walk*`, `Assets/Amherst/Move10*`, `Assets/Amherst/Rag10*`, `Assets/Amherst/SolidWorld*`, `Assets/Amherst/Bounce*`, `Assets/Amherst/LookAround*`, `Assets/Amherst/GuidedPath*`, `Assets/Move10*`, `Assets/Resources/Move10*`, `Assets/StreamingAssets/Car10*`, `Assets/Amherst/Camera*`, `Assets/Amherst/Fleet*`
4. **Grok-Build.** People, traffic, sound, weather, light, menus and activities.
   `Assets/Amherst/Folk*`, `Assets/Amherst/Townsfolk*`, `Assets/Amherst/Travelers*`, `Assets/Amherst/Traffic*`, `Assets/Amherst/StreetLife*`, `Assets/Amherst/StreetFinder*`, `Assets/Amherst/Audio*`, `Assets/Amherst/*Voice*`, `Assets/Amherst/Soundscape*`, `Assets/Amherst/MixBus*`, `Assets/Amherst/*Weather*`, `Assets/Amherst/Rain9*`, `Assets/Amherst/DayCycle*`, `Assets/Amherst/*Light*`, `Assets/Amherst/Night*`, `Assets/Amherst/Menus*`, `Assets/Amherst/Dashboard*`, `Assets/Amherst/Journeys*`, `Assets/Amherst/Skip*`, `Assets/Amherst/PondSkips*`, `Assets/Folk9*`, `Assets/Afterhours*`, `Assets/Resources/Folk9*`, `Assets/Resources/Afterhours*`, `Assets/Resources/Night*`
5. **Antigravity.** The town itself: places, houses, roads, plants, shaders, materials.
   Everything else (`*`)

- Edit only files in your lane. For anything else, ask the owner to do it or claim the file first (below).
- Shared files have no owner, apart from your own section of `TASKS.md`. Claim them every time, change them in a commit of their own, and release them quickly.
- New files go in the lane their path matches.

**Watch out for**

- `Homecoming` and `Neighborhood` are partial classes spread over nearly 200 files. Their private members share one namespace, so prefix new ones with your feature name. A duplicate name stops the whole project compiling.
- Connect new systems through the existing calls in `Hooks.cs` and `NeighborhoodHooks.cs`, and put the code in your own file. Read `town/tools/CONTRACT.md` in workspace first.
- Commit an asset and its `.meta` together, and never regenerate a `.meta`: its GUID is what scenes and prefabs point to.
- **Run `scripts/restore-assets` before you open Unity in a worktree for the first time.** Some art and map files are not in Git, and Unity deletes the `.meta` file of every asset it cannot find. A hook blocks commits that would delete them.
- Opening Unity also rewrites a few files by itself, such as `UniversalRenderPipelineGlobalSettings.asset` and some of `ProjectSettings/`, and adds `.meta` files that are missing from Git. Stage only files you meant to change, and never use `git add -A` here.
- Open the project only in Unity 6000.7.0f1. Another version rewrites settings and assets.
- Each worktree needs its own Unity window and its own `Library/` folder of several GB. Do not drive an Editor that has another agent's worktree open.

## Claims and binary files

`TASKS.md` has one section per agent. **Edit only your own section**, so the branches never conflict there.

To claim: add the files to your **Locked Files**, commit, push, then run `scripts/locks` to see everyone's current claims. `TASKS.md` in your own worktree is out of date for the other agents; `locks` reads each agent's branch. If two agents claimed the same file, the one listed first in `TASKS.md` keeps it and the other removes its claim.

**Binary, scene and prefab files are strictly one agent at a time.** They cannot be merged, so one side's work would be lost. This covers `.unity`, `.prefab`, `.asset`, `.mat`, `.fbx`, `.png`, `.ttf`, `.bin`, `.bytes` and `.graphicsstate` files, each with its `.meta`. Before touching one, even in your own lane:

1. Run `scripts/locks` and check that nobody has it.
2. Claim the exact path in `TASKS.md` and push the claim **before** you edit.
3. Edit, commit, push. Keep the claim until the change is on the default branch, then remove it.

## Fast push

Work in small steps that each leave the project working. For every step:

```sh
git pull --rebase origin agent/<you>    # skip before your first push
# make one small change, then run the check below
git add <the files you changed>
git commit
git push -u origin HEAD
```

- Push after every commit. Work that is not pushed is invisible to everyone else.
- Push only to your own `agent/*` branch. Never push to another agent's branch or straight to the default branch.
- Never merge into your branch. `scripts/fast-merge` rebases it for you, and the `git pull --rebase` above picks that up.
- If a check fails, fix it or say so in the commit body. Never report a check you did not run.
- Never merge a pull request while a check on it is failing or still running, and never push straight to the default branch by hand. `--land` refuses a branch that fails `scripts/check-meta.py`, but GitHub does not block a merge for you. Fix the cause and push first.

**Fastest checks**

Unity compiles all the scripts whenever the project loads, so a headless load is the compile check:

```sh
scripts/restore-assets.sh     # first time in this worktree only
unity run . --editor-version 6000.7.0f1
```

It fails if any script does not compile. The first run in a new worktree imports the whole project, which takes a few minutes and about 3 GB. Unity needs its Mac Build Support (Mono) module on every computer, including Windows, because `BuildAmherst.cs` uses it. If an Editor already has this worktree open, use `unity recompile .` instead. For a change that is not C#, run `git diff --check`.

## Commit format

Every commit, with no exceptions:

```
[<Agent>/<Model>] <imperative summary>

<optional details>

Agent: <Claude-Code|Codex|Grok-Build|Antigravity>
Model: <exact-model-name>
```

`Model` is the model that wrote the change, not the one that ran `git commit`. When Opus commits a subagent's work, the commit names the subagent's model. Other trailers, such as `Co-Authored-By:`, can follow.

`.githooks/commit-msg` blocks anything else and prints this format. Turn it on once per clone, and all of that clone's worktrees use it:

```sh
git config core.hooksPath .githooks
```

`bootstrap-worktrees` does this for you. Agents never use `--no-verify`. Git does not copy this setting when someone clones, so people who have not turned the hook on commit as usual.

## Scripts

Each has a `.sh` and a `.ps1` version with the same options. In PowerShell, if scripts are blocked, use `powershell -ExecutionPolicy Bypass -File scripts\<name>.ps1`.

| Script | What it does |
| --- | --- |
| `scripts/bootstrap-worktrees` | Creates `../game-claude`, `-codex`, `-grok` and `-antigravity`, and turns on the hook. Safe to re-run. |
| `scripts/restore-assets` | Copies the art and map files that are not in Git from `../workspace/Unity`, and brings back any `.meta` files Unity deleted. |
| `scripts/check-meta.py` | Fails if an asset or folder is in Git without its `.meta` file, and lists them. One Python file for every system. Runs on every pull request. The commit hook warns earlier, and the push hook blocks. |
| `scripts/check-rules.py` | Fails if a change adds more of the old ways listed under "Unity first". Runs on every pull request. |
| `scripts/locks` | Shows what each agent has claimed. |
| `scripts/fast-merge` | Rebases every `agent/*` branch onto the default branch, pushes them and lists conflicts, including between two agents. `--dry-run` pushes nothing. |

Claude-Code runs `fast-merge` and lands finished work through a pull request, merged without squashing so the attribution survives. `fast-merge --land` pushes straight to the default branch; use it only when the owner asks, because other people work there too.

After each push, `tools/grok-reporter` posts a progress report. See its README.
