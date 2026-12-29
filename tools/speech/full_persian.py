"""Build the full published Persian test set and a duplicate-free manifest without training data."""
from pathlib import Path
import argparse, csv, hashlib, io, json, wave
import pyarrow.parquet as pq
from fetch import verify
from prepare import normalize

def build(output):
    sources = json.loads(Path(__file__).with_name('sources.json').read_text(encoding='utf8'))
    shards = sorted((Path(p), h) for p, _, h in sources if p.startswith('ney/data/test-'))
    if len(shards) != 4:
        raise ValueError('Expected the four pinned test shards')
    for path, digest in shards:
        verify(path, digest)
    output.mkdir(parents=True, exist_ok=False)
    speakers = set()
    seen = set()
    rows = []
    distinct = []
    for path, _ in shards:
        for batch in pq.ParquetFile(path).iter_batches(batch_size=64):
            for row in batch.to_pylist():
                key = 'persian-' + str(int(row['id']))
                text = row['text'].strip()
                if not text:
                    raise ValueError('Empty reference')
                pcm = normalize(io.BytesIO(row['audio']['bytes'])).tobytes()
                digest = hashlib.sha256(pcm).digest()
                with (output / (key + '.wav')).open('xb') as stream, wave.open(stream, 'wb') as audio:
                    audio.setparams((1, 2, 16000, 0, 'NONE', ''))
                    audio.writeframes(pcm)
                with (output / (key + '.txt')).open('x', encoding='utf8') as f:
                    f.write(text)
                item = (key + '.wav', key + '.txt', 'fa', '')
                rows.append(item)
                if digest not in seen:
                    distinct.append(item)
                    seen.add(digest)
                speakers.add(row['speaker_id'])
    if (len(rows), len(distinct), len(speakers)) != (2149, 2132, 30):
        raise ValueError('Unexpected public split or decoder output')
    for name, items in [('all', rows), ('distinct', distinct)]:
        with (output / (name + '.csv')).open('x', encoding='utf-8-sig', newline='') as f:
            writer = csv.writer(f)
            writer.writerow(('Audio', 'Reference', 'Language', 'Critical'))
            writer.writerows(items)
    print(len(rows), 'rows,', len(distinct), 'unique waveforms,', len(speakers), 'speakers')

if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('output', type=Path)
    build(parser.parse_args().output)
