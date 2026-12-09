# Blender-generated first-person assets
# Run with Blender 3.6+ / 4.x: blender --background --python Tools/Blender/generate_viewmodels.py
# Outputs FBX files into Assets/Resources/Generated so Unity can load them with Resources.Load.
import bpy
import math
import os
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "Resources", "Generated")
os.makedirs(OUT_DIR, exist_ok=True)

# PBR palette: restrained tactical colors with metallic hardware.
def make_material(name, color, metallic=0.0, roughness=0.55):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    return mat

STEEL = make_material("Weapon | blued steel", (0.075, 0.095, 0.105), .82, .27)
DARK = make_material("Weapon | polymer", (0.045, 0.055, 0.05), .08, .42)
WOOD = make_material("Weapon | walnut", (.22, .105, .045), .08, .48)
BRASS = make_material("Weapon | brass details", (.48, .31, .095), .72, .3)
RUBBER = make_material("Gloves | textured charcoal", (.055, .065, .06), .02, .83)
FABRIC = make_material("Sleeves | olive fabric", (.12, .17, .12), .0, .9)
SKIN = make_material("Skin | warm neutral", (.48, .31, .22), .0, .72)
VEST = make_material("NPC | olive plate carrier", (.13, .17, .12), .05, .83)
PANTS = make_material("NPC | field trousers", (.17, .19, .15), .0, .87)
BOOT = make_material("NPC | boots", (.055, .052, .043), .02, .76)


def assign(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    return obj


def rounded_box(name, loc, dims, mat, bevel=.025, parent=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dims
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign(obj, mat)
    if bevel:
        mod = obj.modifiers.new("Machined edge highlights", "BEVEL")
        mod.width = bevel
        mod.segments = 3
        normal = obj.modifiers.new("Weighted corner normals", "WEIGHTED_NORMAL")
        normal.keep_sharp = True
    if parent:
        obj.parent = parent
    return obj


def sphere(name, loc, scale, mat, parent=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, location=loc)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign(obj, mat)
    for face in obj.data.polygons:
        face.use_smooth = True
    if parent:
        obj.parent = parent
    return obj


def cylinder_between(name, a, b, radius, mat, vertices=24, parent=None, radius2=None):
    a, b = Vector(a), Vector(b)
    axis = b - a
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=radius, radius2=radius if radius2 is None else radius2,
                                    depth=axis.length, location=(a + b) * .5)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_mode = 'QUATERNION'
    obj.rotation_quaternion = axis.to_track_quat('Z', 'Y')
    assign(obj, mat)
    bevel = obj.modifiers.new("Soft manufactured edges", "BEVEL")
    bevel.width = min(radius * .12, .012)
    bevel.segments = 2
    obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
    if parent:
        obj.parent = parent
    return obj


def clear_scene():
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)


def add_fp_arms(root):
    # Forearms, cuffs, articulated palms and individual fingers are intentionally separate meshes.
    for side, label in [(-1, "L"), (1, "R")]:
        cylinder_between("Sleeve_" + label, (side*.24, -.22, -.43), (side*.16, -.045, .12), .105, FABRIC, parent=root, radius2=.077)
        rounded_box("Glove cuff " + label, (side*.16, -.045, .12), (.17, .105, .10), DARK, .025, root)
        sphere("Gloved palm " + label, (side*.145, -.012, .205), (.092, .055, .115), RUBBER, root)
        # Finger ridges and thumb make the gripping silhouette read at first-person scale.
        for finger in range(4):
            x = side*.145 + (finger - 1.5) * .038
            rounded_box("Glove finger %s %d" % (label, finger), (x, -.014, .285), (.029, .043, .09), RUBBER, .012, root)
            rounded_box("Finger armor %s %d" % (label, finger), (x, .009, .29), (.022, .009, .035), DARK, .004, root)
        cylinder_between("Glove thumb " + label, (side*.22, -.005, .20), (side*.10, -.01, .28), .027, RUBBER, parent=root)
        for seam in range(3):
            rounded_box("Sleeve seam %s %d" % (label, seam), (side*(.21 - seam*.018), -.13, -.15 + seam*.11), (.11, .008, .012), DARK, .003, root)


def add_rail_and_sights(root, length=.72):
    rounded_box("Top accessory rail", (0, .112, .02), (.075, .018, length), STEEL, .007, root)
    for i in range(9):
        rounded_box("Rail slot %02d" % i, (0, .124, -.27 + i*.073), (.082, .007, .009), BRASS if i == 4 else DARK, .002, root)
    rounded_box("Rear sight", (0, .15, -.24), (.055, .07, .035), STEEL, .009, root)
    rounded_box("Front sight", (0, .16, .37), (.035, .09, .025), STEEL, .006, root)


