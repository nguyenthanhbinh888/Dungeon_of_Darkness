using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DungeonOfDarkness
{
    [RequireComponent(typeof(Canvas))]
    public sealed class UIManager : MonoBehaviour
    {
        [SerializeField] private string area;
        [SerializeField] private Sprite crest, goldIcon, keyIcon;
        [SerializeField] private Rect bossArena;
        private static readonly Color Ink = new(.045f, .053f, .078f, .96f);
        private static readonly Color Trim = new(.70f, .54f, .34f);
        private static readonly Color Ivory = new(.96f, .89f, .75f);
        private static readonly Color Muted = new(.76f, .76f, .79f);
        private Font font;
        private RectTransform root, hud, overlay, panel, bossPanel;
        private Text hp, xp, gold, key, bossText, prompt, notification;
        private Image hpFill, xpFill, bossFill;
        private float messageExpires;
        private GameManager game;
        private GameManager.State shown;
        private bool hasShown, help;
        private Health playerHealth, bossHealth;

        private void Start()
        {
            game = GameManager.Instance;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            root = (RectTransform)transform;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();
            var input = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            input.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            input.transform.SetSiblingIndex(root.GetSiblingIndex() + 1);

            if (area.Length > 0) BuildHud();
            overlay = Box(root, "Overlay", Vector2.zero, Vector2.zero, new Color(.024f, .03f, .058f, .80f));
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            game.Changed += Refresh;
            game.Notified += ShowMessage;
            playerHealth = game.Player ? game.Player.Health : null;
            bossHealth = game.Boss ? game.Boss.Health : null;
            if (playerHealth) playerHealth.Changed += Refresh;
            if (bossHealth) bossHealth.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (game)
            {
                game.Changed -= Refresh;
                game.Notified -= ShowMessage;
            }
            if (playerHealth) playerHealth.Changed -= Refresh;
            if (bossHealth) bossHealth.Changed -= Refresh;
        }

        private void Update()
        {
            if (!hud || !game.Playing) return;
            prompt.text = game.Player.Nearby ? game.Player.Nearby.Prompt : string.Empty;
            prompt.transform.parent.gameObject.SetActive(prompt.text.Length > 0);
            if (Time.unscaledTime >= messageExpires) notification.text = string.Empty;
            if (game.Boss)
                bossPanel.gameObject.SetActive(game.Boss.Health.Alive && bossArena.Contains(game.Player.transform.position));
        }

        private void BuildHud()
        {
            hud = Place(root, "HUD", Vector2.zero, Vector2.zero);
            hud.anchorMin = Vector2.zero;
            hud.anchorMax = Vector2.one;
            hud.offsetMin = hud.offsetMax = Vector2.zero;
            var topLeft = Card(hud, "Player stats", new Vector2(24, -24), new Vector2(278, 92));
            Anchor(topLeft, new Vector2(0, 1));
            hp = Label(topLeft, new Vector2(14, -17), new Vector2(250, 22), "", 16, Ivory);
            hpFill = Bar(topLeft, new Vector2(14, -41), 250, new Color(.76f, .24f, .28f));
            xp = Label(topLeft, new Vector2(14, -55), new Vector2(250, 19), "", 12, Muted);
            xpFill = Bar(topLeft, new Vector2(14, -76), 250, new Color(.46f, .68f, .86f));

            var zone = Card(hud, "Area", new Vector2(0, -22), new Vector2(334, 41));
            Anchor(zone, new Vector2(.5f, 1));
            Label(zone, new Vector2(8, -5), new Vector2(318, 31), area, 17, Ivory, TextAnchor.MiddleCenter);

            var topRight = Card(hud, "Loot", new Vector2(-24, -24), new Vector2(197, 44));
            Anchor(topRight, Vector2.one);
            Icon(topRight, new Vector2(9, -8), goldIcon, 27);
            Icon(topRight, new Vector2(109, -8), keyIcon, 27);
            gold = Label(topRight, new Vector2(40, -8), new Vector2(65, 29), "", 16, Ivory);
            key = Label(topRight, new Vector2(141, -8), new Vector2(45, 29), "", 16, Ivory);

            bossPanel = Card(hud, "Boss", new Vector2(0, -74), new Vector2(350, 45));
            Anchor(bossPanel, new Vector2(.5f, 1));
            bossText = Label(bossPanel, new Vector2(8, -4), new Vector2(334, 22), "ORC GENERAL", 15, Ivory, TextAnchor.MiddleCenter);
            bossFill = Bar(bossPanel, new Vector2(15, -29), 320, new Color(.83f, .30f, .24f));
            bossPanel.gameObject.SetActive(false);

            var promptBox = Card(hud, "Interaction", new Vector2(0, 80), new Vector2(252, 38));
            Anchor(promptBox, new Vector2(.5f, 0));
            prompt = Label(promptBox, new Vector2(4, -4), new Vector2(244, 30), "", 16, Ivory, TextAnchor.MiddleCenter);
            promptBox.gameObject.SetActive(false);
            var noticeBox = Place(hud, "Notice", new Vector2(0, 115), new Vector2(720, 30));
            Anchor(noticeBox, new Vector2(.5f, 0));
            notification = Label(noticeBox, Vector2.zero, new Vector2(720, 30), "", 17, Ivory, TextAnchor.MiddleCenter);

            var controls = Place(hud, "Controls", new Vector2(0, 19), new Vector2(840, 27));
            Anchor(controls, new Vector2(.5f, 0));
            Label(controls, Vector2.zero, new Vector2(840, 27),
                "WASD / MŨI TÊN  Di chuyển     •     CHUỘT TRÁI  Đánh     •     SPACE  Lướt     •     ESC  Tạm dừng",
                13, Muted, TextAnchor.MiddleCenter);
        }

        private void Refresh()
        {
            if (hud && game.Player)
            {
                var health = game.Player.Health;
                hp.text = $"HP  {health.Current} / {health.Max}";
                SetFill(hpFill, (float)health.Current / health.Max);
                xp.text = game.Level == 3 ? "CẤP 3  /  MAX" : $"CẤP {game.Level}  /  XP {game.Xp} / {game.RequiredXp}";
                SetFill(xpFill, game.Level == 3 ? 1f : (float)game.Xp / game.RequiredXp);
                gold.text = game.Gold.ToString();
                key.text = game.Keys.ToString();
                if (game.Boss)
                {
                    var enemy = game.Boss.Health;
                    SetFill(bossFill, (float)enemy.Current / enemy.Max);
                    bossText.text = $"ORC GENERAL   {enemy.Current} / {enemy.Max}";
                }
            }
            if (hasShown && shown == game.Current) return;
            hasShown = true;
            shown = game.Current;
            DrawOverlay();
        }

        private void ShowMessage(string message)
        {
            if (!notification) return;
            notification.text = message;
            messageExpires = Time.unscaledTime + 2.6f;
        }

        private void DrawOverlay()
        {
            if (panel) Destroy(panel.gameObject);
            overlay.gameObject.SetActive(shown != GameManager.State.Playing);
            if (shown == GameManager.State.Playing) return;

            bool menu = shown == GameManager.State.MainMenu;
            var size = menu ? new Vector2(648, 463) : new Vector2(520, 354);
            panel = Card(overlay, "Panel " + shown, Vector2.zero, size);
            Anchor(panel, new Vector2(.5f, .5f));
            string title = shown switch
            {
                GameManager.State.MainMenu => help ? "Hướng dẫn" : "Dungeon of Darkness",
                GameManager.State.Paused => "Tạm dừng",
                GameManager.State.GameOver => "Chiến binh đã gục",
                GameManager.State.Victory => "Chiến thắng",
                _ => "Đang tải"
            };
            if (menu && !help) Icon(panel, new Vector2(size.x / 2 - 28, -26), crest, 56);
            float titleTop = menu && !help ? -85 : -28;
            Label(panel, new Vector2(12, titleTop), new Vector2(size.x - 24, 65), title,
                menu ? 47 : 38, Ivory, TextAnchor.MiddleCenter);

            switch (shown)
            {
                case GameManager.State.MainMenu when help:
                    Label(panel, new Vector2(24, -102), new Vector2(size.x - 48, 228),
                        "WASD hoặc phím mũi tên  ·  Di chuyển\nChuột trái  ·  Đánh theo hướng đang nhìn\nSpace  ·  Lướt né\nE  ·  Mở rương hoặc cửa\nEsc  ·  Tạm dừng\n\nTìm chìa khóa, hạ Orc General và nhặt viên đá.",
                        20, Muted, TextAnchor.MiddleCenter);
                    MakeButton("Quay lại", -377, () => { help = false; DrawOverlay(); });
                    break;
                case GameManager.State.MainMenu:
                    Label(panel, new Vector2(14, -153), new Vector2(size.x - 28, 29),
                        "Vào hầm ngục và thu hồi viên đá sức mạnh.", 18, Muted, TextAnchor.MiddleCenter);
                    MakeButton("Chơi mới", -215, game.NewGame, true);
                    MakeButton("Hướng dẫn", -275, () => { help = true; DrawOverlay(); });
                    MakeButton("Thoát", -335, Application.Quit);
                    break;
                case GameManager.State.Paused:
                    MakeButton("Tiếp tục", -113, game.Resume, true);
                    MakeButton("Chơi lại", -170, game.NewGame);
                    MakeButton("Về menu", -227, game.BackToMenu);
                    Label(panel, new Vector2(50, -302), new Vector2(120, 23), "Âm lượng", 15, Muted);
                    VolumeSlider(new Vector2(161, -305));
                    break;
                case GameManager.State.GameOver:
                case GameManager.State.Victory:
                    Label(panel, new Vector2(10, -106), new Vector2(size.x - 20, 38),
                        $"Cấp {game.Level}    •    {game.Gold} vàng", 20, Muted, TextAnchor.MiddleCenter);
                    MakeButton("Chơi lại", -173, game.NewGame, true);
                    MakeButton("Về menu", -230, game.BackToMenu);
                    break;
            }
        }

        private void MakeButton(string text, float y, UnityAction action, bool primary = false)
        {
            var rect = Box(panel, text, new Vector2((panel.sizeDelta.x - 252f) / 2, y), new Vector2(252, 45),
                primary ? new Color(.58f, .36f, .20f) : new Color(.15f, .17f, .22f));
            var picture = rect.GetComponent<Image>();
            picture.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = picture;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, .88f, .69f);
            colors.pressedColor = new Color(.76f, .70f, .61f);
            button.colors = colors;
            button.onClick.AddListener(action);
            Label(rect, Vector2.zero, rect.sizeDelta, text, 20, Ivory, TextAnchor.MiddleCenter);
        }

        private void VolumeSlider(Vector2 position)
        {
            var rect = Place(panel, "Volume", position, new Vector2(290, 24));
            Box(rect, "Track", new Vector2(0, -7), new Vector2(290, 10), new Color(.26f, .26f, .32f));
            var track = Place(rect, "Handle area", new Vector2(7, 0), new Vector2(276, 24));
            var handle = Box(track, "Handle", Vector2.zero, new Vector2(14, 24), Trim);
            handle.GetComponent<Image>().raycastTarget = true;
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.value = AudioManager.Volume;
            slider.onValueChanged.AddListener(AudioManager.SetVolume);
        }

        private void Icon(RectTransform parent, Vector2 position, Sprite sprite, float size)
        {
            var icon = Box(parent, "Icon", position, Vector2.one * size, Color.white).GetComponent<Image>();
            icon.sprite = sprite;
            icon.preserveAspect = true;
        }

        private static Image Bar(RectTransform parent, Vector2 position, float width, Color color)
        {
            var box = Box(parent, "Bar track", position, new Vector2(width, 8), new Color(.20f, .21f, .27f));
            return Box(box, "Fill", Vector2.zero, box.sizeDelta, color).GetComponent<Image>();
        }

        private static void SetFill(Image image, float value) =>
            image.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, image.transform.parent.GetComponent<RectTransform>().rect.width * value);

        private Text Label(RectTransform parent, Vector2 position, Vector2 size, string value, int points, Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var label = Place(parent, "Label", position, size).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = points;
            label.alignment = alignment;
            label.color = color;
            label.text = value;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Card(RectTransform parent, string name, Vector2 at, Vector2 size)
        {
            var rect = Box(parent, name, at, size, Ink);
            Box(rect, "Top trim", Vector2.zero, new Vector2(size.x, 2), Trim);
            Box(rect, "Bottom trim", new Vector2(0, -size.y + 2), new Vector2(size.x, 2), Trim * .68f);
            return rect;
        }

        private static RectTransform Box(RectTransform parent, string name, Vector2 at, Vector2 size, Color color)
        {
            var rect = Place(parent, name, at, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static RectTransform Place(RectTransform parent, string name, Vector2 at, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = size;
            rect.anchoredPosition = at;
            return rect;
        }

        private static void Anchor(RectTransform rect, Vector2 anchor)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        }
    }
}
