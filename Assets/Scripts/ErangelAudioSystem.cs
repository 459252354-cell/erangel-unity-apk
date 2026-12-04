using UnityEngine;

namespace ErangelNextGen
{
    public class ErangelAudioSystem : MonoBehaviour
    {
        public static ErangelAudioSystem Instance;

        public bool Muted { get; private set; } = false;

        private AudioSource _bgmSrc;
        private AudioSource _sfxSrc;
        private AudioSource _loopSrc;

        private AudioClip _bgmClip;
        private AudioClip _clipAR;
        private AudioClip _clipSMG;
        private AudioClip _clipSniper;
        private AudioClip _clipShotgun;
        private AudioClip _clipReload;
        private AudioClip _clipFootstep;
        private AudioClip _clipHit;
        private AudioClip _clipHeadshot;
        private AudioClip _clipExplosion;
        private AudioClip _clipHeal;
        private AudioClip _clipClick;
        private AudioClip _clipEngine;
        private AudioClip _clipPlane;
        private AudioClip _clipWind;

        public void InitAudio()
        {
            Instance = this;
            _bgmSrc = gameObject.AddComponent<AudioSource>();
            _bgmSrc.loop = true;
            _bgmSrc.volume = 0.42f;
            _bgmSrc.playOnAwake = false;

            _sfxSrc = gameObject.AddComponent<AudioSource>();
            _sfxSrc.playOnAwake = false;
            _sfxSrc.volume = 0.85f;

            _loopSrc = gameObject.AddComponent<AudioSource>();
            _loopSrc.loop = true;
            _loopSrc.playOnAwake = false;
            _loopSrc.volume = 0.35f;

            _bgmClip = Resources.Load<AudioClip>("Audio/lobby_bgm");
            if (_bgmClip != null)
            {
                _bgmSrc.clip = _bgmClip;
                _bgmSrc.Play();
            }

            _clipAR = Resources.Load<AudioClip>("Audio/SFX/gun_m416") ?? GenGunshot(0.18f, 190f, 0.9f);
            _clipSMG = Resources.Load<AudioClip>("Audio/SFX/gun_ump45") ?? GenGunshot(0.11f, 340f, 0.72f);
            _clipSniper = Resources.Load<AudioClip>("Audio/SFX/gun_awm") ?? GenGunshot(0.36f, 115f, 1.0f);
            _clipShotgun = Resources.Load<AudioClip>("Audio/SFX/gun_s686") ?? GenGunshot(0.28f, 130f, 0.95f);
            _clipReload = Resources.Load<AudioClip>("Audio/SFX/reload") ?? GenReload();
            _clipFootstep = Resources.Load<AudioClip>("Audio/SFX/step_grass") ?? GenFootstep();
            _clipHit = GenTone(0.06f, 1150f, 0.55f);
            _clipHeadshot = Resources.Load<AudioClip>("Audio/SFX/kill_confirm") ?? GenTone(0.11f, 1850f, 0.78f);
            _clipExplosion = Resources.Load<AudioClip>("Audio/SFX/explosion") ?? GenExplosion();
            _clipHeal = Resources.Load<AudioClip>("Audio/SFX/med_use") ?? GenTone(0.22f, 660f, 0.4f);
            _clipClick = Resources.Load<AudioClip>("Audio/SFX/ui_click") ?? GenTone(0.035f, 880f, 0.3f);
            _clipEngine = GenHum(1.0f, 62f, 0.25f);
            _clipPlane = GenHum(1.2f, 92f, 0.32f);
            _clipWind = GenHum(1.4f, 180f, 0.22f);
        }

        public void SetMuted(bool m)
        {
            Muted = m;
            AudioListener.volume = m ? 0f : 1f;
        }

        public void SetLobbyBgmActive(bool active)
        {
            if (_bgmSrc == null || _bgmClip == null) return;
            if (active && !_bgmSrc.isPlaying) _bgmSrc.Play();
            else if (!active && _bgmSrc.isPlaying) _bgmSrc.Stop();
        }

        public void PlayGunshot(WeaponClass wc)
        {
            if (Muted || _sfxSrc == null) return;
            AudioClip c = _clipAR;
            if (wc == WeaponClass.SMG) c = _clipSMG;
            else if (wc == WeaponClass.Sniper || wc == WeaponClass.DMR) c = _clipSniper;
            else if (wc == WeaponClass.Shotgun) c = _clipShotgun;
            _sfxSrc.pitch = Random.Range(0.94f, 1.06f);
            _sfxSrc.PlayOneShot(c, 0.85f);
        }

