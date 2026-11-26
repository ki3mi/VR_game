using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using FingerTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace AndesSim
{
    [DefaultExecutionOrder(-500)]
    public sealed class MobileExperience : MonoBehaviour
    {
        public static bool IsPaused { get; private set; }
        public static MobileExperience Instance { get; private set; }
        public bool GyroscopeMode { get; private set; }
        public bool HasGyroscope => AttitudeSensor.current != null;

        const int MousePointer = -1;
        const int NoPointer = -2;
        readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        PointerEventData uiProbe;
        TrainingDirector director;
        ExplorationController explorer;
        MentorPresenter mentor;
        Camera cameraView;
        GameObject menu, settings, controls, historyButton, restartButton, recenterButton;
        Text sensorStatus, playLabel, menuContext, tourCaption, volumeValue;
        Button dragButton, gyroButton;
        RectTransform quitRect;
        Image tourProgress;
        RectTransform safeArea, menuSafeArea;
        Quaternion lastView, sensorZero, viewZero;
        bool started, sensorCalibrated, dragging, touchEnabled;
        float yaw, pitch;
        int pointer = NoPointer;
        Vector2 pressPosition, lastPosition;
        Font font;
        Font mono;
        Vector3 homeCameraPosition;
        Quaternion homeCameraRotation;
        float homeCameraFov, tourTime;
        bool touring;

        void Awake()
        {
            Instance = this;
            IsPaused = true;
            director = GetComponent<TrainingDirector>();
            mentor = GetComponent<MentorPresenter>();
            explorer = FindAnyObjectByType<ExplorationController>();
            cameraView = explorer.viewCamera != null ? explorer.viewCamera : Camera.main;
            director.enabled = false;
            explorer.enabled = false;
            var legacyUI = GetComponent<UIManager>();
            if (legacyUI != null) legacyUI.enabled = false;
            foreach (var simulator in FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRInteractionSimulator>())
                simulator.gameObject.SetActive(false);
            foreach (var driver in cameraView.GetComponents<Behaviour>())
                if (driver.GetType().Name == "TrackedPoseDriver") driver.enabled = false;
            if (explorer.xrOrigin != null && explorer.xrOrigin.CameraFloorOffsetObject != null)
            {
                explorer.xrOrigin.CameraYOffset = 1.65f;
                explorer.xrOrigin.CameraFloorOffsetObject.transform.localPosition = Vector3.up * 1.65f;
                cameraView.transform.localPosition = Vector3.zero;
            }
            AudioListener.volume = PlayerPrefs.GetFloat("Andes.Volume", .75f);
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            ReadView();
        }

        void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            touchEnabled = true;
        }

        void Start()
        {
            mentor.Root.gameObject.SetActive(false);
            BuildUI();
            mentor.HistoryClosed += ReturnFromHistory;
            SelectCamera(PlayerPrefs.GetInt("Andes.Gyroscope", 0) == 1);
            BeginMenuTour();
        }

        void Update()
        {
            if (!CanLook())
            {
                CancelGesture();
                return;
            }

            var touches = FingerTouch.activeTouches;
            if (touches.Count > 0 || pointer >= 0)
            {
                if (pointer == MousePointer) CancelGesture();
                if (pointer == NoPointer)
                {
                    // A second finger cannot take over an existing gesture.
                    if (touches.Count == 1 && touches[0].phase == UnityEngine.InputSystem.TouchPhase.Began)
                        BeginGesture(touches[0].finger.index, touches[0].screenPosition);
                    return;
                }

                foreach (var touch in touches)
                {
                    if (touch.finger.index != pointer) continue;
                    if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended) EndGesture(touch.screenPosition);
                    else if (touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled) CancelGesture();
                    else MoveGesture(touch.screenPosition);
                    return;
                }
                CancelGesture();
                return;
            }

#if UNITY_EDITOR
            var mouse = Mouse.current;
            if (mouse == null) return;
            var position = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame) BeginGesture(MousePointer, position);
            if (pointer != MousePointer) return;
            if (mouse.leftButton.wasReleasedThisFrame) EndGesture(position);
            else if (mouse.leftButton.isPressed) MoveGesture(position);
            else CancelGesture();
