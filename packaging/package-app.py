"""Package public application files and an existing Windows runtime, never user data."""
import argparse
import io
import json
import pathlib
import tarfile

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--runtime-root', type=pathlib.Path, required=True)
parser.add_argument('--output', type=pathlib.Path)
args = parser.parse_args()
repo = pathlib.Path(__file__).resolve().parent.parent
runtime = args.runtime_root.resolve()
output = (args.output or repo / 'releases/latest/Kuanyan-data.tar').resolve()
for name in ['node', 'python', 'ollama', 'models']:
    if not (runtime / name).is_dir():
        parser.error(f'Missing runtime directory: {name}')
files = ['tool', 'licenses', '.openai/hosting.json', 'dist', '浏览器助手',
         '款研.exe', '退出款研.exe', '款研.html', '启动选款工具.cmd', '启动HTML版.cmd',
         '停止工具.cmd', 'start.ps1', 'stop.ps1', '使用说明.txt',
         'THIRD_PARTY_NOTICES.txt', 'brands-seed.json', 'package.json', 'package-info.json']
for name in files:
    if not (repo / name).exists():
        parser.error(f'Missing {name}; run packaging/build-windows.ps1 first')

def clean(info):
    path = pathlib.PurePosixPath(info.name)
    if path.is_absolute() or '..' in path.parts:
        raise ValueError('Unsafe archive path')
    if any(part in {'.local-data', 'edge-session', '__pycache__'} for part in path.parts):
        return None
    if path.suffix in {'.log', '.pyc'} or path.name.startswith('.env') or path.name in {'Cookies', 'Login Data'}:
        return None
    return info

output.parent.mkdir(parents=True, exist_ok=True)
with tarfile.open(output, 'w:gz', compresslevel=1, dereference=True) as archive:
    for name in files:
        if name == 'package-info.json':
            metadata = json.loads((repo / name).read_text(encoding='utf-8-sig'))
            metadata.update(distribution='windows-installer', modelWeightsIncluded=True,
                            privateDataIncluded=False, browserSessionIncluded=False)
            data = json.dumps(metadata, ensure_ascii=False, indent=2).encode('utf-8')
            info = archive.gettarinfo(str(repo / name), arcname=name)
            info.size = len(data)
            archive.addfile(info, io.BytesIO(data))
        else:
            archive.add(repo / name, arcname=name, filter=clean)
    for name in ['node', 'python', 'ollama', 'models']:
        archive.add(runtime / name, arcname=f'.ai-runtime/{name}', filter=clean)
print(output)
