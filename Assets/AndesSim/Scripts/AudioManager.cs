using UnityEngine;

namespace AndesSim
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioManager : MonoBehaviour
    {
        [Range(0f, 1f)] public float volume = 0.2f;
        [SerializeField] AudioClip[] foleyClips = System.Array.Empty<AudioClip>();

        AudioSource source;
        AudioSource foley;
        MentorPresenter mentor;
        bool foleyPaused;
        AudioClip notice;
        AudioClip evidence;
        AudioClip result;
        AudioClip inspect;
        AudioClip travel;
        AudioClip control;
        AudioClip pulse;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            mentor = GetComponent<MentorPresenter>();
            foley = gameObject.AddComponent<AudioSource>();
            foley.playOnAwake = false;
            foley.spatialBlend = 0f;
            foley.priority = 150;
            notice = CreateCue("AndesSim_Aviso", 0.14f, 440f, 493.88f);
            evidence = CreateCue("AndesSim_Evidencia", 0.23f, 523.25f, 659.25f);
            result = CreateCue("AndesSim_Resultado", 0.35f, 392f, 523.25f);
            inspect = CreateCue("AndesSim_Inspeccion", 0.10f, 860f, 580f);
            travel = CreateCue("AndesSim_Traslado", 0.21f, 260f, 640f);
            control = CreateCue("AndesSim_Control_Activo", 0.22f, 392f, 783.99f);
            pulse = CreateCue("AndesSim_Pulso_Orden", 0.054f, 1320f, 990f);
        }

        public void PlayNotice() => Play(notice);
        public void PlayEvidence() => Play(evidence);
        public void PlayResult() => Play(result);
        public void PlayInspect() => Play(inspect, .65f);
        public void PlayTravel() => Play(travel, .8f);
        public void PlayControl() => Play(control);
        public void PlayPulse() => Play(pulse, .27f);

        public void PlayFoley(string cue)
        {
            if (foley == null || MobileExperience.IsPaused) return;
            foreach (var clip in foleyClips)
            {
                if (clip == null || clip.name != cue) continue;
                StopFoley();
                foley.volume = volume * (mentor != null && mentor.IsVoicePlaying ? .72f : 1f);
                foley.clip = clip;
                foley.Play();
                return;
            }
        }

        void Update()
        {
            if (foley == null || foley.clip == null) return;
            bool pause = MobileExperience.IsPaused || (mentor != null && mentor.PresentationPaused);
            if (pause && foley.isPlaying)
            {
                foley.Pause();
                foleyPaused = true;
            }
            else if (!pause && foleyPaused)
            {
                foleyPaused = false;
                foley.UnPause();
            }
        }

        public void StopFoley()
        {
            foleyPaused = false;
            if (foley == null) return;
            foley.Stop();
            foley.clip = null;
        }

        void Play(AudioClip clip, float gain = 1f)
        {
            if (!MobileExperience.IsPaused && source != null && source.isActiveAndEnabled && clip != null)
                source.PlayOneShot(clip, volume * gain);
        }

        void OnDestroy()
        {
            if (notice != null) Destroy(notice);
            if (evidence != null) Destroy(evidence);
            if (result != null) Destroy(result);
            if (inspect != null) Destroy(inspect);
            if (travel != null) Destroy(travel);
            if (control != null) Destroy(control);
            if (pulse != null) Destroy(pulse);
        }

        static AudioClip CreateCue(string name, float duration, float fromHz, float toHz)
        {
            const int sampleRate = 22050;
            var samples = new float[Mathf.CeilToInt(duration * sampleRate)];
            float attack = Mathf.Min(.015f, duration * .15f);
            float release = Mathf.Min(.08f, duration * .7f);
            float phase = 0f;

            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)sampleRate;
                float frequency = Mathf.Lerp(fromHz, toHz, time / duration);
                float envelope = Mathf.Clamp01(time / attack) * Mathf.Clamp01((duration - time) / release);
                phase += 2f * Mathf.PI * frequency / sampleRate;
                samples[i] = 0.5f * envelope * Mathf.Sin(phase);
            }

            var clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
