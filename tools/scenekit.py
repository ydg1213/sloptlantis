"""Writes boss scenes as text. Shared by make_zone1_scenes.py and make_zone24_scenes.py; run from the project folder."""
import numpy as np
from PIL import Image
A='assets/sprites/boss/'; sz=lambda f:Image.open(A+f+'.png').size
def alpha(f): return np.array(Image.open(A+f+'.png'))[...,3]>0
q=lambda *l:'PackedStringArray('+', '.join(f'"{x}"' for x in l)+')'
P=lambda s:f'NodePath("{s}")'
def frames(path,files_anims,file,n):
    w,h=sz(file); w//=n
    o=['[gd_resource type="SpriteFrames" format=3]\n',f'[ext_resource type="Texture2D" path="res://{A}{file}.png" id="0"]\n']
    o+=[f'[sub_resource type="AtlasTexture" id="f{k}"]\natlas = ExtResource("0")\nregion = Rect2({k*w}, 0, {w}, {h})\n' for k in range(n)]
    an=[]
    for name,ks,fps in files_anims:
        an.append('{\n"frames": ['+', '.join(f'{{\n"duration": 1.0,\n"texture": SubResource("f{k}")\n}}' for k in ks)+f'],\n"loop": true,\n"name": &"{name}",\n"speed": {fps}\n}}')
    open(path,'w').write('\n'.join(o)+'\n[resource]\nanimations = ['+', '.join(an)+']\n')
    return w,h
def scene(path,ids,subs,N): open(path,'w').write('[gd_scene format=3]\n\n'+'\n'.join(ids)+'\n\n'+'\n'.join(subs)+'\n'+'\n'.join(N))
class S:
    def __init__(s): s.ids={}; s.N=[]
    def e(s,kind,path,i): s.ids[i]=f'[ext_resource type="{kind}" path="res://{path}" id="{i}"]'
    def sc(s,*names):
        for n in names: s.e('Script',f'scripts/{"components" if n=="HealthComponent" else "boss"}/{n}.cs',n)
    def node(s,name,typ,parent,script=None,paths=(),**k):
        h=f'[node name="{name}" type="{typ}"'+(f' parent="{parent}"' if parent else '')+(' node_paths=PackedStringArray('+', '.join(f'"{p}"' for p in paths)+')' if paths else '')+']'
        s.N.append(h+'\n'+(f'script = ExtResource("{script}")\n' if script else '')+''.join(f'{a} = {b}\n' for a,b in k.items()))
    def bar(s):
        s.node('Screen','CanvasLayer','.',layer=2)
        s.node('BossBar','Control','Screen','BossBar',('NameLabel',),visible='false',layout_mode=3,anchors_preset=5,anchor_left=0.5,anchor_right=0.5,offset_left=-130.0,offset_top=30.0,offset_right=130.0,offset_bottom=37.0,mouse_filter=2,NameLabel=P('Name'))
        s.node('Name','Label','Screen/BossBar',offset_left=0.0,offset_top=-21.0,offset_right=260.0,offset_bottom=-3.0,**{'theme_override_colors/font_outline_color':'Color(0, 0, 0, 1)','theme_override_constants/outline_size':4,'theme_override_font_sizes/font_size':12},horizontal_alignment=1)
    def root(s,name,phase):
        s.node(name,'Node2D',None,'BossFight',('Phases','Bar'),ArenaSize='Vector2(480, 192)',Phases=f'[{P(phase)}]',Bar=P('Screen/BossBar'),Speaker='""')
