# Build #155 — turrets show their own source-game mesh + texture

Jesse 2026-12-05 22:16 EST: "get rid of the coded turret meshes — when a
turret is equipped, show that turret's own mesh and texture from its source
game." Code + verify only (this agent). Landing agent follows: copy the
files below into staging, set versionCode 155 on the STAGING
ProjectSettings.asset, run the verifier, land + push per the usual route.

## What changed (live tree)

Code (3 files):
- `Assets/_Groundfire/Scripts/Vehicles/TurretModelCatalogue.cs` (NEW) —
  item-id → model table: Resources paths, pivot height, muzzle local pos.
- `Assets/_Groundfire/Scripts/Vehicles/VehicleTurretSystem.cs` —
  BuildTurret now tries the mesh first (`TryBuildMeshTurret`), falling
  back to the coded cylinders (`BuildCodedTurret`, verbatim) only when
  the catalogue has no model or a mesh fails to load. AcquireTarget /
  Fire / TurretRangeFor / UpdateTurret / RebuildTurrets are byte-identical
  to staging (verifier V8) — no gameplay change: same ranges, rates,
  damage, equip rules, yaw-only tracking, tracer + flash.
- `Assets/_Groundfire/Scripts/UI/CreditsUI.cs` — GoF2 credit entry gains
  "turrets" (standing credits rule; same Fishlabs source).

Assets (new folder `Assets/_Groundfire/Resources/Turrets/`, 20 OBJs +
6 PNGs + 27 .metas with fresh unique GUIDs; templates copied from the
Anaan ship .metas):
- 10 models × Base.obj + Gun.obj, already in metres (scale 0.004275 —
  the median of the 59 converted GoF2 ship factors, so each turret keeps
  its exact GoF2 size relative to the ships). Base: X/Z centred, bottom
  Y=0. Gun: pivot (yaw axis) at origin, barrel +Z.
- 6 diffuse PNGs (256×256, PVRTC4 decoded — see below). The 4 models
  with no texture get a flat gunmetal material on the real mesh (NOT
  the coded mesh).

## Turret → mesh mapping (all 10 catalogue turrets mapped, none fallback)

| Item | Model | Mesh + texture | Evidence |
|---|---|---|---|
| Hammerhead D1 (gof2_047) | Turret001 | mesh + tex | Single barrel; D2A2 is the twin-gun one (wiki), so 001 is the D1 by elimination |
| Hammerhead D2A2 (gof2_048) | Turret002 | mesh + tex | TWIN barrels in the render; wiki: D2A2 is "an expanded version of the Hammerhead D1 with twin guns" |
| L'ksaar (gof2_049) | Turret003 | mesh + tex | The only Vossk turret; 003's texture is Vossk green with green glow |
| Berger AGT 20mm (gof2_180) | VAutoturret001 | mesh + tex | Valkyrie DLC's 3 auto-turret models ↔ the 3 auto turrets (fid 16 = 1) in price order; 001's rotary gatling fits Berger's 100 ms reload (fastest of all turrets) |
| Skuld AT XR (gof2_181) | VAutoturret002 | mesh + tex | Twin cannons; highest auto damage (9) |
| HH-AT Archimedes (gof2_182) | VAutoturret003 | mesh + tex | Single long barrel; top auto (blueprint, $500,144) |
| PE Proton (gof2_198) | PlasmaCollector001 | mesh only | Price order; items_42 fid 49/50/51 scale with tier |
| PE Ambipolar-5 (gof2_199) | PlasmaCollector002 | mesh only | Price order |
| PE Fusion H2 (gof2_200) | PlasmaCollector003 | mesh only | Price order |
| Matador TS (gof2_224) | SnTurret004 | mesh only | Only Supernova gun-turret model; quad barrels in the render |

Residual uncertainty (stated plainly): the auto-turret and collector
orderings rest on price/tier order + the 3-models↔3-items count match,
not on a per-item mesh field — no such field exists in items_42 (all
weapon fids are stats/flags only; fid 60/61 appear on primaries too).
If Jesse's in-game check shows Berger/Skuld/Archimedes (or the
collectors) wearing each other's models, the fix is a one-line swap in
TurretModelCatalogue.cs.

## Texture gap (fallback list — mesh real, texture missing)

- SnTurret004 (Matador TS) and PlasmaCollector001/002/003 (all three PE
  collectors): NO diffuse .aei exists for them anywhere in the GoF2
  v1.1.4 IPA. The game binary references the paths
  (`.../supernova/3d/textures/low/pvrtc/turrets/sn_turret_004_diffuse.aei`
  etc.) but the files are not in the IPA (Supernova DLC content, not
  shipped in this build). They render their real mesh with a flat
  gunmetal URP Lit material. If Jesse sources the textures later, set
  TexturePath in the catalogue and the mesh picks them up — no code
  change needed.
- No turret falls back to the coded mesh. The coded mesh is only reached
  if a future turret item has no catalogue entry, or a mesh file fails
  to load.

## Source + conversion (all in `~/workspace/gof2_ground/build155/`)

- Source: GoF2 v1.1.4 iOS IPA
  `~/workspace/goals/gof2-ios-save-conversion/files/gof2_save_ios/gof2_v114_ipa/31109-Galaxy-on-Fire-2-v1-1-4.ipa`
  (meshes + textures extracted to `turret_source/`; the game binary
  itself was also extracted to `ipa_bin/` for the strings check).
