"""Rebuilds models without opening Blender's window:

    blender -b --factory-startup --python build_batch.py -- actors level

Names after "--" are the modules to build (osb_<name>.py, each with a build() function). "textures" repaints the textures.
Nothing is read from or saved to a .blend, so several of these can run next to each other.
"""
import importlib
import os
import sys
import time

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.edit.use_global_undo = False
if not hasattr(bpy.ops.export_scene, "fbx"):
    import addon_utils
    addon_utils.enable("io_scene_fbx")
import osb_core

for name in sys.argv[sys.argv.index("--") + 1:]:
    t = time.time()
    if name == "textures":
        osb_core.make_textures()
    else:
        importlib.import_module("osb_" + name).build()
    print("[build] %s done in %.1f s" % (name, time.time() - t), flush=True)
