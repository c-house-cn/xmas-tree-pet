using System;
using System.IO;
using System.Media;
using System.Windows.Media;

namespace XmasTreePet
{
    public class SoundFxEngine
    {
        public static readonly string[] TrackNames = new string[]
        {
            "祝你圣诞快乐 (We Wish You a Merry Christmas)",
            "铃儿响叮当 (Jingle Bells)",
            "平安夜 (Silent Night)"
        };

        private SoundPlayer _bgmPlayer;
        private MemoryStream _bgmStream;
        private int _currentTrack = -1;
        private bool _isPlaying;
        private readonly string _sfxDir;
        private readonly MediaPlayer[] _sfxPool;
        private int _sfxCursor;
        public bool SfxEnabled = true;

        public SoundFxEngine(string dataDir)
        {
            _sfxDir = Path.Combine(dataDir, "sfx_cache");
            Directory.CreateDirectory(_sfxDir);
            _sfxPool = new MediaPlayer[6];
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                _sfxPool[i] = new MediaPlayer();
            }
            EnsureSfxFiles();
        }

        public bool IsMusicPlaying
        {
            get { return _isPlaying; }
        }

        public void SetMusicState(bool enabled, int trackIndex)
        {
            if (!enabled)
            {
                StopMusic();
                return;
            }
            if (_isPlaying && _currentTrack == trackIndex) return;
            PlayTrack(trackIndex);
        }

        public void StopMusic()
        {
            _isPlaying = false;
            if (_bgmPlayer != null)
            {
                try { _bgmPlayer.Stop(); _bgmPlayer.Dispose(); } catch { }
                _bgmPlayer = null;
            }
            if (_bgmStream != null)
            {
                try { _bgmStream.Dispose(); } catch { }
                _bgmStream = null;
            }
        }

        private void PlayTrack(int trackIndex)
        {
            StopMusic();
            _currentTrack = ((trackIndex % TrackNames.Length) + TrackNames.Length) % TrackNames.Length;
            byte[] wav = SynthesizeTrack(_currentTrack);
            _bgmStream = new MemoryStream(wav);
            _bgmPlayer = new SoundPlayer(_bgmStream);
            _bgmPlayer.PlayLooping();
            _isPlaying = true;
        }

        public void PlayPolaroidShutter()
        {
            PlayCachedWav("polaroid_shutter.wav", 0.75);
        }

        public void PlayOrnamentHangChime(double hNorm)
        {
            int idx = 0;
            if (hNorm < 0.34) idx = 2;      // high branch -> bright high chime
            else if (hNorm < 0.68) idx = 1; // mid branch -> warm mid chime
            else idx = 0;                   // lower branch -> rich low chime
            PlayCachedWav(string.Format("chime_{0}.wav", idx), 0.72);
        }

        public void PlayPickupPop()
        {
            PlayCachedWav("pickup_pop.wav", 0.55);
        }

        private void PlayCachedWav(string fileName, double volume)
        {
            if (!SfxEnabled) return;
            try
            {
                string full = Path.Combine(_sfxDir, fileName);
                if (!File.Exists(full)) return;
                MediaPlayer mp = _sfxPool[_sfxCursor];
                _sfxCursor = (_sfxCursor + 1) % _sfxPool.Length;
                mp.Stop();
                mp.Open(new Uri(full, UriKind.Absolute));
                mp.Volume = volume;
                mp.Play();
            }
            catch { }
        }

        private void EnsureSfxFiles()
        {
            try
            {
                string shutterPath = Path.Combine(_sfxDir, "polaroid_shutter.wav");
                if (!File.Exists(shutterPath))
                    File.WriteAllBytes(shutterPath, BuildShutterAndChordWav());

                string popPath = Path.Combine(_sfxDir, "pickup_pop.wav");
                if (!File.Exists(popPath))
                    File.WriteAllBytes(popPath, BuildPopWav());

                double[] baseFreqs = new double[] { 523.25, 659.25, 783.99 };
                for (int i = 0; i < 3; i++)
                {
                    string cp = Path.Combine(_sfxDir, string.Format("chime_{0}.wav", i));
                    if (!File.Exists(cp))
                        File.WriteAllBytes(cp, BuildCelestaChimeWav(baseFreqs[i]));
                }
            }
            catch { }
        }