#endif
        }

        bool CanLook() => started && !IsPaused && !mentor.BlocksWorldInput && !explorer.PanelVisible;

        void BeginGesture(int id, Vector2 position)
        {
            if (HitsInterface(position)) return;
            pointer = id;
            pressPosition = lastPosition = position;
            dragging = false;
            SyncExternalView();
        }

        void MoveGesture(Vector2 position)
        {
            var scale = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height));
            if (!dragging)
            {
                float threshold = Mathf.Max(5f, scale * .012f);
                if ((position - pressPosition).sqrMagnitude < threshold * threshold) return;
                dragging = true;
            }
            var delta = position - lastPosition;
            lastPosition = position;
            if (GyroscopeMode || delta == Vector2.zero) return;
            SyncExternalView();
            yaw = Mathf.Repeat(yaw + delta.x * 145f / scale, 360f);
            pitch = Mathf.Clamp(pitch - delta.y * 120f / scale, -80f, 80f);
            ApplyView();
        }

        void EndGesture(Vector2 position)
        {
            MoveGesture(position);
            bool select = !dragging && mentor.IsReadyForAction && !HitsInterface(position);
            CancelGesture();
            if (select) explorer.SelectAtScreenPoint(position);
        }

        void CancelGesture()
        {
            pointer = NoPointer;
            dragging = false;
        }

        bool HitsInterface(Vector2 position)
        {
            if (mentor.IsScreenPointOverUI(position) || !Screen.safeArea.Contains(position)) return true;
            var events = EventSystem.current;
            if (events == null) return false;
            if (uiProbe == null) uiProbe = new PointerEventData(events);
            uiProbe.position = position;
            events.RaycastAll(uiProbe, uiHits);
            bool hit = uiHits.Count > 0;
            uiHits.Clear();
            return hit;
        }

        void LateUpdate()
        {
            if (safeArea != null) FitSafeArea(safeArea);
            if (menuSafeArea != null) FitSafeArea(menuSafeArea);
            if (touring && !started && menu.activeSelf) UpdateMenuTour();
            if (recenterButton != null)
                recenterButton.SetActive(GyroscopeMode && !mentor.BlocksWorldInput);
            if (!CanLook())
            {
                sensorCalibrated = false;
                return;
            }
            SyncExternalView();
            if (!GyroscopeMode) return;
            if (!HasGyroscope)
            {
                SelectCamera(true);
                return;
            }

            Quaternion sensor = AttitudeSensor.current.attitude.ReadValue();
            sensor = new Quaternion(sensor.x, sensor.y, -sensor.z, -sensor.w);
            if (Quaternion.Dot(sensor, sensor) < .5f) return;
            if (!sensorCalibrated)
            {
                sensorZero = sensor;
                viewZero = lastView;
                sensorCalibrated = true;
            }
            var rotation = viewZero * Quaternion.Inverse(sensorZero) * sensor;
            yaw = rotation.eulerAngles.y;
            pitch = Mathf.Clamp(Mathf.DeltaAngle(0, rotation.eulerAngles.x), -80f, 80f);
            ApplyView();
        }

        void SyncExternalView()
        {
            if (Quaternion.Angle(lastView, cameraView.transform.rotation) <= .1f) return;
            ReadView();
            sensorCalibrated = false;
        }

        void ReadView()
        {
            lastView = cameraView.transform.rotation;
            yaw = lastView.eulerAngles.y;
            pitch = Mathf.DeltaAngle(0, lastView.eulerAngles.x);
        }

        void ApplyView()
        {
            lastView = Quaternion.Euler(pitch, yaw, 0);
            cameraView.transform.rotation = lastView;
        }

        public void SelectCamera(bool gyro)
        {
            CancelGesture();
            if (gyro && HasGyroscope) InputSystem.EnableDevice(AttitudeSensor.current);
            GyroscopeMode = gyro && HasGyroscope;
            sensorCalibrated = false;
            PlayerPrefs.SetInt("Andes.Gyroscope", gyro ? 1 : 0);
            PlayerPrefs.Save();
            if (sensorStatus == null) return;
            sensorStatus.text = gyro && !HasGyroscope
                ? "El sensor no está disponible. Puedes mirar arrastrando sobre la sala."
                : GyroscopeMode ? "Giroscopio activo. Mueve el teléfono para mirar."
                : "Arrastre activo. Desliza sobre la sala para mirar.";
            SetInputChoice(dragButton, !GyroscopeMode);
            SetInputChoice(gyroButton, GyroscopeMode);
        }

        public void BeginOrResume()
        {
            CancelGesture();
            IsPaused = false;
            menu.SetActive(false);
            settings.SetActive(false);
            mentor.Root.gameObject.SetActive(true);
            controls.SetActive(true);
            if (!started)
            {
                EndMenuTour();
                explorer.enabled = true;
                director.enabled = true;
                started = true;
                playLabel.text = "Continuar entrenamiento";
                historyButton.SetActive(true);
                restartButton.SetActive(true);
                menuContext.text = "Entrenamiento en pausa";
                tourCaption.text = "SESIÓN EN PAUSA";
                tourProgress.rectTransform.anchorMax = Vector2.one;
                quitRect.anchoredPosition = new Vector2(166, -271);
            }
            sensorCalibrated = false;
        }

        void OpenMenu(bool configuration)
        {
            CancelGesture();
            IsPaused = true;
            mentor.ClearUISelection();
            mentor.Root.gameObject.SetActive(false);
            controls.SetActive(false);
            menu.SetActive(!configuration);
            settings.SetActive(configuration);
        }

        void OpenHistory()
        {
            menu.SetActive(false);
            mentor.Root.gameObject.SetActive(true);
            mentor.SetHistoryVisible(true);
        }

        void ReturnFromHistory() => OpenMenu(false);

        void RestartTraining()
        {
            BeginOrResume();
            mentor.RequestRestart();
        }

        void BuildUI()
        {
            font = mentor.InterfaceFont;
            mono = Resources.Load<Font>("RobotoMono-Regular") ?? font;
            var root = new GameObject("Mobile_Controls", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (EventSystem.current == null)
                new GameObject("Mobile_EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

            menuSafeArea = Panel(root.transform, "MenuSafeArea", Color.clear);
            safeArea = Panel(root.transform, "SafeArea", Color.clear);
            FitSafeArea(safeArea);
            controls = Panel(safeArea, "TouchControls", Color.clear).gameObject;
            var controlPanel = controls.GetComponent<RectTransform>();
            Button(controlPanel, "Menú", Vector2.one, new Vector2(-177, -37), new Vector2(94, 48), () => OpenMenu(false));
            Button(controlPanel, "Ajustes", Vector2.one, new Vector2(-68, -37), new Vector2(104, 48), () => OpenMenu(true));
            recenterButton = Button(controlPanel, "Recentrar cámara", Vector2.one, new Vector2(-94, -94),
                new Vector2(164, 46), () => sensorCalibrated = false).gameObject;
            controls.SetActive(false);

            FitSafeArea(menuSafeArea);
            menu = Panel(menuSafeArea, "MainMenu", Color.clear).gameObject;
            Scrim(menu.transform);
            var left = new Vector2(0, .5f);
            var center = new Vector2(.5f, .5f);
            Brand(menu.transform);
            menuContext = LeftLabel(menu.transform, "Investigación de incidentes", left, 72, 180, 465, 30, 20, OperationsUI.Mint);
            var title = LeftLabel(menu.transform, "Centro de\ndatos", left, 68, 70, 570, 178, 78, OperationsUI.Ivory);
            title.fontStyle = FontStyle.Bold;
            title.lineSpacing = .85f;
            LeftLabel(menu.transform, "Reconstruye una sesión nocturna con Elliot Alderson y pon a prueba las defensas del banco.",
                left, 72, -47, 472, 72, 22, OperationsUI.Muted);
            playLabel = Button(menu.transform, "Comenzar entrenamiento", left, new Vector2(282, -137),
                new Vector2(420, 64), BeginOrResume, true).GetComponentInChildren<Text>();
            Button(menu.transform, "Configuración", left, new Vector2(180, -209), new Vector2(216, 52), () => OpenMenu(true));
            historyButton = Button(menu.transform, "Historial", left, new Vector2(396, -209), new Vector2(192, 52), OpenHistory).gameObject;
            restartButton = Button(menu.transform, "Reiniciar entrenamiento", left, new Vector2(384, -271), new Vector2(216, 48), RestartTraining).gameObject;
            quitRect = (RectTransform)Button(menu.transform, "Salir", left, new Vector2(398, -209),
                new Vector2(188, 52), Application.Quit).transform;
            historyButton.SetActive(false);
            restartButton.SetActive(false);

            var locator = Panel(menu.transform, "Localización", OperationsUI.Panel);
            OperationsUI.Round(locator.GetComponent<Image>());
            Place(locator, new Vector2(1f, 0), new Vector2(-189, 73), new Vector2(290, 83));
            tourCaption = LeftLabel(locator, "PASILLO DE RACKS", center, -125, 4, 250, 29, 16, OperationsUI.Ivory);
            tourCaption.font = mono;
            var track = Panel(locator, "Recorrido de cámara", OperationsUI.Raised);
            Place(track, center, new Vector2(0, -19), new Vector2(250, 3));
            tourProgress = Panel(track, "Posición", OperationsUI.Mint).GetComponent<Image>();
            tourProgress.raycastTarget = false;

            settings = Panel(menuSafeArea, "Settings", new Color32(8, 18, 26, 234)).gameObject;
            Brand(settings.transform);
            var sheet = Panel(settings.transform, "Ajustes de sesión", OperationsUI.Panel);
            OperationsUI.Round(sheet.GetComponent<Image>());
            Place(sheet, center, Vector2.zero, new Vector2(694, 478));
            var settingsTitle = LeftLabel(sheet, "Configuración", center, -303, 180, 600, 64, 43, OperationsUI.Ivory);
            settingsTitle.fontStyle = FontStyle.Bold;
            LeftLabel(sheet, "Volumen general", center, -301, 101, 360, 42, 22, OperationsUI.Ivory);
            volumeValue = LeftLabel(sheet, "", center, 202, 100, 96, 38, 20, OperationsUI.Mint);
            volumeValue.alignment = TextAnchor.MiddleRight;
            volumeValue.font = mono;
            var sliderRect = Panel(sheet, "VolumeSlider", Color.clear);
            Place(sliderRect, center, new Vector2(0, 55), new Vector2(598, 54));
            sliderRect.GetComponent<Image>().raycastTarget = true;
            var groove = Panel(sliderRect, "Nivel", OperationsUI.Raised);
            Place(groove, center, Vector2.zero, new Vector2(598, 7));
            var fill = Panel(groove, "Volumen", OperationsUI.Mint);
            var handle = Panel(sliderRect, "Handle", OperationsUI.Ivory);
            Place(handle, center, Vector2.zero, new Vector2(22, 30));
            OperationsUI.Round(handle.GetComponent<Image>());
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.handleRect = handle;
            slider.fillRect = fill;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.value = AudioListener.volume;
            volumeValue.text = Mathf.RoundToInt(slider.value * 100) + "%";
            slider.onValueChanged.AddListener(value =>
            {
                volumeValue.text = Mathf.RoundToInt(value * 100) + "%";
                AudioListener.volume = value;
                PlayerPrefs.SetFloat("Andes.Volume", value);
                PlayerPrefs.Save();
            });
            LeftLabel(sheet, "Control de cámara", center, -301, 4, 500, 38, 22, OperationsUI.Ivory);
            dragButton = Button(sheet, "Arrastre", center, new Vector2(-153, -48), new Vector2(292, 54), () => SelectCamera(false));
            gyroButton = Button(sheet, "Giroscopio", center, new Vector2(153, -48), new Vector2(292, 54), () => SelectCamera(true));
            sensorStatus = LeftLabel(sheet, "", center, -299, -108, 600, 61, 18, OperationsUI.Muted);
            Button(sheet, "Volver", center, new Vector2(-209, -182), new Vector2(180, 54),
                () => { if (started) BeginOrResume(); else OpenMenu(false); });
            settings.SetActive(false);
        }

        void BeginMenuTour()
        {
            homeCameraPosition = cameraView.transform.localPosition;
            homeCameraRotation = cameraView.transform.localRotation;
            homeCameraFov = cameraView.fieldOfView;
            touring = true;
            UpdateMenuTour();
        }

        void UpdateMenuTour()
        {
            // Follow the aisle between the rack rows and then frame the banking terminal.
            tourTime = Mathf.Repeat(tourTime + Time.unscaledDeltaTime, 38f);
            float angle = tourTime / 38f * Mathf.PI * 2f;
            float along = .5f - .5f * Mathf.Cos(angle);
            Vector3 position = new Vector3(.9f + .65f * Mathf.Sin(angle), 1.62f + .62f * along,
                Mathf.Lerp(-1.85f, 5.15f, along));
            Vector3 target = Vector3.Lerp(new Vector3(-2.85f, 1.55f, .95f), new Vector3(-1.85f, 1.45f, 9.1f), along);
            cameraView.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position, Vector3.up));
            cameraView.fieldOfView = Mathf.Lerp(57f, 65f, along);
            tourCaption.text = along < .6f ? "PASILLO DE RACKS" : "OPERACIONES SWIFT";
            tourProgress.rectTransform.anchorMax = new Vector2(.06f + .94f * along, 1f);
        }

        void EndMenuTour()
        {
            if (!touring) return;
            touring = false;
            if (cameraView == null) return;
            cameraView.transform.SetLocalPositionAndRotation(homeCameraPosition, homeCameraRotation);
            cameraView.fieldOfView = homeCameraFov;
            ReadView();
        }

        void Brand(Transform parent)
        {
            var anchor = new Vector2(0, 1);
            var mark = Panel(parent, "Marca ANDES", Color.clear);
            Place(mark, anchor, new Vector2(85, -58), new Vector2(34, 32));
            var leftStroke = Panel(mark, "Ladera", OperationsUI.Mint);
            Place(leftStroke, Vector2.one * .5f, new Vector2(-7, 0), new Vector2(6, 28));
            leftStroke.localRotation = Quaternion.Euler(0, 0, -29);
            var rightStroke = Panel(mark, "Cumbre", OperationsUI.Ivory);
            Place(rightStroke, Vector2.one * .5f, new Vector2(6, 0), new Vector2(6, 28));
            rightStroke.localRotation = Quaternion.Euler(0, 0, 29);
            var brand = LeftLabel(parent, "ANDES–SIM   /   BANCO ANDINO", anchor, 117, -58, 460, 35, 18, OperationsUI.Ivory);
            brand.font = mono;
        }

        static void Scrim(Transform parent)
        {
            var item = new GameObject("Fondo de lectura", typeof(RectTransform), typeof(MenuScrim));
            var rect = item.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            item.GetComponent<MenuScrim>().raycastTarget = false;
        }

        static void SetInputChoice(Button button, bool active)
        {
            if (button == null) return;
            OperationsUI.Style(button, active ? OperationsUI.Mint : OperationsUI.Raised, active);
            button.GetComponentInChildren<Text>().color = active ? OperationsUI.Ink : OperationsUI.Ivory;
        }

        internal static void FitSafeArea(RectTransform rect)
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var area = Screen.safeArea;
            rect.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            rect.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static RectTransform Panel(Transform parent, string name, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = panel.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = color.a > .95f;
            return rect;
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        Text Label(Transform parent, string caption, Vector2 anchor, Vector2 position, Vector2 size, int fontSize)
        {
            var obj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            Place(obj.GetComponent<RectTransform>(), anchor, position, size);
            var label = obj.GetComponent<Text>();
            label.font = font;
            label.text = caption;
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.supportRichText = false;
            label.raycastTarget = false;
            return label;
        }

        Text LeftLabel(Transform parent, string caption, Vector2 anchor, float left, float y,
            float width, float height, int size, Color color)
        {
            var label = Label(parent, caption, anchor, new Vector2(left + width * .5f, y), new Vector2(width, height), size);
            label.alignment = TextAnchor.MiddleLeft;
            label.color = color;
            return label;
        }

        Button Button(Transform parent, string caption, Vector2 anchor, Vector2 position, Vector2 size,
            UnityEngine.Events.UnityAction action, bool primary = false)
        {
            var rect = Panel(parent, caption, OperationsUI.Raised);
            Place(rect, anchor, position, size);
            var button = rect.gameObject.AddComponent<OperationsButton>();
            button.targetGraphic = rect.GetComponent<Image>();
            OperationsUI.Style(button, primary ? OperationsUI.Amber : OperationsUI.Raised, primary);
            button.onClick.AddListener(action);
            var label = Label(rect, caption, new Vector2(.5f, .5f), Vector2.zero, size - Vector2.one * 10, primary ? 22 : 18);
            label.color = primary ? OperationsUI.Ink : OperationsUI.Ivory;
            if (primary)
            {
                label.fontStyle = FontStyle.Bold;
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin += new Vector2(20, 0);
                var arrow = Label(rect, "›", Vector2.one * .5f, new Vector2(size.x * .5f - 35, 1),
                    new Vector2(35, size.y - 4), 36);
                arrow.color = OperationsUI.Ink;
            }
            return button;
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            CancelGesture();
            sensorCalibrated = false;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) OnApplicationFocus(false);
        }

        void OnDisable()
        {
            CancelGesture();
            EndMenuTour();
            if (touchEnabled) EnhancedTouchSupport.Disable();
            touchEnabled = false;
        }

        void OnDestroy()
        {
            if (mentor != null) mentor.HistoryClosed -= ReturnFromHistory;
            if (Instance != this) return;
            Instance = null;
            IsPaused = false;
        }
    }
}
