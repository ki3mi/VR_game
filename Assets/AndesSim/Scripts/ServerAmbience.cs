using UnityEngine;

namespace AndesSim
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class ServerAmbience : MonoBehaviour
    {
        [SerializeField] AudioClip attackMusic;
        [SerializeField] AudioClip defenseMusic;
        [Range(0, 1)] public float volume = 0.2f;

        const float AnalysisGain = .55f;
        const float DialogueGain = .30f;
        const float DefenseTrackGain = .67f;
        const float GainFadePerSecond = .55f;
        AudioSource source;
        TrainingDirector training;
        MentorPresenter mentor;
        AudioClip lastTrack;
        bool paused;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.priority = 192;
            source.volume = 0f;
        }

        void Start()
        {
            training = FindAnyObjectByType<TrainingDirector>();
            mentor = FindAnyObjectByType<MentorPresenter>();
        }

        void Update()
        {
            if (MobileExperience.IsPaused || (mentor != null && mentor.PresentationPaused))
            {
                if (source.isPlaying)
                {
                    source.Pause();
                    paused = true;
                }
                return;
            }

            if (paused)
            {
                source.UnPause();
                paused = false;
            }

            var phase = training != null && training.isActiveAndEnabled
                ? TrainingPhaseVisuals.GetPhase(training.Stage)
                : GameManager.I != null && GameManager.I.mode == SimMode.Defensa
                    ? TrainingPhaseVisuals.Phase.Defense
                    : TrainingPhaseVisuals.Phase.Attack;
            bool analyzing = phase == TrainingPhaseVisuals.Phase.Analysis;
            if (!analyzing) lastTrack = phase == TrainingPhaseVisuals.Phase.Defense ? defenseMusic : attackMusic;
            else if (training.Stage == TrainingStage.Welcome) lastTrack = attackMusic;
            AudioClip requested = analyzing && lastTrack == null ? attackMusic : lastTrack;
            float targetVolume = volume * (analyzing ? AnalysisGain : 1f);
            if (requested != null && requested == defenseMusic) targetVolume *= DefenseTrackGain;
            if (mentor != null && (mentor.IsMentorTyping || mentor.IsVoicePlaying))
                targetVolume *= DialogueGain;

            float gainStep = GainFadePerSecond * Time.unscaledDeltaTime;
            if (source.clip != requested)
            {
                source.volume = Mathf.MoveTowards(source.volume, 0f, gainStep);
                if (source.volume > 0f) return;
                source.Stop();
                source.clip = requested;
                if (requested != null) source.Play();
            }
            source.volume = Mathf.MoveTowards(source.volume, targetVolume, gainStep);
        }

        void OnDisable()
        {
            if (source == null) return;
            source.Stop();
            source.clip = null;
            source.volume = 0f;
            paused = false;
            lastTrack = null;
        }
    }
}
