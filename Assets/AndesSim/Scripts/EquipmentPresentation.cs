using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace AndesSim
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TrainingDirector))]
    public sealed class EquipmentPresentation : MonoBehaviour
    {
        [SerializeField] Material signalMaterial;

        static readonly Color Plate = new Color(.095f, .125f, .15f);
        static readonly Color Steel = new Color(.47f, .55f, .59f);
        static readonly Color Ink = new Color(.022f, .045f, .068f);
        static readonly Color Pane = new Color(.055f, .10f, .14f);
        static readonly Color Track = new Color(.14f, .23f, .28f);
        static readonly Color Muted = new Color(.62f, .73f, .77f);
        static readonly Color Paper = new Color(.91f, .95f, .94f);
        static readonly Color Mint = new Color(.28f, .93f, .70f);
        static readonly Color Amber = new Color(1f, .73f, .33f);
        static readonly Color Coral = new Color(1f, .38f, .32f);

        readonly List<GameObject> roots = new List<GameObject>();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<Renderer> covered = new List<Renderer>();
        readonly Image[] orderTicks = new Image[36];
        readonly Text[] rowState = new Text[3];
        readonly Image[] policyLines = new Image[3];
        readonly Renderer[] portLamps = new Renderer[8];
        readonly Color[] portTints = new Color[8];
        TrainingDirector owner;
        AudioManager cues;
        Transform terminal, network, printer, controls;
        Material chassis;
        Mesh unit;
        Font mono;
        Camera view;
        Vector3 savedPosition;
        Quaternion savedRotation;
        float savedFov;
        int generation;
        Transform tray, printerButton, token, relay;
        Text clock, headline, subhead, orderCount, source, acState, portReadout;
        Text recordTime, recordDetail;
        Image scan;
        string activeCue;
        int phase;
        int lastOrders = -1, lastDefenseMask = -1;
        long lastMinute = -1;
        TrainingStage lastStage;
        bool ready;
        public bool IsPlaying => view != null;

        void Start()
        {
            owner = GetComponent<TrainingDirector>();
            cues = GetComponent<AudioManager>();
            if (signalMaterial == null) return;
            foreach (var item in FindObjectsByType<ExplorationTarget>())
            {
                switch (item.uniqueId)
                {
                    case "terminal_swift": terminal = item.transform; break;
                    case "switch_barato": network = item.transform; break;
                    case "impresora_apagada": printer = item.transform; break;
                    case "panel_controles": controls = item.transform; break;
                }
            }
            if (terminal == null || network == null || printer == null || controls == null) return;
            var desk = terminal.Find("Mesa");
            chassis = desk != null ? desk.GetComponent<Renderer>().sharedMaterial : signalMaterial;
            mono = Resources.Load<Font>("RobotoMono-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var block = new EquipmentMesh();
            block.Box(Vector3.zero, Vector3.one);
            unit = block.Build("Equipment / unit");
            meshes.Add(unit);
            BuildTerminal();
            BuildSwitch();
            BuildPrinter();
            BuildPanel();
            ready = true;
            Refresh(true);
        }

        Transform Detail(Transform target, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(target, false);
            roots.Add(root);
            return root.transform;
        }

        void Cover(Transform target, string child)
        {
            var original = target.Find(child);
            var renderer = original != null ? original.GetComponent<Renderer>() : null;
            if (renderer == null || !renderer.enabled) return;
            renderer.enabled = false;
            covered.Add(renderer);
        }

        Renderer Part(Transform parent, string name, Vector3 point, Vector3 size, Color color, bool luminous = false)
        {
            var r = EquipmentMesh.Place(parent, unit, luminous ? signalMaterial : chassis, name, color);
            r.transform.localPosition = point;
            r.transform.localScale = size;
            return r;
        }

        void Bank(Transform root, string name, EquipmentMesh pieces, Color tint)
        {
            Mesh mesh = pieces.Build(name);
            meshes.Add(mesh);
            EquipmentMesh.Place(root, mesh, chassis, name, tint);
        }

        void BuildTerminal()
        {
            Transform root = Detail(terminal, "Consola de operaciones · puesto 03");
            Cover(terminal, "Titulo_SWIFT");
            Cover(terminal, "Estado_SWIFT");
            var keys = new EquipmentMesh();
            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 14; col++)
                    keys.Box(new Vector3(-.433f + col * .066f, .973f, -.193f - row * .055f),
                        new Vector3(.053f, .015f, .042f));
            keys.Box(new Vector3(-.075f, .973f, -.410f), new Vector3(.32f,.015f,.040f));
            Bank(root, "Teclas mecánicas", keys, Steel);
            Part(root, "Ratón óptico", new Vector3(.65f,.948f,-.31f), new Vector3(.109f,.062f,.17f), Plate);
            Part(root, "Rueda de desplazamiento", new Vector3(.65f,.982f,-.28f), new Vector3(.015f,.014f,.043f), Steel);
            Part(root, "Piloto del monitor", new Vector3(.801f,1.145f,.089f), new Vector3(.032f,.012f,.011f), Mint, true);

            var screen = new EquipmentSurface(root, "Consola SWIFT", new Vector3(0f,1.65f,.078f),
                1.73f, 960, 508, mono);
            screen.Rect("Vidrio",0,0,960,508,Ink);
            screen.Rect("Barra",0,0,960,66,Pane);
            screen.Rect("Marca",22,19,6,30,Mint);
            screen.Type("Puesto","ANDES / OPERACIONES",45,11,510,42,26,Paper);
            clock = screen.Type("Hora","",692,12,245,41,23,Muted);
            screen.Type("Aplicación","SWIFT   /   TERMINAL 03",29,84,620,32,19,Muted);
            headline = screen.Type("Operación","",28,120,905,61,45,Paper);
            subhead = screen.Type("Fuente","",31,185,895,34,22,Muted);
            screen.Rect("Libro",29,244,568,218,Pane);
            screen.Type("Evento","ÚLTIMO EVENTO",48,258,495,29,19,Mint);
            recordTime = screen.Type("Momento","",48,306,498,41,30,Paper);
            recordDetail = screen.Type("Detalle","",48,365,521,70,21,Muted);
            screen.Rect("Telemetría",612,244,319,218,Pane);
            screen.Type("Cola","ÓRDENES ENVIADAS",628,258,300,29,18,Muted);
            orderCount = screen.Type("Total","00",627,292,162,77,56,Mint);
            for (int i = 0; i < orderTicks.Length; i++)
                orderTicks[i] = screen.Rect("Orden " + (i + 1),632 + i % 18 * 15,387 + i / 18 * 18,11,11,Track);
            scan = screen.Rect("Consulta en curso",29,468,902,4,Mint);
            source = screen.Type("Conexión","",30,479,912,24,15,Muted);
        }

        void BuildSwitch()
        {
            Transform root = Detail(network,"Patch panel · distribución");
            var contacts = new EquipmentMesh();
            for (int p = 0; p < 8; p++)
            {
                float x = -.56f + p * .16f;
                for (int k = 0; k < 8; k++)
                    contacts.Box(new Vector3(x - .036f + k * .010f,1.570f,-.414f), new Vector3(.005f,.023f,.012f));
                Cover(network, "LED_Puerto_" + p);
                portLamps[p] = Part(root,"Estado del puerto " + (p + 1),new Vector3(x,1.65f,-.406f),
                    new Vector3(.032f,.018f,.012f),Track,true);
            }
            Bank(root,"Contactos RJ45",contacts,new Color(.70f,.53f,.28f));
            var vents = new EquipmentMesh();
            for (int i = 0; i < 20; i++)
                vents.Box(new Vector3(-.50f + .052f * i,1.694f,-.09f),new Vector3(.017f,.009f,.20f));
            Bank(root,"Ventilación",vents,Ink);
            AddPatchCord(root,0,-.65f,new Color(.09f,.44f,.53f));
            AddPatchCord(root,7,.66f,new Color(.71f,.45f,.16f));
            var tag = new EquipmentSurface(root,"Identificación de enlace",new Vector3(0,1.35f,-.346f),1.31f,720,91,mono);
            tag.Rect("Placa",0,0,720,91,Plate);
            tag.Type("Equipo","SW-03    DISTRIBUCIÓN",14,3,690,40,30,Paper);
            portReadout = tag.Type("Mapa","01  TERMINAL      /      08  UPLINK",14,47,691,37,22,Mint);
        }

        void AddPatchCord(Transform root, int port, float channel, Color color)
        {
            float x = -.56f + port * .16f;
            Part(root,"Conector 8P8C",new Vector3(x,1.55f,-.436f),new Vector3(.097f,.071f,.059f),Steel);
            Part(root,"Bota de alivio",new Vector3(x,1.545f,-.489f),new Vector3(.087f,.062f,.065f),color);
            var go = new GameObject("Latiguillo " + (port + 1), typeof(LineRenderer));
            go.transform.SetParent(root,false);
            var wire = go.GetComponent<LineRenderer>();
            wire.useWorldSpace = false;
            wire.sharedMaterial = signalMaterial;
            EquipmentMesh.Tint(wire,color);
            wire.widthMultiplier = .027f;
            wire.numCornerVertices = 3;
            var knots = new[] {
                new Vector3(x,1.544f,-.505f), new Vector3(x,1.536f,-.565f),
                new Vector3(x,1.499f,-.605f), new Vector3(channel,1.32f,-.60f),
                new Vector3(channel,1.24f,-.49f), new Vector3(channel,1.20f,-.285f),
                new Vector3(channel,.912f,-.284f)
            };
            wire.positionCount = knots.Length;
            wire.SetPositions(knots);
        }

        void BuildPrinter()
        {
            Transform root = Detail(printer,"Módulo de salida y alimentación");
            tray = new GameObject("Bandeja extensible vacía").transform;
            tray.SetParent(root,false);
            tray.localPosition = new Vector3(0,1.133f,-.345f);
            Part(tray,"Bandeja",new Vector3(0,0,-.09f),new Vector3(.81f,.026f,.22f),Plate);
            Part(tray,"Borde frontal",new Vector3(0,.010f,-.201f),new Vector3(.80f,.035f,.018f),Steel);
            var ribs = new EquipmentMesh();
            for (int i = 0; i < 6; i++)
                ribs.Box(new Vector3(-.27f + i * .108f,.013f,-.087f),new Vector3(.013f,.010f,.19f));
            Bank(tray,"Guías del papel",ribs,Steel);
            Part(root,"Marco del visor apagado",new Vector3(.383f,1.282f,-.400f),new Vector3(.245f,.106f,.016f),Plate);
            Part(root,"LCD sin alimentación",new Vector3(.383f,1.282f,-.410f),new Vector3(.212f,.074f,.01f),Ink);
            printerButton = Part(root,"Tecla de alimentación",new Vector3(.544f,1.281f,-.405f),new Vector3(.040f,.045f,.031f),Steel).transform;
            var vents = new EquipmentMesh();
            for (int i = 0; i < 12; i++)
                vents.Box(new Vector3(-.476f + i * .028f,1.032f,-.381f),new Vector3(.013f,.054f,.008f));
            Bank(root,"Rejilla del fusor",vents,Plate);
            var tag = new EquipmentSurface(root,"Ficha del periférico",new Vector3(0,.79f,-.46f),1.08f,640,112,mono);
            tag.Rect("Placa",0,0,640,112,Plate);
            tag.Type("Serie","PR-03   /   CONFIRMACIONES",15,5,605,43,27,Paper);
            acState = tag.Type("Revisión","BANDEJA DE SALIDA",15,57,607,42,23,Muted);
        }

        void BuildPanel()
        {
            Transform root = Detail(controls,"Módulos de control y custodia");
            Cover(controls,"Titulo_Controles");
            for (int i = 0; i < 3; i++) Cover(controls,"Nombre_Control_" + i);
            var face = new EquipmentSurface(root,"Pantalla de políticas",new Vector3(.225f,1.49f,-.236f),1.30f,640,934,mono);
            face.Rect("Vidrio",0,0,640,934,Ink);
            face.Rect("Cabecera",0,0,640,94,Pane);
            face.Type("Panel","SEGURIDAD   /   03",20,17,605,61,37,Paper);
            string[] numbers = {"01   IDENTIDAD","02   AUTORIZACIÓN","03   OBSERVABILIDAD"};
            string[] controlsText = {"Segundo factor","Ventana de acceso","Registro SIEM"};
            for (int i = 0; i < 3; i++)
            {
                int y = 119 + i * 264;
                face.Rect("Módulo " + i,11,y,618,239,Pane);
                face.Type("Función",numbers[i],29,y + 12,578,37,23,Muted);
                face.Type("Control",controlsText[i],28,y + 57,578,60,39,Paper);
                rowState[i] = face.Type("Estado","",29,y + 122,580,50,28,Amber);
                face.Rect("Carril",29,y + 192,551,10,Track);
                policyLines[i] = face.Rect("Confirmación",29,y + 192,26,10,Mint);
            }
            // A separate operating reader sits below the first panel indicator.
            Part(root,"Lector de llave",new Vector3(-.645f,1.76f,-.244f),new Vector3(.36f,.13f,.106f),Plate);
            Part(root,"Boca USB",new Vector3(-.645f,1.76f,-.302f),new Vector3(.139f,.05f,.016f),Ink);
            token = new GameObject("Llave física MFA").transform;
            token.SetParent(root,false);
            Part(token,"Contacto USB",new Vector3(0,0,.054f),new Vector3(.109f,.036f,.089f),Steel);
            Part(token,"Llave",Vector3.zero,new Vector3(.142f,.058f,.112f),new Color(.13f,.33f,.37f));
            Part(token,"Contacto táctil",new Vector3(0,.033f,-.009f),new Vector3(.068f,.012f,.055f),Amber);
            relay = new GameObject("Selector de política").transform;
            relay.SetParent(root,false);
            relay.localPosition = new Vector3(-.65f,1.395f,-.317f);
            Part(relay,"Palanca",new Vector3(0,.06f,-.027f),new Vector3(.074f,.163f,.064f),Steel);
            var screws = new EquipmentMesh();
            foreach (float x in new[] {-.90f,.90f})
                foreach (float y in new[] {.55f,2.46f})
                    screws.Box(new Vector3(x,y,-.261f),new Vector3(.046f,.046f,.032f));
            Bank(root,"Tornillería",screws,Steel);
        }

        void Update()
        {
            if (!ready || owner == null || owner.game == null) return;
            Refresh(false);
        }

        void Refresh(bool force)
        {
            if (owner.game == null) return;
            var game = owner.game;
            long minute = game.CurrentTime.Ticks / System.TimeSpan.TicksPerMinute;
            int count = game.OrdersSent;
            int mask = (game.HasDefense(DefenseControl.MfaId) ? 1 : 0) |
                (game.HasDefense(DefenseControl.ScheduleId) ? 2 : 0) |
                (game.HasDefense(DefenseControl.SiemId) ? 4 : 0);
            bool stageChanged = owner.Stage != lastStage;
            if (force || minute != lastMinute)
                clock.text = game.CurrentTime.ToString("dd/MM   HH:mm", CultureInfo.InvariantCulture);
            if (force || count != lastOrders)
            {
                orderCount.text = count.ToString("00", CultureInfo.InvariantCulture);
                for (int i = 0; i < orderTicks.Length; i++) orderTicks[i].color = i < count ? Amber : Track;
            }
            if (force || stageChanged || minute != lastMinute || count != lastOrders) DrawTerminal();
            if (force || mask != lastDefenseMask)
            {
                DrawPolicies(mask);
                if (!IsPlaying) SetMechanisms(mask);
            }
            if (force || stageChanged || count != lastOrders) SetPorts(false);
            lastStage = owner.Stage;
            lastOrders = count;
            lastMinute = minute;
            lastDefenseMask = mask;
        }

        void DrawTerminal()
        {
            var game = owner.game;
            bool log = activeCue == "log";
            bool block = game.SessionBlocked || game.ProtectedEventRecorded;
            bool closed = game.AttackResultOrders.HasValue && game.mode == SimMode.Ataque;
            bool sending = owner.Stage == TrainingStage.Transmission || activeCue == "payments" ||
                owner.Stage == TrainingStage.PaymentQuery || owner.Stage == TrainingStage.PaymentReview;
            if (log)
            {
                headline.text = "Registro local";
                subhead.text = "FUENTE / copia de la terminal";
                recordTime.text = phase == 0 ? "001   ·   20:36" : phase == 1 ? "005   ·   22:06" : "008   ·   03:59";
                recordDetail.text = phase == 0 ? "Inicio de sesión" : phase == 1 ? "Cola de 36 órdenes" : "Cierre de sesión";
            }
            else if (block)
            {
                headline.text = "Acceso bloqueado";
                subhead.text = "EVENTO PROTEGIDO / registro central";
                recordTime.text = "20:36   ·   RECHAZADO";
                recordDetail.text = "Regla fuera de horario\nIntegridad verificada";
            }
            else if (sending)
            {
                headline.text = "Cola de pagos";
                subhead.text = "CANAL / mensajería financiera";
                recordTime.text = game.CurrentTime.ToString("HH:mm",CultureInfo.InvariantCulture) + "   ·   COLA";
                recordDetail.text = "Estado de envío\nComprobantes impresos: 0";
            }
            else if (closed || game.State == ScenarioState.Ejecucion)
            {
                headline.text = closed ? "Archivo de sesión" : "Registro de acceso";
                subhead.text = "FUENTE / autenticación local";
                recordTime.text = closed ? "03:59   ·   CIERRE" : "20:36   ·   ACEPTADO";
                recordDetail.text = closed ? "Fin de la sesión" : "Cuenta: operador.swift\nSegundo factor: ausente";
            }
            else
            {
                headline.text = "Consola de operaciones";
                subhead.text = "CANAL / supervisión del puesto";
                recordTime.text = "EN ESPERA";
                recordDetail.text = "Terminal disponible";
            }
            source.text = block ? "SIEM   /   EVENTO CENTRAL PROTEGIDO" : "SWIFT   /   MONITOR LOCAL";
        }

        void DrawPolicies(int mask)
        {
            string[] enabledText = {"Llave registrada","08:00 – 18:00","Custodia activa"};
            for (int i = 0; i < rowState.Length; i++)
            {
                bool active = (mask & (1 << i)) != 0;
                rowState[i].text = active ? enabledText[i] : "Pendiente";
                rowState[i].color = active ? Mint : Muted;
                policyLines[i].rectTransform.sizeDelta = new Vector2(active ? 551f : 26f,10f);
            }
        }

        void SetMechanisms(int mask)
        {
            bool active = (mask & 1) != 0;
            token.localPosition = active ? new Vector3(-.645f,1.76f,-.39f) : new Vector3(-.78f,1.63f,-.33f);
            token.localRotation = Quaternion.Euler(0,active ? 0 : -22,0);
            relay.localRotation = Quaternion.Euler((mask & 2) != 0 ? -22 : 22,0,0);
        }

        void SetPorts(bool trace)
        {
            for (int i = 0; i < portLamps.Length; i++)
            {
                bool traffic = owner.Stage == TrainingStage.Transmission && ((owner.game.OrdersSent + i) & 1) == 0;
                Color tint = i == 0 || i == 7 ? traffic || trace ? Amber : Mint : Track;
                if (portTints[i] == tint) continue;
                portTints[i] = tint;
                EquipmentMesh.Tint(portLamps[i], tint);
            }
        }

        public IEnumerator Play(TrainingDirector director, string cue)
        {
            Cancel();
            if (!ready || director == null || director.exploration == null) yield break;
            Transform subject = cue switch
            {
                "switch" => network,
                "printer" => printer,
                "mfa" or "schedule" or "siem" => controls,
                "access" or "payments" or "log" or "blocked" => terminal,
                _ => null
            };
            if (subject == null) yield break;
            view = director.exploration.viewCamera;
            if (view == null) yield break;
            int ticket = generation;
            savedPosition = view.transform.localPosition;
            savedRotation = view.transform.localRotation;
            savedFov = view.fieldOfView;
            activeCue = cue;
            phase = 0;
            bool contacted = false;
            float elapsed = 0;
            float duration = cue == "log" || cue == "printer" ? 3.75f : 3.20f;
            try
            {
                while (ticket == generation && elapsed < duration)
                {
                    if (!director.mentor.PresentationPaused)
                    {
                        elapsed += Mathf.Min(Time.unscaledDeltaTime,.1f);
                        float t = Mathf.Clamp01(elapsed / duration);
                        if (!contacted && t >= .35f)
                        {
                            contacted = true;
                            cues?.PlayFoley(cue);
                        }
                        Animate(subject, cue, t);
                    }
                    yield return null;
                }
            }
            finally
            {
                if (ticket == generation) Cancel();
            }
        }

        void Animate(Transform subject, string cue, float t)
        {
            float glide = Mathf.SmoothStep(0,1,t);
            float inspect = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.19f,.66f,t));
            float y = cue switch
            {
                "switch" => 1.56f, "printer" => 1.15f, "mfa" => 1.78f,
                "schedule" => 1.47f, "siem" => .98f, _ => 1.63f
            };
            bool screen = subject == terminal;
            float width = screen ? 2.27f : subject == controls ? 1.83f : 1.51f;
            float focusX = cue switch { "switch" => Mathf.Lerp(-.43f,.31f,glide), "mfa" => -.19f, _ => 0f };
            Vector3 focus = subject.TransformPoint(new Vector3(focusX,y + (cue == "blocked" ? .12f * glide : 0f),-.23f));
            Vector3 position = subject.TransformPoint(new Vector3(Mathf.Lerp(-.48f,.19f,glide),y + Mathf.Lerp(.39f,.16f,glide),
                -width + .17f * inspect));
            view.transform.SetPositionAndRotation(position,Quaternion.LookRotation(focus - position));
            view.fieldOfView = screen ? 48f : 51f;
            switch (cue)
            {
                case "printer":
                    // Empty tray moves under manual inspection while the power LED and LCD stay dark.
                    float open = inspect * (1f - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.78f,1f,t)));
                    tray.localPosition = new Vector3(0,1.133f,-.345f - .28f * open);
                    printerButton.localPosition = new Vector3(.544f,1.281f,-.405f + .014f * Mathf.Sin(Mathf.PI * inspect));
                    acState.text = open > .1f ? "BANDEJA VACÍA   /   LCD APAGADO" : "BANDEJA DE SALIDA";
                    break;
                case "switch":
                    SetPorts((int)(t * 12) % 2 == 0);
                    portReadout.text = t < .47f ? "01  TERMINAL   /   ENLACE ACTIVO" : "08  UPLINK     /   SALIDA DE RED";
                    break;
                case "mfa":
                    token.localPosition = Vector3.Lerp(new Vector3(-.70f,1.72f,-.58f),new Vector3(-.645f,1.76f,-.39f),inspect);
                    token.localRotation = Quaternion.Euler(0,Mathf.Lerp(-16,0,inspect),0);
                    ShowPolicy(0,t,"Leyendo llave…");
                    break;
                case "schedule":
                    relay.localRotation = Quaternion.Euler(Mathf.Lerp(22f,-22f,inspect),0,0);
                    ShowPolicy(1,t,"Aplicando horario…");
                    break;
                case "siem":
                    ShowPolicy(2,t,"Verificando copia…");
                    break;
                case "log":
                    phase = t < .38f ? 0 : t < .67f ? 1 : 2;
                    DrawTerminal();
                    source.text = phase == 0 ? "ARCHIVO LOCAL   /   RECORRIDO DE ENTRADAS" : "DISCONTINUIDAD   /   FALTAN ENTRADAS";
                    break;
                case "access":
                case "payments":
                case "blocked":
                    DrawTerminal();
                    source.text = cue == "access" ? "CONSULTA   /   AUDITORÍA DE ACCESO" :
                        cue == "payments" ? "CONSULTA   /   COLA DE ENVÍOS" : "SIEM   /   BLOQUEO CONFIRMADO";
                    break;
            }
            if (screen) scan.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(30,902,inspect),4);
        }

        void ShowPolicy(int i,float t,string processing)
        {
            float fraction = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.20f,.78f,t));
            bool active = (lastDefenseMask & (1 << i)) != 0;
            if (fraction >= 1f) rowState[i].text = active ? i == 0 ? "Llave registrada" : i == 1 ? "08:00 – 18:00" : "Custodia activa" : "Pendiente";
            else rowState[i].text = processing;
            rowState[i].color = fraction >= 1f && active ? Mint : Amber;
            policyLines[i].rectTransform.sizeDelta = new Vector2(Mathf.Lerp(26,551,fraction),10);
        }

        public void Cancel()
        {
            generation++;
            if (view != null)
            {
                view.transform.SetLocalPositionAndRotation(savedPosition,savedRotation);
                view.fieldOfView = savedFov;
                view = null;
            }
            activeCue = null;
            if (!ready || owner == null || owner.game == null || tray == null) return;
            tray.localPosition = new Vector3(0,1.133f,-.345f);
            printerButton.localPosition = new Vector3(.544f,1.281f,-.405f);
            acState.text = "BANDEJA DE SALIDA";
            portReadout.text = "01  TERMINAL      /      08  UPLINK";
            scan.rectTransform.sizeDelta = new Vector2(902,4);
            Refresh(true);
        }

        void OnDisable() => Cancel();

        void OnDestroy()
        {
            foreach (var item in covered) if (item != null) item.enabled = true;
            foreach (var root in roots) if (root != null) Destroy(root);
            foreach (var mesh in meshes) if (mesh != null) Destroy(mesh);
        }
    }
}

