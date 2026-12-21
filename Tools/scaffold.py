"""Create the initial Unity text assets and deterministic GUIDs. Existing scene and prefab edits are preserved."""
from pathlib import Path
from hashlib import md5

base=Path('Assets/CampusAccessibility')
def guid(path):
    return md5(Path(path).as_posix().encode()).hexdigest()

def create(path,content):
    path=Path(path)
    path.parent.mkdir(parents=True,exist_ok=True)
    if not path.exists():
        path.write_text(content.strip()+'\n',encoding='utf8')

def root(name,components,layer=0):
    links='\n'.join(f'  - component: {{fileID: {n}}}' for n in [4000]+components)
    return f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1 &1000
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
{links}
  m_Layer: {layer}
  m_Name: {name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &4000
Transform:
  m_ObjectHideFlags: 0
  m_GameObject: {{fileID: 1000}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {{fileID: 0}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
"""

app=guid(base/'Scripts/Core/CampusApp.cs')
scenes=['MainMenu','DemoCampus','GaussianSplattingTest','RealCampus','PhysicsTestLab']
build="""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1045 &1
EditorBuildSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Scenes:
"""
for name in scenes:
    path=base/'Scenes'/(name+'.unity')
    create(path,root(name,[114000])+f"""--- !u!114 &114000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_GameObject: {{fileID: 1000}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {app}, type: 3}}
  m_Name:
  m_EditorClassIdentifier:
  mode: {name}
--- !u!1660057539 &9223372036854775807
SceneRoots:
  m_ObjectHideFlags: 0
  m_Roots:
  - {{fileID: 4000}}
""")
    build+=f'  - enabled: 1\n    path: {path.as_posix()}\n    guid: {guid(path)}\n'
create('ProjectSettings/EditorBuildSettings.asset',build+'  m_configObjects: {}')
for item in ['Wheelchair/Chair','Doors/Door','Ramps/Ramp','Elevators/Gate','Furniture/Desk','Obstacles/Threshold']:
    chair=item.endswith('/Chair')
    shape=root(item.split('/')[-1],[6500] if chair else [6500,3300,2300],10 if chair else 8 if 'Ramp' in item else 9)
    shape+="""--- !u!65 &6500
BoxCollider:
  m_ObjectHideFlags: 0
  m_GameObject: {fileID: 1000}
  m_Material: {fileID: 0}
  m_IsTrigger: 0
  m_Enabled: 1
  serializedVersion: 3
  m_Size: {x: 1, y: 1, z: 1}
  m_Center: {x: 0, y: 0, z: 0}
"""
    if not chair:
        shape+="""--- !u!33 &3300
MeshFilter:
  m_ObjectHideFlags: 0
  m_GameObject: {fileID: 1000}
  m_Mesh: {fileID: 10202, guid: 0000000000000000e000000000000000, type: 0}
--- !u!23 &2300
MeshRenderer:
  m_ObjectHideFlags: 0
  m_GameObject: {fileID: 1000}
  m_Enabled: 1
  m_CastShadows: 1
  m_ReceiveShadows: 1
  m_RenderingLayerMask: 1
  m_Materials:
  - {fileID: 10303, guid: 0000000000000000f000000000000000, type: 0}
  m_SortingLayerID: 0
  m_SortingOrder: 0
"""
    create(base/'Resources/Prefabs'/(item+'.prefab'),shape)
layers=['Default','TransparentFX','Ignore Raycast','','Water','UI','','','CampusGround','CampusSolid','Wheelchair']+['']*21
create('ProjectSettings/TagManager.asset',"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!78 &1
TagManager:
  serializedVersion: 2
  tags: []
  layers:
"""+''.join('  - '+l+'\n' for l in layers)+"""  m_SortingLayers:
  - name: Default
    uniqueID: 0
    locked: 0
  m_RenderingLayers:
  - Default""")
for folder in [Path('Assets'),Path('Packages/edu.campus.splat')]:
    for p in list(folder.rglob('*')):
        if p.suffix=='.meta' or p.name=='package.json':continue
        imp={'.cs':'MonoImporter','.prefab':'PrefabImporter','.asmdef':'AssemblyDefinitionImporter',
             '.json':'TextScriptImporter','.bytes':'TextScriptImporter','.shader':'ShaderImporter','.mat':'NativeFormatImporter'}.get(p.suffix,'DefaultImporter')
        extra='folderAsset: yes\n' if p.is_dir() else ''
        create(str(p)+'.meta',f'fileFormatVersion: 2\nguid: {guid(p)}\n{extra}{imp}:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: ')
