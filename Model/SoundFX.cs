using System;
using System.IO;
using System.Media;

namespace CoreDefender
{
    public static class SoundFX
    {
        private static readonly Random rng = new Random();

        private static SoundPlayer[] shootSounds = Array.Empty<SoundPlayer>();
        private static SoundPlayer[] popSounds = Array.Empty<SoundPlayer>();
        private static SoundPlayer[] pickupSounds = Array.Empty<SoundPlayer>();
        private static SoundPlayer? coreHitSound;
        private static SoundPlayer? levelUpSound;
        private static SoundPlayer? gameOverSound;
        private static SoundPlayer? clickSound;

        public static bool IsMuted { get; set; } = false;

        public static void Init()
        {
            shootSounds = new[]
            {
                CreateSlideTone(420, 140, 0.055, 0.08, WaveType.Triangle),
                CreateSlideTone(460, 155, 0.055, 0.08, WaveType.Triangle),
                CreateSlideTone(390, 130, 0.055, 0.08, WaveType.Triangle)
            };

            popSounds = new[]
            {
                CreateSlideTone(180, 620, 0.085, 0.16, WaveType.Sine),
                CreateSlideTone(210, 680, 0.085, 0.16, WaveType.Sine),
                CreateSlideTone(160, 560, 0.085, 0.16, WaveType.Sine)
            };

            pickupSounds = new[]
            {
                CreateSlideTone(880, 1320, 0.06, 0.09, WaveType.Sine),
                CreateSlideTone(980, 1480, 0.06, 0.09, WaveType.Sine)
            };

            coreHitSound = CreateSlideTone(240, 75, 0.22, 0.24, WaveType.Triangle);

            levelUpSound = CreateMelody(new[]
            {
                (523.25, 0.08),
                (659.25, 0.08),
                (783.99, 0.10),
                (1046.50, 0.22)
            }, 0.16, WaveType.Triangle);

            gameOverSound = CreateSadTrombone();

            clickSound = CreateSlideTone(600, 800, 0.04, 0.12, WaveType.Sine);
        }

        public static void PlayShoot() => PlayRandom(shootSounds);
        public static void PlayPop() => PlayRandom(popSounds);
        public static void PlayPickup() => PlayRandom(pickupSounds);
        public static void PlayCoreHit() { if (!IsMuted) coreHitSound?.Play(); }
        public static void PlayLevelUp() { if (!IsMuted) levelUpSound?.Play(); }
        public static void PlayGameOver() { if (!IsMuted) gameOverSound?.Play(); }
        public static void PlayClick() { if (!IsMuted) clickSound?.Play(); }

        private static void PlayRandom(SoundPlayer[] pool)
        {
            if (IsMuted || pool.Length == 0) return;
            pool[rng.Next(pool.Length)].Play();
        }

        private enum WaveType { Sine, Triangle }

        private static SoundPlayer CreateSlideTone(double startFreq, double endFreq, double durationSec, double volume, WaveType wave)
        {
            int sampleRate = 22050;
            int samples = (int)(sampleRate * durationSec);
            byte[] pcm = new byte[samples * 2];
            double phase = 0;

            for (int i = 0; i < samples; i++)
            {
                double t = (double)i / samples;
                double freq = startFreq + (endFreq - startFreq) * t;
                phase += 2.0 * Math.PI * freq / sampleRate;

                double envelope = Math.Sin(Math.PI * Math.Pow(t, 0.5)) * (1.0 - t);
                double raw = wave == WaveType.Sine
                    ? Math.Sin(phase)
                    : (2.0 / Math.PI) * Math.Asin(Math.Sin(phase));

                short sample = (short)(raw * envelope * volume * short.MaxValue);
                pcm[i * 2] = (byte)(sample & 0xFF);
                pcm[i * 2 + 1] = (byte)((sample >> 8) & 0xFF);
            }

            return BuildWavPlayer(pcm, sampleRate);
        }

        private static SoundPlayer CreateMelody((double freq, double dur)[] notes, double volume, WaveType wave)
        {
            int sampleRate = 22050;
            using var ms = new MemoryStream();
            double phase = 0;

            foreach (var (freq, dur) in notes)
            {
                int samples = (int)(sampleRate * dur);
                for (int i = 0; i < samples; i++)
                {
                    double t = (double)i / samples;
                    phase += 2.0 * Math.PI * freq / sampleRate;
                    double envelope = Math.Sin(Math.PI * t);
                    double raw = wave == WaveType.Sine
                        ? Math.Sin(phase)
                        : (2.0 / Math.PI) * Math.Asin(Math.Sin(phase));

                    short sample = (short)(raw * envelope * volume * short.MaxValue);
                    ms.WriteByte((byte)(sample & 0xFF));
                    ms.WriteByte((byte)((sample >> 8) & 0xFF));
                }
            }

            return BuildWavPlayer(ms.ToArray(), sampleRate);
        }

        private static SoundPlayer CreateSadTrombone()
        {
            int sampleRate = 22050;
            var notes = new (double startFreq, double endFreq, double dur)[]
            {
                (311.13, 305.0, 0.22),
                (293.66, 288.0, 0.22),
                (277.18, 272.0, 0.22),
                (261.63, 235.0, 0.55)
            };

            using var ms = new MemoryStream();
            double phase = 0;

            for (int n = 0; n < notes.Length; n++)
            {
                var (f1, f2, dur) = notes[n];
                int samples = (int)(sampleRate * dur);
                for (int i = 0; i < samples; i++)
                {
                    double t = (double)i / samples;
                    double vibrato = (n == 3) ? Math.Sin(t * 28.0) * 6.0 : 0.0;
                    double freq = f1 + (f2 - f1) * t + vibrato;
                    phase += 2.0 * Math.PI * freq / sampleRate;

                    double envelope = Math.Min(1.0, t * 12.0) * (1.0 - t * 0.85);
                    double raw = (2.0 / Math.PI) * Math.Asin(Math.Sin(phase));

                    short sample = (short)(raw * envelope * 0.20 * short.MaxValue);
                    ms.WriteByte((byte)(sample & 0xFF));
                    ms.WriteByte((byte)((sample >> 8) & 0xFF));
                }
            }

            return BuildWavPlayer(ms.ToArray(), sampleRate);
        }

        private static SoundPlayer BuildWavPlayer(byte[] pcmData, int sampleRate)
        {
            var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + pcmData.Length);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(sampleRate);
                writer.Write(sampleRate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(pcmData.Length);
                writer.Write(pcmData);
            }
            stream.Position = 0;
            var player = new SoundPlayer(stream);
            player.Load();
            return player;
        }
    }
}