- Meshes: main `turret_001/002/003` (+ `_gun`), supernova
  `sn_turret_004` (+ `_gun`) and `sn_plasma_collector_001/002/003`
  (+ `_gun_anim`), Valkyrie `v_autoturret_001/002/003`
  (+ `_gun` / `_gun_anim`). Converted with `convert_turrets.js`
  (reuses the proven `parseAEMRaw`); per-model `_manifest.json`
  records bounds, scale, pivot height, muzzle, texture status.
- Textures: the 6 diffuse `.aei` files are PVRTC4 (format id 18),
  which the workspace converter did not handle — wrote
  `decode_pvrtc4.py`, a faithful port of the PowerVR SDK
  `PVRTDecompress.cpp` 4bpp path (twiddled blocks, 5554 colours,
  swizzled modulation addressing), verified by eye: all 6 decode to
  coherent turret atlases (grey Terran, green Vossk, dark Valkyrie).
  The 6 `normal_specular.aei` files were NOT decoded (not needed —
  ships ship diffuse-only too).
- V5 flip (important): `parseAEMRaw` flips V5 files 180° about Y at
  read — proven correct for SHIPS. The Supernova turret files are
  written barrel +Z like the V4 guns, so the flip would turn their
  barrels BACKWARDS. `convert_turrets.js` undoes the flip for V5
  turret meshes (negate X/Z of positions + normals); recorded as
  `v5FlipUndone` in the supernova manifests. Previews confirm all
  barrels point +Z after the undo.
- The `_add` / `_gun_add` / `_gun_emissive` variants (additive glow
  passes) were NOT staged — base visual only. A later polish pass can
  add them as additive sub-meshes if Jesse wants the glow.
- Renders: `preview/*_front34.png` for all 10 models (render2.py;
  textured where a texture exists, flat otherwise). All assemblies
  read correctly: gun sits on the base, barrel forward, yaw pivot at
  the base top. PlasmaCollector002's gun is a sphere on a flat disc —
  a ball-joint look; its lower half sinks below the mount into the
  roof, exactly like a socket (same idea as the coded base sunk 0.03).

## How it works in-game

- `BuildTurret` → `TryBuildMeshTurret`: loads base + gun meshes from
  Resources, base child of the head at (0, −0.02, 0) (sunk like the
  coded base), gun on a `TurretGunPivot` child of the head at
  (0, PivotHeightM, 0). The head still yaws to track (unchanged
  `UpdateTurret`), so the gun tracks exactly like the coded barrel.
- Muzzle tip is a child of the gun pivot at `MuzzleLocal` (barrel tip
  from the manifest), so the tracer + flash originate at the real
  muzzle. No colliders are added to the mesh parts (visual only).
- Material: URP Lit, texture as `_BaseMap` when present, else the same
  gunmetal as the coded turret (0.08 grey, metallic 0.9, smoothness
  0.5). A texture that fails to load falls back to gunmetal, never pink.
- Same mounts: `TurretMounts` from the hardpoints, unchanged (#58 rule
  intact — imported mods keep their own hardpoints; the turret mounts
  on the vehicle's turret hardpoint).

## Verify

- `python3 verify_build155.py` — 13/13 PASS (V1–V12 + V9 credit line).
- Roslyn: 0 errors (`compile_check.sh`).
- `hud_layout_check.py`: PASS.
- Verifier scope note: live-vs-staging .cs diffs in HUD.cs,
  MobileControls.cs, VehicleController.cs and MoonNpcSpawner.cs are
  parallel #154 work / the known-stale MoonNpcSpawner.cs, not #155
  (V9 proves #155's change set method-by-method).

## Landing notes (for the landing agent)

- Copy into staging: the 3 changed .cs files + the whole new
  `Assets/_Groundfire/Resources/Turrets/` folder (47 files incl.
  .metas). Do NOT copy `~/workspace/gof2_ground/build155/` itself.
- Set versionCode 155 on the STAGING ProjectSettings.asset only (live
  still reads 88 — untouched by this build).
- Run `verify_build155.py` after staging (it reads the live tree;
  point it at staging or re-run pre-land as usual), Roslyn 0, layout
  PASS, then land + push per the usual route (git add first,
  write-tree --missing-ok + commit-tree -p <tip> + update-ref).
- Do NOT stage live MoonNpcSpawner.cs (stale comment drift, as always).

## Phone test (for Jesse)

Equip a GoF2 turret in the garage and look at it on the ship in the
hangar, then in flight:
- Hammerhead D1 → single big cannon, grey with orange glowing rings.
- Hammerhead D2A2 → twin barrels on a low dome.
- L'ksaar → green Vossk turret with green glow.
- Berger / Skuld / Archimedes → the three Valkyrie auto-turrets
  (rotary gatling / twin cannons / single long barrel).
- Matador TS → quad barrels, flat gunmetal (no texture in the IPA).
- PE collectors → dish / sphere / cylinder collector, flat gunmetal.
- The turret should still yaw to track hostiles and fire tracers from
  the barrel tip, exactly as before — only the shape changed.
- If Berger/Skuld/Archimedes (or the collectors) look swapped, say so —
  it's a one-line fix in the catalogue.
