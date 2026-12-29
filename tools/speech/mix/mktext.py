from pathlib import Path
import re,itertools,json,random
P=Path('round3')
def words(s):
    return [v.strip() for v in re.split("([A-Za-z']+(?: [A-Za-z']+)*)",s) if v.strip()]
def read():
    out=[]
    rows=Path(__file__).with_name('original.txt').read_text(encoding='utf8').splitlines()
    for i,template in enumerate(rows):
        if not template.strip():continue
        groups=re.findall(r'\{([^}]*)\}',template)
        assert groups and len(groups)<=2
        items=list(itertools.product(*[s.split('|') for s in groups]))
        random.Random(349+i).shuffle(items)
        for group in items[:6]:
            text=template
            for key,sub in zip(groups,group):text=text.replace('{'+key+'}',sub,1)
            assert not re.search(r'[{}|]',text)
            out.append((i,'valid' if (i%24==5) else 'train',text))
    return out
def en(part):return bool(re.search('[a-zA-Z]',part))
if __name__=='__main__':
    P.mkdir(exist_ok=True)
    rows=read()
    eng={v for _,_,text in rows for part in words(text) if en(part) for v in part.lower().split()}
    vocab={l.split()[0] for l in Path('cmu-cmudict.dict').read_text(encoding='utf8').splitlines() if l.strip()}
    print(len(rows),len(eng),'unknown',eng-vocab,flush=True)
    from phones import start
    convert=start()
    check=convert(['نشست سران سیاسی کشورها به خوبی پیش رفت','کتابِ جدیدِ من روی میز است'])
    if check!=['neSast-e sarAn-e siyAsi-ye keSvarhA be xubi piS raft','ketAb-e jadid-e man ru-ye miz ?ast']:raise ValueError('Pronunciation model mismatch')
    terms=sorted({part for _,_,text in rows for part in words(text) if not en(part)},key=lambda t:(len(t),t))
    phon={}
    for i in range(0,len(terms),20):
        batch=terms[i:i+20]
        phon.update(zip(batch,convert(batch)))
        if not i%100:print(i,len(terms),flush=True)
    assert all(phon.values())
    print('chars',sorted(set(''.join(phon.values()))))
    (P/'fa-phones.json').write_text(json.dumps(phon,ensure_ascii=False,indent=2),encoding='utf8')
