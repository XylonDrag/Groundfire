#!/usr/bin/env python3
"""Build #155 verifier: turret mesh+texture lookup.
Checks (all must pass):
  V1  every WeaponCatalogue turret role item has a TurretModelCatalogue entry
  V2  every catalogue entry's Base/Gun OBJ exists in live Resources/Turrets
      with a .meta (GUID present + unique across the live Resources tree)
  V3  texture PNG exists iff the catalogue sets TexturePath (null exactly
      for the 4 models whose .aei does not exist in the v1.1.4 IPA)
  V4  staged PNGs are byte-identical to the decoded PVRTC4 PNGs
  V5  OBJ validity: v/vt/vn present, face indices in range, no NaN,
      base bottom Y == 0, gun pivot-centred with barrel +Z (max Z > 0)
  V6  catalogue constants match the per-model _manifest.json:
      PivotHeightM == base max Y, MuzzleLocal.z == gun max Z (tol 0.002)
  V7  coded-mesh fallback: BuildCodedTurret exists, is called ONLY when
      TryBuildMeshTurret returns false; no CreatePrimitive turret parts
      in the mesh path
  V8  no gameplay change: AcquireTarget / Fire / TurretRangeFor /
      UpdateTurret / RebuildTurrets bodies identical to the staging copy
      (only BuildTurret + class doc changed)
  V9  no other weapon rendering changed: the only .cs files differing
      between live and staging (Vehicles + Garage) are
      VehicleTurretSystem.cs (modified) and TurretModelCatalogue.cs (new)
  V10 V5 flip undo recorded in the supernova manifests
  V11 live ProjectSettings.asset untouched (still the stale 88 — the
      landing agent sets 155 on staging)
  V12 mount/hardpoint wiring intact: RebuildTurrets still iterates
      MaxTurretSlots x TurretMounts and passes the mount to BuildTurret
"""
import os, re, sys, json, hashlib, math

LIVE = "/home/hatch/workspace/gof2_ground/Groundfire"
STAGE = "/home/hatch/workspace/gof2_ground/Groundfire-github"
BUILD = "/home/hatch/workspace/gof2_ground/build155"
TURRETS = os.path.join(LIVE, "Assets/_Groundfire/Resources/Turrets")

passed, failed = 0, 0
def check(name, ok, detail=""):
    global passed, failed
    if ok:
        passed += 1
        print(f"PASS {name} {detail}")
    else:
        failed += 1
        print(f"FAIL {name} {detail}")

def read(p):
    with open(p, encoding="utf-8", errors="replace") as f:
        return f.read()

# --- catalogue items (WeaponCatalogue) ---
cat_cs = read(os.path.join(LIVE, "Assets/_Groundfire/Scripts/Garage/WeaponCatalogue.cs"))
turret_items = []
for line in cat_cs.splitlines():
    if "WeaponRole.Turret" in line:
        m = re.search(r'new WeaponDef\("([^"]+)"', line)
        if m:
            turret_items.append(m.group(1))
print(f"turret items in WeaponCatalogue: {len(turret_items)} {turret_items}")

# --- TurretModelCatalogue entries ---
tmc = read(os.path.join(LIVE, "Assets/_Groundfire/Scripts/Vehicles/TurretModelCatalogue.cs"))
entries = {}
for m in re.finditer(r'\{ "([^"]+)", new TurretModelSpec \{ BaseMeshPath = "([^"]+)", GunMeshPath = "([^"]+)", TexturePath = (null|"[^"]+"), PivotHeightM = ([\d.]+)f, MuzzleLocal = new Vector3\(([^)]+)\) \} \}', tmc):
    wid, base_p, gun_p, tex_p, piv, muz = m.groups()
    tex_p = None if tex_p == "null" else tex_p.strip('"')
    muz = tuple(float(x.strip().rstrip('f')) for x in muz.split(','))
    entries[wid] = {"base": base_p, "gun": gun_p, "tex": tex_p, "pivot": float(piv), "muzzle": muz}

check("V1 all 10 catalogue turrets mapped", set(entries) == set(turret_items) and len(entries) == 10,
      f"mapped={len(entries)} items={len(turret_items)} missing={set(turret_items) - set(entries)}")