def add_weapon(root, kind):
    # Coordinates: +Z points down the barrel, +Y is up. This is the Unity camera-facing orientation.
    if kind in ("AK_47", "Sniper_Rifle", "Minigun", "Shotgun"):
        body_mat = WOOD if kind == "AK_47" else DARK
        rounded_box("Receiver", (0, 0, -.015), (.22, .17, .42), STEEL, .035, root)
        rounded_box("Upper receiver cover", (0, .092, .005), (.205, .055, .35), body_mat, .018, root)
        rounded_box("Handguard", (0, .012, .265), (.17, .12, .30), body_mat, .025, root)
        cylinder_between("Barrel", (0, .025, .37), (0, .025, .77), .027, STEEL, parent=root)
        cylinder_between("Muzzle brake", (0, .025, .73), (0, .025, .82), .044, STEEL, parent=root, radius2=.037)
        for z in (.74, .78, .82):
            rounded_box("Muzzle vent", (0, .052, z), (.065, .014, .012), DARK, .004, root)
        rounded_box("Stock", (0, .025, -.37), (.14, .14, .32), body_mat, .025, root)
        rounded_box("Butt pad", (0, .025, -.54), (.15, .16, .045), RUBBER, .015, root)
        rounded_box("Pistol grip", (0, -.17, -.075), (.095, .23, .12), DARK, .022, root).rotation_euler[0] = math.radians(-12)
        rounded_box("Trigger guard", (0, -.105, .07), (.115, .018, .105), STEEL, .02, root)
        rounded_box("Trigger", (0, -.12, .06), (.018, .048, .018), BRASS, .005, root)
        rounded_box("Magazine", (0, -.17, .09), (.13, .26, .12), DARK, .028, root).rotation_euler[0] = math.radians(-8)
        for z in (-.01, .04, .09, .14):
            rounded_box("Magazine ribs", (0, -.2, z), (.135, .012, .012), STEEL, .003, root)
        for side in (-1, 1):
            rounded_box("Receiver pins", (side*.113, .01, -.14), (.009, .022, .022), BRASS, .006, root)
        add_rail_and_sights(root)
        if kind == "Sniper_Rifle":
            cylinder_between("Optic tube", (0, .22, -.15), (0, .22, .22), .055, STEEL, parent=root)
            for z in (-.11, .18):
                cylinder_between("Optic ring", (0, .22, z-.025), (0, .22, z+.025), .082, STEEL, parent=root)
            sphere("Scope lens", (0, .22, .235), (.061, .061, .012), make_material("Optic | blue glass", (.08,.23,.31), .65,.15), root)
            rounded_box("Cheek rest", (0, .13, -.38), (.14,.075,.22), RUBBER, .02, root)
        elif kind == "Minigun":
            for i in range(6):
                angle = math.tau*i/6
                x, y = math.cos(angle)*.075, .025+math.sin(angle)*.075
                cylinder_between("Rotary barrel %d" % i, (x,y,.35), (x,y,.84), .018, STEEL, parent=root)
            cylinder_between("Barrel hub", (0,.025,.32), (0,.025,.48), .12, DARK, parent=root)
            rounded_box("Minigun top handle", (0,.20,-.02), (.20,.09,.16), DARK, .025, root)
        elif kind == "Shotgun":
            rounded_box("Shotgun pump", (0,-.045,.22), (.19,.09,.20), RUBBER, .02, root)
            cylinder_between("Shell tube", (0,-.11,.25), (0,-.11,.68), .035, STEEL, parent=root)
            for z in (.30,.39,.48,.57):
                cylinder_between("Shell band", (0,-.11,z-.008), (0,-.11,z+.008), .041, BRASS, parent=root)
    elif kind in ("Glock", "Desert_Eagle"):
        large = kind == "Desert_Eagle"
        width, height, length = ((.19,.17,.43) if large else (.16,.13,.36))
        rounded_box("Slide", (0,.04,.055), (width,height,length), STEEL, .035, root)
        rounded_box("Slide top serrations", (0,.13,-.04), (width*.88,.012,.12), DARK, .008, root)
        for side in (-1, 1):
            for i in range(5):
                rounded_box("Slide serration", (side*width*.49,.04,-.06+i*.025), (.009,.055,.009), DARK, .003, root)
        cylinder_between("Pistol barrel", (0,.03,.20), (0,.03,.38 if large else .34), .027, STEEL, parent=root)
        rounded_box("Pistol frame", (0,-.04,-.005), (width*.86,.10,length*.86), DARK, .025, root)
        grip = rounded_box("Textured pistol grip", (0,-.17,-.10), (width*.72,.23,.13), DARK, .025, root)
        grip.rotation_euler[0] = math.radians(-12)
        for i in range(5):
            rounded_box("Grip texture", (0,-.20,-.18+i*.033), (width*.74,.012,.012), STEEL, .003, root)
        rounded_box("Pistol trigger guard", (0,-.12,.07), (.085,.018,.09), STEEL, .018, root)
        rounded_box("Pistol trigger", (0,-.13,.055), (.014,.04,.014), BRASS, .004, root)
        rounded_box("Magazine base", (0,-.255,-.13), (.09,.018,.09), STEEL, .007, root)
        for side in (-1, 1):
            rounded_box("Slide release", (side*.10,-.01,-.07), (.018,.025,.055), BRASS, .005, root)
        rounded_box("Front sight", (0,.135,.19), (.025,.025,.018), STEEL, .005, root)
        rounded_box("Rear sight", (0,.135,-.12), (.055,.025,.018), STEEL, .005, root)
    elif kind == "RPG":
        cylinder_between("Launcher tube", (0,.02,-.35), (0,.02,.56), .115, DARK, vertices=32, parent=root, radius2=.10)
        cylinder_between("Muzzle rim", (0,.02,.50), (0,.02,.60), .14, STEEL, vertices=32, parent=root, radius2=.12)
        cylinder_between("Rocket nose", (0,.02,.56), (0,.02,.92), .085, BRASS, vertices=32, parent=root, radius2=.012)
        rounded_box("Launcher grip", (0,-.17,-.15), (.11,.18,.12), DARK, .025, root)
        rounded_box("Launcher trigger guard", (0,-.13,.01), (.08,.018,.10), STEEL, .015, root)
        rounded_box("RPG optic", (0,.17,-.20), (.13,.10,.18), STEEL, .025, root)
        for z in (-.31,-.23,-.15,-.07,.01):
            rounded_box("Tube grip rings", (0,.02,z), (.235,.018,.018), STEEL, .006, root)


