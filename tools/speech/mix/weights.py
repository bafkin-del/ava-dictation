from pathlib import Path
import math, struct, hashlib
import numpy as np
MODEL=Path('givia/ggml-persian-v3-turbo.bin')
HASH='bca7276dbf3be1a99dd4d40e4fa91b0d2de1ebca54abdb61084d103c19dd7c83'
def convert(k):
    for old,new in (('blocks.','layers.'),('positional_embedding','embed_positions.weight'),('token_embedding','embed_tokens'),
            ('.attn_ln.','.self_attn_layer_norm.'),('.attn.','.self_attn.'),('.cross_attn_ln.','.encoder_attn_layer_norm.'),('.cross_attn.','.encoder_attn.'),
            ('.query.','.q_proj.'),('.key.','.k_proj.'),('.value.','.v_proj.'),('.out.','.out_proj.'),('.mlp.0.','.fc1.'),('.mlp.2.','.fc2.'),('.mlp_ln.','.final_layer_norm.'),('.ln_post.','.layer_norm.'),('.ln.','.layer_norm.')):
        k=k.replace(old,new)
    return 'model.'+k
def tensors(model=MODEL):
    table={}
    with model.open('rb') as f:
        if hashlib.file_digest(f,'sha256').hexdigest()!=HASH:raise ValueError("Unexpected base model")
        f.seek(0)
        h=struct.unpack('<14i',f.read(56))
        f.seek(56+4*h[12]*h[13])
        for _ in range(struct.unpack('<I',f.read(4))[0]):
            f.seek(struct.unpack('<I',f.read(4))[0],1)
        while header:=f.read(12):
            d,n,t=struct.unpack('<iii',header)
            shape=struct.unpack('<'+'i'*d,f.read(4*d))[::-1]
            name=convert(f.read(n).decode())
            dt=np.dtype({0:'<f4',1:'<f2'}[t])
            table[name]=(shape,dt,f.tell())
            f.seek(math.prod(shape)*dt.itemsize,1)
        if f.tell()!=model.stat().st_size:raise ValueError("Truncated model")
    return table
def load(config,model=MODEL):
    import torch
    from transformers import WhisperConfig,WhisperForConditionalGeneration
    t=tensors(model)
    config=WhisperConfig.from_pretrained(config,local_files_only=True)
    config._attn_implementation='sdpa'
    with torch.device("meta"):
        base=WhisperForConditionalGeneration(config).half()
    base.to_empty(device='cuda')
    base.tie_weights()
    with torch.no_grad(),model.open('rb') as f:
        for name,p in base.named_parameters():
            shape,dt,pos=t.pop(name)
            f.seek(pos)
            val=np.fromfile(f,dtype=dt,count=math.prod(shape)).reshape(shape)
            if val.shape!=tuple(p.shape) and val.squeeze().shape!=tuple(p.shape):raise ValueError((name,shape,p.shape))
            p.copy_(torch.from_numpy(val.reshape(tuple(p.shape))))
        if t:raise ValueError(t.keys())
    return base.eval()
