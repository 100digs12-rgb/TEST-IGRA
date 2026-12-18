"""Eight orthographic passes, including a shell separation study for each model."""
import sys,bpy,gpu,math,json,html
import numpy as np
from pathlib import Path
from mathutils import Matrix,Vector
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from view.gpu_tools import program,preserve_state,Target,code
from view.geometry import Palette,loops,faces,readprop
from view.render import Inputs
from game.data import BASE,L
from blueprints import records,REF
from models.surface import png
from export import reveal,save_json
FOLDER=BASE/'Review'/'Models'
SIZE=400
def shader():
    return program('sheets',Inputs,[('VEC3','N'),('VEC3','tileV'),('VEC4','surf')],[('MAT4','mvp'),('VEC4','light')],[('FLOAT_2D','atlas')],"""
void main(){
    gl_Position=mvp*vec4(pointIn,1.);
    N=normalIn;
    tileV=coordIn.xyz;
    surf=matIn;
}""",code('world.frag').split('vec3 sheen')[0]+"""
void main(){
    vec3 n=normalize(N);
    vec3 c=albedo(int(tileV.z+.5),tileV.xy);
    if (surf.w<0.) c=vec3(.02,.53,.78)*(-surf.w);
    vec3 key=normalize(light.xyz+vec3(-.72,-.34,1.3));
    float brightness=.24+.65*max(0.,dot(n,key))+.24*max(0.,dot(n,light.xyz))+.19*n.z;
    vec3 col=c*(brightness+min(1.6,surf.y))+.23*surf.x*pow(max(0.,dot(n,key)),32.);
    col=pow(max(col,vec3(0.)),vec3(.4545));
    if (light.w>.5)outColor=vec4(.98,.88,.69,1.);
    else outColor=vec4(col,max(.28,surf.z));
}""")

def children(o):
    return [c for c in o.children_recursive if c.type in ('MESH','FONT') and
            not (o.name=='Seeker' and (c.hide_render or any(g.hide_render for g in c.users_collection)))]

def local_meshes(root,dg,palette):
    chunks=[];pivots=[]
    for o in children(root):
        evaluated=o.evaluated_get(dg)
        me=evaluated.to_mesh()
        values=loops(me,palette,0)
        if values:
            data,index=values
            local=root.matrix_world.inverted()@evaluated.matrix_world
            transform=np.array(local.to_3x3(),'f')
            data['pointIn']=data['pointIn']@transform.T+np.array(local.translation,'f')
            data['normalIn']=data['normalIn']@np.linalg.inv(transform)
            chunks.append(values)
            # Move shells as whole solids. A face or a UV seam never splits a piece.
            ids=np.arange(len(me.vertices))
            edges=readprop(me.edges,'vertices',2,'i')
            for step in range(60):
                last=ids.copy()
                p,q=ids[edges].T
                np.minimum.at(ids,p,q);np.minimum.at(ids,q,p)
                ids=ids[ids]
                if np.array_equal(last,ids):break
            labels=ids[readprop(me.loops,'vertex_index',1,'i')]
            points=data['pointIn']
            low=np.full((len(ids),3),np.inf,'f')
            high=-low
            np.minimum.at(low,labels,points);np.maximum.at(high,labels,points)
            pivots.append((low[labels]+high[labels])*.5)
        evaluated.to_mesh_clear()
    return chunks,pivots

def shot(target,sh,atlas,pts,draw,d,mask,span=0):
    eye=Vector(d).normalized()
    x=Vector((0,0,1)).cross(eye).normalized()
    y=eye.cross(x).normalized()
    mat=np.array([x,y,-eye],'f')
    view=pts@mat.T
    low=view.min(axis=0);high=view.max(axis=0)
    width=high-low
    scale=1.79/max(width[0],width[1],.001,span)
    viewmat=np.eye(4,dtype='f')
    viewmat[:3,:3]=mat
    viewmat[:3,3]=-(low+high)*.5
    viewmat[:2,:]*=scale
    viewmat[2,:]*=1.86/max(.001,width[2])
    with target.draw((.076,.086,.129,1.) if mask else (.142,.162,.213,1.)):
        sh.bind()
        sh.uniform_sampler('atlas',atlas)
        sh.uniform_float('mvp',Matrix(viewmat))
        sh.uniform_float('light',(*eye,float(mask)))
        gpu.state.face_culling_set('NONE')
        for j,batch in enumerate(draw):
            if batch:
                if j:gpu.state.blend_set('ALPHA')
                batch.draw(sh)
    return target.pixels()[:,:,:3]