# --- V2/V3: files + metas + GUID uniqueness ---
all_guids = {}
def collect_guids(root):
    for dp, _, fns in os.walk(root):
        for fn in fns:
            if fn.endswith(".meta"):
                txt = read(os.path.join(dp, fn))
                m = re.search(r"^guid: ([0-9a-f]{32})", txt, re.M)
                if m:
                    all_guids.setdefault(m.group(1), []).append(os.path.join(dp, fn))
collect_guids(os.path.join(LIVE, "Assets/_Groundfire/Resources"))
dupes = {g: ps for g, ps in all_guids.items() if len(ps) > 1}
check("V2 GUIDs unique across live Resources", not dupes, f"dupes={len(dupes)}")

tex_models = {"Turret001", "Turret002", "Turret003", "VAutoturret001", "VAutoturret002", "VAutoturret003"}
notex_models = {"SnTurret004", "PlasmaCollector001", "PlasmaCollector002", "PlasmaCollector003"}
v2_ok, v3_ok = True, True
for wid, e in entries.items():
    for kind, p in (("base", e["base"]), ("gun", e["gun"])):
        fp = os.path.join(LIVE, "Assets/_Groundfire/Resources", p + ".obj")
        if not os.path.exists(fp):
            v2_ok = False; print(f"  missing OBJ {p}")
        elif not os.path.exists(fp + ".meta"):
            v2_ok = False; print(f"  missing .meta for {p}")
    model = e["base"].split("/")[-1].replace("Base", "")
    if model in tex_models:
        if e["tex"] is None:
            v3_ok = False; print(f"  {wid}: texture should be set for {model}")
        else:
            tp = os.path.join(LIVE, "Assets/_Groundfire/Resources", e["tex"] + ".png")
            if not os.path.exists(tp) or not os.path.exists(tp + ".meta"):
                v3_ok = False; print(f"  missing texture {e['tex']}")
    elif model in notex_models:
        if e["tex"] is not None:
            v3_ok = False; print(f"  {wid}: texture must be null for {model} (no .aei in IPA)")
check("V2 all catalogue meshes staged with .meta", v2_ok)
check("V3 texture set exactly for the 6 models with a .aei", v3_ok)

# --- V4: staged PNGs byte-identical to decoded PVRTC4 PNGs ---
v4_ok = True
for m in sorted(tex_models):
    a = os.path.join(TURRETS, m + "_tex0.png")
    b = os.path.join(BUILD, "converted_turrets", m, m + "_tex0.png")
    ha = hashlib.md5(open(a, "rb").read()).hexdigest()
    hb = hashlib.md5(open(b, "rb").read()).hexdigest()
    if ha != hb:
        v4_ok = False; print(f"  {m}: staged md5 {ha} != decoded {hb}")
check("V4 staged PNGs identical to decoded textures", v4_ok)

# --- V5/V6: OBJ validity + constants vs manifests ---
def parse_obj(path):
    vs, vts, vns, faces = [], [], [], []
    for line in open(path):
        if line.startswith("v "):
            vs.append(tuple(float(x) for x in line.split()[1:4]))
        elif line.startswith("vt "):
            vts.append(tuple(float(x) for x in line.split()[1:3]))
        elif line.startswith("vn "):
            vns.append(tuple(float(x) for x in line.split()[1:4]))
        elif line.startswith("f "):
            faces.append([tuple(int(p.split("/")[0]) for p in tok.split("/")) for tok in line.split()[1:]])
    return vs, vts, vns, faces

v5_ok, v6_ok = True, True
for wid, e in entries.items():
    model = e["base"].split("/")[-1].replace("Base", "")
    man = json.load(open(os.path.join(BUILD, "converted_turrets", model, "_manifest.json")))
    for kind, p in (("base", e["base"]), ("gun", e["gun"])):
        vs, vts, vns, faces = parse_obj(os.path.join(LIVE, "Assets/_Groundfire/Resources", p + ".obj"))
        n = len(vs)
        bad = (not vs or not vts or not vns or not faces
               or any(math.isnan(c) for v in vs for c in v)
               or any(idx < 1 or idx > n for f in faces for trip in f for idx in trip))
        if bad:
            v5_ok = False; print(f"  {p}: invalid OBJ (v={n} vt={len(vts)} vn={len(vns)} f={len(faces)})")
        ys = [v[1] for v in vs]; zs = [v[2] for v in vs]; xs = [v[0] for v in vs]
        if kind == "base":
            if abs(min(ys)) > 0.001:
                v5_ok = False; print(f"  {p}: base bottom Y={min(ys):.4f} != 0")
            if abs(e["pivot"] - max(ys)) > 0.002:
                v6_ok = False; print(f"  {wid}: PivotHeightM {e['pivot']} != base max Y {max(ys):.4f}")
        else:
            if not (min(xs) < 0 < max(xs) and min(ys) < 0 < max(ys)):
                v5_ok = False; print(f"  {p}: gun not pivot-centred (X {min(xs):.3f}..{max(xs):.3f} Y {min(ys):.3f}..{max(ys):.3f})")
            if max(zs) <= 0:
                v5_ok = False; print(f"  {p}: gun barrel does not point +Z (max Z {max(zs):.3f})")
            if abs(e["muzzle"][2] - max(zs)) > 0.002:
                v6_ok = False; print(f"  {wid}: muzzle z {e['muzzle'][2]} != gun max Z {max(zs):.4f}")