        private static byte[] BuildShutterAndChordWav()
        {
            int sr = 22050;
            int len = (int)(sr * 0.68);
            double[] mix = new double[len];
            Random rng = new Random(20261225);
            // Soft mechanical camera shutter click (two crisp micro-transients) + warm C-major9 celesta sparkle
            for (int i = 0; i < len; i++)
            {
                double t = (double)i / sr;
                double click1 = t < 0.022 ? (rng.NextDouble() * 2.0 - 1.0) * Math.Exp(-t * 220.0) * 0.55 : 0.0;
                double click2 = (t >= 0.042 && t < 0.068) ? (rng.NextDouble() * 2.0 - 1.0) * Math.Exp(-(t - 0.042) * 190.0) * 0.42 : 0.0;
                double chime = 0.0;
                if (t >= 0.055)
                {
                    double ct = t - 0.055;
                    double env = Math.Min(1.0, ct / 0.006) * Math.Exp(-ct * 4.8);
                    chime = (Math.Sin(2.0 * Math.PI * 523.25 * ct) * 0.34
                           + Math.Sin(2.0 * Math.PI * 659.25 * ct) * 0.28
                           + Math.Sin(2.0 * Math.PI * 783.99 * ct) * 0.26
                           + Math.Sin(2.0 * Math.PI * 1046.50 * ct) * 0.20) * env;
                }
                mix[i] = click1 + click2 + chime * 0.62;
            }
            return EncodeWav16(mix, sr);
        }

        private static byte[] BuildCelestaChimeWav(double baseFreq)
        {
            int sr = 22050;
            int len = (int)(sr * 0.62);
            double[] mix = new double[len];
            for (int i = 0; i < len; i++)
            {
                double t = (double)i / sr;
                double env1 = Math.Min(1.0, t / 0.005) * Math.Exp(-t * 5.2);
                double tone1 = Math.Sin(2.0 * Math.PI * baseFreq * t) * 0.55
                             + Math.Sin(2.0 * Math.PI * baseFreq * 2.0 * t) * 0.22 * Math.Exp(-t * 8.0);
                double tone2 = 0.0;
                if (t > 0.055)
                {
                    double t2 = t - 0.055;
                    double env2 = Math.Min(1.0, t2 / 0.005) * Math.Exp(-t2 * 5.6);
                    tone2 = (Math.Sin(2.0 * Math.PI * (baseFreq * 1.5) * t2) * 0.45
                           + Math.Sin(2.0 * Math.PI * (baseFreq * 2.0) * t2) * 0.20) * env2;
                }
                mix[i] = (tone1 * env1 + tone2) * 0.55;
            }
            return EncodeWav16(mix, sr);
        }

        private static byte[] BuildPopWav()
        {
            int sr = 22050;
            int len = (int)(sr * 0.16);
            double[] mix = new double[len];
            for (int i = 0; i < len; i++)
            {
                double t = (double)i / sr;
                double freq = 360.0 + 480.0 * Math.Min(1.0, t / 0.07);
                double env = Math.Min(1.0, t / 0.004) * Math.Exp(-t * 24.0);
                mix[i] = Math.Sin(2.0 * Math.PI * freq * t) * env * 0.45;
            }
            return EncodeWav16(mix, sr);
        }

