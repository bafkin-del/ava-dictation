"""Build the strictly separated public speech evaluation manifests. Run in the private data directory."""
import csv, io, re, hashlib, json, tarfile, sys, random, wave, collections, difflib
from pathlib import Path
import pyarrow.parquet as pq, soundfile as sf, numpy as np, soxr
base=Path('corpus')
base.mkdir(exist_ok=True)
splits=collections.defaultdict(list)
checks=set()
def save(split,kind,idx,source,ref):
    ref=ref.strip()
    x,sr=sf.read(source,dtype='float32')
    if x.ndim==2:x=x.mean(axis=1)
    if sr!=16000:x=soxr.resample(x,sr,16000)
    pcm=(np.clip(x,-1,0.999969)*32768).round().astype('<i2').tobytes()
    digest=hashlib.sha256(pcm).hexdigest()
    if digest in checks:return
    checks.add(digest)
    name=kind+'-'+str(idx)
    with wave.open(str(base/(name+'.wav')),'wb') as f:
        f.setparams((1,2,16000,0,'NONE','not compressed'));f.writeframes(pcm)
    (base/(name+'.txt')).write_text(ref,encoding='utf-8')
    splits[split].append([name+'.wav',name+'.txt','en' if kind.startswith('en') else 'fa',''])
def export(split):
    with (base/(split+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.writer(f);w.writerow(['Audio','Reference','Language','Critical']);w.writerows(splits[split])
    print(split,len(splits[split]),flush=True)
if 'fa' in sys.argv:
    d=Path('perle/data/persian_english')
    entries=list(map(json.loads,(d/'metadata.jsonl').read_text(encoding='utf-8').splitlines()))
    if len(entries)!=300:raise ValueError('Check the pinned Perle metadata')
    random.Random(6031).shuffle(entries)
    accepted=['برای saving money باید یه budget ماهانه داشته باشی و از خریدهای impulse خودداری کنی']
    for row in entries:
        ref=row['transcript']
        norm=' '.join(re.findall(r'\w+',ref.lower()))
        if any(difflib.SequenceMatcher(None,norm,t).ratio()>=.89 for t in accepted):continue
        accepted.append(norm)
        save('mixdev' if len(accepted)<=51 else 'mixtest','mix',Path(row['file_name']).stem,d/row['file_name'],ref)
    for s in ['mixdev','mixtest']:export(s)
    groups=set()
    for part,size in [('validation',50),('test',150)]:
        path=next(Path('ney/data').glob(part+'*.parquet'))
        rows=pq.ParquetFile(path).read().to_pylist()
        ids=set(r['speaker_id'] for r in rows)
        if groups.intersection(ids):raise ValueError('Speaker overlap')
        groups|=ids
        random.Random(1782).shuffle(rows)
        split='fadev' if part=='validation' else 'fatest'
        for row in rows[:size]:save(split,'fa',row['id'],io.BytesIO(row['audio']['bytes']),row['text'])
        print(part,len(rows),'speakers',len(ids));export(split)
    splits['dev']=splits['mixdev']+splits['fadev'];export('dev')
    splits['final-fa']=splits['mixtest']+splits['fatest'];export('final-fa')
if 'en' in sys.argv:
    for k in ('clean','other'):
        with tarfile.open('test-'+k+'.tar.gz','r|gz') as t:
            refs,clips={},{}
            for m in t:
                if not m.isfile():continue
                if m.name.endswith('.trans.txt'):
                    for l in t.extractfile(m).read().decode().splitlines():
                        a,b=l.split(' ',1);refs[a]=b
                elif m.name.endswith('.flac'):
                    clips[Path(m.name).stem]=t.extractfile(m).read()
            order=sorted(clips);random.Random(6809).shuffle(order)
            for i in order[:100]:save('en'+k,'en'+k,i,io.BytesIO(clips[i]),refs[i])
            export('en'+k)
    splits['entest']=splits['enclean']+splits['enother'];export('entest')
