"""Offline Persian Whisper Small decoder adaptation. Outputs a private, unpromoted candidate."""
import os
os.environ.update(HF_HUB_OFFLINE='1',TRANSFORMERS_OFFLINE='1',HF_HUB_DISABLE_TELEMETRY='1',
                  TOKENIZERS_PARALLELISM='false',WANDB_DISABLED='true')
from pathlib import Path
import argparse, json, random, math, hashlib, wave
import torch
import soundfile as sf
from transformers import WhisperForConditionalGeneration,WhisperProcessor
from peft import get_peft_model, LoraConfig

def read(folder,split,kind):
    rows=[json.loads(line) for line in (folder/(split+'.jsonl')).read_text(encoding='utf8').splitlines()]
    for row in rows:
        path=Path(row['audio'])
        if row.get('source')!=kind or not path.resolve().is_relative_to(folder.resolve()):
            raise ValueError('Unexpected source. Rebuild the reviewed dataset first.')
        with wave.open(str(path)) as f:
            if (f.getframerate(),f.getnchannels(),f.getsampwidth())!=(16000,1,2):raise ValueError('Bad audio format')
            if hashlib.sha256(f.readframes(f.getnframes())).hexdigest()!=row['id']:raise ValueError('Audio changed')
    return rows

def train(a):
    general=read(a.data,'train','Neyshekar')
    valid=read(a.data,'valid','Neyshekar')
    private=[]
    if a.private:
        private=read(a.private,'train','private')
        valid=read(a.private,'valid','private')+valid
    if {r['id'] for r in general+private}&{r['id'] for r in valid}:raise ValueError('Split leakage')
    if not torch.cuda.is_available():raise RuntimeError('No CUDA. No cloud fallback.')
    torch.set_num_threads(2)
    torch.manual_seed(2718)
    rng=random.Random(2718)
    rng.shuffle(general);rng.shuffle(private)
    valid=valid[:a.validation]
    if not valid or not general or a.steps<1:raise ValueError('Empty experiment')
    a.output.mkdir(parents=True,exist_ok=False)
    print(torch.cuda.get_device_name(),torch.cuda.mem_get_info(),flush=True)
    proc=WhisperProcessor.from_pretrained(a.model,language='persian',task='transcribe',local_files_only=True)
    base=WhisperForConditionalGeneration.from_pretrained(a.model,local_files_only=True,dtype=torch.float16,attn_implementation='sdpa')
    base.config.use_cache=False
    base.to('cuda')
    net=get_peft_model(base,LoraConfig(r=8,lora_alpha=16,lora_dropout=.05,
        target_modules=r'.*decoder\.layers\.\d+\.(self_attn|encoder_attn)\.(q_proj|v_proj)$'))
    params=[p for p in net.parameters() if p.requires_grad]
    if not params:raise ValueError('No adapters selected')
    print('Trainable parameters',sum(p.numel() for p in params),flush=True)
    opt=torch.optim.AdamW(params,lr=a.lr)
    def example(record):
        x,sr=sf.read(record['audio'],dtype='float32')
        features=proc.feature_extractor(x,sampling_rate=sr,return_tensors='pt').input_features.to('cuda',dtype=torch.float16)
        labels=proc.tokenizer(record['text'],return_tensors='pt').input_ids[:,1:].to('cuda')
        with torch.no_grad():states=base.model.encoder(features).last_hidden_state.detach()
        return states.cpu(),labels
    def loss(item):
        hidden,labels=item
        return net(encoder_outputs=(hidden.to('cuda'),),labels=labels,use_cache=False).loss.float()
    with torch.no_grad():
        net.eval()
        validation=[example(row) for row in valid]
    def assess(step):
        net.eval()
        with torch.no_grad():value=sum(loss(case).item() for case in validation)/len(validation)
        if not math.isfinite(value):raise RuntimeError('Unstable validation loss')
        print('Step',step,'validation loss',round(value,5),'peak MiB',round(torch.cuda.max_memory_allocated()/2**20),flush=True)
        return value
    best=assess(0)
    stale=0
    chosen=0
    for step in range(1,a.steps+1):
        net.train()
        # Encoder is frozen. Keep the feature mapping deterministic.
        base.model.encoder.eval()
        opt.zero_grad(set_to_none=True)
        for i in range(a.accumulate):
            n=(step-1)*a.accumulate+i
            row=private[(n//5)%len(private)] if private and n%5==4 else general[n%len(general)]
            value=loss(example(row))/a.accumulate
            if not torch.isfinite(value):raise RuntimeError('Nonfinite training loss')
            value.backward()
        torch.nn.utils.clip_grad_norm_(params,1.0,error_if_nonfinite=True)
        opt.step()
        if step==1 or step%a.interval==0 or step==a.steps:
            check=assess(step)
            if check<best:
                best=check;chosen=step;stale=0
                net.save_pretrained(a.output/'adapter',safe_serialization=True,save_embedding_layers=False)
            else:stale+=1
            if stale>=3:break
    print('Chosen checkpoint',chosen,'validation loss',round(best,5),flush=True)
    (a.output/'result.json').write_text(json.dumps(dict(best=best,chosen=chosen,steps=step,private=bool(private),validation=len(valid))),encoding='utf8')
if __name__=='__main__':
    parser=argparse.ArgumentParser()
    for name in ('model','data','output'):parser.add_argument(name,type=Path)
    parser.add_argument('--private',type=Path)
    parser.add_argument('--steps',type=int,default=80)
    parser.add_argument('--interval',type=int,default=20)
    parser.add_argument('--accumulate',type=int,default=2)
    parser.add_argument('--validation',type=int,default=16)
    parser.add_argument('--lr',type=float,default=0.0001)
    train(parser.parse_args())
