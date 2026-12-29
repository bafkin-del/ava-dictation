"""Draft local sentence times for unreviewed iPhone training sheets. Never trains or approves."""
import argparse
import csv
from pathlib import Path
import re
import subprocess

import numpy as np

from prepare import decoder

RATE = 16000
FRAME = 320
MAX_SECONDS = 600
COLUMNS = 'Audio StartSeconds EndSeconds Text Language Split Session Group TrainingConsent Verified'.split()


def read_pcm(path):
    flags = ['-f', 'mov', '-enable_drefs', '0'] if path.suffix.lower() == '.m4a' else ['-f', 'wav']
    run = subprocess.run([
        decoder(), '-nostdin', '-hide_banner', '-xerror', '-loglevel', 'error',
        '-protocol_whitelist', 'file', *flags, '-i', path, '-vn', '-sn', '-dn',
        '-ac', '1', '-ar', str(RATE), '-t', str(MAX_SECONDS + 1), '-f', 's16le', 'pipe:1'
    ], capture_output=True, timeout=90)
    if run.returncode or len(run.stdout) % 2:
        raise ValueError('Unreadable local memo')
    samples = np.frombuffer(run.stdout, dtype='<i2')
    if not RATE // 4 <= len(samples) <= RATE * MAX_SECONDS:
        raise ValueError('For automatic timing, use a memo from 0.25 seconds to 10 minutes')
    return samples


def pauses(samples, count):
    """Require the same count of distinct speech regions at two pause lengths."""
    frames = len(samples) // FRAME
    if frames < 12:
        raise ValueError('Memo too short')
    x = samples[:frames * FRAME].reshape(frames, FRAME).astype('float32')
    level = np.sqrt(np.mean(x * x, axis=1))
    noise, speech = np.percentile(level, [10, 95])
    if speech < max(45, noise * 3):
        raise ValueError('No clear difference between speech and quiet sections')
    threshold = max(25, noise * 2.5, speech * .035)
    active = np.flatnonzero(level > threshold)
    if len(active) < 8:
        raise ValueError('Too little speech')

    def segments(gap):
        groups = np.split(active, np.flatnonzero(np.diff(active) > gap) + 1)
        # Discard only isolated clicks. Pause padding is shorter than half the minimum gap.
        return [(int(g[0]), int(g[-1]) + 1) for g in groups if len(g) >= 5]

    regions = segments(30)
    if len(regions) != count or regions != segments(36):
        # Natural hesitations can be longer than 600 ms. Only merge them if the
        # requested boundaries remain distinct across the one-second pause band.
        longer = segments(40)
        if count < 2 or len(regions) <= count or len(longer) != count or longer != segments(48):
            raise ValueError(f'Expected {count} clear sentences, detected {len(regions)} at a 600 ms pause. Review manually.')
        regions = longer
    result = []
    for left, right in regions:
        start = max(0, left - 10) * FRAME / RATE
        end = min(frames, right + 10) * FRAME / RATE
        if not .25 <= end - start <= 30:
            raise ValueError('Sentence outside the suggested range. Review manually.')
        result.append((f'{start:.3f}', f'{end:.3f}'))
    return result


def draft(sheet, output):
    if sheet.resolve().parent != output.resolve().parent or output.suffix.lower() != '.csv':
        raise ValueError('Save a new CSV next to the original sheet')
    if output.exists():
        raise FileExistsError('Choose a new file to preserve earlier review')
    with sheet.open(encoding='utf-8-sig', newline='') as stream:
        reader = csv.DictReader(stream)
        if reader.fieldnames != COLUMNS:
            raise ValueError('Use the Ava training sheet with its original column order')
        rows = list(reader)
    if not rows:
        raise ValueError('Empty training sheet')
    groups = {}
    membership = {}
    folder = sheet.resolve().parent
    for i, row in enumerate(rows, 2):
        if None in row or None in row.values() or any(not row[k].strip() for k in ('Audio','Text','Session','Group')):
            raise ValueError(f'Incomplete row {i}')
        if row['Language'] != 'fa' or row['Split'] not in ('train','valid'):
            raise ValueError('Only Persian-led training and validation rows are eligible')
        if any(row[k].strip().lower() not in ('', 'no') for k in ('TrainingConsent','Verified')) or row['StartSeconds'] or row['EndSeconds']:
            raise ValueError('Use a blank sheet with no existing consent, verification or times')
        source = Path(row['Audio'])
        if source.is_absolute() or source.drive or source.root or '..' in source.parts or ':' in str(source):
            raise ValueError('Only a local relative path is allowed')
        path = (folder / source).resolve()
        if (not path.is_relative_to(folder) or str(path).startswith('\\\\') or
                path.suffix.lower() not in ('.m4a','.wav') or not path.is_file()):
            raise ValueError(f'Choose a local M4A or WAV inside the sheet folder at row {i}')
        if any(re.search(r'(?i)ava[-_ ]?[abh](?![a-z])', value) for value in
               (source.stem, path.stem, row['Session'], row['Group'])):
            raise ValueError('Keep assessment memos separate')
        for tag in ('file:' + str(path).casefold(), 'session:' + row['Session'].strip().casefold(),
                    'group:' + row['Group'].strip().casefold(), 'text:' + re.sub(r'\W','',row['Text'].casefold())):
            if membership.setdefault(tag, row['Split']) != row['Split']:
                raise ValueError('A memo, session, group or sentence crosses splits')
        groups.setdefault(path, []).append(row)
        row['TrainingConsent'] = row['Verified'] = 'no'
    # Do not write a partially populated sheet if any memo is ambiguous.
    for index, (path, lines) in enumerate(groups.items(), 1):
        try:
            times = pauses(read_pcm(path), len(lines))
        except ValueError as exc:
            raise ValueError(f'Memo {index}. {exc}') from exc
        for row, (start, end) in zip(lines, times, strict=True):
            row['StartSeconds'], row['EndSeconds'] = start, end
    with output.open('x', encoding='utf-8-sig', newline='') as stream:
        writer = csv.DictWriter(stream, fieldnames=COLUMNS)
        writer.writeheader()
        writer.writerows(rows)
    return len(groups), len(rows)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('sheet', type=Path)
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    try:
        memos, cuts = draft(args.sheet, args.output)
        print(f'{cuts} draft ranges from {memos} local memos. Verify every cut and transcript before approving.')
    except (OSError, ValueError, subprocess.TimeoutExpired) as exc:
        parser.error(str(exc))
