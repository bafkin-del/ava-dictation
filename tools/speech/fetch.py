"""Download selected, pinned public assets. Never reads or transmits recordings."""
from pathlib import Path
import concurrent.futures, json, hashlib, subprocess, sys
import argparse

def verify(path,expected):
    if len(expected)==40:
        data=path.read_bytes()
        got=hashlib.sha1(f'blob {len(data)}\0'.encode()+data).hexdigest()
    else:
        with path.open('rb') as f:
            got=hashlib.file_digest(f,'md5' if len(expected)==32 else 'sha256').hexdigest()
    if got!=expected:raise ValueError(f'Checksum failed for {path.name}')

def fetch(item):
    path,url,digest=item
    p=Path(path).resolve()
    if not p.is_relative_to(Path.cwd().resolve()):raise ValueError(path)
    if p.exists():
        verify(p,digest)
        return
    if args.check:raise FileNotFoundError(p)
    p.parent.mkdir(exist_ok=True,parents=True)
    part=p.with_suffix(p.suffix+'.part')
    if part.is_symlink():raise ValueError('Unsafe temporary file')
    subprocess.run(['curl.exe','--retry','3','--retry-all-errors','--connect-timeout','20',
        '--max-time','1800','--proto','=https','--proto-redir','=https','-fsSL',url,'-o',str(part)],check=True)
    verify(part,digest)
    part.rename(p)

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('sets',nargs='+',choices=['perle','ney','small','givia','english','mix','lombalo','ney-test'])
    parser.add_argument('--check',action='store_true')
    args=parser.parse_args()
    pinned=json.loads(Path(__file__).with_name('sources.json').read_text())
    jobs=[(path,'https://huggingface.co/'+url,digest) for path,url,digest in pinned if path.split('/')[0] in args.sets and (not path.startswith('ney/data/test-') or 'test-00000-' in path)]
    if 'ney-test' in args.sets:
        jobs.extend((path,'https://huggingface.co/'+url,digest) for path,url,digest in pinned if path.startswith('ney/data/test-'))
    # Deduplicate the first shard when multiple collections are requested together.
    jobs=list(dict.fromkeys(jobs))
    if 'mix' in args.sets or 'lombalo' in args.sets:
        for path,url,digest in json.loads((Path(__file__).parent/'mix'/'public.json').read_text()):
            group='lombalo' if path.startswith('lombalo/') else 'mix'
            if group in args.sets:
                jobs.append(('round2/'+path,url,digest))
    if 'english' in args.sets:
        for name,digest in [('test-clean.tar.gz','32fa31d27d2e1cad72775fee3f4849a9'),('test-other.tar.gz','fb5a50374b501bb3bac4815ee91d3135')]:
            jobs.append((name,'https://www.openslr.org/resources/12/'+name,digest))
    with concurrent.futures.ThreadPoolExecutor(4) as pool:
        list(pool.map(fetch,jobs))
    print('Verified',len(jobs),'files')