def sheet(o,dg,pal,atlas,target,sh):
    chunks,pivots=local_meshes(o,dg,pal)
    pts=np.concatenate([data['pointIn'] for data,index in chunks])
    draw=faces(chunks)
    dirs=[(0,-1,.0),(1,0,.0),(0,1,.0),(.72,-1,.436),(.72,-1,.436)]
    if o.name in ('Carpet','coin0','juice0','juice1','juice2','juice3','juice4','meal0','meal1','meal2'):
        dirs[3]=dirs[4]=(.201,-.49,1.)
    longest=np.ptp(pts,axis=0).max()
    imgs=[shot(target,sh,atlas,pts,draw,d,i==4,longest if i<3 else 0) for i,d in enumerate(dirs)]
    for im in imgs:assert np.std(im)>6.,o.name
    strip=np.concatenate(imgs,axis=1)
    for i in range(1,len(imgs)):strip[:,i*SIZE-1:i*SIZE+1]=(22,23,33)
    png(FOLDER/(o.name+'.png'),strip)
    study=[shot(target,sh,atlas,pts,draw,(0,-.00001,q),False,longest) for q in (1,-1)]
    centre=.5*(pts.max(0)+pts.min(0))
    for (v,idx),p in zip(chunks,pivots):v['pointIn']+=.73*(p-centre)
    exploded=np.concatenate([v['pointIn'] for v,idx in chunks])
    study.append(shot(target,sh,atlas,exploded,faces(chunks),(.652,-1,.46),False))
    strip=np.concatenate(study,axis=1)
    for i in (1,2):strip[:,i*SIZE-1:i*SIZE+1]=(22,23,33)
    png(FOLDER/'Angles'/(o.name+'.png'),strip)
    return {'size_m':[round(float(t),5) for t in np.ptp(pts,axis=0)],'bottom_m':round(float(pts[:,2].min()),5),
            'parts':len(chunks),'triangles':sum(len(f) for v,f in chunks)}
def get_record(key):
    k={'ChairR':'ChairL','Target1':'Target0'}.get(key,key)
    for family,items in {'Bowl':['soup','bowl','meal'],'Bottle':['potion','empty','juice','cork'],
        'Coin':['coin'],'Hands':['hand'],'Spirit':['spirit'],'Soul':['soul'],'Gem':['gem'],
        'Blank':['blank'],'Charms':['relic']}.items():
        if any(key.startswith(prefix) for prefix in items):k=family
    return next(row for row in records if row[0]==k)