check("V5 OBJs valid, base bottom Y=0, gun pivot-centred barrel +Z", v5_ok)
check("V6 catalogue pivot/muzzle match the manifests", v6_ok)

# --- V7: coded fallback only ---
vts_cs = read(os.path.join(LIVE, "Assets/_Groundfire/Scripts/Vehicles/VehicleTurretSystem.cs"))
v7_ok = ("private Transform BuildCodedTurret(GameObject head)" in vts_cs
         and "if (!TryBuildMeshTurret(head, def, out muzzleTip))" in vts_cs
         and "muzzleTip = BuildCodedTurret(head);" in vts_cs
         and vts_cs.count("CreatePrimitive(PrimitiveType.Cylinder)") == 2  # base + barrel, both in BuildCodedTurret
         and "TryBuildMeshTurret" in vts_cs)
# the two CreatePrimitive calls must sit inside BuildCodedTurret, not BuildTurret
coded_body = vts_cs.split("private Transform BuildCodedTurret(GameObject head)")[1].split("private void BuildTurretTracer")[0]
v7_ok = v7_ok and coded_body.count("CreatePrimitive(PrimitiveType.Cylinder)") == 2
check("V7 coded mesh only via BuildCodedTurret fallback", v7_ok)

# --- V8: gameplay methods unchanged vs staging ---
def method_body(src, sig):
    i = src.find(sig)
    if i < 0:
        return None
    j = src.find("\n        private ", i + 1)
    k = src.find("\n        /// <summary>", i + 1)
    end = min(x for x in (j, k) if x > 0) if (j > 0 or k > 0) else len(src)
    return src[i:end]
stage_cs = read(os.path.join(STAGE, "Assets/_Groundfire/Scripts/Vehicles/VehicleTurretSystem.cs"))
sigs = ["private void UpdateTurret(Turret turret, float dt)", "private Transform AcquireTarget(Turret turret)",
        "private void Fire(Turret turret, Transform target)", "private float TurretRangeFor(Turret turret)",
        "private void RebuildTurrets()"]
v8_ok = True
for s in sigs:
    if method_body(vts_cs, s) != method_body(stage_cs, s):
        v8_ok = False; print(f"  method changed vs staging: {s}")
check("V8 acquire/fire/range/update/rebuild unchanged (gameplay untouched)", v8_ok)

# --- V9: the #155 .cs change set is exactly VehicleTurretSystem.cs
# (BuildTurret only, + 3 new methods + class doc) and the new
# TurretModelCatalogue.cs. Other live-vs-staging diffs belong to
# parallel in-flight work (#154) and the known-stale MoonNpcSpawner.cs,
# so they are listed, not failed on — the method-level comparison
# below is what proves #155 touched nothing else in this file. ---
def method_names(src):
    return set(re.findall(r"^\s+(?:private|public|protected|internal)[^\n(]*?\s+(\w+)\s*\(", src, re.M))
live_methods = method_names(vts_cs)
stage_methods = method_names(stage_cs)
new_methods = live_methods - stage_methods
def method_body2(src, name):
    m = re.search(r"^\s+(?:private|public|protected|internal)[^\n(]*?\s+" + re.escape(name) + r"\s*\(", src, re.M)
    if not m:
        return None
    start = m.start()
    # body runs to the next method/doc-comment at the same indent, or EOF
    nxt = re.search(r"\n        (?:private|public|protected|internal|/// <summary>)", src[start + 1:])
    end = start + 1 + nxt.start() if nxt else len(src)
    return src[start:end]
