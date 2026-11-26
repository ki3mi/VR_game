using UnityEngine;
using UnityEngine.UI;

namespace AndesSim
{
    [DisallowMultipleComponent]
    public sealed class TransmissionPresentation : MonoBehaviour
    {
        [SerializeField] Material signalMaterial;

        static readonly Color CableColor = new Color(.45f, .13f, .1f);
        static readonly Color InactiveCable = new Color(.22f, .25f, .28f);
        static readonly Color PulseColor = new Color(1f, .37f, .08f);
        static readonly Color PulseCore = new Color(1f, .90f, .56f);
        static readonly Color PanelColor = new Color(.028f, .041f, .055f);
        const float PulseTail = .14f;
        const int TailSamples = 6;
        const int PulseSlots = 8;

        readonly Pulse[] pulses = new Pulse[PulseSlots];
        Camera view;
        MentorPresenter presenter;
        Vector3 savedPosition, roomCenter;
        Quaternion savedRotation;
        float savedFov;
        GameObject cables;
        RectTransform panel, meterFill;
        Text counter, caption;
        Vector3[] route;
        float[] distances;
        int nextPulse;

        struct Pulse
        {
            public LineRenderer halo, core;
            public float started;
        }

        public int PulseCount { get; private set; }

        public bool Begin(Camera camera, MentorPresenter mentor, ExplorationTarget terminal,
            ExplorationTarget network, ExplorationTarget printer, int orderTotal)
        {
            End();
            PulseCount = 0;
            nextPulse = 0;
            if (camera == null || mentor == null || mentor.Root == null || signalMaterial == null ||
                terminal == null || network == null || printer == null) return false;

            view = camera;
            presenter = mentor;
            savedPosition = view.transform.localPosition;
            savedRotation = view.transform.localRotation;
            savedFov = view.fieldOfView;
            roomCenter = terminal.transform.position;

            Vector3 origin = Port(terminal, .74f, .94f);
            Vector3 switchIn = Port(network, .46f, 1.53f) - network.transform.right * .25f;
            Vector3 switchOut = Port(network, .46f, 1.53f) + network.transform.right * .24f;
            Vector3 printPort = Port(printer, .47f, 1.03f);
            Vector3 uplink = network.transform.position + new Vector3(-.88f, 1.75f, .83f);
            float bendZ = roomCenter.z - 1.42f;
            route = new[]
            {
                origin, Floor(origin), new Vector3(origin.x, .07f, bendZ),
                new Vector3(switchIn.x, .07f, bendZ), Floor(switchIn), switchIn,
                switchOut, new Vector3(switchOut.x, 1.53f, uplink.z), uplink
            };
            var standby = new[]
            {
                origin, Floor(origin), new Vector3(origin.x, .07f, bendZ),
                new Vector3(printPort.x, .07f, bendZ), Floor(printPort), printPort
            };
            distances = new float[route.Length];
            for (int i = 1; i < route.Length; i++)
                distances[i] = distances[i - 1] + Vector3.Distance(route[i - 1], route[i]);

            cables = new GameObject("Ruta de órdenes SWIFT");
            cables.transform.SetParent(transform, false);
            Cable("Enlace de confirmaciones inactivo", standby, .065f, InactiveCable);
            Cable("Cubierta del enlace SWIFT", route, .115f, new Color(.12f, .055f, .05f));
            Cable("Enlace a red externa", route, .05f, CableColor);
            for (int i = 0; i < pulses.Length; i++)
            {
                pulses[i].halo = CreateLine("Pulso / halo", TailSamples, .21f, PulseColor);
                pulses[i].core = CreateLine("Pulso / núcleo", TailSamples, .078f, PulseCore);
                pulses[i].started = float.NegativeInfinity;
                pulses[i].halo.enabled = pulses[i].core.enabled = false;
            }

            BuildHud(mentor.Root.Find("SafeArea") as RectTransform ?? mentor.Root);
            presenter.SetCinematicLayout(true);
            SetProgress(0, orderTotal);
            Frame(0f, 0f);
            return true;
        }

        static Vector3 Port(ExplorationTarget equipment, float forwardOffset, float y)
        {
            Vector3 point = equipment.transform.position - equipment.transform.forward * forwardOffset;
            point.y += y;
            return point;
        }

        static Vector3 Floor(Vector3 point) => new Vector3(point.x, .07f, point.z);

        public void Emit(float elapsed)
        {
            if (view == null) return;
            pulses[nextPulse].started = elapsed;
            nextPulse = (nextPulse + 1) % pulses.Length;
            PulseCount++;
        }

        public void Present(float elapsed, float flightSeconds, int sent, int total, float progress, float closing)
        {
            if (view == null) return;
            Frame(progress, closing);
            SetProgress(sent, total);
            for (int i = 0; i < pulses.Length; i++)
            {
                var (halo, core) = (pulses[i].halo, pulses[i].core);
                float phase = (elapsed - pulses[i].started) / flightSeconds;
                bool active = phase <= 1f + PulseTail;
                halo.enabled = core.enabled = active;
                if (!active) continue;
                for (int j = 0; j < TailSamples; j++)
                {
                    var point = PointOnRoute(phase - PulseTail * (1f - j / (TailSamples - 1f)));
                    halo.SetPosition(j, point);
                    core.SetPosition(j, point + Vector3.up * .016f);
                }
            }
        }

