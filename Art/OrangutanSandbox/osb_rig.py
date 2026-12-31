"""The skeleton for hand-made clips of the orangutan, and the way a clip gets into Unity.

The model has no bones: it is made of separate parts that OrangutanPose turns. This is a skeleton with a bone for every part, each at the
pivot of that part and with the same name, so that a clip can be made in Blender and played on those parts. Bone roll and the axes of a
bone do not matter in the game: it reads how far a bone is turned since the rest pose, in the space of the whole orangutan.

    blender -b --factory-startup --python build_batch.py -- rig          writes OrangutanRig.fbx, the skeleton in its rest pose
    blender -b --factory-startup --python build_batch.py -- clips        writes the clips of osb_clips.py, Orangutan@<Name>.fbx
    blender --factory-startup --python osb_rig.py -- work <file.blend> [Name]   a file to animate in: model on the skeleton, with that clip on it
    blender -b <file.blend> --python osb_rig.py -- export <Name>         writes the action on that skeleton as Orangutan@<Name>.fbx

A .blend stays on the machine of who works in it; only the .fbx is committed. Places and turns in this file are those of Unity: metres,
x to its right, y up, z ahead, the capsule stands on the origin.
"""
import json
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Matrix, Quaternion, Vector

V = Vector
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.environ.get("OSB_CLIPS") or os.path.join(os.path.dirname(os.path.dirname(HERE)), "Assets", "Games", "OrangutanSandbox", "Art", "Animation")
FPS = 60
ARMATURE = "OrangutanSkeleton"

# name: (parent, joint, end). CONTRACT_RIG.md has the same places.
BONES = {
    "Root": (None, (0, 0, 0), (0, 0, .2)),
    "Pelvis": ("Root", (0, .46, 0), (0, .63, 0)),
    "Belly": ("Pelvis", (0, .46, .05), (0, .60, .05)),              # how thick the pelvis is: only its scale is read, x and z
    "Chest": ("Pelvis", (0, .63, 0), (0, .89, 0)),
    "Head": ("Chest", (0, .89, 0), (0, 1.17, 0)),
    "Can": ("Root", (.25, .6, .3), (.25, .7, .3)),                  # what it holds: the middle of it, y through its lid
}
for tag, s in (("L", -1), ("R", 1)):
    BONES["UpperArm" + tag] = ("Chest", (s * .245, .80, 0), (s * .245, .50, 0))
    BONES["Forearm" + tag] = ("UpperArm" + tag, (s * .245, .50, 0), (s * .245, .19, 0))
    BONES["Hand" + tag] = ("Forearm" + tag, (s * .245, .19, 0), (s * .245, .05, 0))
    BONES["Thigh" + tag] = ("Pelvis", (s * .115, .45, 0), (s * .115, .245, 0))
    BONES["Shin" + tag] = ("Thigh" + tag, (s * .115, .245, 0), (s * .115, .085, 0))
    BONES["Foot" + tag] = ("Shin" + tag, (s * .115, .085, 0), (s * .115, .085, .12))

UPPER, FORE, THIGH, SHIN = .30, .31, .205, .16
WAIST = .63 - .46
SPACE_REST = {-1: None, 1: None}


# ---------------------------------------------------------------- Unity and Blender
def place(u):
    """A place or direction of Unity in Blender, where characters face -y."""
    return V((-u[0], -u[2], u[1]))


def turned(q):
    """A turn of Unity in Blender."""
    return Quaternion((q.w, q.x, q.z, -q.y))


def euler(x, y, z):
    """Quaternion.Euler of Unity, degrees: x nods forward, y turns to its right, z leans to its left."""
    x, y, z = (math.radians(a) for a in (x, y, z))
    return Quaternion((0, 1, 0), y) @ Quaternion((1, 0, 0), x) @ Quaternion((0, 0, 1), z)


def look(ahead, up):
    """Quaternion.LookRotation."""
    f = V(ahead).normalized()
    r = V(up).cross(f).normalized()
    u = f.cross(r)
    return Matrix(((r.x, u.x, f.x), (r.y, u.y, f.y), (r.z, u.z, f.z))).to_quaternion()


def side_of(wish, axis):
    s = V(wish) - axis * V(wish).dot(axis)
    if s.length < 1e-3:
        s = V((0, 0, 1)) - axis * axis.z
    return s.normalized()


def hanging(direction, front):
    """A part that hangs down at rest: along direction, its front to front. LimbIk.Hanging."""
    return look(side_of(front, direction), -direction)


