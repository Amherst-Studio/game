# Shader work, issues 108 to 120: rules for every session

The task is the issue in `Amherst-Studio/workspace`. Read it first, then `URP.md`, `LIGHTING.md` and `BOUNCE.md` here. These rules replace the lanes in `AGENTS.md` for this work.

**Order:** all parts are written first. The whole game is tested once, at the end, on the Mac.

1. **Unity's own way first:** a built-in URP feature, then Shader Graph, then a small custom function with the reason in a comment. Look the feature up in Unity's 6000.7 / URP 17.7 documentation or in the package source. Never invent an API name.
2. **One switch per issue**, in `Assets/Amherst/New18.cs`: `if(New18.On(New18.Grass))`. Do not edit that file, `Gfx15Bench.cs` or `Gfx15Key`. Keep the old way behind the switch. It is deleted after the owner accepts the new look.
3. **Edit only the files your brief names.** In a file that two sessions share, change only the named functions. Leave the formatting of other lines alone. Put new code in a new file with your part's name, such as `Grass18.cs`.
4. `Homecoming` and `Neighborhood` are partial classes over many files. End new member names with `18` and a word of your part.
5. **You have no Unity editor.** Say plainly in the pull request what is not compiled, seen or measured. Read the package source for signatures. Check Shader Graph and `.asset` files as text: every id that is referenced exists, and JSON parses.
6. **`.meta` files:** every new file and folder gets one, with a new random GUID. Never change an existing GUID. Run `python3 scripts/check-meta.py`.
7. **Bounced light (`BOUNCE.md`):** moving, thin or far things only receive it (`LitMesh.Receives`, `.Unbounced()`). A mesh made while playing needs `GraphicsBuffer.Target.Raw`. A material that gives light back needs a `Meta` pass.
8. **No freezes:** nothing big is created, compiled or uploaded in one frame while driving. Spread it out and reuse it.
9. **No hand-made building** may be replaced, covered, moved or change shape.
10. **The repository is public.** No personal names, house numbers, addresses, keys or local paths. No Unity sample or Asset Store files unless the licence allows a public copy; note the licence. CC0 is fine. Nothing copied from Unity's guide.
11. **Hand over:** branch `agent/claude-<part>`, one pull request per issue to `main`, not merged. Commit format as in `AGENTS.md`. The pull request lists what changed, how to switch it off, what to look at (place, hour, weather) and what is unproven. Do not touch `Resources/Warmup`: the lists are recorded once at the end.
