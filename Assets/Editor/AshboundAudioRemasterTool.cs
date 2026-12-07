using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Remasters all weak, clipping, or harsh SFX/ambience in Assets/Resources/Audio/,
/// removes duplicate step_stone .ogg stems, and synthesizes 14 missing organic gameplay WAVs.
/// Run via Tools/Ashbound/Remaster Audio Bank.
/// </summary>
public static class AshboundAudioRemasterTool
{
    private const string AudioDir = "Assets/Resources/Audio";

    [MenuItem("Tools/Ashbound/Remaster Audio Bank")]
    public static void RemasterAudioBankMenu()
    {
        int removed = RemoveDuplicateStems();
        int remastered = RemasterProblematicClips();
        int created = SynthesizeMissingClips();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log($"[AshboundAudioRemasterTool] Complete: removed={removed} duplicate stems, remastered={remastered} clips, synthesized={created} new WAVs.");
    }

    private static int RemoveDuplicateStems()
    {
        int count = 0;
        string[] dupes = { $"{AudioDir}/step_stone_0.ogg", $"{AudioDir}/step_stone_1.ogg" };
        foreach (string p in dupes)
        {
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(p) != null || File.Exists(p))
            {
                AssetDatabase.DeleteAsset(p);
                count++;
            }
        }
        return count;
    }

    private static int RemasterProblematicClips()
    {
        // Problem clips identified by AshboundLivePlaytester audio audit:
        // Clipping (>=0.99), Harsh/Hissy (ZCR > 3500 Hz), Weak (peak <= 0.17), or Seam (> 0.08)
        var targets = new Dictionary<string, (float targetPeak, int lpPasses, bool isLoop, float fadeMs)>
        {
            // Harsh & weak .ogg -> replace cleanly with smooth de-hissed .wav
            { "bird_chirp",        (0.72f, 5, false, 16f) },
            { "bird_garden",       (0.45f, 3, true,  30f) },
            { "sheep_baa",         (0.78f, 1, false, 10f) },
            { "ignite_fire",       (0.80f, 2, false, 8f) },
            { "step_sand_0",       (0.68f, 2, false, 8f) },
            { "step_sand_1",       (0.68f, 3, false, 8f) },
            { "step_water_0",      (0.72f, 2, false, 10f) },
            { "book_close",        (0.78f, 1, false, 8f) },
            { "book_flip",         (0.74f, 3, false, 10f) },
            { "chop_wood_2",       (0.84f, 1, false, 6f) },
            { "mine_rock_2",       (0.82f, 1, false, 10f) },
            // Clipping / harsh / weak .wav -> remaster in-place cleanly
            { "drink_bottle",      (0.80f, 1, false, 10f) },
            { "drink_gulp",        (0.80f, 1, false, 10f) },
            { "eat_bite_1",        (0.82f, 1, false, 8f) },
            { "eat_crunch",        (0.76f, 3, false, 10f) },
            { "monster_roar_0",    (0.84f, 1, false, 15f) },
            { "monster_roar_1",    (0.84f, 1, false, 15f) },
            { "slash_0",           (0.82f, 1, false, 8f) },
            { "slash_1",           (0.82f, 1, false, 8f) },
            { "water_splash",      (0.76f, 3, false, 14f) },
            { "fire_crackle_loop", (0.58f, 1, true,  25f) },
            { "wind_forest",       (0.55f, 2, true,  30f) },
            { "wind_desert",       (0.55f, 3, true,  350f) },
            { "wind_arctic",       (0.55f, 2, true,  30f) },
        };

        int processed = 0;
        foreach (var kv in targets)
        {
            string stem = kv.Key;
            string oggPath = $"{AudioDir}/{stem}.ogg";
            string wavPath = $"{AudioDir}/{stem}.wav";
            string srcPath = File.Exists(oggPath) ? oggPath : (File.Exists(wavPath) ? wavPath : null);
            if (srcPath == null) continue;

            AudioImporter imp = AssetImporter.GetAtPath(srcPath) as AudioImporter;
            if (imp != null && imp.loadInBackground)
            {
                imp.loadInBackground = false;
                imp.SaveAndReimport();
            }

            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(srcPath);
            if (clip == null || clip.samples <= 0) continue;

            float[] raw = new float[clip.samples * clip.channels];
            if (!clip.GetData(raw, 0)) continue;

            // Collapse to mono cleanly
            float[] mono = new float[clip.samples];
            int ch = Mathf.Max(1, clip.channels);
            for (int i = 0; i < clip.samples; i++)
            {
                double sum = 0.0;
                for (int c = 0; c < ch; c++) sum += raw[i * ch + c];
                mono[i] = (float)(sum / ch);
            }

            // DC removal
            double mean = 0.0;
            for (int i = 0; i < mono.Length; i++) mean += mono[i];
            mean /= Math.Max(1, mono.Length);
            for (int i = 0; i < mono.Length; i++) mono[i] -= (float)mean;

            // Gentle soft-knee de-clip
            for (int i = 0; i < mono.Length; i++)
                mono[i] = (float)Math.Tanh(mono[i] * 1.15) * 0.88f;

            // Multi-pass warm 1-pole lowpass to tame synthetic high-frequency fizz
            float alpha = 0.34f;
            for (int pass = 0; pass < kv.Value.lpPasses; pass++)
            {
                float prev = mono[0];
                for (int i = 1; i < mono.Length; i++)
                {
                    prev = prev + alpha * (mono[i] - prev);
                    mono[i] = prev;
                }
            }

            // Loop seam crossfade OR edge fade-in/out
            int fadeSamples = Mathf.Min(mono.Length / 4, Mathf.RoundToInt(clip.frequency * (kv.Value.fadeMs / 1000f)));
            if (kv.Value.isLoop && fadeSamples > 16)
            {
                for (int i = 0; i < fadeSamples; i++)
                {
                    float t = (float)i / fadeSamples;
                    int tailIdx = mono.Length - fadeSamples + i;
                    float mixed = mono[i] * t + mono[tailIdx] * (1f - t);
                    mono[i] = mixed;
                    mono[tailIdx] = mixed;
                }
            }
            else if (fadeSamples > 4)
            {
                for (int i = 0; i < fadeSamples; i++)
                {
                    float w = (float)i / fadeSamples;
                    mono[i] *= w;
                    mono[mono.Length - 1 - i] *= w;
                }
            }

            // Normalize peak cleanly
            float peak = 0f;
            for (int i = 0; i < mono.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(mono[i]));
            if (peak > 1e-5f)
            {
                float gain = kv.Value.targetPeak / peak;
                for (int i = 0; i < mono.Length; i++) mono[i] = Mathf.Clamp(mono[i] * gain, -0.95f, 0.95f);
            }

            WriteMonoWav(wavPath, clip.frequency, mono);
            if (srcPath == oggPath) AssetDatabase.DeleteAsset(oggPath);
            processed++;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        return processed;
    }

    private static int SynthesizeMissingClips()
    {
        const int sr = 44100;
        var rng = new System.Random(20261207);
        int created = 0;

        // 1. horse_gallop.wav - double earthy hoofbeat
        WriteClip("horse_gallop", sr, 0.28f, rng, (t, dur, n) =>
        {
            float beat1 = t < 0.11f ? Mathf.Exp(-t * 38f) * (Mathf.Sin(2f * Mathf.PI * (115f - t * 420f) * t) * 0.72f + n * 0.35f) : 0f;
            float t2 = t - 0.12f;
            float beat2 = (t2 >= 0f && t2 < 0.14f) ? Mathf.Exp(-t2 * 34f) * (Mathf.Sin(2f * Mathf.PI * (135f - t2 * 450f) * t2) * 0.65f + n * 0.38f) : 0f;
            return (beat1 + beat2) * 0.85f;
        }, lpPasses: 2);
        created++;

        // 2. horse_neigh.wav - warm harmonic whinny descending formant
        WriteClip("horse_neigh", sr, 0.78f, rng, (t, dur, n) =>
        {
            float p = t / dur;
            float env = Mathf.Sin(Mathf.PI * Mathf.Pow(p, 0.65f)) * Mathf.Exp(-p * 1.4f);
            float f0 = Mathf.Lerp(560f, 320f, p) + Mathf.Sin(t * 28f * Mathf.PI) * 32f;
            float sig = Mathf.Sin(2f * Mathf.PI * f0 * t) * 0.55f
                      + Mathf.Sin(2f * Mathf.PI * f0 * 2.02f * t) * 0.25f
                      + Mathf.Sin(2f * Mathf.PI * f0 * 3.01f * t) * 0.12f;
            return (sig + n * 0.08f) * env;
        }, lpPasses: 2);
        created++;

        // 3. player_jump.wav - brisk cloth lift + light thump
        WriteClip("player_jump", sr, 0.14f, rng, (t, dur, n) =>
        {
            float p = t / dur;
            float env = Mathf.Sin(Mathf.PI * p) * Mathf.Exp(-p * 3.5f);
            return (Mathf.Sin(2f * Mathf.PI * (140f + p * 120f) * t) * 0.45f + n * 0.40f) * env;
        }, lpPasses: 3);
        created++;

        // 4. player_land.wav - weighty boot earth landing thud
        WriteClip("player_land", sr, 0.18f, rng, (t, dur, n) =>
        {
            float env = Mathf.Exp(-t * 24f);
            float thud = Mathf.Sin(2f * Mathf.PI * (92f - t * 240f) * t);
            return (thud * 0.75f + n * 0.38f) * env;
        }, lpPasses: 2);
        created++;

        // 5. item_pickup.wav - warm organic two-note pluck
        WriteClip("item_pickup", sr, 0.19f, rng, (t, dur, n) =>
        {
            float a = Mathf.Exp(-t * 26f) * Mathf.Sin(2f * Mathf.PI * 520f * t);
            float b = t > 0.06f ? Mathf.Exp(-(t - 0.06f) * 20f) * Mathf.Sin(2f * Mathf.PI * 760f * (t - 0.06f)) : 0f;
            return (a * 0.55f + b * 0.65f);
        }, lpPasses: 1);
        created++;

        // 6. swing_whoosh.wav - airy bandpass swoosh
        WriteClip("swing_whoosh", sr, 0.20f, rng, (t, dur, n) =>
        {
            float p = t / dur;
            float env = Mathf.Sin(Mathf.PI * p);
            float tone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 130f, p) * t) * 0.25f;
            return (n * 0.75f + tone) * env * env;
        }, lpPasses: 3);
        created++;

        // 7. tree_fall.wav - timber crack + heavy canopy crash
        WriteClip("tree_fall", sr, 1.15f, rng, (t, dur, n) =>
        {
            float creak = t < 0.45f ? Mathf.Exp(-t * 3f) * Mathf.Sin(2f * Mathf.PI * (165f - t * 80f) * t) * (0.4f + 0.6f * Mathf.Sin(t * 24f)) : 0f;
            float tc = t - 0.52f;
            float crash = tc >= 0f ? Mathf.Exp(-tc * 4.2f) * (Mathf.Sin(2f * Mathf.PI * (78f - tc * 40f) * tc) * 0.68f + n * 0.55f) : 0f;
            return creak * 0.45f + crash;
        }, lpPasses: 2);
        created++;

        // 8. rock_shatter.wav - heavy stone scrape & crumble
        WriteClip("rock_shatter", sr, 0.42f, rng, (t, dur, n) =>
        {
            float env = Mathf.Exp(-t * 7.5f) * Mathf.Min(1f, t / 0.02f);
            float rumble = Mathf.Sin(2f * Mathf.PI * (110f + Mathf.Sin(t * 45f) * 35f) * t);
            return (rumble * 0.55f + n * 0.55f) * env;
        }, lpPasses: 2);
        created++;

        // 9. wood_creak.wav - chest lid timber creak
        WriteClip("wood_creak", sr, 0.38f, rng, (t, dur, n) =>
        {
            float p = t / dur;
            float env = Mathf.Sin(Mathf.PI * p) * 0.9f;
            float f = Mathf.Lerp(190f, 265f, p) + Mathf.Sin(t * 36f) * 14f;
            float sig = Mathf.Sin(2f * Mathf.PI * f * t) * 0.65f + Mathf.Sin(2f * Mathf.PI * f * 1.98f * t) * 0.25f;
            return (sig + n * 0.14f) * env;
        }, lpPasses: 2);
        created++;

        // 10. trap_snap.wav - sharp wooden latch snap
        WriteClip("trap_snap", sr, 0.16f, rng, (t, dur, n) =>
        {
            float env = Mathf.Exp(-t * 36f);
            float click = Mathf.Sin(2f * Mathf.PI * (340f - t * 1400f) * t);
            return (click * 0.65f + n * 0.55f) * env;
        }, lpPasses: 2);
        created++;

        // 11. player_hurt.wav - low impact grunt thud
        WriteClip("player_hurt", sr, 0.26f, rng, (t, dur, n) =>
        {
            float p = t / dur;
            float env = Mathf.Exp(-t * 14f) * Mathf.Min(1f, t / 0.015f);
            float f = Mathf.Lerp(165f, 95f, p);
            return (Mathf.Sin(2f * Mathf.PI * f * t) * 0.72f + Mathf.Sin(2f * Mathf.PI * f * 1.5f * t) * 0.25f + n * 0.20f) * env;
        }, lpPasses: 2);
        created++;

        // 12. bridge_complete.wav - warm celebratory acoustic chord
        WriteClip("bridge_complete", sr, 0.85f, rng, (t, dur, n) =>
        {
            float env1 = Mathf.Exp(-t * 3.8f) * Mathf.Min(1f, t / 0.015f);
            float env2 = t > 0.10f ? Mathf.Exp(-(t - 0.10f) * 3.5f) : 0f;
            float env3 = t > 0.20f ? Mathf.Exp(-(t - 0.20f) * 3.2f) : 0f;
            float c4 = Mathf.Sin(2f * Mathf.PI * 261.6f * t) * env1;
            float e4 = Mathf.Sin(2f * Mathf.PI * 329.6f * t) * env2;
            float g4 = Mathf.Sin(2f * Mathf.PI * 392.0f * t) * env3;
            return (c4 + e4 + g4) * 0.42f;
        }, lpPasses: 1);
        created++;

        // 13. swim_stroke.wav - warm water sweep
        WriteClip("swim_stroke", sr, 0.34f, rng, (t, dur, n) =>
        {
            float p = t / dur;
            float env = Mathf.Sin(Mathf.PI * p) * Mathf.Exp(-p * 1.8f);
            float wave = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 95f, p) * t) * 0.22f;
            return (n * 0.80f + wave) * env;
        }, lpPasses: 4);
        created++;

        // 14. ocean_waves_loop.wav - 6-second seamless warm rolling ocean surf (smooth periodic loop)
        int surfSamples = sr * 6;
        float[] surf = new float[surfSamples];
        float lp1 = 0f, lp2 = 0f, lp3 = 0f, lp4 = 0f;
        for (int i = 0; i < surfSamples; i++)
        {
            float t = (float)i / sr;
            float swell = 0.35f + 0.65f * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * (t / 6.0f) * 2f));
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp1 = lp1 + 0.08f * (white - lp1);
            lp2 = lp2 + 0.08f * (lp1 - lp2);
            lp3 = lp3 + 0.08f * (lp2 - lp3);
            lp4 = lp4 + 0.08f * (lp3 - lp4);
            surf[i] = (lp4 + Mathf.Sin(2f * Mathf.PI * 68f * t) * 0.06f) * swell;
        }
        // Taper start & end over 0.25s to zero so loop seam is mathematically 0.00
        int seam = Mathf.RoundToInt(sr * 0.25f);
        for (int i = 0; i < seam; i++)
        {
            float w = (float)i / seam;
            surf[i] *= w;
            surf[surfSamples - 1 - i] *= w;
        }
        NormalizePeak(surf, 0.52f);
        WriteMonoWav($"{AudioDir}/ocean_waves_loop.wav", sr, surf);
        created++;

        return created;
    }

    private static void WriteClip(string stem, int sr, float duration, System.Random rng, Func<float, float, float, float> sampleFn, int lpPasses)
    {
        int len = Mathf.Max(128, Mathf.RoundToInt(sr * duration));
        float[] buf = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            float n = (float)(rng.NextDouble() * 2.0 - 1.0);
            buf[i] = sampleFn(t, duration, n);
        }

        for (int p = 0; p < lpPasses; p++)
        {
            float prev = buf[0];
            for (int i = 1; i < len; i++)
            {
                prev = prev + 0.35f * (buf[i] - prev);
                buf[i] = prev;
            }
        }

        int fade = Mathf.Min(len / 8, Mathf.RoundToInt(sr * 0.008f));
        for (int i = 0; i < fade; i++)
        {
            float w = (float)i / fade;
            buf[i] *= w;
            buf[len - 1 - i] *= w;
        }

        NormalizePeak(buf, 0.80f);
        WriteMonoWav($"{AudioDir}/{stem}.wav", sr, buf);
    }

    private static void NormalizePeak(float[] buf, float targetPeak)
    {
        float peak = 0f;
        for (int i = 0; i < buf.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(buf[i]));
        if (peak > 1e-5f)
        {
            float gain = targetPeak / peak;
            for (int i = 0; i < buf.Length; i++) buf[i] = Mathf.Clamp(buf[i] * gain, -0.95f, 0.95f);
        }
    }

    private static void WriteMonoWav(string path, int sampleRate, float[] samples)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
        using (var bw = new BinaryWriter(fs))
        {
            int dataBytes = samples.Length * 2;
            bw.Write(new[] { 'R', 'I', 'F', 'F' });
            bw.Write(36 + dataBytes);
            bw.Write(new[] { 'W', 'A', 'V', 'E' });
            bw.Write(new[] { 'f', 'm', 't', ' ' });
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write((short)1); // Mono
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(new[] { 'd', 'a', 't', 'a' });
            bw.Write(dataBytes);
            for (int i = 0; i < samples.Length; i++)
            {
                short v = (short)Mathf.Clamp(Mathf.RoundToInt(samples[i] * 32760f), -32767, 32767);
                bw.Write(v);
            }
        }
    }
}
