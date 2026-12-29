"""Merge only trained decoder projections into a separate whisper.cpp Small test file."""
from pathlib import Path
import argparse, hashlib, json, math, re, struct
import numpy as np
from safetensors import safe_open

def check(path,expected):
    with path.open('rb') as f:
        if hashlib.file_digest(f,'sha256').hexdigest()!=expected:
            raise ValueError(f'Unexpected model version {path}')

def q51(weights):
    blocks=weights.reshape(-1,32)
    lo=blocks.min(axis=1,keepdims=True)
    scale=(blocks.max(axis=1,keepdims=True)-lo)/31
    inv=np.divide(1.,scale,out=np.zeros_like(scale),where=scale!=0)
    codes=np.clip((blocks-lo)*inv+.5,0,31).astype(np.uint8)
    prefix=np.hstack((scale,lo)).astype('<f2').view(np.uint8)
    high=np.packbits(codes>>4,axis=1,bitorder="little")
    packed=(codes[:,:16]&15)|(codes[:,16:]<<4)
    return np.hstack((prefix,high,packed)).tobytes()

def convert(template,model,adapter,output):
    if output.exists():raise FileExistsError(output)
    check(template,'ae85e4a935d7a567bd102fe55afc16bb595bdb618e11b2fc7591bc08120411bb')
    original=model/'model.safetensors'
    check(original,'1d7734884874f1a1513ed9aa760a4f8e97aaa02fd6d93a3a85d27b2ae9ca596b')
    config=json.loads((adapter/'adapter_config.json').read_text())
    if (config['r'],config['lora_alpha'],config['peft_type'])!=(8,16,'LORA'):
        raise ValueError('Use the unmodified output from adapt.py')
    seen=set()
    with safe_open(original,framework='numpy') as base, safe_open(adapter/'adapter_model.safetensors',framework='numpy') as delta, template.open('rb') as f:
        f.seek(56+80*201*4)
        for _ in range(struct.unpack('<I',f.read(4))[0]):
            f.seek(struct.unpack('<I',f.read(4))[0],1)
        end=f.tell()
        f.seek(0)
        data=bytearray(f.read(end))
        while h:=f.read(12):
            d,n,t=struct.unpack('<iii',h)
            dims=f.read(4*d)
            shape=struct.unpack('<'+'i'*d,dims)
            k=f.read(n)
            value=f.read(math.prod(shape)*{0:128,1:64,7:24}[t]//32)
            replace=re.fullmatch(r'decoder\.blocks\.(\d+)\.(attn|cross_attn)\.(query|value)\.weight',k.decode())
            if replace:
                i,att,proj=replace.groups()
                part='self_attn' if att=='attn' else 'encoder_attn'
                name=f'model.decoder.layers.{i}.{part}.{proj[0]}_proj'
                keys=['base_model.model.'+name+'.lora_'+side+'.weight' for side in 'AB']
                a,b=(delta.get_tensor(x).astype('f') for x in keys)
                weight=base.get_tensor(name+'.weight').astype('f')+2*(b@a)
                if weight.shape!=shape[::-1] or not np.isfinite(weight.astype('<f2')).all():
                    raise ValueError(name)
                seen.update(keys)
                if t!=7:raise ValueError('Expected Q5_1')
                value=q51(weight)
            data.extend(h+dims+k+value)
    if len(seen)!=96:
        raise ValueError('Expected 48 adapted projection matrices')
    with output.open('xb') as f:
        f.write(data)
    print(output,len(data),hashlib.sha256(data).hexdigest())

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    for arg in ('template','model','adapter','output'):
        parser.add_argument(arg,type=Path)
    convert(**vars(parser.parse_args()))
