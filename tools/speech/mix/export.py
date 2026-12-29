"""Merge the public adapter into a distinct fp16 file for offline evaluation."""
from pathlib import Path
import math,re,sys,json,shutil
import numpy as np
from safetensors import safe_open
from weights import MODEL,tensors
def export(adapter,out):
    conf=json.loads((adapter/'adapter_config.json').read_text())
    if (conf['r'],conf['lora_alpha'],conf['peft_type'])!=(8,16,'LORA'):raise ValueError('Expected public trial')
    with safe_open(adapter/'adapter_model.safetensors',framework='numpy') as delta, MODEL.open('rb') as f:
        patch={};seen=set()
        for name,(shape,dtype,pos) in tensors().items():
            if not re.fullmatch(r'model\.decoder\.layers\.\d+\.(self_attn|encoder_attn)\.(q_proj|v_proj)\.weight',name):continue
            f.seek(pos)
            orig=np.fromfile(f,dtype=dtype,count=math.prod(shape)).reshape(shape)
            keys=['base_model.model.'+name[:-7]+'.lora_'+k+'.weight' for k in 'AB']
            a,b=(delta.get_tensor(k).astype('f') for k in keys)
            if dtype!=np.float16 or a.shape!=(8,1280) or b.shape!=(1280,8):raise ValueError(name)
            adapted=(orig.astype('f')+2*(b@a)).astype(dtype)
            if not np.isfinite(adapted).all() or adapted.shape!=shape or np.array_equal(adapted,orig):raise ValueError(name)
            patch[pos]=adapted.tobytes();seen.update(keys)
        if len(patch)!=16 or set(delta.keys())!=seen:raise ValueError('Unrecognized projection set')
        f.seek(0)
        with out.open('xb') as dest:
            shutil.copyfileobj(f,dest,8*1024*1024)
            for pos,data in patch.items():
                dest.seek(pos);dest.write(data)
    if out.stat().st_size!=MODEL.stat().st_size:raise ValueError('Bad export')
    with out.open('rb') as f:
        for pos,data in patch.items():
            f.seek(pos)
            if f.read(len(data))!=data:raise ValueError('Verification failed')
    print('Verified',len(patch),'adapted projections',out.stat().st_size,flush=True)
if __name__=='__main__':export(*(Path(x) for x in sys.argv[1:]))