def export_fbx(filepath):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=filepath, use_selection=True, object_types={'EMPTY','MESH'},
                             apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False,
                             axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
                             use_mesh_modifiers=True, path_mode='AUTO')


def build_viewmodel(kind):
    clear_scene()
    root = bpy.data.objects.new("ViewModel_" + kind, None)
    bpy.context.collection.objects.link(root)
    root.empty_display_type = 'PLAIN_AXES'
    add_fp_arms(root)
    add_weapon(root, kind)
    path = os.path.join(OUT_DIR, "ViewModel_" + kind + ".fbx")
    export_fbx(path)
    print("Exported", path)


def build_npc():
    clear_scene()
    root = bpy.data.objects.new("Sandbox_NPC", None)
    bpy.context.collection.objects.link(root)
    root.empty_display_type = 'PLAIN_AXES'
    # Silhouette is assembled from individually shaded, beveled pieces for a readable tactical character.
    cylinder_between("Left leg", (-.12,-.77,0), (-.12,-.13,0), .075, PANTS, parent=root, radius2=.105)
    cylinder_between("Right leg", (.12,-.77,0), (.12,-.13,0), .075, PANTS, parent=root, radius2=.105)
    rounded_box("Left boot", (-.12,-.79,.07), (.15,.11,.26), BOOT, .025, root)
    rounded_box("Right boot", (.12,-.79,.07), (.15,.11,.26), BOOT, .025, root)
    rounded_box("Field jacket torso", (0,.22,0), (.43,.57,.25), FABRIC, .08, root)
    rounded_box("Plate carrier vest", (0,.26,.14), (.38,.42,.09), VEST, .055, root)
    for side in (-1,1):
        rounded_box("Shoulder pad", (side*.24,.43,.015), (.14,.20,.20), VEST, .05, root)
        cylinder_between("NPC arm", (side*.25,.43,0), (side*.29,.02,.04), .065, FABRIC, parent=root, radius2=.05)
        rounded_box("Glove", (side*.29,-.015,.045), (.09,.10,.09), RUBBER, .025, root)
        for pouch in range(2):
            rounded_box("Vest magazine pouch", (side*(.085+pouch*.10),.17,.205), (.075,.14,.065), DARK, .018, root)
        rounded_box("Knee pad", (side*.12,-.45,.055), (.14,.15,.035), VEST, .025, root)
    rounded_box("Chest panel", (0,.36,.195), (.18,.11,.025), DARK, .012, root)
    for i in range(4):
        rounded_box("Chest webbing", (0,.13+i*.08,.20), (.34,.012,.012), FABRIC, .003, root)
    cylinder_between("Neck", (0,.48,0), (0,.56,0), .075, SKIN, parent=root)
    sphere("Head", (0,.67,0), (.14,.18,.13), SKIN, root)
    sphere("Helmet shell", (0,.79,0), (.16,.105,.15), DARK, root)
    rounded_box("Helmet brow", (0,.75,.105), (.25,.025,.055), STEEL, .012, root)
    for side in (-1,1):
        sphere("Ear", (side*.14,.66,0), (.035,.05,.04), SKIN, root)
        rounded_box("Boot lace %d" % side, (side*.12,-.75,.19), (.095,.008,.012), STEEL, .003, root)
    path = os.path.join(OUT_DIR, "Sandbox_NPC.fbx")
    export_fbx(path)
    print("Exported", path)


for weapon in ["AK_47", "Glock", "Desert_Eagle", "Sniper_Rifle", "RPG", "Minigun", "Shotgun"]:
    build_viewmodel(weapon)
build_npc()
print("Finished. Unity imports the FBX files automatically; wait for its asset import to complete.")
