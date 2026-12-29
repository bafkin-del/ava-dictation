"""Synthetic training data from Hammseda CC0 prompts and Alifthi CC-BY 4.0 Persian TTS."""
import json,re,random,sys,hashlib,time
from pathlib import Path
import numpy as np, soxr
from piper_tts import PiperVoice,SynthesisConfig
import onnxruntime as ort
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from prepare import Writer
R=Path('round2')
def check(p,h):
    b=p.read_bytes()
    actual=hashlib.sha256(b).hexdigest() if len(h)==64 else hashlib.sha1(f'blob {len(b)}\0'.encode()+b).hexdigest()
    if h!=actual:raise ValueError(p)
def make(extend=False):
    pool=[]
    for name,_,digest in json.loads(Path(__file__).with_name('public.json').read_text()):
        p=R/name
        if name.startswith('tts/'):check(p,digest)
        if name.startswith('ham/') and name.endswith('.jsonl'):
            check(p,digest)
            pool.extend(json.loads(s) for s in p.read_text(encoding='utf8').splitlines())
    if extend:
        seen={json.loads(line)['prompt'] for line in (R/'synthetic/origins.jsonl').read_text().splitlines()}
        pool=[v for v in pool if v['id'] not in seen]
    rng=random.Random(8743 if extend else 8781)
    lo,hi=(6,28) if extend else (8,22)
    rng.shuffle(pool)
    voice=PiperVoice.load(R/'tts/model.onnx')
    options=ort.SessionOptions()
    options.intra_op_num_threads=3;options.inter_op_num_threads=1
    voice.session=ort.InferenceSession(str(R/'tts/model.onnx'),sess_options=options,providers=['CPUExecutionProvider'])
    # Approximate Persian-accented consonants and vowels on some of the speech.
    table=str.maketrans({'θ':'s','ð':'z','ɹ':'r','ɪ':'i','ʊ':'u','ʌ':'a','æ':'a','ɛ':'e','ɒ':'ɑ','ɔ':'o','ə':'e','ŋ':'nɡ','w':'v','ɜ':'e','ː':''})
    target=R/('expanded' if extend else 'synthetic')
    w=Writer(target)
    start=time.monotonic()
    with (target/'origins.jsonl').open('x') as out:
        for record in pool:
            t=record['text'].strip()
            if not (lo<=len(t.split())<=hi and re.search('[a-z]{3}',t) and re.search('[آ-ی]',t)) or re.search(r'[\d/<>@#_]',t):continue
            i=len(w.rows['train'])+len(w.rows['valid'])
            split='valid' if i%16==0 else 'train'
            sid=6 if split=='valid' else rng.randrange(6)
            adjusted=rng.random()<(.82 if extend else .75)
            config=SynthesisConfig(speaker_id=sid,length_scale=(rng.uniform(.77,.98) if extend else rng.uniform(.78,1.04)),noise_scale=.55,noise_w_scale=.65)
            chunks=[]
            for ph in voice.phonemize(t):
                if adjusted: ph=list(''.join(ph).translate(table))
                ids=voice.phonemes_to_ids(ph)
                if len(ids)>2:chunks.append(voice.phoneme_ids_to_audio(ids,config))
            if not chunks:continue
            x=soxr.resample(np.concatenate(chunks),22050,16000)
            if not np.isfinite(x).all() or not 32000<len(x)<320000 or np.abs(x).max()<.01:continue
            pcm=np.rint(x*(24576/np.abs(x).max())).astype('<i2')
            w.append(split,'SyntheticHammseda',t,pcm,['voice:'+str(sid),'prompt:'+record['id']])
            out.write(json.dumps(dict(id=w.rows[split][-1]['id'],prompt=record['id'],split=split,voice=sid,adjusted=adjusted))+'\n')
            if i%25==0:print(i,round(time.monotonic()-start,1),flush=True)
            if i==(511 if extend else 383):break
    w.finish()
if __name__=='__main__':
    import argparse
    parser=argparse.ArgumentParser()
    parser.add_argument('--extend',action='store_true',help='Use unused independent prompts after the first run')
    make(parser.parse_args().extend)
