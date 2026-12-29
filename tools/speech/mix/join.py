"""Create reproducible artificial bilingual training and validation examples from public training splits."""
import io, json, re, random, hashlib, sys
from pathlib import Path
import pyarrow.parquet as pq, numpy as np, soundfile as sf
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from prepare import Writer
R=Path('round2')
rng=random.Random(8781)
def parquet(name,digest):
    file=R/(name+'.parquet')
    with file.open('rb') as f:
        if hashlib.file_digest(f,'sha256').hexdigest()!=digest:raise ValueError(name)
    return pq.ParquetFile(file)
def read(x):
    samples,sr=sf.read(x,dtype='float32')
    if sr!=16000 or samples.ndim!=1: raise ValueError('Expected 16 kHz mono')
    return samples
def trim(x):
    if not np.isfinite(x).all():raise ValueError('Nonfinite recording')
    peak=np.max(np.abs(x))
    if peak<.003:raise ValueError('Silent recording')
    idx=np.flatnonzero(np.abs(x)>.025*peak)
    x=x[max(0,idx[0]-640):idx[-1]+641].copy()
    if len(x)<1280:raise ValueError('Too short')
    x*=min(.85/peak,.085/(np.sqrt(np.mean(x*x))+1e-6))
    ramp=np.linspace(0,1,112,dtype='float32')
    x[:112]*=ramp;x[-112:]*=ramp[::-1]
    return x
def english():
    f=parquet('aligned','c85b0d96853d139666b811f66ff36743fbdd8e8657ec1f40c66d3bb9231d476f')
    speakers=sorted({s.split('-')[0] for s in f.read(columns=['id'])['id'].to_pylist()})
    rng.shuffle(speakers)
    hold=set(speakers[:25])
    seen=set()
    pool={'train':[],'valid':[]}
    for batch in f.iter_batches(32,columns=['id','subset','audio','words']):
        for row in batch.to_pylist():
            if row['subset']!='train-clean-100':raise ValueError('Unexpected split')
            sp=row['id'].split('-')[0]
            key='valid' if sp in hold else 'train'
            if len(pool[key])>=(560 if key=='train' else 60):continue
            w=row['words']
            sizes=[1,2,2,3]
            size=rng.choice(sizes)
            slots=list(range(len(w)-size+1))
            rng.shuffle(slots)
            for i in slots:
                words=w[i:i+size]
                text=' '.join(k['word'] for k in words)
                if text in seen or not re.fullmatch('[a-z]+( [a-z]+)*',text) or max(len(k['word']) for k in words)<5:continue
                if any(k['end']-k['start']<.10 for k in words):continue
                a,b=words[0]['start'],words[-1]['end']
                if not .34<=b-a<=2.4:continue
                x=read(io.BytesIO(row['audio']['bytes']))[max(0,int(16000*a)-120):int(16000*b)+120]
                pool[key].append((text,trim(x),'Libri:'+row['id'],['libri:'+sp]))
                seen.add(text)
                break
    f=parquet('mswc','b45cf922db1fd3d94ccd2e52d1cbae3db8affbe3ea36b1152db9f61e48457ce0')
    used=set()
    for batch in f.iter_batches(64):
        for row in batch.to_pylist():
            word=row['keyword'];sp=row['speaker_id']
            if not row['is_valid'] or not sp or word in seen or sp in used or not re.fullmatch('[a-z]{5,}',word):continue
            try:x=trim(read(io.BytesIO(row['audio']['bytes'])))
            except ValueError:continue
            used.add(sp);seen.add(word)
            pool['train'].append((word,x,'MSWC:'+word,['mswc:'+sp]))
            if len(used)>=45:break
        if len(used)>=45:break
    for v in pool.values():rng.shuffle(v)
    return pool
def persian(split):
    rows=[json.loads(line) for line in Path('trainset',split+'.jsonl').read_text(encoding='utf8').splitlines()]
    rng.shuffle(rows)
    for row in sorted(rows,key=lambda r:len(r['text'].split())>10):
        p=Path(row['audio']).resolve()
        if p.parent!=Path('trainset').resolve() or row['source']!='Neyshekar':raise ValueError('Unexpected source')
        x=read(p)
        if hashlib.sha256((x*32768).astype('<i2').tobytes()).hexdigest()!=row['id']:raise ValueError('Modified cut')
        yield row['text'].strip(),trim(x),'Ney:'+row['id'],['ney:'+row['id']]
def create():
    pool=english()
    writer=Writer(R/'joined')
    with (R/'joined/origins.jsonl').open('x',encoding='utf8') as out:
        for split,n in [('train',400),('valid',32)]:
            fa=iter(persian(split));en=iter(pool[split])
            for i in range(n):
                plan=rng.choice(['fef','fef','fefe','efe','fe','ef','fef']) if i%5 else 'f'
                parts=[next(fa if lang=='f' else en) for lang in plan]
                sounds=[np.zeros(800,dtype='f')]
                for _,samples,_,_ in parts:
                    sounds.extend([samples,np.zeros(rng.randint(80,1400),dtype='f')])
                text=' '.join(t if j==len(parts)-1 else t.rstrip('.!?،؛؟') for j,(t,*_) in enumerate(parts))
                data=np.rint(np.concatenate(sounds)*32768).astype('<i2')
                groups=[item for *_,gs in parts for item in gs]
                writer.append(split,'PublicJoin',text,data,groups)
                out.write(json.dumps(dict(split=split,plan=plan,parts=[p[2] for p in parts],id=writer.rows[split][-1]['id']))+'\n')
    writer.finish()
if __name__=='__main__':create()
