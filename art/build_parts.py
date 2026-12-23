"""Build the rounded mesh parts used by Lost Eden."""
import base64
import struct
import sys
from pathlib import Path

import bpy
import bmesh


def rounded_part(name, bevel_width, segments, shape):
    bpy.ops.mesh.primitive_cube_add()
    obj = bpy.context.object
    obj.name = name
    bevel = obj.modifiers.new("Rounded edges", "BEVEL")
    bevel.width = bevel_width
    bevel.segments = segments
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    for vertex in obj.data.vertices:
        x, y, z = vertex.co
        vertex.co = shape(x, y, z)
    mesh = bmesh.new()
    mesh.from_mesh(obj.data)
    bmesh.ops.triangulate(mesh, faces=list(mesh.faces))
    mesh.to_mesh(obj.data)
    mesh.free()
    return obj


def encode(obj):
    mesh = obj.data
    data = bytearray(struct.pack("<H", len(mesh.vertices)))
    for vertex in mesh.vertices:
        x, y, z = vertex.co
        # Blender Z-up to game Y-up, retaining triangle winding.
        data.extend(struct.pack("bbb", round(x * 110), round(z * 110), round(-y * 110)))
    for face in mesh.polygons:
        data.extend(struct.pack("<HHH", *face.vertices))
    return base64.b64encode(data).decode("ascii")


def helmet(x, y, z):
    return x * (.88 + .12 * z), y * (1 - .06 * z), z


def shell(x, y, z):
    return x * (1 - .14 * z), y, z


bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
parts = [
    rounded_part("Helmet - broad brow", .73, 4, helmet),
    rounded_part("Shell - tapered ceramic", .55, 3, shell),
]
target = Path(sys.argv[sys.argv.index("--") + 1])
for index, obj in enumerate(parts):
    obj.location.x = index * 3.2
    obj.color = ((.24, .71, .67, 1), (.76, .38, .20, 1))[index]
def material(name, color):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    return mat


