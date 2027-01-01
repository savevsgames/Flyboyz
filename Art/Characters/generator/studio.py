"""Neutral review lighting and a Cycles CPU render helper. Review images only."""
import math

import bpy
from mathutils import Vector

SUN = (("Key", (50, 0, -35), 3.2), ("Fill", (60, 0, 70), 1.1), ("Rim", (-55, 0, 20), 2.2))


def setup(samples=24, background=(0.42, 0.50, 0.56)):
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.device, s.cycles.samples, s.cycles.use_denoising = "CPU", samples, True
    s.cycles.transparent_max_bounces = 16
    s.view_settings.view_transform = "Standard"
    s.world = s.world or bpy.data.worlds.new("Studio")
    s.world.use_nodes = True
    bg = next(n for n in s.world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value, bg.inputs[1].default_value = (*background, 1), 0.9
    for name, rot, power in SUN:
        light = bpy.data.lights.new(name, "SUN")
        light.energy, light.angle = power, 0.2
        ob = bpy.data.objects.new(name, light)
        ob.rotation_euler = [math.radians(a) for a in rot]
        s.collection.objects.link(ob)
    cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    s.collection.objects.link(cam)
    s.camera = cam
    return cam


def shoot(cam, path, yaw, pitch=8, width=2.0, target=(0, 0, 0), size=(480, 480), distance=8, ortho=True):
    """yaw 0 is the front, 90 his left side, 180 the back."""
    a, e = math.radians(yaw), math.radians(pitch)
    d = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
    t = Vector(target)
    cam.location = t + d * distance
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    cam.data.type = "ORTHO" if ortho else "PERSP"
    if ortho:
        cam.data.ortho_scale = width
    else:
        cam.data.angle = math.radians(width)
    r = bpy.context.scene.render
    r.resolution_x, r.resolution_y, r.resolution_percentage, r.filepath = *size, 100, str(path)
    bpy.ops.render.render(write_still=True)
