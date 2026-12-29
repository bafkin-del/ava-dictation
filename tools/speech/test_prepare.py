"""Privacy and split checks using only synthetic audio in a temporary directory."""
import csv, tempfile, unittest, subprocess
from pathlib import Path
import numpy as np
import soundfile as sf
from prepare import Writer, private, decoder

class PersonalIntake(unittest.TestCase):
    def setUp(self):
        folder=tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root=Path(folder.name)
        self.csv=self.root/'approved.csv'
        self.rows=[
            dict(Audio='one.wav',Text='روز اول',Language='fa',Split='train',Session='s1',Group='g1',TrainingConsent='yes',Verified='yes'),
            dict(Audio='two.wav',Text='روز دوم',Language='fa',Split='valid',Session='s2',Group='g2',TrainingConsent='yes',Verified='yes')]
        for i,row in enumerate(self.rows):
            sf.write(self.root/row['Audio'],np.random.default_rng(i).uniform(-.1,.1,24000),24000)
    def feed(self,name='cuts'):
        with self.csv.open('w',encoding='utf-8-sig',newline='') as stream:
            out=csv.DictWriter(stream,fieldnames=self.rows[0])
            out.writeheader()
            out.writerows(self.rows)
        writer=Writer(self.root/name)
        private(self.csv,writer)
        writer.finish()
    def test_allowed(self):
        self.feed()
        self.assertEqual(len(list((self.root/'cuts').glob('*.wav'))),2)
        for f in (self.root/'cuts').glob('*.wav'):
            self.assertEqual(sf.info(f).samplerate,16000)
    def test_requires_review_and_training_consent(self):
        for key in ['Verified','TrainingConsent']:
            with self.subTest(key=key):
                self.rows[0][key]='no'
                with self.assertRaises(ValueError):self.feed(key)
                self.rows[0][key]='yes'
    def test_protect_holdout(self):
        for i,name in enumerate(('Ava-A.wav','Ava-B.wav','Ava-H.wav','../personal.wav','Ava-H.m4a')):
            self.rows[0]['Audio']=name
            with self.assertRaises(ValueError):self.feed(str(i))
        self.rows[0].update(Audio='one.wav',Split='test')
        with self.assertRaises(ValueError):self.feed()
    def test_bad_boundaries(self):
        for i,(start,end) in enumerate([('','1'),('nan','1'),('1','0'),('0','31'),('0','2')]):
            for row in self.rows:row.update(StartSeconds=start,EndSeconds=end)
            with self.assertRaises(ValueError):self.feed(str(i))
    def test_memo(self):
        if not (Path(__file__).resolve().parents[2]/'runtime'/'ava-audio.exe').exists():
            self.skipTest('Install the local audio decoder for M4A')
        subprocess.run([decoder(),'-nostdin','-loglevel','error','-n','-i',self.root/'one.wav',self.root/'memo.m4a'],check=True)
        for row in self.rows:row.update(StartSeconds='.15',EndSeconds='.85')
        self.rows[0]['Audio']='memo.m4a'
        self.feed()
        self.assertTrue(all(sf.info(f).frames==11200 for f in (self.root/'cuts').glob('*.wav')))
    def test_no_split_overlap(self):
        for key in ['Audio','Session','Group','Text']:
            with self.subTest(key=key):
                original=self.rows[1][key]
                self.rows[1][key]=self.rows[0][key]
                with self.assertRaises(ValueError):self.feed(key)
                self.rows[1][key]=original
if __name__=='__main__':unittest.main()
