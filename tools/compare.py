"""python -I tools/compare.py <folder with control/ and fixed/>     (or --selftest)
Compares the game with and without the collider fix, one place at a time. Positions and sizes may differ by 1 mm (rounding).
Exit codes: 0 = no differences found where they matter, 1 = something changed, 2 = the comparison doesn't count."""
import collections, os, re, sys
sys.stdout.reconfigure(encoding="utf-8")
CLOSE = 0.0011


def nums(s):
    return [float(x) for x in re.split("[,;]", s)] if re.fullmatch(r"[-0-9.,;eE+]+", s) else None


def near(a, b, tol=CLOSE):
    x, y = nums(a), nums(b)
    if x is None or y is None: return a == b
    return len(x) == len(y) and all(abs(p - q) <= tol for p, q in zip(x, y))


def turn_near(a, b):
    return all(min(abs(p - q) % 360, 360 - abs(p - q) % 360) <= 0.05 for p, q in zip(nums(a), nums(b)))


def probe_near(a, b):
    """The actual shape, from rays. Older results don't have it ("?"), so they can't show that the shape stayed the same."""
    if a == b: return True
    x, y = a.split(","), b.split(",")
    return len(x) == len(y) and all(p == q or (p != "none" and q != "none" and p != "?" and q != "?" and p != "off" and q != "off" and abs(float(p) - float(q)) <= CLOSE) for p, q in zip(x, y))


def same_box(a, b):
    # path, centre, turn, size, bounds, flags, and its actual physics shape. Fields 6 and 7 say whether it moves by itself, and
    # whether it's still negative
    return probe_near(a[8], b[8]) and a[0] == b[0] and near(a[1], b[1]) and turn_near(a[2], b[2]) and near(a[3], b[3]) and near(a[4], b[4], 0.002) and a[5] == b[5]


def match(control, fixed):
    """Pairs up boxes with the same path, then returns the ones left over on each side."""
    by = collections.defaultdict(list)
    for f in fixed: by[f[0]].append(f)
    left, pairs = [], []
    for c in control:
        k = next((i for i, f in enumerate(by[c[0]]) if same_box(c, f)), None)
        if k is None: left.append(c)
        else: pairs.append((c, by[c[0]].pop(k)))
    return pairs, left, [f for v in by.values() for f in v]


def judge(c, f):
    """c and f: dicts of boxes, walkable, building, warnings and status. Returns (exit code, lines to print)."""
    out = [f"without the fix: {c['status']}", f"with the fix:    {f['status']}"]
    if not c["status"].startswith("OK") or not f["status"].startswith("OK"): return 2, out + ["DOESN'T COUNT: one of the runs didn't finish"]
    if any(b[8] == "?" for b in c["boxes"] + f["boxes"]): out.append("WARNING: there are no rays in these results, so they can't show whether the actual shapes changed")
    if not c["boxes"] or not c["walkable"] or not c["building"]: return 2, out + ["DOESN'T COUNT: there's nothing to compare"]
    if c["building"] != f["building"]:
        n = sum((collections.Counter(c["building"]) - collections.Counter(f["building"])).values())
        return 2, out + [f"DOESN'T COUNT: the buildings are different ({n} of {len(c['building'])} pieces)"]
    out.append(f"same building: {len(c['building'])} pieces")
    bad = False

    pairs, lost, extra = match(c["boxes"], f["boxes"])
    flipped = sum(1 for a, b in pairs if a[7] == "negative" and b[7] == "ok")
    worse = sum(1 for a, b in pairs if a[7] == "ok" and b[7] == "negative")
    out.append(f"boxes: {len(pairs)} are the same, including {flipped} the fix changed; {sum(1 for a, b in pairs if b[7] == 'negative')} are still negative")
    if worse: bad = True; out.append(f"CHANGED: {worse} boxes became negative")
    # Something that differs matters if it doesn't move by itself, or if it's negative in either run
    still = [x for x in lost + extra if x[6] == "still" or x[7] == "negative"]
    moving = len(lost) + len(extra) - len(still)
    if moving: out.append(f"left out: {moving} boxes on things that move by themselves")
    if still:
        bad = True
        out.append(f"CHANGED (or different for some other reason): {len(still)} boxes")
        for tag, group in (("only without the fix", lost), ("only with the fix", extra)):
            for x in [x for x in group if x in still][:12]: out.append(f"   {tag}: {' | '.join(x)[:260]}")

    w = collections.Counter(c["walkable"]); g = collections.Counter(f["walkable"])
    gone, new = sum((w - g).values()), sum((g - w).values())
    if gone or new: bad = True; out.append(f"CHANGED: where monsters can walk. {gone} of {sum(w.values())} triangles went and {new} are new")
    else: out.append(f"where monsters can walk: exactly the same ({sum(w.values())} triangles)")

    path = lambda x: (re.search(r'path "([^"]*)"', x) or [None, "?"])[1]
    cw, fw = collections.Counter(map(path, c["warnings"])), collections.Counter(map(path, f["warnings"]))
    out.append(f"warnings: {sum(cw.values())} without the fix, {sum(fw.values())} with it")
    if fw - cw: bad = True; out.append(f"CHANGED: {sum((fw - cw).values())} warnings are new, such as {list((fw - cw))[:3]}")
    if sum(fw.values()) >= sum(cw.values()): bad = True; out.append("NO HELP: there aren't fewer warnings")
    for k, v in collections.Counter("made from a prefab" if "(Clone)" in p else "part of a scene" for p in fw.elements()).items(): out.append(f"   still showing, {k}: {v}")
    return (1 if bad else 0), out + ["RESULT: " + ("don't use this fix as it is" if bad else "no boxes or walkable areas changed here, and there are fewer warnings")]


