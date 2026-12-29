using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using System.Collections;
using System.Collections.Generic;

namespace ChaosFlight
{
    public class Bootstrap : MonoBehaviour
    {
        private CabinRefs _cabin;
        private RectTransform _menuPanel;
        private RectTransform _hudPanel;
        private Text _scoreText;
        private Text _timeText;
        private Text _heldText;
        private Text _eventText;
        private GameObject _roomListContainer;
        private InputField _ipInput;
        private GameObject _hostStartButton;
        private RectTransform _joystick;
        private Vector2 _joystickStartPos;
        private bool _solo;
        private float _roomRefreshAt;

        private void Awake()
        {
            _cabin = CabinBuilder.Build();
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            CreateUI();
            SetupEnvironment();
            LanDiscovery.StartListen();
            var nm = NetworkManager.Singleton;
            if (nm != null)
            {
                var playerPrefab = Resources.Load<GameObject>("Player");
                var gameStatePrefab = Resources.Load<GameObject>("GameState");
                if (playerPrefab != null) nm.AddNetworkPrefab(playerPrefab);
                if (gameStatePrefab != null) nm.AddNetworkPrefab(gameStatePrefab);
            }
        }

        private void SetupEnvironment()
        {
            var lightGo = new GameObject("DirectionalLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            lightGo.transform.rotation = Quaternion.Euler(50, -30, 0);

            var camGo = new GameObject("Main Camera");
            camGo.AddComponent<Camera>();
            camGo.tag = "MainCamera";
        }

        private void CreateUI()
        {
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.AddComponent<GraphicRaycaster>();

            Font font = GetFont();

            // Menu Panel
            _menuPanel = CreatePanel(canvasGo.transform, "MenuPanel", new Color(0,0,0,0.8f));
            CreateText(_menuPanel, "Title", "胡闹客舱 (Chaos Flight)", font, 48, new Vector2(0, 200));

            CreateButton(_menuPanel, "Solo", "Solo", font, new Vector2(0, 100), () => StartSolo());
            CreateButton(_menuPanel, "Host", "Host", font, new Vector2(0, 30), () => StartHost());

            _roomListContainer = new GameObject("RoomList");
            _roomListContainer.transform.SetParent(_menuPanel);
            var rtList = _roomListContainer.AddComponent<RectTransform>();
            rtList.anchoredPosition = new Vector2(0, -100);

            _ipInput = CreateInputField(_menuPanel, "IPInput", font, new Vector2(0, -250), "127.0.0.1");
            CreateButton(_menuPanel, "JoinIP", "Join IP", font, new Vector2(0, -310), () => Join(_ipInput.text));

            _hostStartButton = CreateButton(_menuPanel, "StartFlight", "START FLIGHT", font, new Vector2(0, -380), () => GameState.Instance.StartGameServer()).gameObject;
            _hostStartButton.SetActive(false);

            // HUD
            _hudPanel = CreatePanel(canvasGo.transform, "HUD", Color.clear);
            _hudPanel.GetComponent<Image>().raycastTarget = false;
            _hudPanel.gameObject.SetActive(false);
            _scoreText = CreateText(_hudPanel, "Score", "Score: 0", font, 30, new Vector2(-200, 250));
            _timeText = CreateText(_hudPanel, "Time", "Time: 180", font, 30, new Vector2(200, 250));
            _heldText = CreateText(_hudPanel, "Held", "Held: None", font, 24, new Vector2(0, -250));
            _eventText = CreateText(_hudPanel, "Event", "", font, 40, new Vector2(0, 150));

            // Virtual Joystick
            var joyBase = CreatePanel(_hudPanel, "JoystickBase", new Color(1,1,1,0.2f));
            joyBase.sizeDelta = new Vector2(200, 200);
            joyBase.anchoredPosition = new Vector2(150, 150);
            joyBase.anchorMin = joyBase.anchorMax = Vector2.zero;
            
            var joyStickGo = CreatePanel(joyBase, "Stick", new Color(1,1,1,0.5f));
            joyStickGo.sizeDelta = new Vector2(80, 80);
            _joystick = joyStickGo;
            
            var trigger = joyBase.gameObject.AddComponent<JoystickTrigger>();
            trigger.OnDragAction = (delta) => {
                _joystick.anchoredPosition = Vector2.ClampMagnitude(delta, 80);
                InputState.Move = _joystick.anchoredPosition / 80f;
            };
            trigger.OnEndDragAction = () => {
                _joystick.anchoredPosition = Vector2.zero;
                InputState.Move = Vector2.zero;
            };

            // Interact Button
            var interactBtn = CreateButton(_hudPanel, "Interact", "INTERACT", font, new Vector2(-150, 150), () => InputState.SetInteract());
            interactBtn.GetComponent<RectTransform>().anchorMin = interactBtn.GetComponent<RectTransform>().anchorMax = new Vector2(1, 0);
            interactBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 100);
        }

