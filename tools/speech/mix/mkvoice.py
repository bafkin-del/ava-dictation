"""Training-only synthesis. Powered by tiny-ava (Mehdi Allahyari / OncillaAI) https://huggingface.co/mehdi-hf/tiny-ava CC BY 4.0."""
from mktext import words,read,en,P
import numpy as np,onnxruntime as ort,soxr
from pathlib import Path
import sys,hashlib,time,random,re,json
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from prepare import Writer
def checked(path,sha):
    if hashlib.sha256(path.read_bytes()).hexdigest()!=sha:raise ValueError(path)
    return path
model=checked(P/'tts/tiny-ava-v2.onnx','ee49d4f51882cd7acbcd28ce7ace570e47897018d03db410b6b883bcc818bed2')
cmu=checked(Path('cmu-cmudict.dict'),'81917843c7f44ce2b094ac63873c2c7a4cf802040792c455ba3ca406891c3d22')
dictionary={}
for row in cmu.read_text(encoding='utf8').splitlines():
    key,*phones=row.split('#',1)[0].split()
    dictionary[key]=phones
dictionary.update(remix='R IY1 M IH2 K S'.split(),smoothie='S M UW1 DH IY0'.split())
symbols=json.loads(checked(P/'tts/tiny-ava-v2.json','a7dbdd2752ca4052431d2bd4bfb710f0decc8095b435c78893f8a0f64e70ea8c').read_text(encoding='utf8'))['symbols']
fa=json.loads(Path(__file__).with_name('fa-phones.json').read_text(encoding='utf8'))
FA=dict(zip('aAeoiupbtdkgq?fvszSZxhCjmn lry'.replace(' ',''),'a ɑ e o i u p b t d k ɡ q ʔ f v s z ʃ ʒ x h tʃ dʒ m n l r j'.split()))
EN=dict(zip('AA AE AH AO AW AY B CH D DH EH ER EY F G HH IH IY JH K L M N NG OW OY P R S SH T TH UH UW V W Y Z ZH'.split(),
    'ɑː æ ʌ ɔː aʊ aɪ b tʃ d ð ɛ ɜː eɪ f ɡ h ɪ iː dʒ k l m n ŋ oʊ ɔɪ p ɹ s ʃ t θ ʊ uː v w j z ʒ'.split()))
accent={'θ':'s','ð':'z','ɹ':'r','ɪ':'i','ʊ':'u','ʌ':'a','æ':'a','ɛ':'e','ɚ':'e','ɜː':'e','ɔː':'o','ɑː':'ɑ','ə':'e','w':'v','iː':'i','uː':'u','oʊ':'o'}
def seq(text,iran):
    tokens=[1]; stress=[0]
    def push(sym,s=0):
        tokens.append(symbols.index(sym));stress.append(s)
    def space():
        if len(tokens)>1:push('<sp>')
    for part in words(text):
        if en(part):
            for token in part.lower().split():
                space()
                for phone in dictionary[token]:
                    name=phone.rstrip('012')
                    s=int(phone[-1]) if name!=phone else 0
                    symbol={'AH0':'ə','ER0':'ɚ'}.get(phone,EN[name])
                    push(accent.get(symbol,symbol) if iran else symbol,s)
        else:
            phones=fa[part].replace('mikan','mikon').replace('sh','S').replace('kh','x').replace('sare1','sar-e').replace('guS kani','guS koni').replace('Cek kani','Cek koni').replace('barim','berim').replace('ru-ye kAmel','ro kAmel')
            for token in phones.split():
                space()
                dst=token.split('-')[0]
                v=max((i for i,c in enumerate(dst) if c in 'aAeoiu'),default=-1)
                for i,c in enumerate(token.replace('-','')):
                    push(FA[c],2 if i>=len(dst) and c=='e' else int(i==v))
    push('.');push('<eos>')
    if len(tokens)>512:raise ValueError('Too long')
    return np.array([tokens],np.int64),np.array([stress],np.int64)
def main():
    opt=ort.SessionOptions();opt.intra_op_num_threads=3;opt.inter_op_num_threads=1
    sess=ort.InferenceSession(str(model),sess_options=opt,providers=['CPUExecutionProvider'])
    rows=read()
    rng=random.Random(8781)
    rng.shuffle(rows)
    for _,_,text in rows:seq(text,True)
    writer=Writer(P/'spoken')
    start=time.monotonic()
    with (P/'spoken/origins.jsonl').open('x') as out:
        for i,(group,split,text) in enumerate(rows):
            use_accent=rng.random()<.57
            ids,st=seq(text,use_accent)
            sid=0 if split=='train' else 2
            def rand(a,b):return np.array([rng.uniform(a,b)],np.float32)
            x,dur=sess.run(None,dict(tokens=ids,stress=st,voice=np.array([sid],np.int64),speed=rand(.98,1.19),pitch_shift=rand(-.10,.055),pitch_range=rand(.96,1.14)))
            x=soxr.resample(x[0],24000,16000)
            if np.max(np.abs(x))<.003 or len(x)<24000 or len(x)>400000 or not np.isfinite(x).all():raise ValueError('Invalid audio')
            pcm=np.rint(x*(24576/np.abs(x).max())).astype('<i2')
            writer.append(split,'Everyday',text,pcm,['voice:'+str(sid),'template:'+str(group)])
            out.write(json.dumps(dict(id=writer.rows[split][-1]['id'],split=split,template=group,accent=use_accent,voice=sid))+'\n')
            if i%50==0:print(i,round(time.monotonic()-start,1),len(x)/16000,flush=True)
    writer.finish()
if __name__=='__main__':main()