def bend(root, end, hint, first, second):
    """Two bones from root to end, the joint between them towards hint."""
    to = end - root
    far = min(to.length, (first + second) * .999)
    along = to.normalized()
    cos = max(-1, min(1, (first * first + far * far - second * second) / (2 * first * far)))
    middle = along * (first * cos) + side_of(hint, along) * (first * math.sqrt(max(0, 1 - cos * cos)))
    return middle.normalized(), (along * far - middle).normalized()


for s in SPACE_REST:
    SPACE_REST[s] = look((0, -1, 0), (s, 0, 0))                     # hand space at rest: z to the fingers, y out of the back of the hand


# ---------------------------------------------------------------- the skeleton
def skeleton():
    """An armature in the rest pose."""
    data = bpy.data.armatures.new(ARMATURE)
    ob = bpy.data.objects.new(ARMATURE, data)
    bpy.context.scene.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT')
    for name, (parent, head, tail) in BONES.items():
        bone = data.edit_bones.new(name)
        bone.head, bone.tail, bone.roll = place(head), place(tail), 0
        bone.parent = data.edit_bones[parent] if parent else None
        bone.use_connect = False
    bpy.ops.object.mode_set(mode='OBJECT')
    for bone in ob.pose.bones:
        bone.rotation_mode = 'QUATERNION'
    return ob


class Pose:
    """One moment. Turns are since the rest pose and in the space of the orangutan, like OrangutanPose has them."""

    def __init__(self):
        self.hips = V((0, .46, 0))
        self.turn = {n: Quaternion() for n in BONES}
        self.extra = 0.0                                            # m that the back is longer
        self.belly = 1.0                                            # how thick it is, breathing
        self.can = V(BONES["Can"][1])
        self.at = {}

    def body(self):
        """Works out where the joints of the torso are."""
        p, c = self.turn["Pelvis"], self.turn["Chest"]
        self.at["Root"] = V((0, 0, 0))
        self.at["Pelvis"] = V(self.hips)
        self.at["Chest"] = self.at["Pelvis"] + p @ V((0, WAIST + self.extra * .5, 0)) + c @ V((0, self.extra * .5, 0))
        self.at["Head"] = self.at["Chest"] + c @ V((0, .26, 0))
        for tag, s in (("L", -1), ("R", 1)):
            self.at["UpperArm" + tag] = self.at["Chest"] + c @ V((s * .245, .17, 0))
            self.at["Thigh" + tag] = self.at["Pelvis"] + p @ V((s * .115, -.01, 0))
        self.turn["Belly"] = p.copy()
        self.at["Belly"] = self.at["Pelvis"] + p @ V((0, 0, .05))
        self.at["Can"] = V(self.can)

    def arm(self, tag, wrist, hint, hand):
        """hint: where the elbow goes. hand: turn of the hand in hand space, None hangs in line with the forearm."""
        s = -1 if tag == "L" else 1
        root = self.at["UpperArm" + tag]
        a, b = bend(root, V(wrist), V(hint), UPPER, FORE)
        # the inside of the elbow stays in the plane it bends in; taken from the hint alone it would turn right round where a bone points along that
        along = (V(wrist) - root).normalized()
        front = -side_of(hint, along)
        self.turn["UpperArm" + tag], self.turn["Forearm" + tag] = (hanging(c, along.rotation_difference(c) @ front) for c in (a, b))
        self.at["Forearm" + tag] = root + a * UPPER
        self.at["Hand" + tag] = root + a * UPPER + b * FORE
        self.turn["Hand" + tag] = hand @ SPACE_REST[s].inverted() if hand is not None else self.turn["Forearm" + tag].copy()

    def leg(self, tag, ball, toes):
        s = -1 if tag == "L" else 1
        way = euler(0, toes, 0)
        ankle = V(ball) + way @ V((0, .085, -.105))
        root = self.at["Thigh" + tag]
        a, b = bend(root, ankle, way @ V((s * .2, 0, 1)), THIGH, SHIN)
        self.turn["Thigh" + tag], self.turn["Shin" + tag] = hanging(a, (0, 0, 1)), hanging(b, (0, 0, 1))
        self.at["Shin" + tag] = root + a * THIGH
        self.at["Foot" + tag] = ankle
        self.turn["Foot" + tag] = way

    def put_on(self, ob, frame=None):
        """Sets the bones of the armature to this, with keys when a frame is given."""
        rest, now = {}, {}
        for name, (parent, _, _) in BONES.items():
            bone = ob.pose.bones[name]
            rest[name] = bone.bone.matrix_local
            now[name] = Matrix.LocRotScale(place(self.at[name]), turned(self.turn[name]) @ rest[name].to_quaternion(), None)
            local = (rest[parent].inverted() @ rest[name]) if parent else rest[name]
            moved = (now[parent].inverted() @ now[name]) if parent else now[name]
            loc, rot, _ = (local.inverted() @ moved).decompose()
            if frame is not None and bone.rotation_quaternion.dot(rot) < 0:
                rot = -rot
            bone.location, bone.rotation_quaternion = loc, rot
            bone.scale = (self.belly, 1, self.belly) if name == "Belly" else (1, 1, 1)
            if frame is not None:
                for path in ("location", "rotation_quaternion", "scale"):
                    bone.keyframe_insert(path, frame=frame)


