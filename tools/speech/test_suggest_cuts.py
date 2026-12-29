"""Local-only sentence timing regression tests on synthetic signals."""
from pathlib import Path
import csv
import subprocess
import tempfile
import unittest

import numpy as np
import soundfile as sf

from prepare import Writer, decoder, memo, private
from suggest_cuts import RATE, COLUMNS, draft, pauses


class DraftCuts(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.sheet = self.root / 'sheet.csv'
        self.out = self.root / 'draft.csv'
        self.audio = self.root / 'Ava-T1.wav'
        self.rows = [[self.audio.name, '', '', text, 'fa', 'train', 'first', str(i), 'no', 'no']
                     for i, text in enumerate(['جمله اول', 'جمله دوم'])]
        silence = np.zeros(RATE)
        voice = np.random.default_rng(42).normal(0, .1, RATE)
        sf.write(self.audio, np.concatenate([silence, voice, silence, voice * .3, silence]), RATE)

    def save(self):
        with self.sheet.open('w', encoding='utf-8-sig', newline='') as stream:
            writer = csv.writer(stream)
            writer.writerow(COLUMNS)
            writer.writerows(self.rows)

    def check_times(self):
        self.save()
        self.assertEqual(draft(self.sheet, self.out), (1, 2))
        with self.out.open(encoding='utf-8-sig', newline='') as stream:
            rows = list(csv.DictReader(stream))
        self.assertEqual([r['Text'] for r in rows], ['جمله اول', 'جمله دوم'])
        for i, row in enumerate(rows):
            start, end = float(row['StartSeconds']), float(row['EndSeconds'])
            self.assertAlmostEqual(start, .8 + 2*i, delta=.06)
            self.assertAlmostEqual(end, 2.2 + 2*i, delta=.06)
            self.assertEqual((row['Verified'], row['TrainingConsent']), ('no','no'))
            self.assertGreater(len(memo(self.root / row['Audio'], start, end)), RATE)
        with self.assertRaises(ValueError):
            private(self.out, Writer(self.root/'cuts'))
        with self.assertRaises(FileExistsError):
            draft(self.sheet, self.out)

    def test_wave_timestamps_and_privacy(self):
        self.check_times()

    def test_m4a_round_trip(self):
        out = self.audio.with_suffix('.m4a')
        subprocess.run([decoder(), '-nostdin', '-loglevel', 'error', '-n', '-i', self.audio, out], check=True)
        for row in self.rows:
            row[0] = out.name
        self.check_times()

    def test_no_accidental_approval_or_timing_overwrite(self):
        for i in [1,2,8,9]:
            with self.subTest(field=i):
                old = self.rows[0][i]
                self.rows[0][i] = 'yes' if i >= 8 else '0.5'
                self.save()
                with self.assertRaises(ValueError):
                    draft(self.sheet, self.out)
                self.rows[0][i] = old
        self.assertFalse(self.out.exists())

    def test_reject_held_out_or_outside_folder(self):
        for field, value in [(6,'Ava-H'),(7,'Ava-A'),(5,'test'),(0,'../Ava-T1.wav'),(0,'//server/share/test.wav')]:
            old = self.rows[0][field]
            self.rows[0][field] = value
            self.save()
            with self.assertRaises(ValueError):
                draft(self.sheet, self.out)
            self.rows[0][field] = old
        self.assertFalse(self.out.exists())

    def test_split_overlap(self):
        self.rows[1][5] = 'valid'
        self.save()
        with self.assertRaises(ValueError):
            draft(self.sheet, self.out)

    def test_missing_line(self):
        self.rows.pop()
        self.save()
        with self.assertRaises(ValueError):
            draft(self.sheet, self.out)
        self.assertFalse(self.out.exists())

    def test_silence_noise_and_borderline_gaps(self):
        for signal in [np.zeros(RATE), np.full(RATE, 1000),
                       np.repeat([0,500,0,500,0],[RATE, RATE, 10560, RATE, RATE])]:
            with self.assertRaises(ValueError):
                pauses(signal, 2)

    def test_short_hesitation_before_clear_sentence_break(self):
        data = np.repeat([0,500,0,500,0,500,0], [RATE,RATE,11200,RATE,RATE,RATE,RATE])
        self.assertEqual(pauses(data,2), [('0.800','3.900'),('4.500','5.900')])
        self.assertRaises(ValueError, pauses, data, 3)

    def test_click_and_short_pauses(self):
        data = np.repeat([0,500,0,500,0,2000,0],[RATE,RATE,4000,RATE,RATE,320,RATE])
        self.assertEqual(pauses(data,1), [('0.800','3.460')])


if __name__ == '__main__':
    unittest.main()