        public void PlayReload() { PlayOne(_clipReload, 0.7f, 1f); }
        public void PlayFootstep() { PlayOne(_clipFootstep, 0.45f, Random.Range(0.88f, 1.12f)); }
        public void PlayHit(bool head) { PlayOne(head ? _clipHeadshot : _clipHit, head ? 0.8f : 0.6f, 1f); }
        public void PlayExplosion() { PlayOne(_clipExplosion, 0.95f, Random.Range(0.92f, 1.05f)); }
        public void PlayHeal() { PlayOne(_clipHeal, 0.55f, 1f); }
        public void PlayClick() { PlayOne(_clipClick, 0.45f, 1f); }

        public void SetAmbientLoop(int mode) // 0=none, 1=vehicle, 2=plane
        {
            if (_loopSrc == null) return;
            if (mode == 0)
            {
                if (_loopSrc.isPlaying) _loopSrc.Stop();
                return;
            }
            AudioClip target = mode == 1 ? _clipEngine : (mode == 2 ? _clipPlane : _clipWind);
            if (_loopSrc.clip != target || !_loopSrc.isPlaying)
            {
                _loopSrc.clip = target;
                _loopSrc.Play();
            }
        }

        private void PlayOne(AudioClip c, float vol, float pitch)
        {
            if (Muted || _sfxSrc == null || c == null) return;
            _sfxSrc.pitch = pitch;
            _sfxSrc.PlayOneShot(c, vol);
        }

        private static AudioClip GenGunshot(float dur, float baseFreq, float gain)
        {
            int sr = 22050;
            int n = Mathf.Max(256, (int)(sr * dur));
            float[] data = new float[n];
            uint seed = 2463534242u;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * (14f / dur * 0.2f + 18f));
                seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
                float noise = ((seed & 0xffff) / 32768f) - 1f;
                float punch = Mathf.Sin(2f * Mathf.PI * (baseFreq * Mathf.Exp(-t * 14f)) * t);
                data[i] = Mathf.Clamp((noise * 0.72f + punch * 0.48f) * env * gain, -1f, 1f);
            }
            return MakeClip("gun", data, sr);
        }

        private static AudioClip GenReload()
        {
            int sr = 22050;
            int n = (int)(sr * 0.25f);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float c1 = (t < 0.06f) ? Mathf.Sin(2f * Mathf.PI * 520f * t) * Mathf.Exp(-t * 40f) : 0f;
                float c2 = (t > 0.14f) ? Mathf.Sin(2f * Mathf.PI * 760f * (t - 0.14f)) * Mathf.Exp(-(t - 0.14f) * 35f) : 0f;
                data[i] = Mathf.Clamp((c1 + c2) * 0.7f, -1f, 1f);
            }
            return MakeClip("reload", data, sr);
        }

        private static AudioClip GenFootstep()
        {
            int sr = 22050;
            int n = (int)(sr * 0.09f);
            float[] data = new float[n];
            uint seed = 918273645u;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
                float noise = ((seed & 0xffff) / 32768f) - 1f;
                float thud = Mathf.Sin(2f * Mathf.PI * 95f * t);
                data[i] = (noise * 0.4f + thud * 0.5f) * Mathf.Exp(-t * 36f) * 0.55f;
            }
            return MakeClip("step", data, sr);
        }

        private static AudioClip GenExplosion()
        {
            int sr = 22050;
            int n = (int)(sr * 0.75f);
            float[] data = new float[n];
            uint seed = 135792468u;
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
                float noise = ((seed & 0xffff) / 32768f) - 1f;
                lp = lp * 0.86f + noise * 0.14f;
                float boom = Mathf.Sin(2f * Mathf.PI * (58f * Mathf.Exp(-t * 2.5f)) * t);
                data[i] = Mathf.Clamp((lp * 1.4f + boom * 0.8f) * Mathf.Exp(-t * 3.8f), -1f, 1f);
            }
            return MakeClip("boom", data, sr);
        }

        private static AudioClip GenTone(float dur, float freq, float gain)
        {
            int sr = 22050;
            int n = Mathf.Max(128, (int)(sr * dur));
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * (8f / dur * 0.35f)) * gain;
            }
            return MakeClip("tone", data, sr);
        }

        private static AudioClip GenHum(float dur, float freq, float gain)
        {
            int sr = 22050;
            int n = (int)(sr * dur);
            float[] data = new float[n];
            uint seed = 44556677u;
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
                float noise = ((seed & 0xffff) / 32768f) - 1f;
                lp = lp * 0.92f + noise * 0.08f;
                float h = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.25f;
                data[i] = (h + lp * 0.6f) * gain;
            }
            return MakeClip("hum", data, sr);
        }

        private static AudioClip MakeClip(string name, float[] samples, int sr)
        {
            var c = AudioClip.Create(name, samples.Length, 1, sr, false);
            c.SetData(samples, 0);
            return c;
        }
    }
}