# ---------------------------------------------------------------- to Unity
def write(ob, name, frames):
    """Only the skeleton, with the action on it when there are frames. Frame 0 shows the rest pose and is not part of the clip."""
    # its name is the start of the path of every curve: "OrangutanSkeleton.001" would move nothing in Unity
    ob.name = ob.data.name = ARMATURE
    if ob.name != ARMATURE:
        raise SystemExit("[clip] there is another object called " + ARMATURE + " in this file")
    os.makedirs(OUT, exist_ok=True)
    scene = bpy.context.scene
    scene.render.fps, scene.render.fps_base = FPS, 1
    scene.unit_settings.system, scene.unit_settings.scale_length = 'METRIC', 1
    if frames:
        scene.frame_start, scene.frame_end = 1, frames
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    path = os.path.join(OUT, name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'ARMATURE'}, axis_forward='-Z', axis_up='Y',
                             apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False,
                             add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X', use_armature_deform_only=False,
                             bake_anim=bool(frames), bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False,
                             bake_anim_force_startend_keying=True, bake_anim_step=1, bake_anim_simplify_factor=0)
    return path


def table(ob):
    """Every bone as Blender has it, for the check in Unity: joint and axes in Blender's space, metres, roll in degrees."""
    rows = {}
    for bone in ob.data.bones:
        m = bone.matrix_local
        rows[bone.name] = {"parent": bone.parent.name if bone.parent else "", "head": list(m.translation), "length": bone.length,
                           "roll": math.degrees(bone.AxisRollFromMatrix(m.to_3x3())[1]), "x": list(m.col[0][:3]), "y": list(m.col[1][:3]), "z": list(m.col[2][:3]),
                           "scale": list(m.to_scale())}
    return rows


def note(name, what):
    """Numbers for checks, only when somebody asks for them."""
    folder = os.environ.get("OSB_CLIP_NOTES")
    if folder:
        os.makedirs(folder, exist_ok=True)
        with open(os.path.join(folder, name + ".json"), "w") as f:
            json.dump(what, f, indent=1)


def build():
    ob = skeleton()
    note("rig_blender", table(ob))
    print("[build] " + write(ob, "OrangutanRig", 0))
    bpy.data.armatures.remove(ob.data)


# ---------------------------------------------------------------- for whoever animates
def dress(ob):
    """Hangs the parts of the model on the bones. Slow the first time: it builds the whole model."""
    import osb_actors
    import osb_core
    c = osb_core.collection("Orangutan")
    osb_actors.orangutan(c)
    for part in list(c.objects):
        if part.type != 'MESH':
            continue
        name = part.name.split(".")[0]
        bone = name if name in BONES else "Head" if name.startswith("Head") else "Hand" + name[-1] if name.startswith("HandOpen") else None
        if bone is None:
            continue
        at = part.matrix_world.copy()
        part.parent = None
        part.matrix_world = at
        world = part.matrix_world.copy()
        part.parent, part.parent_type, part.parent_bone = ob, 'BONE', bone
        part.matrix_world = world
        part.hide_render = name.startswith("HandOpen")
        part.hide_set(part.hide_render)
    bpy.context.view_layer.update()
    return c


def main(args):
    if args[0] == "export":
        ob = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
        action = ob.animation_data.action
        first, last = (int(round(f)) for f in action.frame_range)
        first = max(first, 1)
        bpy.context.scene.frame_set(0)
        if first != 1:
            raise SystemExit("[clip] the action starts at frame %d. Let it start at frame 1; frame 0 is the rest pose." % first)
        print("[clip] " + write(ob, "Orangutan@" + args[1], last))
    elif args[0] == "work":
        bpy.ops.wm.read_factory_settings(use_empty=True)
        import osb_clips
        ob = skeleton()
        dress(ob)
        if len(args) > 2:
            osb_clips.put(ob, args[2])
        bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args[1]))
        print("[clip] " + os.path.abspath(args[1]))


if __name__ == "__main__" and "--" in sys.argv:
    main(sys.argv[sys.argv.index("--") + 1:])
