"""Detail geometry in the same units as models.form. Reuses its metric primitives and palette."""
import bpy
import bmesh
from mathutils import Matrix, Vector
from models.form import Part, I, uv, split_twists
from models.surface import material


class Cut(Part):
    # Accumulate in rest coordinates before appending to the existing moving part.
    def __init__(self,name):
        self.name=name
        self.v=[];self.f=[];self.m=[]
        self.matrix=I;self.shift=Vector()

    def mesh_data(self,wardrobe=False):
        data=bpy.data.meshes.new(self.name)
        data.from_pydata(self.v,[],self.f)
        data.update(calc_edges=True)
        for k in dict.fromkeys(self.m):
            data.materials.append(bpy.data.materials[k] if wardrobe else material(k))
        lookup={k:i for i,k in enumerate(dict.fromkeys(self.m))}
        for p,m in zip(data.polygons,self.m):p.material_index=lookup[m]
        split_twists(data)
        uv(data)
        if wardrobe:
            layer=data.uv_layers.active
            layer.name='Surface'
            for p in data.polygons:
                row=max(2,min(7,round(4.7+2.25*p.normal.z-1.3*p.normal.y-.55*p.normal.x)))
                for j in p.loop_indices:
                    u,v=layer.uv[j].vector
                    layer.uv[j].vector=((.25+u*.44)%1,(row+.49+.47*max(-1,min(1,v)))/8)
        return data

    def attach(self,part,rig=None,joint=None):
        if not self.v:return
        me=self.mesh_data(wardrobe=rig is not None and rig.name=='Seeker')
        obj=bpy.data.objects.new(self.name,me)
        part.users_collection[0].objects.link(obj)
        if rig:
            obj.parent=rig
            obj.vertex_groups.new(name=joint).add(list(range(len(me.vertices))),1.,'REPLACE')
            obj.modifiers.new('Skin weights','ARMATURE').object=rig
            obj['joint']=joint
        else:obj.parent=part
        return obj

    def join(self,obj,joint=None):
        # Sharing a palette and the original draw call keeps each rigid part inexpensive.
        if not self.v:return
        base=obj.data
        assert base.shape_keys is None and base.uv_layers.active
        added=self.mesh_data()
        added.uv_layers.active.name=base.uv_layers.active.name
        lut=[]
        for m in added.materials:
            idx=base.materials.find(m.name)
            if idx<0:
                idx=len(base.materials)
                base.materials.append(m)
            lut.append(idx)
        bm=bmesh.new()
        bm.from_mesh(base)
        first=len(bm.verts)
        face=len(bm.faces)
        bm.from_mesh(added)
        bm.faces.ensure_lookup_table()
        for i in range(face,len(bm.faces)):
            f=bm.faces[i]
            f.material_index=lut[f.material_index]
        bm.to_mesh(base)
        bm.free()
        base.update()
        if joint:
            g=obj.vertex_groups.get(joint) or obj.vertex_groups.new(name=joint)
            g.add(list(range(first,len(base.vertices))),1,'REPLACE')
        bpy.data.meshes.remove(added)


def pivot(parent,name,at):
    ob=bpy.data.objects.new(parent.name+'.'+name,None)
    parent.users_collection[0].objects.link(ob)
    ob.parent=parent
    ob.location=at
    ob.empty_display_size=.04
    return ob