def character(name, column, row, color, profile):
    collection = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(collection)
    origin = (column * 4.5, row * 5.3, 0)
    paint = material(name, color)
    dark = material(name + " / charcoal", (.075, .062, .105))
    pale = material(name + " / ivory", (.95, .82, .59))
    pupil = material(name + " / pupil", (.022, .019, .042))
    accent = material(name + " / amber enamel", (.93, .38, .11))

    def part(label, xyz, scale, mat, mesh=None, tilt=0):
        if mesh is None:
            bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=8)
            obj = bpy.context.object
            for linked in tuple(obj.users_collection):
                linked.objects.unlink(obj)
        else:
            obj = bpy.data.objects.new(label, mesh.data.copy())
        collection.objects.link(obj)
        obj.name = name + " / " + label
        obj.location = tuple(a + b for a, b in zip(origin, xyz))
        obj.scale = scale
        obj.rotation_euler.y = tilt
        obj.data.materials.clear()
        obj.data.materials.append(mat)
        return obj

    upright = profile in {"suit", "resident", "troll"}
    shark = profile == "shark"
    dragon = profile == "dragon"
    turtle = profile == "turtle"
    height = 1.48 if upright else .94 if dragon else .66
    front = .12 if upright else .69 if shark or dragon else .61
    size = .64 if upright else .55 if dragon else .48
    part("Body shell", (0, 0, height * .64), (.54, .38 if upright else .83, height * .43), paint, parts[1])
    part("Head shell", (0, -front, height), (size, size * .82, size * .76), paint, parts[0])
    if profile == "suit":
        part("Mask gasket", (0, -front - .3, height), (.55, .19, .30), dark, parts[0])
        part("Backpack", (0, .35, height * .66), (.34, .18, .34), dark, parts[1])
        part("Asymmetric aerial", (.24, -.09, height + .45), (.04, .045, .18), dark, None, -.19)
        part("Antenna light", (.21, -.09, height + .62), (.075, .075, .075), accent)
    elif profile == "resident":
        part("Hair cap", (0, -.015, height + .25), (.53, .42, .26), dark, parts[0])
        part("Camp badge", (0, -.39, .87), (.12, .07, .13), accent)
    else:
        part("Jaw", (0, -front - .36, height - .14), (.31, .29, .16), dark if shark else pale, parts[1])
    for side in (-1, 1):
        eye_z = height + .065
        part("Eye gasket", (side * size * .45, -front - size * .78, eye_z), (.18, .1, .2), dark)
        part("Enamel eye", (side * size * .45, -front - size * .89, eye_z), (.148, .084, .169), pale)
        part("Pupil", (side * size * .41, -front - size * .89 - .076, eye_z), (.069, .036, .09), pupil)
        if upright:
            part("Boot", (side * .26, -.12, .135), (.21, .29, .14), dark, parts[1])
            part("Glove", (side * .69, -.08, height * .56), (.18, .2, .22), paint, parts[1])
            part("Arm", (side * .56, .01, height * .73), (.12, .13, .29), dark, None, side * .43)
        elif not shark:
            for depth in (-.43, .43):
                part("Paw", (side * .42, depth, .12), (.17, .24, .14), paint, parts[1])
        if profile in {"hare", "doe", "fox", "boar", "spined", "bell", "tide", "dragon"}:
            ear = {"hare": .43, "dragon": .36, "fox": .27}.get(profile, .21)
            part("Ear or horn", (side * .3, -front + .12, height + size * .68), (.115, .12, ear),
                 pale if profile in {"dragon", "bell", "doe", "tide"} else paint, None, side * .29)
        if shark or dragon:
            part("Wing" if dragon else "Flipper", (side * (.92 if dragon else .57), .06, height * .72),
                 (.90 if dragon else .54, .46, .10), paint, parts[1], side * -.21)
    if turtle:
        part("Carapace", (0, .17, .78), (.59, .66, .35), dark, parts[0])
        for side in (-1, 0, 1):
            part("Shell scute", (side * .31, .14, 1.04 - abs(side) * .08), (.18, .29, .085), accent, parts[1])
    if profile in {"fox", "dragon", "shark"}:
        part("Tail", (0, 1.07, .51), (.21, .49, .19), paint, parts[1])
    if shark or profile in {"spined", "tide"}:
        for index in range(1 if shark else 3):
            part("Dorsal sail", (0, .14 + index * .24, .93), (.11, .26, .38 - index * .047), accent, parts[0])
    if profile in {"boar", "troll"}:
        for side in (-1, 1):
            part("Tusk", (side * .28, -front - .42, height - .13), (.076, .081, .2), pale, None, side * .2)
    if profile == "bell":
        part("Resonator", (0, .22, height + .32), (.31, .31, .24), accent, parts[1])


cast = [
    ("Explorer", (.11, .57, .56), "suit"),
    ("Villager", (.68, .28, .17), "resident"),
    ("Roe deer", (.65, .34, .15), "doe"),
    ("Spineback", (.26, .19, .29), "spined"),
    ("Blind bellkeeper", (.29, .15, .41), "bell"),
    ("Tide guardian", (.13, .53, .58), "tide"),
    ("Rabbit", (.83, .57, .39), "hare"),
    ("Turtle", (.35, .58, .24), "turtle"),
    ("Fox", (.84, .25, .085), "fox"),
    ("Boar", (.38, .19, .13), "boar"),
    ("Stone troll", (.31, .44, .29), "troll"),
    ("Fire dragon", (.63, .18, .22), "dragon"),
    ("Shark", (.26, .38, .55), "shark"),
]
for index, (name, color, profile) in enumerate(cast):
    character(name, index % 4, -(index // 4), color, profile)
for obj in parts:
    obj.hide_set(True)
    obj.hide_render = True
bpy.ops.object.select_all(action="DESELECT")
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == "VIEW_3D":
            area.spaces.active.shading.color_type = "MATERIAL"
            area.spaces.active.region_3d.view_distance = 31
            area.spaces.active.region_3d.view_location = (6.6, -7.5, .15)
bpy.context.preferences.filepaths.save_version = 0

bpy.ops.wm.save_as_mainfile(filepath=str(target / "LostEdenParts.blend"))
(target / "mesh-data.txt").write_text("\n".join(map(encode, parts)), encoding="ascii")
