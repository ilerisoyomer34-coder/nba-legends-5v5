"""
OYUNCU HUMANOID MODELI - Blender Python Script
Headless çalıştırma: blender --background --python 05_create_player.py

Üretir:
  - Assets/Models/Player.fbx

Tasarım notu: Fotogerçekçi yüz/lisanslı görsel YOK (telif ve "right of publicity"
riskinden kaçınmak için). Stilize, arcade tarzı (NBA Jam benzeri) blok-figür.
Tek bir referans model (H_REF = 2.00m) üretilir; oyuncuya özgü boy farkı Unity
tarafında prefab'a uniform scale uygulanarak elde edilir (PlayerData.heightMeters / H_REF).

Takım rengi / numara da Unity'de runtime'da uygulanır:
  - M_Jersey, M_Shorts  -> MaterialPropertyBlock ile takım rengine boyanır.
  - NumberAnchor_Front / NumberAnchor_Back -> üstüne TextMeshPro 3D numara child'ı eklenir.

Eksen kuralı: Diğer modellerle (Court/Hoop/Ball) birebir aynı export ayarı
(axis_forward='-Z', axis_up='Y'). Bu projede Blender Y -> Unity -Z, Blender Z -> Unity Y
eşlemesi kullanılıyor (BasketballSceneBuilder.cs / NBASceneBuilder.cs ile uyumlu).
Karakterin önü (göğüs/numara) Blender -Y yönüne bakacak şekilde modellenir;
böylece Unity'de transform.forward (+Z) ile hizalanır.
"""

import bpy
import os

PROJECT_ROOT = "/Users/ILERISOY/NBA-Legends-5v5"
MODELS_DIR = os.path.join(PROJECT_ROOT, "Assets", "Models")
os.makedirs(MODELS_DIR, exist_ok=True)

H_REF = 2.00  # referans boy (metre); Unity'de oyuncuya göre scale edilir

# ─── ÖLÇÜLER (metre, H_REF'e göre tasarlandı) ────────────────────────────────
FOOT_H = 0.08
LOWER_LEG_H = 0.46
UPPER_LEG_H = 0.46
PELVIS_H = 0.10
TORSO_WAIST_H = 0.25
TORSO_CHEST_H = 0.37
NECK_H = 0.04
HEAD_R = 0.12

CHEST_W, CHEST_D = 0.42, 0.24
WAIST_W, WAIST_D = 0.32, 0.20
PELVIS_W, PELVIS_D = 0.34, 0.22

UPPER_ARM_LEN, UPPER_ARM_R = 0.32, 0.055
LOWER_ARM_LEN, LOWER_ARM_R = 0.28, 0.045
HAND_R = 0.065

UPPER_LEG_R = 0.09
LOWER_LEG_R = 0.07
FOOT_W, FOOT_D = 0.14, 0.26


def clear_scene():
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete()
    for block in list(bpy.data.meshes):
        if block.users == 0:
            bpy.data.meshes.remove(block)


def setup_units():
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1.0


def make_material(name, color, metallic=0.0, roughness=0.5):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs['Base Color'].default_value = (*color, 1.0)
    bsdf.inputs['Metallic'].default_value = metallic
    bsdf.inputs['Roughness'].default_value = roughness
    return mat


