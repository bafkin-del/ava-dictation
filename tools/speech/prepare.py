"""Make split-safe 16 kHz training cuts. No automatic upload, pseudo-labeling or test selection."""
from pathlib import Path
import argparse, csv, hashlib, io, json, random, re, math, subprocess, functools
import numpy as np
import soundfile as sf
import soxr

def normalize(audio):
    data,sr=sf.read(audio,dtype='float32')
    if data.ndim==2:
        data=data.mean(axis=1)
    if sr!=16000:
        data=soxr.resample(data,sr,16000)
    if not np.isfinite(data).all() or not (1600<=len(data)<=480000):
        raise ValueError('Use finite speech cuts between 0.1 and 30 seconds')
    return np.rint(np.clip(data,-1,32767/32768)*32768).astype('<i2')

class Writer:
    def __init__(self,directory):
        self.base=Path(directory).resolve()
        self.base.mkdir(parents=True,exist_ok=False)
        self.rows={'train':[],'valid':[]}
        self.group={}
        self.seconds={'train':0.,'valid':0.}

    def append(self,split,source,text,data,groups):
        if split not in self.rows or not text.strip():
            raise ValueError('Missing split or transcript')
        digest=hashlib.sha256(data.tobytes()).hexdigest()
        key='pcm:'+digest
        if key in self.group:
            raise ValueError('Duplicate recording')
        groups=list(groups)+[key,'words:'+re.sub(r'\W','',text.casefold())]
        for tag in groups:
            if self.group.setdefault(tag,split)!=split:
                raise ValueError('Recording, session or transcript crosses splits')
        out=self.base/(digest+'.wav')
        sf.write(out,data,16000,subtype='PCM_16')
        self.rows[split].append(dict(audio=str(out),text=text.strip(),id=digest,source=source))
        self.seconds[split]+=len(data)/16000

    def finish(self):
        for split,rows in self.rows.items():
            if not rows:
                raise ValueError('Both train and validation must contain audio')
            with (self.base/(split+'.jsonl')).open('x',encoding='utf8') as out:
                for record in rows:
                    out.write(json.dumps(record,ensure_ascii=False)+'\n')
            print(split,len(rows),'seconds',round(self.seconds[split],1),flush=True)

def public(source,writer):
    import pyarrow.parquet as pq
    for part,split,cap in [('train','train',7200),('validation','valid',360)]:
        path=next(source.glob(part+'-00000-*.parquet'))
        table=pq.ParquetFile(path)
        # Balance repeated speakers without using test scores to pick any clip.
        by_speaker={}
        for batch in table.iter_batches(batch_size=64):
            for row in batch.to_pylist():
                if row['text'].strip() and .5<=row['duration']<=20:
                    by_speaker.setdefault(row['speaker_id'],[]).append(row)
        rng=random.Random(8781)
        for group in by_speaker.values():rng.shuffle(group)
        while by_speaker and writer.seconds[split]<cap:
            for speaker in list(by_speaker):
                r=by_speaker[speaker].pop()
                if not by_speaker[speaker]:del by_speaker[speaker]
                text=r['text'].strip()
                if 'words:'+re.sub(r'\W','',text.casefold()) in writer.group:continue
                data=normalize(io.BytesIO(r['audio']['bytes']))
                if 'pcm:'+hashlib.sha256(data.tobytes()).hexdigest() in writer.group:continue
                writer.append(split,'Neyshekar',text,data,['speaker:'+str(speaker)])
                if writer.seconds[split]>=cap:break
        print(part,'speakers',sum(k.startswith('speaker:') and v==split for k,v in writer.group.items()),flush=True)

@functools.lru_cache(maxsize=1)
def decoder():
    tool=Path(__file__).resolve().parents[2]/'runtime'/'ava-audio.exe'
    with tool.open('rb') as f:
        if hashlib.file_digest(f,'sha256').hexdigest()!='3256173f3f8bffd7df12227c68adf68025edb1832273a9530688a7bb1ed8edec':
            raise ValueError('Unverified Ava audio decoder')
    return tool

def memo(path,start,end):
    try:
        begin,finish=map(float,(start,end))
    except (ValueError,TypeError) as error:
        raise ValueError('StartSeconds and EndSeconds required for long notes and M4A') from error
    if not (math.isfinite(begin) and math.isfinite(finish) and begin>=0 and .1<=finish-begin<=30):
        raise ValueError('Use a reviewed 0.1 to 30 second range')
    trim=f'aresample=16000,atrim=start_sample={round(begin*16000)}:end_sample={round(finish*16000)}'
    flags=['-f','mov','-enable_drefs','0'] if path.suffix.lower()=='.m4a' else ['-f','wav']
    run=subprocess.run([decoder(),'-nostdin','-hide_banner','-xerror','-loglevel','error',
        '-protocol_whitelist','file',*flags,'-i',path,'-af',trim,
        '-vn','-sn','-dn','-ac','1','-ar','16000','-f','s16le','pipe:1'],
        capture_output=True,timeout=60)
    if run.returncode or len(run.stdout)%2:raise ValueError('Unreadable local audio')
    data=np.frombuffer(run.stdout,dtype='<i2')
    if not 1600<=len(data)<=480000 or abs(len(data)-round((finish-begin)*16000))>16:
        raise ValueError(f'Requested cut is outside the recording ({len(data)} samples available)')
    return data

def private(manifest,writer):
    """Only manually reviewed, separately consented, local Persian-led training and validation cuts."""
    with manifest.open(encoding='utf-8-sig',newline='') as f:
        for r in csv.DictReader(f):
            if r['TrainingConsent']!='yes' or r['Verified']!='yes' or r['Split'] not in writer.rows:
                raise ValueError('Held-out, unverified or nonconsenting data cannot enter training')
            if not all(r[k].strip() for k in ['Session','Group','Text','Audio']) or r['Language']!='fa':
                raise ValueError('Missing session, paraphrase group or Persian training label')
            requested=Path(r['Audio'])
            if requested.drive or requested.is_absolute() or '..' in requested.parts:
                raise ValueError('Use relative paths inside the approved folder')
            audio=(manifest.parent/requested).resolve()
            if audio.suffix.lower() not in ('.wav','.m4a') or not audio.is_relative_to(manifest.parent.resolve()) or str(audio).startswith('\\\\'):
                raise ValueError('Choose WAV or M4A in the private manifest directory')
            if any(re.search(r'(?i)ava[-_ ]?[abh](?![a-z])',value) for value in (audio.stem,r['Session'],r['Group'])):
                raise ValueError('Keep diagnostic and test notes out of training')
            start,end=r.get('StartSeconds'),r.get('EndSeconds')
            data=memo(audio,start,end) if audio.suffix.lower()=='.m4a' or start or end else normalize(audio)
            writer.append(r['Split'],'private',r['Text'],data,
                ['session:'+r['Session'].strip().casefold(),'group:'+r['Group'].strip().casefold(),'file:'+str(audio).casefold()])

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('source',type=Path)
    parser.add_argument('output',type=Path)
    parser.add_argument('--reviewed-private',action='store_true')
    a=parser.parse_args()
    w=Writer(a.output)
    (private if a.reviewed_private else public)(a.source,w)
    w.finish()