        private void Update()
        {
            if (GameState.Instance != null)
            {
                _scoreText.text = $"Score: {GameState.Instance.Score.Value}";
                _timeText.text = $"Time: {Mathf.CeilToInt(GameState.Instance.TimeLeft.Value)}s";
                
                string ev = GameState.Instance.EventKindVar.Value.ToString();
                _eventText.text = GameState.Instance.Phase.Value == GamePhase.Finished
                    ? "LANDED! Score " + GameState.Instance.Score.Value
                    : (ev == "None" ? "" : ev);

                if (NetworkManager.Singleton.IsServer && GameState.Instance.Phase.Value == GamePhase.Lobby)
                    _hostStartButton.SetActive(true);
                else
                    _hostStartButton.SetActive(false);
            }

            if (!NetworkManager.Singleton.IsClient || !NetworkManager.Singleton.IsConnectedClient)
            {
                if (Time.time >= _roomRefreshAt) { _roomRefreshAt = Time.time + 1f; RefreshRoomList(); }
                UpdateMenuCamera();
            }
            else
            {
                _menuPanel.gameObject.SetActive(false);
                _hudPanel.gameObject.SetActive(true);
                UpdateFollowCamera();
                
                var player = NetworkManager.Singleton.LocalClient?.PlayerObject;
                if (player != null)
                {
                    var pc = player.GetComponent<PlayerController>();
                    _heldText.text = $"Held: {(ItemType)pc.Held0.Value} / {(ItemType)pc.Held1.Value}";
                }
            }

            if (_cabin.CabinRoot != null && GameState.Instance != null)
            {
                var rot = _cabin.CabinRoot.localEulerAngles;
                rot.z = GameState.Instance.Tilt.Value;
                _cabin.CabinRoot.localEulerAngles = rot;

                for (int i = 0; i < _cabin.Passengers.Count; i++)
                {
                    if (i < GameState.Instance.Passengers.Count)
                    {
                        var p = GameState.Instance.Passengers[i];
                        _cabin.Passengers[i].UpdateVisual(p.Need, p.Patience, p.Mood, GameState.Instance.EventKindVar.Value == EventKind.Luggage && GameState.Instance.EventIndex.Value == i);
                    }
                }

                _cabin.FireObj.SetActive(GameState.Instance.EventKindVar.Value == EventKind.Fire);
                _cabin.LuggageObj.SetActive(GameState.Instance.EventKindVar.Value == EventKind.Luggage);
                if (GameState.Instance.EventKindVar.Value == EventKind.Luggage && GameState.Instance.EventIndex.Value >= 0)
                {
                    int idx = GameState.Instance.EventIndex.Value;
                    _cabin.LuggageObj.transform.position = new Vector3(Layout.SeatsX[idx % 4], 0.5f, Layout.RowsZ[idx / 4]);
                }
            }
        }

        private void UpdateMenuCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;
            cam.transform.position = new Vector3(0, 15, -12);
            cam.transform.LookAt(Vector3.zero);
        }