def assign_material(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def add_box(name, loc, size, parent=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = (size[0] / 2, size[1] / 2, size[2] / 2)
    bpy.ops.object.transform_apply(scale=True)
    if parent is not None:
        obj.parent = parent
    return obj


def add_cylinder(name, loc, radius, depth, parent=None, verts=12):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    bpy.ops.object.shade_smooth()
    if parent is not None:
        obj.parent = parent
    return obj


def add_sphere(name, loc, radius, parent=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=radius, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    bpy.ops.object.shade_smooth()
    if parent is not None:
        obj.parent = parent
    return obj


def add_empty(name, loc, parent=None, rotation=(0, 0, 0)):
    bpy.ops.object.empty_add(type='PLAIN_AXES', location=loc, radius=0.05)
    obj = bpy.context.active_object
    obj.name = name
    obj.rotation_euler = rotation
    if parent is not None:
        obj.parent = parent
    return obj


def build_player():
    mat_jersey = make_material("M_Jersey", (0.85, 0.85, 0.85), roughness=0.55)
    mat_shorts = make_material("M_Shorts", (0.80, 0.80, 0.80), roughness=0.55)
    mat_skin = make_material("M_Skin", (0.68, 0.50, 0.37), roughness=0.6)
    mat_shoes = make_material("M_Shoes", (0.10, 0.10, 0.10), roughness=0.4)

    root = bpy.data.objects.new("Player_Root", None)
    bpy.context.collection.objects.link(root)

    # ── Ayaklar / bacaklar (yerden yukarı) ──
    foot_z = FOOT_H / 2
    lower_leg_z = FOOT_H + LOWER_LEG_H / 2
    knee_z = FOOT_H + LOWER_LEG_H
    upper_leg_z = knee_z + UPPER_LEG_H / 2
    pelvis_bottom_z = knee_z + UPPER_LEG_H
    pelvis_z = pelvis_bottom_z + PELVIS_H / 2
    pelvis_top_z = pelvis_bottom_z + PELVIS_H

    leg_x = PELVIS_W / 2 - UPPER_LEG_R - 0.02

    legs = {}
    for side, sign in (("L", 1), ("R", -1)):
        x = leg_x * sign
        foot = add_box(f"Foot_{side}", (x, -0.04, foot_z), (FOOT_W, FOOT_D, FOOT_H), parent=root)
        assign_material(foot, mat_shoes)
        lower_leg = add_cylinder(f"LowerLeg_{side}", (x, 0, lower_leg_z), LOWER_LEG_R, LOWER_LEG_H, parent=root)
        assign_material(lower_leg, mat_skin)
        upper_leg = add_cylinder(f"UpperLeg_{side}", (x, 0, upper_leg_z), UPPER_LEG_R, UPPER_LEG_H, parent=root)
        assign_material(upper_leg, mat_shorts)
        legs[side] = (foot, lower_leg, upper_leg)

    pelvis = add_box("Pelvis", (0, 0, pelvis_z), (PELVIS_W, PELVIS_D, PELVIS_H), parent=root)
    assign_material(pelvis, mat_shorts)

    # ── Gövde (bel + göğüs, hafif daralan iki kutu) ──
    waist_z = pelvis_top_z + TORSO_WAIST_H / 2
    waist = add_box("Torso_Waist", (0, 0, waist_z), (WAIST_W, WAIST_D, TORSO_WAIST_H), parent=root)
    assign_material(waist, mat_shorts)

    chest_z = pelvis_top_z + TORSO_WAIST_H + TORSO_CHEST_H / 2
    chest = add_box("Torso_Chest", (0, 0, chest_z), (CHEST_W, CHEST_D, TORSO_CHEST_H), parent=root)
    assign_material(chest, mat_jersey)

    torso_top_z = pelvis_top_z + TORSO_WAIST_H + TORSO_CHEST_H

    # numara ankorları (göğüs ön/arka yüzeyi, karakterin önü -Y yönü)
    number_z = chest_z + 0.04
    anchor_front = add_empty("NumberAnchor_Front", (0, -CHEST_D / 2 - 0.001, number_z), parent=root,
                              rotation=(1.5708, 0, 0))
    anchor_back = add_empty("NumberAnchor_Back", (0, CHEST_D / 2 + 0.001, number_z), parent=root,
                             rotation=(1.5708, 0, 3.14159))

    # ── Boyun + kafa ──
    neck_z = torso_top_z + NECK_H / 2
    neck = add_cylinder("Neck", (0, 0, neck_z), 0.06, NECK_H, parent=root)
    assign_material(neck, mat_skin)

    head_z = torso_top_z + NECK_H + HEAD_R
    head = add_sphere("Head", (0, 0, head_z), HEAD_R, parent=root)
    assign_material(head, mat_skin)
    head_top = add_empty("HeadTop", (0, 0, head_z + HEAD_R), parent=root)

    # ── Kollar (omuzdan başlar) ──
    shoulder_z = torso_top_z - 0.06
    shoulder_x = CHEST_W / 2 + UPPER_ARM_R + 0.01

    hands = {}
    for side, sign in (("L", 1), ("R", -1)):
        x = shoulder_x * sign
        upper_arm_z = shoulder_z - UPPER_ARM_LEN / 2
        upper_arm = add_cylinder(f"UpperArm_{side}", (x, 0, upper_arm_z), UPPER_ARM_R, UPPER_ARM_LEN, parent=root)
        assign_material(upper_arm, mat_jersey)

        elbow_z = shoulder_z - UPPER_ARM_LEN
        lower_arm_z = elbow_z - LOWER_ARM_LEN / 2
        lower_arm = add_cylinder(f"LowerArm_{side}", (x, 0, lower_arm_z), LOWER_ARM_R, LOWER_ARM_LEN, parent=root)
        assign_material(lower_arm, mat_skin)

        hand_z = elbow_z - LOWER_ARM_LEN - HAND_R * 0.6
        hand = add_sphere(f"Hand_{side}", (x, 0, hand_z), HAND_R, parent=root)
        assign_material(hand, mat_skin)
        hands[side] = hand

    # Topu tutma/dripling noktası: sağ el, hafif önde
    hand_r_z = hands["R"].location[2]
    ball_anchor = add_empty("BallAnchor", (-shoulder_x, -0.18, hand_r_z), parent=root)

    return root, {
        "anchor_front": anchor_front,
        "anchor_back": anchor_back,
        "head_top": head_top,
        "ball_anchor": ball_anchor,
        "total_height": head_z + HEAD_R,
    }


def export_fbx(filepath):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=filepath,
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        object_types={'MESH', 'EMPTY'},
        use_mesh_modifiers=True,
        mesh_smooth_type='FACE',
        add_leaf_bones=False,
        bake_anim=False,
    )


def main():
    clear_scene()
    setup_units()
    root, refs = build_player()
    out_path = os.path.join(MODELS_DIR, "Player.fbx")
    export_fbx(out_path)
    print(f"[OK] Player export edildi: {out_path}")
    print(f"     Toplam yükseklik (referans): {refs['total_height']:.3f} m (hedef H_REF={H_REF})")


if __name__ == "__main__":
    main()
