using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
    /// <summary>
    /// 提现系列页面（WithdrawView / WithdrawFeeView / WithdrawWaitView）共用的纯代码 UI 工具。
    /// 紫色主题沿用当前工程配色，坐标系与 SupportView 一致：顶部锚点 + 距页顶距离。
    /// </summary>
    public class WithdrawUi {
        public static readonly Color C_PURPLE = new Color(0.224f, 0.176f, 0.573f, 1f);
        public static readonly Color C_PURPLE_LIGHT = new Color(0.62f, 0.53f, 0.95f, 1f);
        public static readonly Color C_PANEL = new Color(0.972f, 0.965f, 1f, 1f);
        public static readonly Color C_WHITE = Color.white;
        public static readonly Color C_PH = new Color(0.55f, 0.50f, 0.70f, 1f);
        public static readonly Color C_GREEN = new Color(0.20f, 0.62f, 0.28f, 1f);
        public static readonly Color C_GREEN_BRIGHT = new Color(0.24f, 0.75f, 0.30f, 1f);
        public static readonly Color C_DIVIDER = new Color(0.80f, 0.76f, 0.92f, 1f);
        public static readonly Color C_CARD = new Color(0.93f, 0.90f, 0.99f, 1f);

        public GameApp app;
        public Font Font => app.Ui.Font ? app.Ui.Font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public WithdrawUi(GameApp app) { this.app = app; }

        public RectTransform Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 size, Vector2 pos) {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = size; rt.anchoredPosition = pos;
            return rt;
        }

        /// <summary>顶部锚点节点，yTop 为元素顶边距页面顶部的距离。</summary>
        public RectTransform Top(string name, Transform parent, Vector2 size, float x, float yTop) {
            return Rect(name, parent, new Vector2(.5f, 1), new Vector2(.5f, 1), size,
                new Vector2(x, -(yTop + size.y / 2)));
        }

        public Text Text(Transform parent, string name, string text, int size, Color color,
            Vector2 pos, Vector2 wh, TextAnchor align, bool bold) {
            var rt = Rect(name, parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), wh, pos);
            return ApplyText(rt.gameObject, text, size, color, align, bold);
        }

        public Text TextTop(Transform parent, string name, string text, int size, Color color,
            float x, float yTop, float w, float h, TextAnchor align, bool bold) {
            var rt = Top(name, parent, new Vector2(w, h), x, yTop);
            return ApplyText(rt.gameObject, text, size, color, align, bold);
        }

        Text ApplyText(GameObject go, string text, int size, Color color, TextAnchor align, bool bold) {
            var t = go.AddComponent<Text>();
            t.font = Font; CountryMoney.Set(t, text); t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = color; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public Image Flat(Transform parent, string name, Vector2 size, Vector2 pos, Color color, bool raycast = false) {
            var rt = Rect(name, parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), size, pos);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = null; img.color = color; img.raycastTarget = raycast;
            return img;
        }

        public Image FlatTop(Transform parent, string name, Vector2 size, float x, float yTop, Color color, bool raycast = false) {
            var rt = Top(name, parent, size, x, yTop);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = null; img.color = color; img.raycastTarget = raycast;
            return img;
        }

        public Image SpriteImage(RectTransform rt, string id, Color color, bool raycast = true) {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = app.Ui.Sprite(id); img.color = color; img.raycastTarget = raycast;
            return img;
        }

        /// <summary>original-ui.json 精灵 border 全 0，运行时重建九宫格，避免拉伸变形。</summary>
        static readonly Dictionary<string, Sprite> slicedCache = new Dictionary<string, Sprite>();
        public Sprite Sliced(string id, Vector4 border) {
            string key = id + ":" + border;
            if (slicedCache.TryGetValue(key, out var cached)) return cached;
            var src = app.Ui.Sprite(id);
            var made = Sprite.Create(src.texture, src.rect, new Vector2(.5f, .5f),
                src.pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
            made.name = src.name + "_sliced";
            slicedCache[key] = made;
            return made;
        }

        public Image SlicedImage(RectTransform rt, string id, Vector4 border, Color color) {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Sliced(id, border); img.type = Image.Type.Sliced;
            img.color = color; img.raycastTarget = true;
            return img;
        }

        /// <summary>
        /// 程序化圆角矩形纹理：两端圆弧半径 corner（像素，纹理尺寸与 RectTransform 一致时即 UI 单位），
        /// 支持纵向渐变高光、浅色内描边或纯色描边环。Image.Type.Simple 绘制到同尺寸 rect 不会变形。
        /// </summary>
        static readonly Dictionary<string, Sprite> shapeCache = new Dictionary<string, Sprite>();
        static Sprite Shape(string key, int w, int h, float corner, Color top, Color bottom,
            Color edge, float rimWidth, bool outlineOnly) {
            Sprite cached;
            if (shapeCache.TryGetValue(key, out cached)) return cached;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[w * h];
            float hw = w / 2f, hh = h / 2f;
            for (int y = 0; y < h; y++) {
                float v = (y + .5f) / h;                  // 0=底 1=顶
                for (int x = 0; x < w; x++) {
                    // 圆角矩形 SDF
                    float dx = Mathf.Abs((x + .5f) - hw) - (hw - corner);
                    float dy = Mathf.Abs((y + .5f) - hh) - (hh - corner);
                    float d = Mathf.Sqrt(Mathf.Max(dx, 0) * Mathf.Max(dx, 0) + Mathf.Max(dy, 0) * Mathf.Max(dy, 0))
                        + Mathf.Min(Mathf.Max(dx, dy), 0) - corner;
                    float a = Mathf.Clamp01(.5f - d);      // 1px 边缘抗锯齿
                    if (a <= 0) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                    Color c = Color.Lerp(bottom, top, v);
                    if (outlineOnly) {
                        a *= 1f - Mathf.Clamp01(-d - rimWidth);  // 只留贴边的环
                        c = top;
                    } else if (edge.a > 0) {
                        c = Color.Lerp(edge, c, Mathf.Clamp01((-d - 1f) / 3f));
                    }
                    c.a = a;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f),
                100f, 0, SpriteMeshType.FullRect, Vector4.zero);
            s.name = key;
            shapeCache[key] = s;
            return s;
        }

        /// <summary>Support 按钮：圆角 36 的渐变紫底 + 浅紫内描边。</summary>
        public static Sprite RoundRect(int w, int h, float corner, Color top, Color bottom, Color edge) {
            return Shape("support_" + w + "_" + h + "_" + corner, w, h, corner, top, bottom, edge, 0, false);
        }
        /// <summary>纯色圆角背景（档位 item 用）。</summary>
        public static Sprite SolidRoundRect(int w, int h, float corner, Color color) {
            return Shape("solid_" + w + "_" + h + "_" + corner + "_" + ColorUtility.ToHtmlStringRGBA(color),
                w, h, corner, color, color, new Color(0, 0, 0, 0), 0, false);
        }
        /// <summary>纯色圆角描边环（档位选中态用）。</summary>
        public static Sprite RoundRectOutline(int w, int h, float corner, float rim, Color color) {
            return Shape("outline_" + w + "_" + h + "_" + corner + "_" + rim + "_" + ColorUtility.ToHtmlStringRGBA(color),
                w, h, corner, color, color, new Color(0, 0, 0, 0), rim, true);
        }

        public Button Button(RectTransform rt, Graphic target, UnityEngine.Events.UnityAction action, string englishLabel = null, bool track = true) {
            return Button(rt, target, () => { action(); return true; }, englishLabel, track);
        }
        public Button Button(RectTransform rt, Graphic target, System.Func<bool> action, string englishLabel = null, bool track = true) {
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = target;
            TrackedUiButton.Bind(b, action, englishLabel, track);
            return b;
        }

        // ---- 提现系列页面共用：紫晶圆角返回键（docs/design/withdraw-back）----
        static Sprite backNormalSprite, backPressedSprite;
        static bool backSpritesChecked;

        static void EnsureBackSprites() {
            if (backSpritesChecked) return;
            backSpritesChecked = true;
            backNormalSprite = LoadRecoverySprite("withdraw_btn_back_default");
            backPressedSprite = LoadRecoverySprite("withdraw_btn_back_pressed");
        }
        static Sprite LoadRecoverySprite(string name) {
            var tex = Resources.Load<Texture2D>("Recovery/Textures/" + name);
            if (!tex) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f),
                100f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>108×108 紫晶圆角返回键：新素材 + 按压反馈；素材缺失时退回 fallback。</summary>
        public static Button DesignBackButton(RectTransform rt, Sprite fallback, UnityEngine.Events.UnityAction action) {
            EnsureBackSprites();
            var img = rt.GetComponent<Image>();
            if (!img) img = rt.gameObject.AddComponent<Image>();
            var sprite = backNormalSprite ? backNormalSprite : fallback;
            if (sprite) { img.sprite = sprite; img.color = Color.white; img.preserveAspect = true; }
            img.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img; TrackedUiButton.Bind(b, () => { action(); return true; }, "Back");
            if (backNormalSprite) {
                b.transition = Selectable.Transition.None; // feedback drives scale and pressed sprite
                var f = rt.gameObject.AddComponent<PressScaleFeedback>();
                f.pressedScale = .94f; f.image = img;
                f.normalSprite = backNormalSprite; f.pressedSprite = backPressedSprite;
            }
            return b;
        }

        public InputField MakeInput(RectTransform box, string placeholder, int fontSize = 30) {
            var img = SlicedImage(box, SP_INPUT, new Vector4(50, 48, 50, 48), C_WHITE);
            var field = box.gameObject.AddComponent<InputField>();
            field.targetGraphic = img;
            field.lineType = InputField.LineType.SingleLine;

            var txtRt = Rect("Text", box, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            txtRt.offsetMin = new Vector2(24, 12); txtRt.offsetMax = new Vector2(-24, -12);
            var txt = txtRt.gameObject.AddComponent<Text>();
            txt.font = Font; txt.fontSize = fontSize; txt.color = C_PURPLE;
            txt.alignment = TextAnchor.MiddleLeft; txt.supportRichText = false; txt.raycastTarget = true;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap; txt.verticalOverflow = VerticalWrapMode.Truncate;

            var phRt = Rect("Placeholder", box, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            phRt.offsetMin = new Vector2(24, 12); phRt.offsetMax = new Vector2(-24, -12);
            var ph = phRt.gameObject.AddComponent<Text>();
            ph.font = Font; ph.fontSize = fontSize; ph.fontStyle = FontStyle.Italic;
            ph.color = C_PH; ph.text = placeholder; ph.alignment = TextAnchor.MiddleLeft;
            ph.raycastTarget = false; ph.horizontalOverflow = HorizontalWrapMode.Wrap;

            field.textComponent = txt;
            field.placeholder = ph;
            return field;
        }

        // 常用精灵 id
        public const string SP_PANEL = "a5e1d9bbfbaed1143bc8a6541e85a3f0_2";   // -h-img_account_di
        public const string SP_INPUT = "2bb57403e0744954d86cf18a7e03908c_2";   // -h-img_email_di
        public const string SP_SUBMIT = "2ed0a382eb1f4f24b8eade75c321352b_2";  // -h-btn_submit_di
        public const string SP_BACK = "95ee01ae25ad0b745be4fdec9698afec_2";    // -h-btn_back=Button（粉色 X）
        public const string SP_RETURN = "6c78177df269686468647a7d1e0e903f_2";  // btn_return：原 uiwithdraw 面板返回箭头
        public const string SP_CURRENT = "f32e1025ac19f6a49a2859b6bad86435_2"; // img_current
        public const string SP_TIER = "9b81f409effce8d428c81b2433112b37_2";    // img_diban002
        public const string SP_SEL = "09906d8a04d9d7f488e030da88b8c51c_2";    // -h-img_xuanzhong
        public const string SP_CHECK = "9ab4c88d5c0e2144e9f837c091a3c189_2";  // -h-img_duihao
        public const string SP_BTN_WITHDRAW = "8a1634fb1c005fd4ea30983d0dde32ca_2"; // btn_withdraw
        public const string SP_BTN_EDIT = "ea987ab1d3de15a408f5c8ce1b1a0655_2";    // btn_editInfo
        // 原工程 4 张渠道卡图（未再使用，保留便于回溯）
        public static readonly string[] SP_LOGOS = {
            "b62e6510d11aa514ea672e442874af75_2",  // -h-img_paypal
            "df7379482f8f5c24e84e31e9fc5d5edd_2", // -h-img_cash
            "596f2be647aebcc42beaf840fdc868b4_2",  // -h-img_venmo
            "979de9a4ccdf65a4f921f097ea4f1520_2",  // -h-img_zelle
        };
        /// <summary>渠道列表对齐 ArrowTrek `WithDrawPlatfrom["US"]`（HWL_Lan.ts）。</summary>
        public static readonly string[] PLATFORMS = { "PayPal", "Cash App", "mastercard", "amazon" };
        /// <summary>Assets/Resources/WithdrawIcons 下的图标文件名，与 PLATFORMS 一一对应；
        /// 图片直接取自 ArrowTrek `assets/resources/CashPlatFake`（276×124 整卡图）。</summary>
        public static readonly string[] ICON_FILES = { "PayPal", "CashApp", "Mastercard", "Amazon" };
        public static readonly int[] TIERS = { 500, 1000, 2000, 3000, 4000, 5000, 6000, 8000 };

        static readonly Dictionary<string, Sprite> iconCache = new Dictionary<string, Sprite>();
        /// <summary>按渠道下标加载 ArrowTrek 风格图标（Resources 内 Texture2D 运行时生成 Sprite）。</summary>
        public static Sprite PlatformIcon(int idx) {
            if (idx < 0 || idx >= ICON_FILES.Length) return null;
            return LoadIconFile(ICON_FILES[idx]);
        }

        static Sprite LoadIconFile(string key) {
            Sprite made;
            if (iconCache.TryGetValue(key, out made)) return made;
            var tex = Resources.Load<Texture2D>("WithdrawIcons/" + key);
            if (!tex) return null;
            made = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            made.name = key;
            iconCache[key] = made;
            return made;
        }

        // CashWait 的 paymentCode → ArrowTrek `CashPlatFake` 本地图标（与远端 paymentIcon 的兜底一致）。
        static readonly Dictionary<string, string> PAYMENT_ICON_FILES = new Dictionary<string, string> {
            { "card", "card" }, { "debit card", "card" }, { "credit card", "card" },
            { "gpay", "gpay" }, { "google pay", "gpay" },
            { "paypal", "PayPal" }, { "upi", "UPI" },
            { "cash app", "CashApp" }, { "cashapp", "CashApp" },
            { "mastercard", "Mastercard" }, { "amazon", "Amazon" },
        };

        /// <summary>等待支付页：接口 paymentCode → 渠道图标（card/gpay/paypal/upi 等，276×124 整卡图）。</summary>
        public static Sprite PaymentMethodIcon(string paymentCode) {
            if (string.IsNullOrEmpty(paymentCode)) return null;
            string key;
            if (!PAYMENT_ICON_FILES.TryGetValue(paymentCode.Trim().ToLowerInvariant(), out key)) return null;
            return LoadIconFile(key);
        }
    }
}