        private static byte[] SynthesizeTrack(int idx)
        {
            int[][] notes;
            double beatSec;
            if (idx == 0)
            {
                beatSec = 0.30;
                notes = new int[][] {
                    new int[]{60,1}, new int[]{65,1}, new int[]{65,1}, new int[]{67,1}, new int[]{65,1}, new int[]{64,1},
                    new int[]{62,2}, new int[]{62,2}, new int[]{62,1}, new int[]{67,1}, new int[]{67,1}, new int[]{69,1},
                    new int[]{67,1}, new int[]{65,1}, new int[]{64,2}, new int[]{60,2}, new int[]{60,1}, new int[]{69,1},
                    new int[]{69,1}, new int[]{71,1}, new int[]{69,1}, new int[]{67,1}, new int[]{65,2}, new int[]{62,2},
                    new int[]{60,1}, new int[]{60,1}, new int[]{62,1}, new int[]{67,1}, new int[]{64,1}, new int[]{65,3}
                };
            }
            else if (idx == 1)
            {
                beatSec = 0.28;
                notes = new int[][] {
                    new int[]{64,1}, new int[]{64,1}, new int[]{64,2},
                    new int[]{64,1}, new int[]{64,1}, new int[]{64,2},
                    new int[]{64,1}, new int[]{67,1}, new int[]{60,1}, new int[]{62,1}, new int[]{64,4},
                    new int[]{65,1}, new int[]{65,1}, new int[]{65,1}, new int[]{65,1},
                    new int[]{65,1}, new int[]{64,1}, new int[]{64,1}, new int[]{64,1},
                    new int[]{64,1}, new int[]{62,1}, new int[]{62,1}, new int[]{64,1}, new int[]{62,2}, new int[]{67,2}
                };
            }
            else
            {
                beatSec = 0.42;
                notes = new int[][] {
                    new int[]{67,2}, new int[]{69,1}, new int[]{67,1}, new int[]{64,4},
                    new int[]{67,2}, new int[]{69,1}, new int[]{67,1}, new int[]{64,4},
                    new int[]{74,2}, new int[]{74,1}, new int[]{71,3},
                    new int[]{72,2}, new int[]{72,1}, new int[]{67,3},
                    new int[]{69,2}, new int[]{69,1}, new int[]{72,2}, new int[]{71,1}, new int[]{69,1},
                    new int[]{67,2}, new int[]{69,1}, new int[]{67,1}, new int[]{64,4}
                };
            }

            int sampleRate = 22050;
            int totalBeats = 2;
            for (int i = 0; i < notes.Length; i++) totalBeats += notes[i][1];
            int totalSamples = (int)(totalBeats * beatSec * sampleRate);
            double[] mix = new double[totalSamples];

            int cursor = 0;
            for (int n = 0; n < notes.Length; n++)
            {
                int midi = notes[n][0] + 12;
                double freq = 440.0 * Math.Pow(2.0, (midi - 69) / 12.0);
                double bassFreq = freq * 0.5;
                int durSamples = (int)(notes[n][1] * beatSec * sampleRate);
                int ringSamples = Math.Min(totalSamples - cursor, (int)(1.4 * sampleRate));

                for (int s = 0; s < ringSamples; s++)
                {
                    double t = (double)s / sampleRate;
                    double env = Math.Min(1.0, t / 0.008) * Math.Exp(-t * 3.8);
                    double tone = Math.Sin(2.0 * Math.PI * freq * t) * 0.65
                                + Math.Sin(2.0 * Math.PI * freq * 2.0 * t) * 0.22 * Math.Exp(-t * 6.0)
                                + Math.Sin(2.0 * Math.PI * freq * 3.0 * t) * 0.10 * Math.Exp(-t * 9.0)
                                + Math.Sin(2.0 * Math.PI * bassFreq * t) * 0.18 * Math.Exp(-t * 4.5);
                    mix[cursor + s] += tone * env * 0.30;
                }
                cursor += durSamples;
            }
            return EncodeWav16(mix, sampleRate);
        }

        private static byte[] EncodeWav16(double[] mix, int sampleRate)
        {
            int dataBytes = mix.Length * 2;
            using (MemoryStream ms = new MemoryStream(44 + dataBytes))
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write(new char[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataBytes);
                bw.Write(new char[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1);
                bw.Write((short)1);
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(new char[] { 'd', 'a', 't', 'a' });
                bw.Write(dataBytes);
                for (int i = 0; i < mix.Length; i++)
                {
                    double clamped = Math.Max(-0.95, Math.Min(0.95, mix[i]));
                    bw.Write((short)(clamped * 32000.0));
                }
                return ms.ToArray();
            }
        }
    }
}
