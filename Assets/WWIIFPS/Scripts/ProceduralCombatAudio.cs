using UnityEngine;

namespace WWIIFPS
{
    public static class ProceduralCombatAudio
    {
        private const int SampleRate = 44100;
        private static AudioClip rifleShot;
        private static AudioClip boltAction;
        private static AudioClip cannonShot;
        private static AudioClip piatShot;
        private static AudioClip armorImpact;
        private static AudioClip tankEngine;
        private static AudioClip panzerEngine;
        private static AudioClip tankTrackClatter;
        private static AudioClip predawnWind;
        private static AudioClip wetStoneFootstep;
        private static AudioClip lightRain;
        private static AudioClip bodyImpact;

        public static AudioClip RifleShot => rifleShot ??= BuildBallisticReport("Lee-Enfield report",
            1.18f, 1974, 178f, 26f, 86f, 0.48f, 0.17f);
        public static AudioClip BoltAction => boltAction ??= BuildBolt();
        public static AudioClip CannonShot => cannonShot ??= BuildBallisticReport("75 mm cannon report",
            2.45f, 1944, 104f, 12f, 36f, 0.92f, 0.32f);
        public static AudioClip PiatShot => piatShot ??= BuildImpact("PIAT spring and bomb", 0.92f,
            0.58f, 68f, 0.58f, 1942);
        public static AudioClip ArmorImpact => armorImpact ??= BuildImpact("Armor penetration impact",
            1.20f, 0.86f, 54f, 0.72f, 7531944);
        public static AudioClip TankEngine => tankEngine ??= BuildEngine();
        public static AudioClip PanzerEngine => panzerEngine ??= BuildPanzerEngine();
        public static AudioClip TankTrackClatter => tankTrackClatter ??= BuildTrackClatter();
        public static AudioClip PredawnWind => predawnWind ??= BuildWind();
        public static AudioClip WetStoneFootstep => wetStoneFootstep ??= BuildFootstep();
        public static AudioClip LightRain => lightRain ??= BuildRain();
        public static AudioClip BodyImpact => bodyImpact ??= BuildBodyImpact();

        private static AudioClip BuildBallisticReport(string name, float duration, int seed,
            float crackDecay, float barkDecay, float boomFrequency, float boomLevel, float echoLevel)
        {
            int count = Mathf.CeilToInt(duration * SampleRate);
            float[] direct = new float[count];
            float[] samples = new float[count];
            System.Random random = new System.Random(seed);
            float fastNoise = 0f;
            float slowNoise = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float rawNoise = (float)(random.NextDouble() * 2.0 - 1.0);
                fastNoise += (rawNoise - fastNoise) * 0.31f;
                slowNoise += (rawNoise - slowNoise) * 0.026f;
                float crack = (rawNoise - fastNoise) * Mathf.Exp(-t * crackDecay) * 1.28f;
                float bark = (fastNoise - slowNoise) * Mathf.Exp(-t * barkDecay) * 0.88f;
                float pressureFrequency = boomFrequency * (1f - Mathf.Clamp01(t * 1.5f) * 0.18f);
                float pressure = Mathf.Sin(t * Mathf.PI * 2f * pressureFrequency) *
                                 Mathf.Exp(-t * (boomFrequency > 60f ? 8.5f : 4.2f)) * boomLevel;
                float mechanicalSnap = Mathf.Sin(t * Mathf.PI * 2f * 720f) *
                                       Mathf.Exp(-t * 82f) * 0.13f;
                float attack = Mathf.Clamp01(t * 4200f);
                direct[i] = (crack + bark + pressure + mechanicalSnap) * attack;
            }