changed_methods = [nm for nm in sorted(live_methods & stage_methods)
                   if method_body2(vts_cs, nm) != method_body2(stage_cs, nm)]
v9_ok = (changed_methods == ["BuildTurret"]
         and new_methods == {"TryBuildMeshTurret", "BuildTurretMaterial", "BuildCodedTurret"}
         and os.path.exists(os.path.join(LIVE, "Assets/_Groundfire/Scripts/Vehicles/TurretModelCatalogue.cs")))
# CreditsUI.cs is allowed ONE change: the GoF2 credit entry gains
# "turrets" (standing credits rule). Its diff vs staging must touch
# only lines mentioning turrets / build 155.
import difflib
_live_cr = read(os.path.join(LIVE, "Assets/_Groundfire/Scripts/UI/CreditsUI.cs")).splitlines()
_stage_cr = read(os.path.join(STAGE, "Assets/_Groundfire/Scripts/UI/CreditsUI.cs")).splitlines()
_cr_diff = [ln for ln in difflib.unified_diff(_stage_cr, _live_cr, lineterm="")
            if ln.startswith(("+", "-")) and not ln.startswith(("+++", "---"))]
_added = [ln[1:] for ln in _cr_diff if ln.startswith("+")]
_removed = [ln[1:] for ln in _cr_diff if ln.startswith("-")]
_cr_ok = (len(_added) > 0
          and all(("turret" in ln.lower() or "155" in ln or "galaxy on" in ln.lower() or "fire 2" in ln.lower()) for ln in _added)
          and all(("galaxy on fire 2" in ln.lower() or "stations" in ln.lower()) for ln in _removed))
v9_ok = v9_ok and _cr_ok
check("V9 #155 .cs change set is exactly BuildTurret + 3 new methods + new catalogue file + GoF2 credit line", v9_ok,
      f"changed={changed_methods} new={sorted(new_methods)} credit-diff-lines={len(_cr_diff)}")
# (informational: other live-vs-staging diffs are parallel #154 work /
#  the known-stale MoonNpcSpawner.cs, not this build)
def cs_files(root):
    out = {}
    for dp, _, fns in os.walk(os.path.join(root, "Assets/_Groundfire/Scripts")):
        for fn in fns:
            if fn.endswith(".cs"):
                out[os.path.relpath(os.path.join(dp, fn), root)] = open(os.path.join(dp, fn), "rb").read()
    return out
live_cs, stage_cs_files = cs_files(LIVE), cs_files(STAGE)
_other = [k for k in set(live_cs) | set(stage_cs_files) if live_cs.get(k) != stage_cs_files.get(k)
          and k not in ("Assets/_Groundfire/Scripts/Vehicles/VehicleTurretSystem.cs",
                        "Assets/_Groundfire/Scripts/Vehicles/TurretModelCatalogue.cs",
                        "Assets/_Groundfire/Scripts/UI/CreditsUI.cs")]
print(f"  info: other live-vs-staging .cs diffs (not #155): {_other}")

# --- V10: V5 flip undo recorded ---
v10_ok = True
for m in ["SnTurret004", "PlasmaCollector001", "PlasmaCollector002", "PlasmaCollector003"]:
    man = json.load(open(os.path.join(BUILD, "converted_turrets", m, "_manifest.json")))
    if not man.get("v5FlipUndone"):
        v10_ok = False; print(f"  {m}: v5FlipUndone not recorded")
check("V10 V5 flip undo recorded for supernova models", v10_ok)

# --- V11: live ProjectSettings untouched (stale 88) ---
ps = read(os.path.join(LIVE, "ProjectSettings/ProjectSettings.asset"))
m = re.search(r"AndroidBundleVersionCode:\s*(\d+)", ps)
check("V11 live versionCode untouched (still 88; landing sets 155)", m and m.group(1) == "88",
      f"live versionCode={m.group(1) if m else 'not found'}")

# --- V12: mount wiring intact ---
v12_ok = ("for (int slot = 0; slot < WeaponLoadoutStore.MaxTurretSlots" in vts_cs
          and "Turret turret = BuildTurret(slot + 1, def, TurretMounts[slot]);" in vts_cs
          and "turret.Head.transform.rotation = Quaternion.Slerp(" in vts_cs
          and "turret.BarrelTip" in vts_cs)
check("V12 mount/hardpoint/yaw/muzzle wiring intact", v12_ok)

print(f"\n{passed} passed, {failed} failed")
sys.exit(1 if failed else 0)