        Vector3 PointOnRoute(float fraction)
        {
            float distance = Mathf.Clamp01(fraction) * distances[distances.Length - 1];
            for (int i = 1; i < route.Length; i++)
            {
                if (distance > distances[i] && i < route.Length - 1) continue;
                return Vector3.Lerp(route[i - 1], route[i],
                    Mathf.InverseLerp(distances[i - 1], distances[i], distance));
            }
            return route[route.Length - 1];
        }

        void Frame(float progress, float closing)
        {
            var front = roomCenter + new Vector3(.8f, 2.80f, -4.65f);
            var left = roomCenter + new Vector3(-.70f, 3.10f, -4.86f);
            var wide = roomCenter + new Vector3(.15f, 3.30f, -5.22f);
            var right = roomCenter + new Vector3(1.45f, 3.00f, -4.70f);
            var monitor = roomCenter + new Vector3(-.65f, 1.00f, -1.20f);
            var switchLane = roomCenter + new Vector3(-2.45f, 1.04f, -1.65f);
            var links = roomCenter + new Vector3(-.70f, .95f, -1.85f);
            var printerLane = roomCenter + new Vector3(2.35f, 1.05f, -2.07f);

            float follow = Ease(Mathf.InverseLerp(0f, .46f, progress));
            float widen = Ease(Mathf.InverseLerp(.50f, .98f, progress));
            float sweep = Ease(closing);
            var position = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(front, left, follow), wide, widen), right, sweep);
            var focus = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(monitor, switchLane, follow), links, widen), printerLane, sweep);
            view.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
            view.fieldOfView = Mathf.Lerp(61f, 68f, Mathf.Max(widen, sweep));
        }

        static float Ease(float t) => t * t * (3f - 2f * t);

        void Cable(string label, Vector3[] points, float width, Color color)
        {
            CreateLine(label, points.Length, width, color).SetPositions(points);
        }

        LineRenderer CreateLine(string label, int points, float width, Color color)
        {
            var item = new GameObject(label, typeof(LineRenderer));
            item.transform.SetParent(cables.transform, false);
            var line = item.GetComponent<LineRenderer>();
            line.sharedMaterial = signalMaterial;
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", color);
            line.SetPropertyBlock(tint);
            line.positionCount = points;
            line.widthMultiplier = width;
            line.numCornerVertices = 3;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        void BuildHud(RectTransform safeArea)
        {
            panel = Box(safeArea, "Transmisión SWIFT", PanelColor);
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, 1f);
            panel.pivot = new Vector2(.5f, 1f);
            panel.anchoredPosition = new Vector2(112f, -16f);
            panel.sizeDelta = new Vector2(326f, 119f);
            Label("TRANSMISIÓN SWIFT", 13, 9, 205, 23, 17, PulseColor, FontStyle.Bold);
            counter = Label("", 222, 7, 90, 28, 21, Color.white, FontStyle.Bold);
            counter.alignment = TextAnchor.MiddleRight;
            Label("Terminal → switch → red externa", 13, 38, 300, 21, 16, Color.white);
            caption = Label("Impresora apagada", 13, 65, 300, 21, 16, PulseCore);
            var meter = Box(panel, "Fondo del contador", new Color(.16f, .20f, .25f));
            Place(meter, 13, 100, 300, 5);
            meterFill = Box(meter, "Órdenes enviadas", PulseColor);
            meterFill.anchorMin = Vector2.zero;
            meterFill.anchorMax = Vector2.up;
            meterFill.offsetMin = meterFill.offsetMax = Vector2.zero;
        }

        void SetProgress(int sent, int total)
        {
            counter.text = $"{sent:00} / {total:00}";
            meterFill.anchorMax = new Vector2(total > 0 ? (float)sent / total : 0f, 1f);
            caption.text = sent == total ? "Impresora apagada · 0 comprobantes" : "Impresora apagada";
        }

        Text Label(string value, int x, int y, int width, int height, int size, Color color, FontStyle style = FontStyle.Normal)
        {
            var item = new GameObject(value, typeof(RectTransform), typeof(Text));
            item.transform.SetParent(panel, false);
            var label = item.GetComponent<Text>();
            Place(label.rectTransform, x, y, width, height);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            label.text = value;
            return label;
        }

        static RectTransform Box(Transform parent, string label, Color color)
        {
            var item = new GameObject(label, typeof(RectTransform), typeof(Image));
            item.transform.SetParent(parent, false);
            var image = item.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image.rectTransform;
        }

        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        public void End()
        {
            if (presenter != null)
            {
                presenter.SetCinematicLayout(false);
                presenter = null;
            }
            if (view != null)
            {
                view.transform.SetLocalPositionAndRotation(savedPosition, savedRotation);
                view.fieldOfView = savedFov;
                view = null;
            }
            if (cables != null)
            {
                cables.SetActive(false);
                Destroy(cables);
                cables = null;
            }
            if (panel != null)
            {
                panel.gameObject.SetActive(false);
                Destroy(panel.gameObject);
                panel = null;
            }
        }

        void OnDisable() => End();
    }
}
