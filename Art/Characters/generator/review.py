"""Render the review sheets in ../review. Pass sheet names to render only those."""
import sys
import tempfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import bpy  # noqa: E402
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


def armed():
    """The kid holding each found weapon, from two sides, and each weapon alone."""
    cells, labels = [], ["Sewing needle blade", "Nunchucks", "Toothpick staff", "Floss and pebble", "Grapple launcher"]
    for yaw in (20, 300):
        for name in weapons.WEAPONS:
            _, rig, _, cam = scene()
            weapons.equip(rig, name)
            cells.append(snap(cam, yaw, width=2.0, target=(-.25, 0, .05) if name == "pebble" else (-.05, 0, .05), size=(420, 400)))
    for make in weapons.WEAPONS.values():
        bpy.ops.wm.read_factory_settings(use_empty=True)
        _, ob = weapons.make(make())
        cam = studio.setup()
        lo, hi = ([f(v.co[i] for v in ob.data.vertices) for i in range(3)] for f in (min, max))
        cells.append(snap(cam, 60, pitch=20, width=1.3 * max(h - l for l, h in zip(lo, hi)), target=[(l + h) / 2 for l, h in zip(lo, hi)], size=(420, 400)))
    sheet(cells, 5, labels, "weapons.jpg")


DEFENCE = ("block", "block_hit", "parry_in", "parry_out", "parried", "attack_punch_wind", "punch_hit", "attack_kick_wind", "attack_kick_hit", "fronttuck_100", "fronttuck_200", "fronttuck_300")
SHEETS = {"turnaround": turnaround, "flight": lambda: pose_sheet(FLIGHT, "flight_poses.jpg"),
          "fight": lambda: pose_sheet(FIGHT, "fly_kwan_do_poses.jpg"), 
          "strikes": lambda: pose_sheet(STRIKES, "travelling_strikes.jpg"), "surface": lambda: pose_sheet(SURFACE, "perch_and_launch.jpg"),
          "ground": lambda: pose_sheet(GROUND, "ground_and_reactions.jpg"), "grab": lambda: pose_sheet(GRAB, "grab_and_throw.jpg"), "walking": walking, "readability": readability, "squad": squad, "veterans": veterans, "weapons": armed, "defence": lambda: pose_sheet(DEFENCE, "block_and_parry.jpg")}

if __name__ == "__main__":
    for s in sys.argv[1:] or SHEETS:
        SHEETS[s]()
