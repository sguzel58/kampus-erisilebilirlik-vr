"""Offline repository checks. Does not simulate Unity, compile shaders or test VR."""
from pathlib import Path
import hashlib
import re
import json

base=Path('Assets/CampusAccessibility')
cfg=Path('ProjectSettings/EditorBuildSettings.asset').read_text()
refs={}
for folder in (Path('Assets'),Path('Packages/edu.campus.splat')):
    for f in folder.rglob('*'):
        if f.suffix in ('.json','.asmdef'):
            json.loads(f.read_text(encoding='utf8'))
        if f.name=='package.json' or f.suffix=='.meta':continue
        meta=Path(str(f)+'.meta')
        guid=re.search(r'guid: ([0-9a-f]{32})',meta.read_text()).group(1)
        assert guid not in refs,guid
        refs[guid]=f
scenes=list((base/'Scenes').glob('*.unity'))
assert len(scenes)==5
for f in scenes:
    scene=f.read_text()
    assert 'mode: '+f.stem in scene
    assert f.as_posix() in cfg
    script=re.search('m_Script: .*guid: ([a-z0-9]+)',scene).group(1)
    assert refs[script]==base/'Scripts/Core/CampusApp.cs'
    guid=re.search('guid: ([0-9a-f]+)',Path(str(f)+'.meta').read_text()).group(1)
    assert 'path: '+f.as_posix()+'\n    guid: '+guid in cfg
prefabs=list(base.rglob('*.prefab'))
assert len(prefabs)==6
for f in prefabs:
    model=f.read_text()
    assert 'BoxCollider:' in model
    if f.stem!='Chair':assert 'MeshRenderer:' in model and 'MeshFilter:' in model
out=base/'Resources/Flat.bytes'
blob=out.read_bytes()
assert blob==Path('Survey/Flat/trained.ply').read_bytes()
header,raw=blob.split(b'end_header\n',1)
metrics=json.loads(Path('Survey/Flat/metrics.json').read_text())
assert len(raw)==metrics['gaussians']*header.count(b'property float ')*4
assert metrics['final_train_mse']<metrics['initial_train_mse']
print(len(refs),'unique asset IDs,',len(scenes),'scenes,',len(prefabs),'prefabs')
print('PLY SHA256',hashlib.sha256(blob).hexdigest())
print('OK')
