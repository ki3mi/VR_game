using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace AndesSim
{
    [DefaultExecutionOrder(150)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TrainingDirector))]
    public sealed class TrainingPhaseVisuals : MonoBehaviour
    {
        public enum Phase { Attack, Analysis, Defense }

        [SerializeField] Material signalMaterial;

        static readonly Color Attack = new Color(1f, .20f, .14f);
        static readonly Color Analysis = new Color(1f, .76f, .21f);
        static readonly Color Defense = new Color(.22f, 1f, .49f);
        static readonly Color Confirmation = new Color(.53f, 1f, .81f);
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        const float EffectSeconds = .74f;
        const int RingSegments = 32;

        readonly List<(Light light, Color color)> lamps = new List<(Light, Color)>();
        readonly List<(Renderer renderer, Material material, MaterialPropertyBlock properties, float brightness)> strips =
            new List<(Renderer, Material, MaterialPropertyBlock, float)>();
        readonly LineRenderer[] marks = new LineRenderer[4];
        readonly HashSet<DefenseControl> activeControls = new HashSet<DefenseControl>();
        MaterialPropertyBlock tint;
        readonly Vector3[] ring = new Vector3[RingSegments + 1];

        TrainingDirector director;
        ExplorationController exploration;
        DefenseControl[] controls;
        Text phaseLabel;
        Image phaseStripe;
        Transform effects;
        Color neutralAmbient, roomColor, roomTarget, effectColor;
        Vector3 effectPosition;
        float effectSize, effectTime;
        bool groundEffect, ready;
        Phase currentPhase;

        public static Phase GetPhase(TrainingStage stage) => stage switch
        {
            TrainingStage.Orientation or TrainingStage.AccessQuery or TrainingStage.Transmission or
                TrainingStage.PaymentQuery => Phase.Attack,
            TrainingStage.PrepareDefense or TrainingStage.Mfa or TrainingStage.Schedule or TrainingStage.Siem or
                TrainingStage.DefenseReady or TrainingStage.DefenseResult => Phase.Defense,
            _ => Phase.Analysis
        };

        static Color PhaseColor(Phase phase) => phase switch
        {
            Phase.Attack => Attack,
            Phase.Defense => Defense,
            _ => Analysis
        };

        void Start()
        {
            tint = new MaterialPropertyBlock();
            director = GetComponent<TrainingDirector>();
            exploration = director.exploration;
            neutralAmbient = RenderSettings.ambientLight;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var lamp in root.GetComponentsInChildren<Light>(true))
                    if (lamp.name.StartsWith("Luz_Techo_", StringComparison.Ordinal) || lamp.name == "Luz_Operaciones")
                        lamps.Add((lamp, lamp.color));

                if (signalMaterial == null) continue;
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    float brightness = renderer.name switch
                    {
                        "Luminaria_Central" => .94f,
                        "Banda_Izquierda" or "Banda_Derecha" => .65f,
                        "Guia_Pasillo" => .55f,
                        _ => 0f
                    };
                    if (brightness == 0f) continue;
                    var original = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(original);
                    strips.Add((renderer, renderer.sharedMaterial, original, brightness));
                }
            }
            controls = FindObjectsByType<DefenseControl>();
            BuildPhaseLabel();
            if (signalMaterial != null) BuildMarks();
            ready = exploration != null;
            if (ready) Attach();
        }

        void OnEnable()
        {
            if (ready) Attach();
        }

        void Attach()
        {
            foreach (var (renderer, _, _, _) in strips)
                renderer.sharedMaterial = signalMaterial;
            exploration.TargetActivated += ShowInteraction;
            activeControls.Clear();
            foreach (var control in controls)
                if (director.game.HasDefense(control.defenseId)) activeControls.Add(control);
            SetPhase(GetPhase(director.Stage));
            roomColor = roomTarget;
            ApplyRoom();
        }

        void OnDisable()
        {
            if (!ready) return;
            if (exploration != null) exploration.TargetActivated -= ShowInteraction;
            RenderSettings.ambientLight = neutralAmbient;
            foreach (var (light, color) in lamps)
                if (light != null) light.color = color;
            foreach (var (renderer, material, properties, _) in strips)
            {
                if (renderer == null) continue;
                renderer.sharedMaterial = material;
                renderer.SetPropertyBlock(properties);
            }
            if (phaseLabel != null) phaseLabel.transform.parent.gameObject.SetActive(false);
            if (effects != null) effects.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (phaseLabel != null) Destroy(phaseLabel.transform.parent.gameObject);
            if (effects != null) Destroy(effects.gameObject);
        }

        void LateUpdate()
        {
            if (!ready) return;
            Phase phase = GetPhase(director.Stage);
            if (phase != currentPhase) SetPhase(phase);
            if (director.mentor.PresentationPaused) return;

            float dt = Time.unscaledDeltaTime;
            if (roomColor != roomTarget)
            {
                roomColor = Vector4.MoveTowards(roomColor, roomTarget, dt * 2.6f);
                ApplyRoom();
            }
            foreach (var control in controls)
            {
                if (control == null) continue;
                if (!director.game.HasDefense(control.defenseId))
                {
                    activeControls.Remove(control);
                    continue;
                }
                if (activeControls.Add(control) && control.indicator != null)
                    StartMark(control.indicator.bounds.center, .16f, Confirmation, false);
            }

            if (effects == null || !effects.gameObject.activeSelf) return;
            effectTime += dt;
            if (effectTime >= EffectSeconds)
                effects.gameObject.SetActive(false);
            else
                DrawMark(effectTime / EffectSeconds);
        }

        void SetPhase(Phase phase)
        {
            currentPhase = phase;
            roomTarget = PhaseColor(phase);
            if (phaseLabel == null) return;
            phaseLabel.transform.parent.gameObject.SetActive(true);
            phaseLabel.text = phase switch
            {
                Phase.Attack => "ATAQUE",
                Phase.Defense => "DEFENSA",
                _ => "ANÁLISIS"
            };
            phaseLabel.color = roomTarget;
            phaseStripe.color = roomTarget;
        }

        void ApplyRoom()
        {
            foreach (var (light, _) in lamps)
                light.color = roomColor;

            // The emissive room cues remain readable with URP additional lights disabled.
            RenderSettings.ambientLight = Color.Lerp(neutralAmbient, roomColor * .66f, .34f);
            foreach (var (renderer, _, _, brightness) in strips)
            {
                tint.Clear();
                tint.SetColor(BaseColor, roomColor * brightness);
                renderer.SetPropertyBlock(tint);
            }
        }

        void BuildPhaseLabel()
        {
            var objectives = director.mentor.Root.Find("SafeArea/Objectives");
            if (objectives == null) return;
            var badge = new GameObject("Fase del entrenamiento", typeof(RectTransform), typeof(Image));
            var rect = badge.GetComponent<RectTransform>();
            rect.SetParent(objectives, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-16, -9);
            rect.sizeDelta = new Vector2(110, 25);
            var background = badge.GetComponent<Image>();
            background.raycastTarget = false;
            background.color = new Color(.06f, .10f, .11f);

            var stripe = new GameObject("Indicador", typeof(RectTransform), typeof(Image));
            var stripeRect = stripe.GetComponent<RectTransform>();
            stripeRect.SetParent(rect, false);
            stripeRect.anchorMin = Vector2.zero;
            stripeRect.anchorMax = Vector2.up;
            stripeRect.pivot = Vector2.zero;
            stripeRect.offsetMin = new Vector2(0, 3);
            stripeRect.offsetMax = new Vector2(3, -3);
            phaseStripe = stripe.GetComponent<Image>();
            phaseStripe.raycastTarget = false;

            var caption = new GameObject("Nombre", typeof(RectTransform), typeof(Text));
            phaseLabel = caption.GetComponent<Text>();
            phaseLabel.rectTransform.SetParent(rect, false);
            phaseLabel.rectTransform.anchorMin = Vector2.zero;
            phaseLabel.rectTransform.anchorMax = Vector2.one;
            phaseLabel.rectTransform.offsetMin = new Vector2(7, 0);
            phaseLabel.rectTransform.offsetMax = new Vector2(-4, 0);
            phaseLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            phaseLabel.fontSize = 14;
            phaseLabel.fontStyle = FontStyle.Bold;
            phaseLabel.alignment = TextAnchor.MiddleCenter;
            phaseLabel.raycastTarget = false;
        }

        void BuildMarks()
        {
            effects = new GameObject("Señal de interacción").transform;
            effects.SetParent(transform, false);
            for (int i = 0; i < marks.Length; i++)
            {
                var mark = new GameObject("Trazo").AddComponent<LineRenderer>();
                mark.transform.SetParent(effects, false);
                mark.sharedMaterial = signalMaterial;
                mark.useWorldSpace = false;
                mark.shadowCastingMode = ShadowCastingMode.Off;
                mark.receiveShadows = false;
                mark.numCornerVertices = 2;
                mark.numCapVertices = 2;
                marks[i] = mark;
            }
            effects.gameObject.SetActive(false);
        }

        public void ShowInteraction(ExplorationTarget target)
        {
            if (target == null) return;
            if (target.kind != ExplorationTarget.Kind.Inspection)
            {
                if (target.destination != null)
                {
                    var destination = target.destination;
                    StartMark(destination.position + destination.forward * .65f + Vector3.up * .032f,
                        .42f, roomTarget, true);
                }
                return;
            }
            float size = target.TryGetComponent<Collider>(out var collider)
                ? Mathf.Clamp(collider.bounds.extents.magnitude * .65f, .42f, 1.20f)
                : .52f;
            StartMark(target.AimPosition, size, roomTarget, false);
        }

        public void ShowConfirmation(Vector3 position) => StartMark(position, .32f, Confirmation, false);

        void StartMark(Vector3 position, float size, Color color, bool ground)
        {
            if (!isActiveAndEnabled || effects == null) return;
            effectPosition = position;
            effectSize = size;
            effectColor = color;
            groundEffect = ground;
            effectTime = 0f;
            effects.gameObject.SetActive(true);
            DrawMark(0f);
        }

        void DrawMark(float progress)
        {
            float extent = effectSize * Mathf.Lerp(.80f, 1.28f, Mathf.SmoothStep(0, 1, progress));
            float width = Mathf.Lerp(.025f, .006f, progress);
            var camera = exploration.viewCamera;
            effects.SetPositionAndRotation(effectPosition, Quaternion.identity);
            if (!groundEffect && camera != null)
            {
                Vector3 offset = camera.transform.position - effectPosition;
                Vector3 toCamera = offset.sqrMagnitude > .001f ? offset.normalized : -camera.transform.forward;
                effects.SetPositionAndRotation(effectPosition + toCamera * .14f, Quaternion.LookRotation(toCamera, camera.transform.up));
            }
            tint.Clear();
            tint.SetColor(BaseColor, effectColor * Mathf.Lerp(1f, .50f, progress));
            for (int i = 0; i < marks.Length; i++)
            {
                var line = marks[i];
                line.enabled = !groundEffect || i == 0;
                if (!line.enabled) continue;
                line.widthMultiplier = width;
                line.SetPropertyBlock(tint);
                if (groundEffect)
                {
                    for (int j = 0; j <= RingSegments; j++)
                    {
                        float angle = j * 2f * Mathf.PI / RingSegments;
                        ring[j] = new Vector3(Mathf.Cos(angle) * extent, 0f, Mathf.Sin(angle) * extent);
                    }
                    line.positionCount = ring.Length;
                    line.SetPositions(ring);
                    continue;
                }
                float x = (i < 2 ? -1 : 1) * extent;
                float y = (i % 2 == 0 ? -1 : 1) * extent;
                line.positionCount = 3;
                line.SetPosition(0, new Vector3(x * .62f, y, 0f));
                line.SetPosition(1, new Vector3(x, y, 0f));
                line.SetPosition(2, new Vector3(x, y * .62f, 0f));
            }
        }
    }
}
