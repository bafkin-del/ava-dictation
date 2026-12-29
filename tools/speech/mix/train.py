"""Adapt decoder projections on public clips and optional reviewed, local cuts."""
import os,sys,time,json,random,math,re
from pathlib import Path
os.environ.update(HF_HUB_OFFLINE='1',HF_HUB_DISABLE_TELEMETRY='1',TOKENIZERS_PARALLELISM='false')
import soundfile as sf
from weights import load
import torch
from transformers import WhisperProcessor
from peft import get_peft_model,LoraConfig
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from adapt import read
R=Path('round2')
def run(out,blend=False,private=None,extend=None,everyday=False):
    start=time.monotonic()
    def log(*args): print(round(time.monotonic()-start,1),*args,flush=True)
    torch.set_num_threads(2)
    torch.manual_seed(8781)
    rng=random.Random(8781)
    train,valid=[read(R/'joined',s,'PublicJoin') for s in ('train','valid')]
    if everyday and (not extend or blend or private):
        raise ValueError('Everyday needs --extend with the public expanded adapter only')
    if everyday:
        daily=read(Path('round3/spoken'),'train','Everyday')
        train=rng.sample(train,100)
        for folder in ('synthetic','expanded'):
            train+=rng.sample(read(R/folder,'train','SyntheticHammseda'),60)
            valid+=read(R/folder,'valid','SyntheticHammseda')
        train+=rng.sample(daily,len(daily)//2)
        valid+=read(Path('round3/spoken'),'valid','Everyday')
    elif blend or extend:
        train+=read(R/'synthetic','train','SyntheticHammseda')
        valid+=read(R/'synthetic','valid','SyntheticHammseda')
    if extend and not everyday:
        # Continue from the public blend, retaining a sample of the original examples.
        train=read(R/'expanded','train','SyntheticHammseda')+rng.sample(train[:400],112)+rng.sample(train[400:],48)
        valid+=read(R/'expanded','valid','SyntheticHammseda')
    if private:
        # Keep each reviewed clip in its declared split. Do not mix in assessment memos.
        extra=read(private,'train','private')
        held=read(private,'valid','private')
        if not extra or not held:raise ValueError('Private training needs reviewed training and validation cuts')
        valid+=held
        rng.shuffle(extra)
        train+=extra
    if not train or not valid:raise ValueError('Empty training or validation data')
    if set(r['id'] for r in train)&set(r['id'] for r in valid):raise ValueError('Duplicate recording')
    def key(r):return re.sub(r'\W','',r['text'].casefold())
    if set(map(key,train))&set(map(key,valid)):raise ValueError('Duplicate transcript across splits')
    if not torch.cuda.is_available():raise RuntimeError('No CUDA. No cloud fallback.')
    rng.shuffle(train)
    proc=WhisperProcessor.from_pretrained(R/'givia',local_files_only=True,extra_special_tokens={})
    proc.tokenizer.set_prefix_tokens(language='persian',task='transcribe',predict_timestamps=False)
    if proc.tokenizer.prefix_tokens!=[50258,50300,50360,50364]:raise ValueError('Unexpected decoder prefix')
    log('Preparing GPU',torch.cuda.get_device_name())
    base=load(R/'givia')
    net=get_peft_model(base,LoraConfig(r=8,lora_alpha=16,lora_dropout=.05,target_modules=r'.*decoder\.layers\.\d+\.(self_attn|encoder_attn)\.(q_proj|v_proj)$'))
    if extend:
        from safetensors.torch import load_file
        from peft import set_peft_model_state_dict
        state=load_file(str(extend/'adapter_model.safetensors'))
        loaded=set_peft_model_state_dict(net,state)
        if loaded.unexpected_keys or len(state)!=32 or any('lora_' in k for k in loaded.missing_keys):
            raise ValueError('Adapter load mismatch')
    params=[p for p in net.parameters() if p.requires_grad]
    if len(params)!=32 or any(p.dtype!=torch.float32 for p in params):raise ValueError('Unexpected adapters')
    log('Training',sum(p.numel() for p in params),'parameters')
    opt=torch.optim.AdamW(params,lr=.000065 if everyday else .00009 if extend else .000165 if blend else .00022)
    @torch.no_grad()
    def example(record):
        x,sr=sf.read(record['audio'],dtype='float32')
        if len(x)>480000: raise ValueError('Truncated training clip')
        features=proc.feature_extractor(x,sampling_rate=sr,return_tensors='pt').input_features.to('cuda',dtype=torch.float16)
        tokens=proc.tokenizer(record['text'].strip(),return_tensors='pt').input_ids.to('cuda')
        if tokens[0,:4].tolist()!=proc.tokenizer.prefix_tokens or tokens.shape[1]>448:raise ValueError('Invalid tokens')
        return base.model.encoder(features).last_hidden_state.detach(),tokens
    def loss(item):
        hidden,tokens=item
        logits=net(encoder_outputs=(hidden,),decoder_input_ids=tokens[:,:-1],use_cache=False).logits
        return torch.nn.functional.cross_entropy(logits[0,3:].float(),tokens[0,4:])
    net.eval()
    validation=[example(r) for r in valid]
    out.mkdir(exist_ok=False)
    @torch.no_grad()
    def assess(step):
        net.eval()
        vals=[loss(t).item() for t in validation]
        overall=sum(vals)/len(vals)
        fa=sum(vals[:32:5])/len(vals[:32:5])
        if not math.isfinite(overall):raise RuntimeError('Invalid validation result')
        report=dict(step=step,val=overall,persian=fa,peak_MiB=round(torch.cuda.max_memory_allocated()/2**20))
        log(report)
        with (out/'loss.jsonl').open('a') as f:f.write(json.dumps(report)+'\n')
        return overall
    best=assess(0);chosen=0;stale=0
    steps=math.ceil(len(train)/4)
    for step in range(1,steps+1):
        net.train()
        base.model.encoder.eval()
        opt.zero_grad(set_to_none=True)
        batch=train[(step-1)*4:step*4]
        for row in batch:
            val=loss(example(row))/len(batch)
            if not torch.isfinite(val):raise ValueError('Unstable gradient')
            val.backward()
        torch.nn.utils.clip_grad_norm_(params,1.,error_if_nonfinite=True)
        opt.step()
        if step==1 or step%10==0 or step==steps:
            score=assess(step)
            if score<best:
                best=score;chosen=step;stale=0
                net.save_pretrained(out/'adapter',safe_serialization=True,save_embedding_layers=False)
            else:stale+=1
            if stale>=(4 if everyday else 3):break
    log('Done',chosen,best)
    (out/'result.json').write_text(json.dumps(dict(best=best,chosen=chosen,steps=step,validation=len(valid),private=bool(private))),encoding='utf8')
if __name__=='__main__':
    import argparse
    parser=argparse.ArgumentParser()
    parser.add_argument('output',type=Path)
    parser.add_argument('--blend',action='store_true')
    parser.add_argument('--extend',type=Path,help='Continue a public blend adapter with expanded data')
    parser.add_argument('--private',type=Path,help='Optional reviewed cuts from prepare.py')
    parser.add_argument('--everyday',action='store_true',help='Use conversational speech with the public expanded adapter')
    args=parser.parse_args()
    run(args.output,args.blend,args.private,args.extend,args.everyday)
