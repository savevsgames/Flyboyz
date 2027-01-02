"""Render the review sheets in ../review. Pass sheet names to render only those."""
import math
import sys
import tempfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import bpy  # noqa: E402
from mathutils import Vector as V  # noqa: E402
from PIL import Image, ImageDraw, ImageFont  # noqa: E402

import flygen  # noqa: E402
import poses  # noqa: E402
import studio  # noqa: E402
import weapons  # noqa: E402

OUT = Path(__file__).resolve().parent.parent / "review"
TMP = Path(tempfile.mkdtemp()) / "shot.png"
FLIGHT = ["hover", "climb", "forward", "boost", "bank_L", "dive", "brake", "land"]
FIGHT = ["guard", "punch_wind", "punch_hit", "upkick_hit", "sidekick_hit", "counter_block", "counter_hit", "hurt"]
STRIKES = ["dashpunch_hit", "flykick_hit", "spinkick_hit", "hammer_hit", "stomp_hit", "uppercut_hit",
           "flipkick_hit", "backkick_hit", "left_hit", "vault_plant"]
SURFACE = ["reach_ahead", "perch_ahead", "press_ahead", "push_ahead", "perch_below", "press_below", "push_below", "brace_low", "toss_hit"]
GROUND = ["ground_guard", "glide_a", "glide_back", "jab_hit", "sweep_hit", "roundhouse_hit", "slide_hit", "launcher_hit", "stun_a", "flung_-60"]

GRAB = ["punch_L_hit", "launchkick_wind", "launchkick_hit", "launchkick_follow", "grab_hit", "grab_hold", "throw_wind", "throw_ahead_hit",
        "throw_left_hit", "throw_right_hit", "throw_back_wind", "throw_back_hit", "held_a"]


def scene(name="kid", samples=24, **kw):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    p, rig, obs, _ = flygen.generate(name)
    obs["WingBlur"].hide_render = True
    return p, rig, obs, studio.setup(samples, **kw)


def hold(rig, name, beat=0.1):
    q = poses.solve(rig, poses.P[name], 1.0)
    q.update(poses.wing_turns(rig, poses.P[name], beat))
    poses.apply(rig, q)


def snap(cam, yaw, **kw):
    studio.shoot(cam, TMP, yaw, **kw)
    return Image.open(TMP).convert("RGB")


