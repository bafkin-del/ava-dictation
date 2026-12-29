from pathlib import Path
import csv,statistics,collections,sys,json
def summarize(where):
    records=collections.defaultdict(list)
    for r in csv.DictReader(open(Path(where)/'accuracy.csv',encoding='utf-8-sig')):
        key=r['model']+' '+r['configuration']+' '+r['sample'].split('-')[0]
        if r['reference_words'] and r['repetition']=='1':records[key].append(r)
    for k,rows in records.items():
        def count(c):return sum(int(r[c]) for r in rows)
        def med(c):return round(statistics.median(float(r[c]) for r in rows),3)
        n=count('reference_words')
        if len(set(r['sample'] for r in rows))!=len(rows):raise ValueError('Duplicate sample ID')
        print(where,k,len(rows),'words',n,'raw/clean/medical accuracy',[round(100*(1-count(c)/n),2) for c in ('raw_word_edits','processed_word_edits','medical_word_edits')],'Latin',count('latin_shared'),'/',count('latin_reference'),'rtf',med('rtf'))
for f in sys.argv[1:]:summarize(f)
