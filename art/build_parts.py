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

# Animation takes on a visible controller. Blender's evaluated curves are
# sampled into the game so the desktop build has no Blender dependency.
scene = bpy.context.scene
bpy.ops.object.empty_add(type="PLAIN_AXES")
controller = bpy.context.object
controller.name = "Explorer motion / preview root"
for obj in bpy.data.collections["Explorer"].objects:
    obj.parent = controller
takes = {
    "Idle": [(0, 0, 0), (.014, .018, -.012), (0, .029, -.021), (-.014, .014, -.01), (0, 0, 0)],
    "Walk": [(0, 0, -.015), (.061, .082, .03), (0, .014, -.015), (-.061, .082, .03), (0, 0, -.015)],
    "Sneak": [(0, .008, -.055), (.038, .034, .024), (0, .004, .041), (-.038, .026, .016), (0, .008, -.055)],
    "Strike": [(0, 0, 0), (-.10, .15, -.20), (.025, .04, .13), (.13, -.15, .41), (.035, -.06, .16), (0, 0, 0)],
    "Swim": [(0, 0, 0), (.051, .071, .05), (0, -.035, .024), (-.051, .071, .05), (0, 0, 0)],
}
baked = []
for number, (name, keys) in enumerate(takes.items()):
    start = 1 + number * 36
    scene.timeline_markers.new(name, frame=start)
    for index, (x, y, z) in enumerate(keys):
        controller.location = (x, -z, y)
        controller.keyframe_insert(data_path="location", frame=start + 30 * index / (len(keys) - 1), group=name)
    samples = []
    for frame in range(start, start + 31):
        scene.frame_set(frame)
        x, y, z = controller.location
        samples.append("new(" + ", ".join(f"{value:.4f}f" for value in (x, z, -y)) + ")")
    baked.append("        static readonly P[] " + name + "Motion = [\n            " + ",\n            ".join(
        ", ".join(samples[i:i + 3]) for i in range(0, len(samples), 3)) + "\n        ];")
scene.frame_end = 175
scene.frame_set(1)

tools = bpy.data.collections.new("Expedition equipment")
scene.collection.children.link(tools)


def profile_part(name, sections, position, color):
    vertices = []
    for height, center, width, depth in sections:
        vertices.extend((center + dx * width, dy * depth, height) for dx, dy in
                        ((1, 0), (0, 1), (-1, 0), (0, -1)))
    faces = [(3, 2, 1, 0)]
    for i in range(len(sections) - 1):
        for j in range(4):
            a = i * 4 + j
            b = i * 4 + (j + 1) % 4
            faces.append((a, b, b + 4, a + 4))
    end = len(vertices) - 4
    faces.append(tuple(range(end, end + 4)))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    obj = bpy.data.objects.new(name, mesh)
    tools.objects.link(obj)
    obj.location = position
    mesh.materials.append(material(name, color))
    triangles = bmesh.new()
    triangles.from_mesh(mesh)
    bmesh.ops.triangulate(triangles, faces=list(triangles.faces))
    triangles.to_mesh(mesh)
    triangles.free()
    return obj


ice = (.48, .68, .68)
item_parts = [
    profile_part("Harpoon / fluted head", [(-1, 0, .24, .38), (-.55, 0, .45, .72), (-.16, 0, 1, .53), (1, 0, .015, .02)], (0, 4, 1), ice),
    profile_part("Axe / crescent wedge", [(-1, -.3, .46, .06), (-.5, .04, .82, .33), (.09, .11, .86, .65), (.55, -.11, .69, .62), (1, -.25, .48, .1)], (2, 4, 1), ice),
    profile_part("Pick / tapered beak", [(-1, .24, .015, .025), (-.64, .19, .23, .27), (-.25, .10, .38, .44), (.6, -.05, .69, .68), (1, -.12, .53, .42)], (4, 4, 1), ice),
    profile_part("Bow / recurved limb", [(-1, -.45, .13, .57), (-.54, -.20, .20, .72), (0, .16, .26, .62), (.57, .55, .19, .45), (1, .39, .07, .27)], (6, 4, 1), (.59, .31, .14)),
    profile_part("Relic / inset blade", [(-1, 0, .53, .41), (-.63, -.14, .88, .66), (-.12, -.16, .63, .78), (.49, -.09, .86, .46), (1, .29, .016, .02)], (8, 4, 1), (.55, .52, .75)),
    profile_part("Crystal / split prism", [(-1, -.09, .35, .39), (-.61, -.08, .73, .66), (.34, .12, .69, .56), (1, .27, .025, .025)], (10, 4, 1), (.31, .78, .65)),
]
(target / "motion-data.txt").write_text("\n".join(baked), encoding="ascii")
(target / "item-meshes.txt").write_text("\n".join(map(encode, item_parts)), encoding="ascii")

bpy.ops.wm.save_as_mainfile(filepath=str(target / "LostEdenParts.blend"))
(target / "mesh-data.txt").write_text("\n".join(map(encode, parts)), encoding="ascii")
