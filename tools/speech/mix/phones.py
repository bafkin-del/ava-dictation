from pathlib import Path
import torch,time,os
from transformers import AutoTokenizer,T5ForConditionalGeneration
os.environ.update(HF_HUB_OFFLINE='1',HF_HUB_DISABLE_TELEMETRY='1',TOKENIZERS_PARALLELISM='false')
def start():
    torch.set_num_threads(3)
    t=AutoTokenizer.from_pretrained('round3/g2p',local_files_only=True)
    m=T5ForConditionalGeneration.from_pretrained('round3/g2p',local_files_only=True,use_safetensors=True).eval()
    @torch.no_grad()
    def process(ls):
        a=t(ls,padding=True,return_tensors='pt')
        return [s.strip() for s in t.batch_decode(m.generate(**a,num_beams=2,max_new_tokens=180),skip_special_tokens=True)]
    return process
if __name__=='__main__':
    convert=start()
    t=time.monotonic()
    print(convert(['امشب بچه ها','کجا رفتن','یه جفت کفش خیلی شیک خریدم','نشست سران سیاسی کشورها به خوبی پیش رفت','کتابِ جدیدِ من روی میز است']))
    print(time.monotonic()-t)