def load(d):
    r = lambda n: [l for l in open(os.path.join(d, n), encoding="utf-8-sig").read().split("\n") if l.strip()] if os.path.exists(os.path.join(d, n)) else []
    st = r("status.txt")
    boxes = []
    for l in r("boxes.txt"):
        b = l.rsplit("|", 8)
        # older results have one less part: no rays
        boxes.append(b if len(b) == 9 and b[7] in ("negative", "ok") else l.rsplit("|", 7) + ["?"])
    assert all(len(b) == 9 and b[7] in ("negative", "ok") for b in boxes), "a box line is the wrong shape"
    return dict(status=st[0] if st else "missing", boxes=boxes, walkable=r("walkable.txt"), building=r("building.txt"), warnings=r("warnings.txt"))


def selftest():
    import copy
    W = 'BoxCollider does not support negative scale or size. path "%s"'
    base = dict(status="OK", building=["Tile(Clone)|1,0,0|0,0,0"], walkable=["0|0,0,0;1,0,0;1,0,1"], warnings=[W % "A/Tile(Clone)/Cube", W % "Env/Wall"],
                boxes=[["A/Tile(Clone)/Cube", "1,2,3", "0,359.99,0", "1,1,1", "1,2,3;1,1,1", "False,8,True", "still", "negative", "0.5,0.5,0.5,0.5,0.5,0.5"], ["Env/Wall", "5,5,5", "0,0,0", "2,2,2", "5,5,5;2,2,2", "False,8,True", "still", "negative", "0.5,0.5,0.5,0.5,0.5,0.5"],
                       ["A/Door", "0,0,0", "0,0,0", "1,1,1", "0,0,0;1,1,1", "False,8,True", "moves", "ok", "0.5,0.5,0.5,0.5,0.5,0.5"]])
    good = copy.deepcopy(base); good["boxes"][0][7] = "ok"; good["boxes"][0][2] = "0,0.01,0"; good["boxes"][0][1] = "1.0005,2,3"; good["boxes"][2][1] = "4,0,0"; good["warnings"] = good["warnings"][1:]
    def case(change):
        x = copy.deepcopy(good); change(x); return judge(base, x)[0]
    tests = {
        "a good fix passes": (case(lambda x: None), 0),
        "a moved box is caught": (case(lambda x: x["boxes"][0].__setitem__(1, "1.1,2,3")), 1),
        "a resized box is caught": (case(lambda x: x["boxes"][0].__setitem__(3, "1,1.01,1")), 1),
        "changed Unity bounds are caught": (case(lambda x: x["boxes"][1].__setitem__(4, "5,5,5;2,2,2.1")), 1),
        "a turned box is caught": (case(lambda x: x["boxes"][1].__setitem__(2, "0,90,0")), 1),
        "a different actual shape is caught, even if Unity says it's the same": (case(lambda x: x["boxes"][0].__setitem__(8, "0.5,0.5,0.55,0.5,0.5,0.5")), 1),
        "a box that rays go through is caught": (case(lambda x: x["boxes"][1].__setitem__(8, "none,none,none,none,none,none")), 1),
        "a missing box is caught": (case(lambda x: x["boxes"].pop(1)), 1),
        "an extra box is caught": (case(lambda x: x["boxes"].append(list(x["boxes"][1]))), 1),
        "a different walkable area is caught": (case(lambda x: x["walkable"].append("0|9,9,9;1,1,1;2,2,2")), 1),
        "a new warning is caught": (case(lambda x: x["warnings"].append(W % "New/Box")), 1),
        "no fewer warnings is caught": (case(lambda x: x["warnings"].append(W % "A/Tile(Clone)/Cube")), 1),
        "a different building doesn't count": (case(lambda x: x["building"].append("Other|0,0,0|0,0,0")), 2),
        "a failed run doesn't count": (case(lambda x: x.__setitem__("status", "FAILED")), 2),
    }
    wrong = [k for k, (got, want) in tests.items() if got != want]
    print(f"compare.py's own tests: {len(tests) - len(wrong)} of {len(tests)} passed", wrong or "")
    return not wrong


if __name__ == "__main__":
    if not selftest(): sys.exit(3)
    if sys.argv[1] == "--selftest": sys.exit(0)
    top = sys.argv[1]
    sub = lambda m: sorted(d for d in os.listdir(os.path.join(top, m)) if os.path.isdir(os.path.join(top, m, d)))
    places = sub("control")
    if places != sub("fixed"):
        print("DOESN'T COUNT: the two runs went to different places:", places, sub("fixed")); sys.exit(2)
    for m in ("control", "fixed"):
        st = open(os.path.join(top, m, "status.txt"), encoding="utf-8-sig").read()
        print(f"{m}: {st}")
        if places and not st.startswith("OK"): print("DOESN'T COUNT: that run didn't finish"); sys.exit(2)
    codes = {}
    for d in places or ["."]:
        code, lines = judge(load(os.path.join(top, "control", d)), load(os.path.join(top, "fixed", d)))
        codes[d] = code
        print(f"\n##### {d}: {('nothing changed, and fewer warnings', 'LOOK AT THIS', 'DOES NOT COUNT')[code]}")
        print("\n".join(lines))
    print(f"\n{sum(c == 0 for c in codes.values())} of {len(codes)} places: nothing changed, and fewer warnings")
    print("to look at:", [d for d, c in codes.items() if c == 1] or "none", "| don't count:", [d for d, c in codes.items() if c == 2] or "none")
    sys.exit(1 if 1 in codes.values() else 2 if 2 in codes.values() else 0)
