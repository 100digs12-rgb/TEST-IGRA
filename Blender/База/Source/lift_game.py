"""Export an isolated Windows cabin without the static dial of the original Blender demo."""
import sys
from pathlib import Path
import bpy
import bmesh

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from export import BASE, I, fbx, fonts, reveal


def remove_demo_dial(obj):
    # Keep whole islands only. The cabin beam is immediately behind the dial.
    mesh = bmesh.new()
    mesh.from_mesh(obj.data)
    chosen = []
    seen = set()
    for v in mesh.verts:
        if v in seen:
            continue
        island = [v]
        seen.add(v)
        for item in island:
            for edge in item.link_edges:
                other = edge.other_vert(item)
                if other not in seen:
                    island.append(other)
                    seen.add(other)
        if all(abs(p.co.x) < 1.04 and .25 < p.co.y < .59 and 2.13 < p.co.z < 3.19 for p in island):
            chosen.extend(island)
    count = len(chosen)
    print("Cabin dial vertices", count, "of", len(mesh.verts))
    assert 100 < count < len(mesh.verts) // 5
    assert max(p.co.z for p in chosen) > 3.08
    assert min(p.co.x for p in chosen) < -.75 and max(p.co.x for p in chosen) > .75
    bmesh.ops.delete(mesh, geom=chosen, context='VERTS')
    mesh.to_mesh(obj.data)
    mesh.free()


if __name__ == '__main__':
    assert bpy.app.background and bpy.context.scene.get('base_build')
    reveal()
    fonts()
    root = bpy.context.scene.objects['Lift']
    root.matrix_basis = I
    remove_demo_dial(bpy.context.scene.objects['Lift.Cabin.Geo'])
    objects = [root] + [o for o in root.children_recursive if o.type in ('MESH', 'ARMATURE', 'EMPTY')]
    assert len(objects) == 24
    path = BASE.parents[1] / 'Unity' / 'Assets' / 'Art' / 'Models' / 'Lift.fbx'
    print('Cabin export', path, fbx(path, objects))
    # Never write the source scene.