def sheet(cells, cols, labels, path):
    w, h = cells[0].size
    im = Image.new("RGB", (w * cols, h * -(-len(cells) // cols)))
    d, font = ImageDraw.Draw(im), ImageFont.load_default(22)
    for i, c in enumerate(cells):
        x, y = i % cols * w, i // cols * h
        im.paste(c, (x, y))
        if i < len(labels):
            d.text((x + 12, y + 8), labels[i], fill=(20, 24, 28) if sum(c.getpixel((3, 3))) > 300 else (230, 232, 235), font=font)
    OUT.mkdir(exist_ok=True)
    im.save(OUT / path, quality=90)


def turnaround():
    _, rig, _, cam = scene(samples=48)
    hold(rig, "stand")
    views = (("Front", 0), ("Three-quarter", 40), ("Side", 90), ("Back", 180))
    sheet([snap(cam, y, width=1.25, target=(0, 0, .06), size=(560, 620)) for _, y in views], 4, [n for n, _ in views], "turnaround.jpg")


def pose_sheet(names, path):
    _, rig, _, cam = scene()
    cells = []
    for yaw in (55, 205):
        for n in names:
            hold(rig, n)
            cells.append(snap(cam, yaw, width=1.75, pitch=10, size=(300, 300)))
    sheet(cells, len(names), names, path)


def walking():
    """One walk cycle, the run into flight, and the landing, seen from the side."""
    p, rig, _, cam = scene()
    shots = [("Walk", i * .0625) for i in range(8)] + [("WalkTakeOff", t) for t in (0, .12, .25, .31, .36, .44, .55, .70)] \
        + [("WalkLanding", t) for t in (0, .10, .16, .23, .30, .42, .55, .70)]
    cells = []
    for clip, t in shots:
        turns, lift = poses.sample(rig, clip, t)
        poses.apply(rig, turns, lift * p["body_length"])
        cells.append(snap(cam, 85, width=1.5, size=(260, 260)))
    sheet(cells, 8, [f"{c} {t:.2f}" for c, t in shots], "walking.jpg")


def readability():
    """Chase view at 5 units and 60 degrees, a 1080p frame cropped to 360x270, on light and dark."""
    cells, labels = [], []
    for label, bg in (("light", (.55, .62, .66)), ("dark", (.022, .026, .032))):
        _, rig, _, cam = scene(background=bg)
        for n in ("hover", "forward", "bank_L", "upkick_hit"):
            hold(rig, n)
            im = snap(cam, 180, pitch=14, ortho=False, distance=5, width=91.5, size=(1920, 1080))
            cells.append(im.crop((780, 405, 1140, 675)))
            labels.append(f"{n} / {label}")
    sheet(cells, 4, labels, "chase_camera_actual_size.png")


def squad():
    """Dad, the kid, the four veterans and the sparring partner at one scale, from the front, side and back."""
    cells, names = [], ("commander", "kid", "veteran_heavy", "veteran_officer", "veteran_scout", "veteran_engineer", "sparring_partner")
    for yaw in (25, 90, 180):
        for name in names:
            p, rig, _, cam = scene(name)
            hold(rig, "stand")
            cells.append(snap(cam, yaw, width=1.9, target=(0, 0, poses.floor(rig) + .82), size=(300, 320)))
    sheet(cells, len(names), ["Dad", "Kid", "Lt. Tiny", "Commander Conquer", "Scout", "Jackpot", "Sparring partner"], "squad.jpg")


def veterans():
    """The three veterans Greg described on January 2, 2027, larger than on the squad sheet."""
    cells, names = [], ("veteran_heavy", "veteran_engineer", "veteran_officer")
    for name in names:
        p, rig, _, cam = scene(name)
        for pose, yaw in (("stand", 25), ("stand", 90), ("stand", 180), ("guard", 25)):
            hold(rig, pose)
            cells.append(snap(cam, yaw, width=2.2, target=(0, 0, poses.floor(rig) + .92 if pose == "stand" else .1), size=(440, 440)))
    sheet(cells, 4, [n if i == 0 else "" for n in ("Lt. Tiny", "Jackpot", "Commander Conquer") for i in range(4)], "veterans.jpg")


def armed(name, shots, yaw, width, size, pitch=12, target=(0, -.1, 0)):
    """One row of weapon stills: clip and time each. Weapons are cleared after each picture."""
    _, rig, _, cam = scene(name)
    cells = []
    for clip, t in shots:
        obs = weapons.equip(rig, clip, t)
        cells.append(snap(cam, yaw, pitch=pitch, width=width, target=target, size=size))
        for o in obs:
            bpy.data.objects.remove(o.parent)
            bpy.data.objects.remove(o)
    return cells


MOVE_ROWS = (("NeedleSlash", (0, .09, .18, .30)), ("NeedleThrust", (.11, .20)), ("NeedleCleave", (0, .20)),
             ("NunchuckWhip", (0, .08, .16, .26)), ("NunchuckFlurry", (.30, .44)), ("NunchuckSmash", (0, .20)),
             ("StaffSweep", (0, .12, .24, .38)), ("StaffJab", (.13, .24)), ("StaffSlam", (0, .24)),
             ("PebbleThrow", (0, .12, .26, .50)), ("PebbleGuard", (.10, .30)), ("PebbleSlam", (.16, .32)))


def weapon_moves():
    """Every weapon attack by key moment, one weapon a row, seen from the chase side."""
    shots = [(c, t) for c, ts in MOVE_ROWS for t in ts]
    cells = armed("kid", shots[:24], 205, 1.9, (300, 270)) + armed("kid", shots[24:], 205, 2.5, (300, 270))
    sheet(cells, 8, [f"{c} {t:.2f}" for c, t in shots], "weapon_moves.jpg")


def found_weapons():
    """Each weapon in his hand, then on its own."""
    clips = ("NeedleGuard", "NunchuckGuard", "StaffGuard", "PebbleGuard", "ReelGuard")
    cells = armed("kid", [(c, .06) for c in clips], 30, 1.75, (400, 340))
    for clip in clips:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        cam, pts, at = studio.setup(24), [], 0
        for mod in weapons.WEAPONS[weapons.weapon_of(clip)]():
            if mod:                                  # loose parts laid end to end along +Y
                holder, ob = weapons.make(mod)
                n = .45 if mod.name.endswith("Line") else 1
                holder.scale = (1, n, 1)
                low = min(v.co.y for v in ob.data.vertices) * n
                holder.location = (0, at - low if pts else 0, 0)
                bpy.context.view_layer.update()
                pts += [ob.matrix_world @ v.co for v in ob.data.vertices]
                at = max(v.y for v in pts) + .03
        lo, hi = (V([f(v[i] for v in pts) for i in range(3)]) for f in (min, max))
        cells.append(snap(cam, 65, pitch=24, width=max(hi - lo) * 1.15, target=(lo + hi) / 2, size=(400, 340)))
    sheet(cells, 5, ["Sewing needle blade", "Nunchucks", "Toothpick staff", "Floss and pebble", "Fly paper reel"], "weapons.jpg")


def captive(rig, clip, ahead, up):
    """A second fly, wound in paper, with its back to the line."""
    p, other, parts, _ = flygen.generate("sparring_partner")
    parts["WingBlur"].hide_render = True
    turns, lift = poses.sample(other, "Snared", .1)
    poses.apply(other, turns, lift * p["body_length"])
    other.location, other.rotation_euler = (0, -ahead, up), (0, 0, math.radians(200))
    bpy.context.view_layer.update()
    weapons.bind(other)


def fly_paper():
    """What the reel is for: fire, haul in, get dragged, and trip something far bigger."""
    cells, labels = [], ["Fire", "Haul in a captive", "Hold on to something stronger", "Hook the line down"]
    size = (560, 400)
    cells += armed("kid", [("ReelFire", .20)], 235, 3.6, size, 14, (.0, -1.2, .1))
    _, rig, _, cam = scene()
    captive(rig, "ReelPull", 3.0, .05)
    weapons.equip(rig, "ReelPull", .25)
    cells.append(snap(cam, 250, pitch=12, width=4.3, target=(0, -1.5, 0), size=size))
    _, rig, _, cam = scene()
    weapons.equip(rig, "ReelTow", 0)
    cells.append(snap(cam, 235, pitch=8, width=3.6, target=(0, -1.0, .2), size=size))
    _, rig, _, cam = scene()
    obs = weapons.equip(rig, "ReelHook", .32)
    fist, tail = rig.pose.bones["Socket_Hand_L"].matrix.translation, obs[0].parent.matrix_world @ V((0, .02, .16))
    m = flygen.Module("Peg")                         # a stand-in for whatever he hooks it to
    peg = fist + V((0, -.16, 0))
    m.add(flygen.lathe(peg + V((0, 0, -1)), (0, 0, 1), [(0, 0), (.05, 0), (.05, 1.25), (0, 1.27)], 16), "Wood", "Root")
    m.add(flygen.torus(peg + V((0, .03, .02)), (0, .3, 1), .075, .014), "SteelBright", "Root")
    at = [(peg + V((0, .09, .02))).lerp(tail, k / 30) - V((0, 0, .14 * math.sin(math.pi * k / 30))) for k in range(31)]
    weapons.ribbon(m, at, [V((math.cos(k * .2), 0, math.sin(k * .2))) for k in range(31)], .030)
    weapons.make(m)
    cells.append(snap(cam, 245, pitch=10, width=2.3, target=(0, -.25, 0), size=size))
    sheet(cells, 2, labels, "fly_paper.jpg")


def tripwire():
    """The line wound round a big creature's legs while he circles it. The legs are stand-ins for scale."""
    _, rig, _, cam = scene(samples=32)
    rig.rotation_euler = (0, 0, math.radians(-62))
    bpy.context.view_layer.update()
    obs = weapons.equip(rig, "ReelPayOut", 0)
    for o in obs[1:]:                                # the line is drawn whole below
        bpy.data.objects.remove(o.parent)
        bpy.data.objects.remove(o)
    start = obs[0].parent.matrix_world @ V(weapons.ANCHOR["reel"])
    legs = flygen.Module("Legs")
    for x, lean in ((3.1, .25), (5.0, -.25)):
        foot, knee, hip = V((x, 1.4, -3.4)), V((x + lean, 1.1, .4)), V((x + lean * 3, 2.4, 4.2))
        for a, b, r0, r1 in ((foot, knee, .26, .38), (knee, hip, .40, .56)):
            legs.add(flygen.limb(a, b, r0, r1, 24), "Forearm", "Root")
        for i in range(10):
            q = foot.lerp(knee, .15 + .08 * i)
            legs.add(flygen.lathe(q + V((0, -.25, 0)), V((.3 * (-1) ** i, -1, .4)), [(0, 0), (.035, 0), (0, .32)], 6), "Brow", "Root", True)
    weapons.make(legs)
    path, n, loops = [], 420, 3.0
    for i in range(n + 1):                           # an oval round both legs, rising, that ends at his muzzle
        k = i / n
        a = math.tau * loops * k + 2.2
        path.append(V((4.05 + 1.55 * math.cos(a), 1.25 + .62 * math.sin(a), -1.9 + 1.5 * k)))
    end = path[-1]
    path += [end.lerp(start, j / 60) - V((0, 0, .18 * math.sin(math.pi * j / 60))) for j in range(1, 61)]
    line = flygen.Module("Line")
    weapons.ribbon(line, path, [V((.35 * math.cos(i * .16), .35 * math.sin(i * .16), 1)) for i in range(len(path))], .055)
    weapons.make(line)
    sheet([snap(cam, 205, pitch=10, ortho=False, distance=13, width=62, target=(2.7, 1, -.3), size=(1280, 720))], 1, ["Circle the legs, then pull tight"], "tripwire.jpg")


def family():
    """Mom, the kid and Dad at one scale."""
    cells, names = [], ("mom", "kid", "commander")
    for yaw in (25, 90, 180):
        for name in names:
            _, rig, _, cam = scene(name)
            hold(rig, "stand")
            cells.append(snap(cam, yaw, width=1.75, target=(0, 0, poses.floor(rig) + .76), size=(380, 400)))
    sheet(cells, 3, ["Mom", "Kid", "Dad"], "family.jpg")


DEFENCE = ("block", "block_hit", "parry_in", "parry_out", "parried", "attack_punch_wind", "punch_hit", "attack_kick_wind", "attack_kick_hit", "fronttuck_100", "fronttuck_200", "fronttuck_300")
SHEETS = {"turnaround": turnaround, "flight": lambda: pose_sheet(FLIGHT, "flight_poses.jpg"),
          "fight": lambda: pose_sheet(FIGHT, "fly_kwan_do_poses.jpg"), 
          "strikes": lambda: pose_sheet(STRIKES, "travelling_strikes.jpg"), "surface": lambda: pose_sheet(SURFACE, "perch_and_launch.jpg"),
          "ground": lambda: pose_sheet(GROUND, "ground_and_reactions.jpg"), "grab": lambda: pose_sheet(GRAB, "grab_and_throw.jpg"), "walking": walking, "readability": readability, "squad": squad, "weapons": found_weapons, "weapon_moves": weapon_moves, "fly_paper": fly_paper, "tripwire": tripwire, "family": family, "veterans": veterans, "defence": lambda: pose_sheet(DEFENCE, "block_and_parry.jpg")}

if __name__ == "__main__":
    for s in sys.argv[1:] or SHEETS:
        SHEETS[s]()
