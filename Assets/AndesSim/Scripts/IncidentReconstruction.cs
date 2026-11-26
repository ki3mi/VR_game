using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace AndesSim
{
    /// <summary>Reconstruction of the 20:36 session, from the remote desks to the local terminal.</summary>
    [DisallowMultipleComponent]
    public sealed class IncidentReconstruction : MonoBehaviour
    {
        [SerializeField] Material signalMaterial;
        const float DeskCloseup = 2.8f;
        const float CutToBank = 4.65f;
        const float ReceivedAt = 6.35f;
        const float Duration = 7.65f;
        const int Coal = 0, Slate = 1, Denim = 2, Metal = 3, Wood = 4, Cyan = 5, Glass = 6,
            Amber = 7, Blue = 8, Skin = 9, Hair = 10, Coat = 11, Cloth = 12, Paper = 13, Brick = 14, Skin2 = 15;
        static readonly Color32[] Palette =
        {
            new Color32(26,32,46,255), new Color32(57,73,91,255), new Color32(76,103,125,255),
            new Color32(103,125,137,255), new Color32(132,99,81,255), new Color32(105,234,222,255),
            new Color32(26,66,88,255), new Color32(242,172,94,255), new Color32(70,126,187,255),
            new Color32(185,134,110,255), new Color32(52,41,45,255), new Color32(70,93,107,255),
            new Color32(130,99,83,255), new Color32(215,218,201,255), new Color32(86,73,72,255),
            new Color32(146,101,82,255)
        };

        readonly List<Mesh> meshes = new List<Mesh>();
        readonly Transform[] heads = new Transform[2];
        readonly Transform[,] forearms = new Transform[2, 2];
        readonly Transform[] cursors = new Transform[2];
        GameObject room, bankSignals;
        RectTransform caption;
        Text location;
        Font captionFont;
        Camera view;
        Material paletteMaterial;
        Texture2D paletteMap;
        Vector3 savedPosition, terminalScreen;
        Quaternion savedRotation;
        float savedFov;
        int generation;
        LineRenderer inbound, trace, receipt;
        Vector3[] route;
        float[] distance;

        void Start()
        {
            if (signalMaterial != null) PrepareRoom();
        }

        public IEnumerator Play(TrainingDirector director)
        {
            Cancel();
            if (director == null || director.exploration == null || director.mentor == null ||
                director.exploration.viewCamera == null || signalMaterial == null) yield break;
            ExplorationTarget terminal = null, network = null;
            foreach (var target in FindObjectsByType<ExplorationTarget>())
            {
                if (target.uniqueId == "terminal_swift") terminal = target;
                if (target.uniqueId == "switch_barato") network = target;
            }
            if (terminal == null || network == null) yield break;

            int run = generation;
            PrepareRoom();
            var sounds = director.GetComponent<AudioManager>();
            view = director.exploration.viewCamera;
            savedPosition = view.transform.localPosition;
            savedRotation = view.transform.localRotation;
            savedFov = view.fieldOfView;
            try
            {
                BuildArrival(terminal, network);
                captionFont = director.mentor.InterfaceFont;
                BuildCaption(director.mentor.Root);
                room.SetActive(true);
                float t = 0f;
                Frame(t);
                while (t < Duration && generation == run)
                {
                    yield return null;
                    if (generation != run) yield break;
                    if (director.mentor.PresentationPaused) continue;
                    float previous = t;
                    t = Mathf.Min(Duration, t + Mathf.Min(Time.unscaledDeltaTime, .12f));
                    if (previous < .72f && t >= .72f) sounds?.PlayFoley("remote_keys");
                    if (previous < 3.1f && t >= 3.1f) sounds?.PlayFoley("remote_keys");
                    if (previous < ReceivedAt && t >= ReceivedAt) sounds?.PlayFoley("ingress");
                    Frame(t);
                }
            }
            finally
            {
                if (run == generation) Cancel();
            }
        }

        public void Cancel()
        {
            generation++;
            if (view != null)
            {
                view.transform.SetLocalPositionAndRotation(savedPosition, savedRotation);
                view.fieldOfView = savedFov;
                view = null;
            }
            if (room != null) room.SetActive(false);
            if (caption != null) { caption.gameObject.SetActive(false); Destroy(caption.gameObject); caption = null; }
            if (bankSignals != null) { bankSignals.SetActive(false); Destroy(bankSignals); bankSignals = null; }
        }

        void Frame(float t)
        {
            if (t < CutToBank)
            {
                var origin = room.transform.position;
                if (t < DeskCloseup)
                {
                    float s = Smooth(t / DeskCloseup);
                    Shot(origin + Vector3.Lerp(new Vector3(-2.35f,1.72f,-2.86f), new Vector3(-1.60f,1.67f,-2.66f), s),
                        origin + Vector3.Lerp(new Vector3(.02f,1.12f,.12f), new Vector3(.22f,1.13f,.25f), s), 51f);
                }
                else
                {
                    float s = Smooth((t - DeskCloseup) / (CutToBank - DeskCloseup));
                    Shot(origin + Vector3.Lerp(new Vector3(-.13f,1.63f,-.89f), new Vector3(-.25f,1.55f,-.60f), s),
                        origin + new Vector3(-.90f,1.19f,.44f), 49f);
                    location.text = "Estación remota   /   Solicitud de sesión";
                }
                for (int op = 0; op < 2; op++)
                {
                    heads[op].localRotation = Quaternion.Euler(3 + 2 * Mathf.Sin(t * 2f + op), 7 * Mathf.Sin(t * 1.45f + op), 0);
                    for (int side = 0; side < 2; side++)
                        forearms[op,side].localRotation = Quaternion.Euler(3.6f * Mathf.Sin(t * 13f + side * 2.8f + op), 0, 0);
                    cursors[op].gameObject.SetActive(Mathf.Repeat(t + op * .20f, .8f) < .49f);
                }
                return;
            }

            if (room.activeSelf)
            {
                room.SetActive(false);
                bankSignals.SetActive(true);
                location.text = "Centro de datos   /   Sesión entrante";
            }
            float travel = Smooth((t - CutToBank) / (ReceivedAt - CutToBank));
            float hold = Smooth((t - ReceivedAt) / (Duration - ReceivedAt));
            Vector3 from = route[0], to = terminalScreen;
            var wide = Vector3.Lerp(from, to, .48f) + new Vector3(.10f,1.66f,-3.72f);
            var close = to + new Vector3(.23f,.45f,-2.13f);
            Shot(Vector3.Lerp(wide, close, travel * .75f + hold * .25f),
                Vector3.Lerp(Vector3.Lerp(from, to, .32f) + Vector3.down * .42f, to, travel), 56 - 7 * travel);
            for (int i = 0; i < trace.positionCount; i++)
                trace.SetPosition(i, OnRoute(Mathf.Clamp01(travel - (1f - i / (float)(trace.positionCount - 1)) * .095f)));
            trace.enabled = t < ReceivedAt;
            if (t >= ReceivedAt)
            {
                location.text = "Terminal SWIFT   /   Sesión aceptada";
                receipt.enabled = true;
                receipt.widthMultiplier = .022f + .026f * (1 - hold);
            }
        }

        static float Smooth(float t) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t));

        void Shot(Vector3 eye, Vector3 lookAt, float fov)
        {
            view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(lookAt - eye, Vector3.up));
            view.fieldOfView = fov;
        }

        void BuildArrival(ExplorationTarget terminal, ExplorationTarget network)
        {
            var tr = terminal.transform;
            Vector3 lan = network.transform.TransformPoint(new Vector3(0,1.55f,-.41f));
            Vector3 port = tr.TransformPoint(new Vector3(-.62f,.93f,-.56f));
            terminalScreen = tr.TransformPoint(new Vector3(0,1.65f,.065f));
            var floor = Mathf.Min(tr.position.y, network.transform.position.y) + .09f;
            route = new[] {lan, new Vector3(lan.x,floor,lan.z), new Vector3(lan.x,floor,port.z-.85f),
                new Vector3(port.x,floor,port.z-.85f), new Vector3(port.x,floor,port.z), port};
            distance = new float[route.Length];
            for (int i = 1; i < distance.Length; i++) distance[i] = distance[i-1] + Vector3.Distance(route[i-1], route[i]);
            bankSignals = new GameObject("Reconstrucción · llegada a la terminal");
            bankSignals.transform.SetParent(transform, false);
            inbound = Line("Conexión entrante", route.Length, .048f, new Color(.20f,.38f,.40f));
            inbound.SetPositions(route);
            trace = Line("Solicitud", 8, .13f, new Color(1f,.58f,.20f));
            receipt = Line("Marco de recepción", 5, .035f, new Color(.33f,.96f,.84f));
            Vector3 right = tr.right * .89f, up = tr.up * .475f;
            Vector3 center = terminalScreen - tr.forward * .032f;
            receipt.SetPositions(new[] {center-right-up,center-right+up,center+right+up,center+right-up,center-right-up});
            receipt.enabled = false;
            bankSignals.SetActive(false);
        }

        Vector3 OnRoute(float u)
        {
            float d = distance[distance.Length-1] * u;
            for (int i = 1; i < route.Length; i++)
                if (d <= distance[i])
                    return Vector3.Lerp(route[i-1], route[i], Mathf.InverseLerp(distance[i-1], distance[i], d));
            return route[route.Length-1];
        }

        LineRenderer Line(string name, int count, float width, Color color)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(bankSignals.transform, false);
            line.sharedMaterial = signalMaterial;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            line.SetPropertyBlock(block);
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.positionCount = count;
            line.numCapVertices = 3;
            line.numCornerVertices = 3;
            line.widthMultiplier = width;
            return line;
        }

        void BuildCaption(RectTransform hud)
        {
            caption = new GameObject("Lugar y hora de la reconstrucción", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            caption.SetParent(hud.Find("SafeArea") ?? hud, false);
            caption.anchorMin = caption.anchorMax = caption.pivot = new Vector2(.5f,1);
            caption.sizeDelta = new Vector2(399,72);
            caption.anchoredPosition = new Vector2(125,-15);
            var bg = caption.GetComponent<Image>();
            bg.color = new Color(.035f,.059f,.08f,.98f);
            bg.raycastTarget = false;
            CaptionText("RECONSTRUCCIÓN FICTICIA   /   20:36", 7, 16, new Color(.96f,.68f,.34f), FontStyle.Bold);
            location = CaptionText("Estación remota   /   Acceso nocturno", 35, 18, Color.white, FontStyle.Normal);
        }

        Text CaptionText(string line, int top, int size, Color color, FontStyle style)
        {
            var label = new GameObject(line, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            var rt = label.rectTransform;
            rt.SetParent(caption, false);
            rt.anchorMin = new Vector2(0,1);
            rt.anchorMax = rt.pivot = Vector2.one;
            rt.offsetMin = new Vector2(14,-top-28);
            rt.offsetMax = new Vector2(-14,-top);
            label.font = captionFont;
            label.fontStyle = style;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = color;
            label.text = line;
            label.raycastTarget = false;
            return label;
        }

        void PrepareRoom()
        {
            if (room != null) return;
            // Tint the single unlit atlas with pre-baked directional shading. This room also
            // runs on the phone quality profile where additional real-time lights are disabled.
            paletteMap = new Texture2D(Palette.Length, 16, TextureFormat.RGBA32, false);
            paletteMap.name = "Sala nocturna · paleta";
            paletteMap.filterMode = FilterMode.Point;
            paletteMap.wrapMode = TextureWrapMode.Clamp;
            var colors = new Color32[Palette.Length * 16];
            for (int shade = 0; shade < 16; shade++)
                for (int tone = 0; tone < Palette.Length; tone++)
                {
                    var c = (Color)Palette[tone] * Mathf.Lerp(.40f,1.14f,shade / 15f);
                    c.a = 1;
                    colors[shade * Palette.Length + tone] = c;
                }
            paletteMap.SetPixels32(colors);
            paletteMap.Apply(false, true);
            paletteMaterial = new Material(signalMaterial) {name = "Reconstrucción · acabados"};
            paletteMaterial.SetTexture("_BaseMap", paletteMap);
            paletteMaterial.SetColor("_BaseColor", Color.white);
            room = new GameObject("Reconstrucción · sala remota");
            room.SetActive(false);
            room.transform.SetParent(transform, false);
            room.transform.position = new Vector3(70,0,0);
            room.transform.rotation = Quaternion.identity;
            var shell = new Geometry();
            BuildArchitecture(shell);
            for (int op = 0; op < 2; op++) BuildDesk(shell, op);
            Mount(shell, room.transform, "Oficina y mobiliario", Vector3.zero);
        }

        void BuildArchitecture(Geometry g)
        {
            g.Box(new Vector3(0,-.08f,0), new Vector3(8,.16f,8), Coal);
            g.Box(new Vector3(0,.54f,2.7f), new Vector3(8,1.08f,.16f), Slate);
            g.Box(new Vector3(-3.9f,1.8f,0), new Vector3(.14f,3.7f,6), Brick);
            g.Box(new Vector3(3.9f,1.8f,0), new Vector3(.14f,3.7f,6), Slate);
            g.Box(new Vector3(0,3.60f,0), new Vector3(8,.12f,7), Coal);
            g.Box(new Vector3(0,2.75f,9.2f), new Vector3(23,7,.18f), Denim);
            for (int i = 0; i < 18; i++)
            {
                float h = 1.15f + (i * 31 % 13) * .26f;
                float x = -8.5f + i;
                float z = 5f + (i * 7 % 5) * .6f;
                g.Box(new Vector3(x,h*.5f,z), new Vector3(.92f,h,.60f), i % 2 == 0 ? Slate : Coal);
                for (int row = 0; row < (int)(h/.35f)-1; row++)
                    for (int col = 0; col < 3; col++)
                        if ((i+row*3+col*5) % 4 != 0)
                            g.Box(new Vector3(x+(col-1)*.22f,.36f+row*.34f,z-.32f), new Vector3(.11f,.105f,.015f), (i+row+col)%4 == 0 ? Amber : Metal);
            }
            for (int i = -3; i <= 3; i++)
                g.Box(new Vector3(i*1.23f,2.20f,2.60f), new Vector3(.065f,2.4f,.12f), Coal);
            g.Box(new Vector3(0,1.12f,2.54f), new Vector3(8,.09f,.25f), Metal);
            for (int i = 0; i < 5; i++)
                g.Box(new Vector3(0,3.42f-i*.095f,2.50f), new Vector3(8,.043f,.15f), Slate);
            for (int i = 0; i < 3; i++)
            {
                float x = -2.85f + 2.7f*i;
                g.Box(new Vector3(x,3.25f,.25f), new Vector3(2.0f,.10f,.23f), Slate);
                g.Box(new Vector3(x,3.18f,.25f), new Vector3(1.88f,.025f,.17f), Paper);
            }
            // Equipment bay on the right; this gives the over-the-shoulder shot a second depth layer.
            g.Box(new Vector3(3.22f,1.05f,1.7f), new Vector3(.85f,2.1f,.72f), Coal);
            for (int i = 0; i < 9; i++)
            {
                g.Box(new Vector3(3.22f,.19f+i*.20f,1.31f), new Vector3(.75f,.15f,.07f), Slate);
                g.Box(new Vector3(3.49f,.19f+i*.20f,1.26f), new Vector3(.035f,.024f,.016f), i%3 == 0 ? Amber : Cyan);
            }
        }

        void BuildDesk(Geometry g, int op)
        {
            float x = op == 0 ? -.88f : 1.06f;
            float z = op == 0 ? 0 : .19f;
            Vector3 o = new Vector3(x,0,z);
            g.Box(o + new Vector3(0,.76f,.21f), new Vector3(1.85f,.075f,.97f), Wood);
            foreach (float side in new[] {-.80f,.8f})
            {
                g.Box(o + new Vector3(side,.37f,.23f), new Vector3(.055f,.74f,.78f), Coal);
                g.Box(o + new Vector3(side,.12f,.23f), new Vector3(.11f,.04f,.87f), Slate);
            }
            g.Box(o + new Vector3(0,1.21f,.51f), new Vector3(.98f,.54f,.063f), Coal);
            g.Box(o + new Vector3(0,1.21f,.47f), new Vector3(.93f,.49f,.013f), Glass);
            g.Box(o + new Vector3(0,.92f,.51f), new Vector3(.08f,.25f,.07f), Metal);
            g.Box(o + new Vector3(0,.80f,.48f), new Vector3(.38f,.03f,.22f), Slate);
            g.Box(o + new Vector3(-.02f,.803f,-.04f), new Vector3(.55f,.035f,.20f), Coal);
            for (int row = 0; row < 4; row++)
                for (int key = 0; key < 12; key++)
                    g.Box(o + new Vector3(-.265f+key*.043f,.827f,-.11f+row*.042f), new Vector3(.037f,.012f,.033f), row == 3 && key==0 ? Cyan : Slate);
            g.Ellipsoid(o + new Vector3(.41f,.828f,-.055f), new Vector3(.046f,.035f,.068f), Metal);
            g.Box(o + new Vector3(-.325f,1.205f,.454f), new Vector3(.23f,.438f,.013f), Slate);
            for (int i = 0; i < 4; i++)
            {
                g.Box(o + new Vector3(-.317f,1.30f-i*.065f,.444f), new Vector3(.16f,.013f,.012f), i == 0 ? Cyan : Metal);
                g.Box(o + new Vector3(.137f,1.16f-i*.042f,.448f), new Vector3(.47f - (i%3)*.09f,.013f,.015f), i % 2 == 0 ? Denim : Metal);
            }
            ScreenLabel(room.transform, o + new Vector3(.11f,1.35f,.438f), "SESIÓN  /  20:36", .61f, .8f);
            ScreenLabel(room.transform, o + new Vector3(.11f,1.235f,.438f), "SOLICITUD DE ACCESO", .64f, .52f);
            var cursor = new Geometry();
            cursor.Box(Vector3.zero, new Vector3(.047f,.015f,.012f), Cyan);
            cursors[op] = Mount(cursor, room.transform, "Actividad de pantalla", o + new Vector3(.342f,1.05f,.443f));
            g.Tube(o+new Vector3(-.61f,.8f,.19f), o+new Vector3(-.61f,.94f,.19f), .054f,.061f, Paper);
            g.Box(o + new Vector3(.64f,.806f,.34f), new Vector3(.30f,.018f,.21f), Paper);
            g.Box(o + new Vector3(.68f,.823f,.22f), new Vector3(.15f,.013f,.015f), Blue);
            BuildOperator(g, o, op);
        }

        void BuildOperator(Geometry g, Vector3 o, int op)
        {
            int jacket = op == 0 ? Coat : Cloth;
            int skin = op == 0 ? Skin : Skin2;
            g.Tube(o+new Vector3(0,.10f,-.57f), o+new Vector3(0,.45f,-.57f), .055f,.055f, Metal);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * .4f;
                var foot = new Vector3(.36f*Mathf.Cos(a),.10f,-.57f+.36f*Mathf.Sin(a));
                g.Tube(o+new Vector3(0,.15f,-.57f), o+foot, .035f,.025f, Coal);
                g.Ellipsoid(o+foot-Vector3.up*.039f,new Vector3(.042f,.050f,.05f),Coal);
            }
            g.Ellipsoid(o+new Vector3(0,.49f,-.48f),new Vector3(.30f,.081f,.285f),Slate);
            g.Tube(o+new Vector3(0,.48f,-.78f),o+new Vector3(0,.80f,-.82f),.042f,.041f,Coal);
            g.Ellipsoid(o+new Vector3(0,.91f,-.81f),new Vector3(.271f,.29f,.061f),Slate);
            g.Ellipsoid(o+new Vector3(0,.80f,-.47f),new Vector3(.235f,.32f,.175f),jacket);
            g.Ellipsoid(o+new Vector3(0,1.06f,-.405f),new Vector3(.259f,.16f,.158f),jacket);
            g.Tube(o+new Vector3(0,1.14f,-.389f),o+new Vector3(0,1.275f,-.345f),.084f,.089f,skin);
            var head = new Geometry();
            head.Ellipsoid(new Vector3(0,.021f,.005f),new Vector3(.143f,.178f,.143f),skin);
            head.Ellipsoid(new Vector3(0,-.054f,.054f),new Vector3(.11f,.118f,.105f),skin);
            head.Ellipsoid(new Vector3(0,.077f,-.026f),new Vector3(.148f,.14f,.143f),Hair);
            head.Ellipsoid(new Vector3(0,0,.153f),new Vector3(.035f,.053f,.04f),skin);
            head.Ellipsoid(new Vector3(0,.022f,-.104f),new Vector3(.132f,.124f,.06f),Hair);
            if (op == 1) head.Ellipsoid(new Vector3(.02f,.11f,-.166f),new Vector3(.090f,.097f,.081f),Hair);
            for (int j = 0; j < 2; j++)
            {
                float s = j == 0 ? -1 : 1;
                head.Ellipsoid(new Vector3(s*.139f,.006f,-.01f),new Vector3(.028f,.046f,.035f),skin);
                head.Box(new Vector3(s*.06f,.035f,.137f),new Vector3(.043f,.011f,.008f),Hair);
                if (op == 0)
                {
                    head.Ellipsoid(new Vector3(s*.15f,.026f,-.010f),new Vector3(.038f,.065f,.053f),Coal);
                    head.Tube(new Vector3(s*.15f,.035f,-.01f),new Vector3(s*.10f,.180f,-.016f),.015f,.016f,Metal);
                }
                g.Tube(o+new Vector3(s*.136f,.55f,-.46f),o+new Vector3(s*.156f,.51f,-.066f),.105f,.085f,Denim);
                g.Tube(o+new Vector3(s*.156f,.51f,-.066f),o+new Vector3(s*.172f,.12f,-.13f),.085f,.063f,Denim);
                g.Ellipsoid(o+new Vector3(s*.172f,.086f,-.052f),new Vector3(.079f,.067f,.151f),Coal);
                var shoulder = new Vector3(s*.223f,1.09f,-.39f);
                var elbow = new Vector3(s*.305f,.86f,-.34f);
                g.Tube(o+shoulder, o+elbow, .10f,.074f,jacket);
                var arm = new Geometry();
                var wrist = new Vector3(-s*.095f,-.008f,.235f);
                arm.Tube(Vector3.zero,wrist,.078f,.049f,jacket);
                arm.Tube(wrist,wrist+new Vector3(0,-.003f,.051f),.044f,.043f,skin);
                arm.Ellipsoid(wrist+new Vector3(0,-.014f,.082f),new Vector3(.055f,.026f,.072f),skin);
                forearms[op,j] = Mount(arm,room.transform,"Brazo · teclado",o+elbow);
            }
            if (op==0) head.Tube(new Vector3(-.10f,.18f,-.016f),new Vector3(.10f,.18f,-.016f),.016f,.016f,Metal);
            heads[op] = Mount(head,room.transform,"Operador · mirada",o+new Vector3(0,1.39f,-.335f));
        }

        void ScreenLabel(Transform parent, Vector3 position, string value, float width, float size)
        {
            var label = new GameObject(value, typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            label.transform.SetParent(parent,false);
            label.transform.localPosition = position;
            label.font = TMP_Settings.defaultFontAsset;
            label.fontSize = size;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(width,.14f);
            label.color = new Color(.78f,.94f,.92f);
            label.text = value;
        }

        Transform Mount(Geometry shapes, Transform parent, string name, Vector3 origin)
        {
            var item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(parent, false);
            item.transform.localPosition = origin;
            var mesh = shapes.Build(name);
            meshes.Add(mesh);
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = paletteMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return item.transform;
        }

        void OnDisable() => Cancel();

        void OnDestroy()
        {
            Cancel();
            if (room != null) Destroy(room);
            foreach (var mesh in meshes) Destroy(mesh);
            if (paletteMaterial != null) Destroy(paletteMaterial);
            if (paletteMap != null) Destroy(paletteMap);
        }

        // Build the whole set and each moving limb as single meshes sharing one small palette atlas.
        sealed class Geometry
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> triangles = new List<int>();
            static readonly Vector3 Key = new Vector3(-.51f,.76f,.46f).normalized;
            static readonly Vector3 Fill = new Vector3(.40f,.14f,-.91f).normalized;

            public void Box(Vector3 center, Vector3 size, int color)
            {
                var e = size*.5f;
                var x = new Vector3(e.x,0,0);
                var y = new Vector3(0,e.y,0);
                var z = new Vector3(0,0,e.z);
                Quad(center-x-y-z,center-x+y-z,center+x+y-z,center+x-y-z,color,center);
                Quad(center+x-y+z,center+x+y+z,center-x+y+z,center-x-y+z,color,center);
                Quad(center-x-y+z,center-x+y+z,center-x+y-z,center-x-y-z,color,center);
                Quad(center+x-y-z,center+x+y-z,center+x+y+z,center+x-y+z,color,center);
                Quad(center-x+y-z,center-x+y+z,center+x+y+z,center+x+y-z,color,center);
                Quad(center-x-y+z,center-x-y-z,center+x-y-z,center+x-y+z,color,center);
            }

            public void Ellipsoid(Vector3 center, Vector3 radii, int color)
            {
                const int bands=8, sides=14;
                for (int j=0;j<bands;j++)
                {
                    float a = Mathf.PI*(j/(float)bands-.5f), b = Mathf.PI*((j+1f)/bands-.5f);
                    for (int i=0;i<sides;i++)
                    {
                        float u = 2*Mathf.PI*i/sides, v = 2*Mathf.PI*(i+1)/sides;
                        Quad(center+OvalPoint(radii,a,u),center+OvalPoint(radii,b,u),
                            center+OvalPoint(radii,b,v),center+OvalPoint(radii,a,v),color,center);
                    }
                }
            }

            static Vector3 OvalPoint(Vector3 r, float latitude, float longitude)
            {
                float circle = Mathf.Cos(latitude);
                return new Vector3(r.x*circle*Mathf.Cos(longitude),r.y*Mathf.Sin(latitude),r.z*circle*Mathf.Sin(longitude));
            }

            public void Tube(Vector3 a, Vector3 b, float r1, float r2, int color)
            {
                const int sides = 10;
                var axis = (b-a).normalized;
                var tangent = Vector3.Cross(axis, Mathf.Abs(axis.y)>.90f ? Vector3.forward : Vector3.up).normalized;
                var bitangent = Vector3.Cross(axis,tangent);
                var mid = (a+b)*.5f;
                for (int i=0;i<sides;i++)
                {
                    float u=2*Mathf.PI*i/sides, v=2*Mathf.PI*(i+1)/sides;
                    var p = tangent*Mathf.Cos(u)+bitangent*Mathf.Sin(u);
                    var q = tangent*Mathf.Cos(v)+bitangent*Mathf.Sin(v);
                    Quad(a+p*r1,b+p*r2,b+q*r2,a+q*r1,color,mid);
                    Quad(b,b+p*r2,b+q*r2,b,color,mid);
                    Quad(a,a+q*r1,a+p*r1,a,color,mid);
                }
            }

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color, Vector3 center)
            {
                Vector3 normal = Vector3.Cross(c-a,d-b).normalized;
                bool reverse = Vector3.Dot(normal, (a+b+c+d)*.25f-center)<0;
                if (reverse) normal = -normal;
                float light = .30f + .57f*Mathf.Max(0,Vector3.Dot(normal,Key)) + .23f*Mathf.Max(0,Vector3.Dot(normal,Fill));
                if (color == Cyan || color == Amber) light = .96f;
                int shade = Mathf.Clamp(Mathf.RoundToInt(15f*light),0,15);
                var sample = new Vector2((color+.5f)/Palette.Length,(shade+.5f)/16f);
                int index=vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                uv.Add(sample); uv.Add(sample); uv.Add(sample); uv.Add(sample);
                triangles.Add(index); triangles.Add(index+(reverse?2:1)); triangles.Add(index+(reverse?1:2));
                triangles.Add(index); triangles.Add(index+(reverse?3:2)); triangles.Add(index+(reverse?2:3));
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh {name = name};
                if (vertices.Count>65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(vertices);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(triangles,0);
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
