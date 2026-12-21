"""CPU SfM for a new output folder. Flat uses a rectilinear crop of each equirectangular image."""
import argparse
from pathlib import Path
import numpy as np
from PIL import Image
import pycolmap as pc

parser = argparse.ArgumentParser()
parser.add_argument("root", type=Path)
parser.add_argument("--flat", type=Path)
args = parser.parse_args()
root = args.root
photos = root / 'images'
reader = pc.ImageReaderOptions()
model = 'SIMPLE_RADIAL'
if args.flat:
    photos.mkdir(parents=True, exist_ok=True)
    y, x = np.mgrid[:1000, :1440] + .5
    x, y = (x-720)/485, (y-500)/485
    u = .71 + np.arctan(x)/(2*np.pi)
    v = .5 + np.arctan2(y, np.hypot(1,x))/np.pi
    for path in sorted(args.flat.glob('*.JPG')):
        im = np.asarray(Image.open(path).convert('RGB'))
        crop = im[(v*len(im)).astype(int), (u*im.shape[1]).astype(int)]
        Image.fromarray(crop).save(photos / path.name, quality=96)
    reader.camera_params = '485,720,500'
    model = 'SIMPLE_PINHOLE'
db = str(root/'features.db')
if Path(db).exists():
    raise FileExistsError('Use a fresh output directory')
sparse = root/'sparse'
sparse.mkdir()
pc.extract_features(db, str(photos), camera_mode=pc.CameraMode.SINGLE,
                    camera_model=model, reader_options=reader, device=pc.Device.cpu)
pc.match_exhaustive(db, device=pc.Device.cpu)
opts = pc.IncrementalPipelineOptions()
opts.ba_refine_focal_length = not args.flat
opts.ba_refine_extra_params = not args.flat
maps = pc.incremental_mapping(db, str(photos), str(sparse), options=opts)
if not maps:
    raise RuntimeError('No reconstruction')
best = max(maps, key=lambda i: maps[i].num_reg_images())
print(best, maps[best].summary())
if not args.flat:
    pc.undistort_images(str(root/'undistorted'), str(sparse/str(best)), str(photos))