def gallery(stats):
    output=['''<!doctype html><html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Таверна · Обзор моделей</title><style>
*{box-sizing:border-box}body{margin:0 auto 6em;max-width:1800px;padding:2vw;background:#13121c;color:#f6ead1;font:16px/1.53 Segoe UI,sans-serif}
header{margin:3vw 0} h1,h2{font-family:Georgia,serif;color:#ffcc77}h1{font-size:clamp(34px,4vw,70px);margin:0;line-height:1.04}
h2{font-size:23px;margin:0} small{color:#c3b0a7;letter-spacing:1px}a{color:#73d8cf}nav{display:flex;flex-wrap:wrap;gap:.45em;margin:1.6em 0}
nav a{font-size:14px;text-decoration:none;padding:.2em .7em;border:1px solid #49414a;border-radius:4px}
a:hover{color:white;background:#382c3b}article{padding:1.5em 0;border-top:1px solid #58433d}
.row{display:grid;grid-template-columns:22fr 78fr;gap:12px;align-items:center;margin-top:1em}
.row img{width:100%;display:block;max-height:23vw;object-fit:contain}
.labels{display:grid;grid-template-columns:repeat(5,1fr);text-align:center;font-size:13px;color:#c3b0a7}
details{padding:.52em 0;max-width:980px}summary{cursor:pointer;color:#76ddce}details img{width:100%;margin-top:.7em}
aside{display:flex;justify-content:space-between;align-items:center;gap:1em}p{margin:.5em 0}code{color:#9fe0c8}
@media(max-width:850px){.row{display:block}.row img{max-height:45vw}.labels{font-size:10px}aside{display:block}article{padding:1em 0}}
</style><header id="top"><small>БАЗА &nbsp; / &nbsp; ПРОВЕРКА ГЕОМЕТРИИ</small><h1>Таверна и арсенал</h1>
<p>Слева полный лист проекта, справа модель в нейтральном свете. Нажмите на изображение для просмотра в полном размере.
Фасад, профиль, тыл, вид сверху и снизу показаны в едином масштабе для каждой модели. Три четверти и силуэт вписаны отдельно.
Размеры даны в метрах по локальным осям X, Y, Z. В разборке цельные детали разнесены от центра для осмотра.</p>
<p><a href="Обзор.html">Обзор проекта</a> &nbsp; · &nbsp; <a href="Обзор.mp4">Первый этаж</a> &nbsp; · &nbsp;
<a href="Арсенал.mp4">Арсенал и стрельбище</a> &nbsp; · &nbsp; <a href="../Карточки.md">Открыть карточки</a></p></header>''']
    output.append('<nav>'+''.join(f'<a href="#{key}">{key}</a>' for key in stats)+'</nav>')
    for idx,(key,row) in enumerate(stats.items()):
        _,title,ref,extra,shape,anchor,animation,check=get_record(key)
        link='../../../Концепт/ТЕСТ-Игра/Референсы/'+ref+'.png'
        assert (FOLDER.parent/link).is_file()
        sizes=' × '.join(f'{v:.3f}'.replace('.',',') for v in row['size_m'])
        output.append(f'''<article id="{key}"><aside><h2>{idx+1:02d} · {title} <small>{key}</small></h2>
        <span>{sizes} м &nbsp; · &nbsp; {row['triangles']:,} тр. &nbsp; · &nbsp; <a href="#top">Наверх</a></span></aside>
        <p>{shape}. {anchor}.</p>
        <div class="row"><a href="{link}"><img src="{link}" loading="lazy" alt="Рисунок проекта"></a>
        <div><a href="Models/{key}.png"><img src="Models/{key}.png" loading="lazy" alt="Модель {key}"></a>
        <div class="labels"><span>Фасад</span><span>Профиль</span><span>Тыл</span><span>Три четверти</span><span>Силуэт</span></div></div></div>
        <p><small>ПРОВЕРКА</small> &nbsp; {check}.</p>
        <details><summary>Сверху, снизу и в разборке</summary><a href="Models/Angles/{key}.png">
        <img src="Models/Angles/{key}.png" loading="lazy" alt="{key} сверху, снизу и в разборке"></a></details></article>''')
    (FOLDER.parent/'Модели.html').write_text('\n'.join(output)+'</html>',encoding='utf8')
def main():
    FOLDER.mkdir(exist_ok=True,parents=True)
    (FOLDER/'Angles').mkdir(exist_ok=True)
    reveal()
    gpu.init()
    scene=bpy.context.scene
    dg=bpy.context.evaluated_depsgraph_get()
    roots=[o for o in scene.objects if o.name==o.get('module') or o.name=='Seeker']
    pal=Palette()
    for o in roots:
        for c in children(o):
            for m in c.data.materials:
                if m:pal.add(m)
    atlas=pal.finish()
    with preserve_state():
        sh=shader()
        target=Target(SIZE,SIZE,'RGBA8',True)
        result={o.name:sheet(o,dg,pal,atlas,target,sh) for o in roots}
    save_json(FOLDER.parent/'dimensions.json',result)
    gallery(result)
    print('SHEETS',len(result),flush=True)
if __name__=='__main__':main()
