// 効果音（ブラウザ版の sfx / urSound と同じ音をプログラムで作る。音のファイルは使わない）
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sereness
{
    public static class Sfx
    {
        public static AudioSource Src;
        const int SR = 44100;
        static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        static readonly System.Random Rng = new System.Random(7);

        /// <summary>鳴らす（オプションで「鳴らさない」なら鳴らさない）</summary>
        public static void Play(string kind)
        {
            if (Src == null || !Options.Sound) return;
            if (!Clips.TryGetValue(kind, out var c)) { c = Make(kind); Clips[kind] = c; }
            if (c != null) Src.PlayOneShot(c, Options.Vol * 1.6f);
        }

        static AudioClip Make(string kind)
        {
            float len = kind == "ur" ? 1.4f : kind == "fx" ? 0.75f : 0.4f;
            var b = new float[(int)(SR * len)];
            switch (kind)
            {
                case "click": Tone(b, 1250, 0, .06f, 2, .22f, .002f); Tone(b, 1870, .015f, .05f, 0, .1f, .002f); break;
                case "draw": Noise(b, 0, .16f, .35f, 2600); Tone(b, 660, .03f, .14f, 0, .12f, .005f, 990); break;
                case "fx": { float[] f = { 784, 988, 1175, 1568 }; for (int i = 0; i < 4; i++) Tone(b, f[i], i * .05f, .5f, 2, .14f, .005f); Noise(b, 0, .3f, .08f, 6000); } break;
                case "hit": Tone(b, 180, 0, .18f, 1, .12f, .002f, 70); Noise(b, 0, .12f, .25f, 900); break;
                case "ur":
                    {
                        float[] f = { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f };
                        for (int i = 0; i < 5; i++) Tone(b, f[i], i * .09f, .9f, 2, .16f, .02f);
                    }
                    break;
                default: return null;
            }
            var clip = AudioClip.Create("sfx_" + kind, b.Length, 1, SR, false);
            clip.SetData(b, 0);
            return clip;
        }

        /// <summary>音を足す。wave：0 サイン / 1 矩形 / 2 三角。音量は attack で上がり、dur で小さくなる</summary>
        static void Tone(float[] b, float f, float t, float dur, int wave, float vol, float attack, float glideTo = 0)
        {
            int s0 = (int)(t * SR), n = (int)(dur * SR); double ph = 0;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float u = i / (float)SR;
                float freq = glideTo > 0 ? f * Mathf.Pow(glideTo / f, u / dur) : f;
                ph += freq / SR; float x = (float)(ph % 1.0);
                float w = wave == 0 ? Mathf.Sin(x * 2 * Mathf.PI) : wave == 1 ? (x < .5f ? 1 : -1) : 1 - 4 * Mathf.Abs(x - .5f);
                float env = u < attack ? u / attack : vol * Mathf.Pow(.0008f / vol, (u - attack) / Mathf.Max(.001f, dur - attack)) / vol;
                b[s0 + i] += w * vol * Mathf.Clamp01(env);
            }
        }
        /// <summary>ざーっという音（freq のあたりだけ残す）</summary>
        static void Noise(float[] b, float t, float dur, float vol, float freq)
        {
            int s0 = (int)(t * SR), n = (int)(dur * SR);
            float a = Mathf.Exp(-2 * Mathf.PI * freq / SR), lp = 0, lp2 = 0;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float x = (float)(Rng.NextDouble() * 2 - 1);
                lp = (1 - a) * x + a * lp; lp2 = (1 - a * .5f) * lp + a * .5f * lp2;   // ゆるい帯域通過
                float env = vol * Mathf.Pow(.0008f / vol, i / (float)n);
                b[s0 + i] += (lp - lp2 * .6f) * env * 2.2f;
            }
        }
    }
}