            int[] echoDelays =
            {
                Mathf.RoundToInt(0.105f * SampleRate),
                Mathf.RoundToInt(0.218f * SampleRate),
                Mathf.RoundToInt(0.365f * SampleRate)
            };
            float[] echoGains = { echoLevel, echoLevel * 0.62f, echoLevel * 0.37f };
            for (int i = 0; i < count; i++)
            {
                float value = direct[i];
                for (int echo = 0; echo < echoDelays.Length; echo++)
                {
                    int source = i - echoDelays[echo];
                    if (source >= 0) value += direct[source] * echoGains[echo];
                }
                samples[i] = (float)System.Math.Tanh(value * 1.18f) * 0.92f;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildImpact(string name, float duration, float noiseLevel,
            float fundamental, float lowLevel, int seed)
        {
            int count = Mathf.CeilToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random random = new System.Random(seed);
            float previousNoise = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                previousNoise = Mathf.Lerp(noise, previousNoise, 0.34f);
                float transient = Mathf.Exp(-t * 18f) * previousNoise * noiseLevel;
                float pressure = Mathf.Sin(t * Mathf.PI * 2f * fundamental) *
                                 Mathf.Exp(-t * 5.2f) * lowLevel;
                float ring = Mathf.Sin(t * Mathf.PI * 2f * fundamental * 2.37f) *
                             Mathf.Exp(-t * 9.5f) * lowLevel * 0.22f;
                float tailNoise = previousNoise * Mathf.Exp(-t * 3.4f) * noiseLevel * 0.16f;
                float attack = Mathf.Clamp01(t * 900f);
                samples[i] = Mathf.Clamp((transient + pressure + ring + tailNoise) * attack, -0.98f, 0.98f);
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildBolt()
        {
            const float duration = 0.58f;
            int count = Mathf.CeilToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random random = new System.Random(303);
            float[] clickTimes = { 0.025f, 0.16f, 0.34f, 0.48f };
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float value = 0f;
                foreach (float click in clickTimes)
                {
                    float age = t - click;
                    if (age < 0f || age > 0.09f) continue;
                    float metallic = Mathf.Sin(age * Mathf.PI * 2f * 1350f) * Mathf.Exp(-age * 62f);
                    float grit = (float)(random.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-age * 78f);
                    value += metallic * 0.30f + grit * 0.16f;
                }
                samples[i] = Mathf.Clamp(value, -0.8f, 0.8f);
            }
            AudioClip clip = AudioClip.Create("Lee-Enfield bolt", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildFootstep()
        {
            const float duration = 0.24f;
            int count = Mathf.CeilToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random random = new System.Random(18031944);
            float grit = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                grit += (noise - grit) * 0.18f;
                float heel = Mathf.Sin(t * Mathf.PI * 2f * 96f) * Mathf.Exp(-t * 34f) * 0.34f;
                float scrape = grit * Mathf.Exp(-t * 22f) * 0.42f;
                float toeAge = t - 0.062f;
                float toe = toeAge > 0f
                    ? Mathf.Sin(toeAge * Mathf.PI * 2f * 138f) * Mathf.Exp(-toeAge * 42f) * 0.16f
                    : 0f;
                samples[i] = Mathf.Clamp((heel + scrape + toe) * Mathf.Clamp01(t * 900f), -0.72f, 0.72f);
            }
            AudioClip clip = AudioClip.Create("Wet cobblestone footstep", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildBodyImpact()
        {
            const float duration = 0.52f;
            int count = Mathf.CeilToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random random = new System.Random(18031945);
            float cloth = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                cloth += (noise - cloth) * 0.075f;
                float thump = Mathf.Sin(t * Mathf.PI * 2f * 54f) * Mathf.Exp(-t * 13f) * 0.34f;
                float stone = Mathf.Sin(t * Mathf.PI * 2f * 112f) * Mathf.Exp(-t * 31f) * 0.10f;
                float fabric = cloth * Mathf.Exp(-t * 18f) * 0.22f;
                float settleAge = t - 0.085f;
                float settle = settleAge > 0f
                    ? Mathf.Sin(settleAge * Mathf.PI * 2f * 67f) *
                      Mathf.Exp(-settleAge * 24f) * 0.08f
                    : 0f;
                samples[i] = Mathf.Clamp((thump + stone + fabric + settle) *
                    Mathf.Clamp01(t * 700f), -0.58f, 0.58f);
            }
            AudioClip clip = AudioClip.Create("Body and webbing impact on wet stone",
                count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildEngine()
        {
            const float duration = 2f;
            int count = Mathf.CeilToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random random = new System.Random(1940);
            float filteredNoise = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float phaseWobble = Mathf.Sin(t * Mathf.PI * 2f * 1.5f) * 1.8f;
                float firing = Mathf.Sin(t * Mathf.PI * 2f * (42f + phaseWobble));
                float harmonic = Mathf.Sin(t * Mathf.PI * 2f * (84f + phaseWobble * 2f)) * 0.35f;
                float combustion = Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 2f * 21f));
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                filteredNoise = Mathf.Lerp(filteredNoise, noise, 0.035f);
                samples[i] = Mathf.Clamp((firing * 0.20f + harmonic * 0.10f +
                    combustion * filteredNoise * 0.12f), -0.55f, 0.55f);
            }
            AudioClip clip = AudioClip.Create("Sherman diesel engine loop", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildPanzerEngine()
        {
            const float duration = 2f;
            int count = Mathf.CeilToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random random = new System.Random(1201944);
            float intakeNoise = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float wobble = Mathf.Sin(t * Mathf.PI * 2f * 2.0f) * 1.25f;
                float firing = Mathf.Sin(t * Mathf.PI * 2f * (58f + wobble));
                float harmonic = Mathf.Sin(t * Mathf.PI * 2f * (116f + wobble * 2f)) * 0.30f;
                float gearWhine = Mathf.Sin(t * Mathf.PI * 2f * (188f + wobble * 1.3f)) * 0.055f;
                float exhaustPulse = Mathf.Max(0f,
                    Mathf.Sin(t * Mathf.PI * 2f * (29f + wobble * 0.5f)));
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                intakeNoise += (noise - intakeNoise) * 0.055f;
                samples[i] = Mathf.Clamp(firing * 0.17f + harmonic * 0.12f +
                    gearWhine + exhaustPulse * intakeNoise * 0.085f, -0.52f, 0.52f);
            }
            AudioClip clip = AudioClip.Create("Panzer IV Maybach petrol engine loop",
                count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildTrackClatter()
        {
            const float duration = 2f;
            int count = Mathf.CeilToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random random = new System.Random(75031944);
            float grit = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float raw = (float)(random.NextDouble() * 2.0 - 1.0);
                grit += (raw - grit) * 0.055f;
                float linkPhase = Mathf.Repeat(t, 0.0625f);
                float returnPhase = Mathf.Repeat(t + 0.028f, 0.091f);
                float primary = Mathf.Sin(linkPhase * Mathf.PI * 2f * 520f) *
                                Mathf.Exp(-linkPhase * 92f) * 0.23f;
                float returnRun = Mathf.Sin(returnPhase * Mathf.PI * 2f * 285f) *
                                  Mathf.Exp(-returnPhase * 72f) * 0.11f;
                float plateRattle = grit * (0.06f + Mathf.Exp(-linkPhase * 58f) * 0.14f);
                float lowChurn = Mathf.Sin(t * Mathf.PI * 2f * 34f) * 0.045f;
                samples[i] = Mathf.Clamp(primary + returnRun + plateRattle + lowChurn,
                    -0.52f, 0.52f);
            }
            AudioClip clip = AudioClip.Create("Sherman track and return-roller clatter",
                count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildWind()
        {
            const float duration = 4f;
            int count = Mathf.CeilToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random random = new System.Random(1803);
            float slow = 0f;
            float faster = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                slow = Mathf.Lerp(slow, noise, 0.0022f);
                faster = Mathf.Lerp(faster, noise, 0.014f);
                float gust = 0.62f + Mathf.Sin(t * Mathf.PI * 0.5f) * 0.18f +
                             Mathf.Sin(t * Mathf.PI * 1.5f) * 0.08f;
                samples[i] = Mathf.Clamp((slow * 0.64f + faster * 0.16f) * gust, -0.24f, 0.24f);
            }
            AudioClip clip = AudioClip.Create("Predawn mountain wind", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildRain()
        {
            const float duration = 4f;
            int count = Mathf.CeilToInt(duration * SampleRate);
            float[] samples = new float[count];
            System.Random random = new System.Random(4041944);
            float smooth = 0f;
            float nextDrop = 0.03f;
            float dropStarted = -1f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                smooth += (noise - smooth) * 0.12f;
                float hiss = (noise - smooth) * 0.045f + smooth * 0.018f;
                if (t >= nextDrop)
                {
                    dropStarted = t;
                    nextDrop += 0.025f + (float)random.NextDouble() * 0.095f;
                }
                float dropAge = t - dropStarted;
                float drop = dropAge >= 0f && dropAge < 0.028f
                    ? Mathf.Sin(dropAge * Mathf.PI * 2f * 1100f) * Mathf.Exp(-dropAge * 150f) * 0.055f
                    : 0f;
                samples[i] = Mathf.Clamp(hiss + drop, -0.16f, 0.16f);
            }
            AudioClip clip = AudioClip.Create("Light rain on stone", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