        private void UpdateFollowCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var player = NetworkManager.Singleton.LocalClient?.PlayerObject;
            if (player != null)
            {
                cam.transform.position = player.transform.position + new Vector3(0, 7.5f, -7.5f);
                cam.transform.LookAt(player.transform.position + Vector3.up * 1.5f);
            }
        }

        private void RefreshRoomList()
        {
            foreach (Transform child in _roomListContainer.transform) Destroy(child.gameObject);
            var rooms = LanDiscovery.Rooms;
            float y = 0;
            foreach (var ip in rooms)
            {
                var btn = CreateButton(_roomListContainer.transform, "Room", ip, GetFont(), new Vector2(0, y), () => Join(ip));
                btn.GetComponent<RectTransform>().sizeDelta = new Vector2(300, 40);
                y -= 50;
            }
        }

        private void StartSolo()
        {
            _solo = true;
            NetworkManager.Singleton.StartHost();
            StartCoroutine(SpawnGameStateCoroutine());
        }

        private void StartHost()
        {
            NetworkManager.Singleton.StartHost();
            LanDiscovery.StartHostAnnounce();
            StartCoroutine(SpawnGameStateCoroutine());
        }

        private IEnumerator SpawnGameStateCoroutine()
        {
            var prefab = Resources.Load<GameObject>("GameState");
            var go = Instantiate(prefab);
            go.GetComponent<NetworkObject>().Spawn();
            while (GameState.Instance == null) yield return null;
            if (_solo) GameState.Instance.StartGameServer();
        }

        private void Join(string ip)
        {
            var utp = NetworkManager.Singleton.GetComponent<UnityTransport>();
            utp.SetConnectionData(ip, 7777);
            NetworkManager.Singleton.StartClient();
        }

        // UI Helpers
        private Font GetFont()
        {
            string[] cjk = { "Arial", "DroidSansFallback", "NotoSansCJK", "STHeiti" };
            foreach (var f in cjk) { Font found = Font.CreateDynamicFontFromOSFont(f, 24); if (found != null) return found; }
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private RectTransform CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        private Text CreateText(Transform parent, string name, string content, Font font, int size, Vector2 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = size;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(600, size * 1.5f);
            rt.anchoredPosition = pos;
            return txt;
        }

        private Button CreateButton(Transform parent, string name, string label, Font font, Vector2 pos, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.3f, 0.3f, 0.3f);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(action);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(200, 50);
            rt.anchoredPosition = pos;
            CreateText(go.transform, "Label", label, font, 24, Vector2.zero);
            return btn;
        }

        private InputField CreateInputField(Transform parent, string name, Font font, Vector2 pos, string placeholder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            var input = go.AddComponent<InputField>();
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(300, 40);
            rt.anchoredPosition = pos;

            var textArea = new GameObject("Text Area");
            textArea.transform.SetParent(go.transform, false);
            var rtArea = textArea.AddComponent<RectTransform>();
            rtArea.anchorMin = Vector2.zero; rtArea.anchorMax = Vector2.one;
            rtArea.offsetMin = new Vector2(5, 5); rtArea.offsetMax = new Vector2(-5, -5);

            var text = CreateText(textArea.transform, "Text", "", font, 20, Vector2.zero);
            text.alignment = TextAnchor.MiddleLeft;
            text.color = Color.black;
            text.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            text.GetComponent<RectTransform>().anchorMax = Vector2.one;
            text.GetComponent<RectTransform>().offsetMin = text.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            input.textComponent = text;
            input.text = placeholder;
            return input;
        }
    }

    public class JoystickTrigger : MonoBehaviour, UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IEndDragHandler
    {
        public System.Action<Vector2> OnDragAction;
        public System.Action OnEndDragAction;
        public void OnDrag(UnityEngine.EventSystems.PointerEventData eventData)
        {
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(transform as RectTransform, eventData.position, eventData.pressEventCamera, out local);
            OnDragAction?.Invoke(local);
        }
        public void OnEndDrag(UnityEngine.EventSystems.PointerEventData eventData) => OnEndDragAction?.Invoke();
    }
}
