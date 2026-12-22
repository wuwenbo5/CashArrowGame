using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using ArrowReplica;

namespace ArrowReplica {
    /// <summary>
    /// Support 客服反馈页。纯代码构建（不依赖 original-ui.json 面板），复用工程内
    /// 紫色主题精灵，布局参照 ArrowTrek 的 SupportView：标题栏 + Contact Support +
    /// Feedback 多行框 + Email 框 + Submit + 分隔线 + 邮箱链接。
    /// 提交接入真实接口：game-event 取 userCode → suggestion/submit 提交反馈。
    /// </summary>
    public class SupportView : MonoBehaviour {
        // ---- 紫色主题配色（与提现页一致）----
        static readonly Color C_PURPLE = new Color(0.224f, 0.176f, 0.573f, 1f);       // 深紫（正文/标题）
        static readonly Color C_PURPLE_LIGHT = new Color(0.62f, 0.53f, 0.95f, 1f);   // 浅紫（边框）
        static readonly Color C_PANEL = new Color(0.972f, 0.965f, 1f, 1f);           // 面板米白偏紫
        static readonly Color C_WHITE = new Color(1f, 1f, 1f, 1f);
        static readonly Color C_PH = new Color(0.55f, 0.50f, 0.70f, 1f);             // 占位灰紫
        static readonly Color C_GREEN = new Color(0.20f, 0.62f, 0.28f, 1f);         // 邮箱链接绿
        static readonly Color C_DIVIDER = new Color(0.80f, 0.76f, 0.92f, 1f);

        // ---- 接口配置（与 ArrowTrek 一致）----
        const string MAIL = "support@arrowsweep.win";

        // ---- 可复用精灵 id ----
        const string SP_PANEL = "a5e1d9bbfbaed1143bc8a6541e85a3f0_2";   // -h-img_account_di
        const string SP_INPUT = "2bb57403e0744954d86cf18a7e03908c_2";   // -h-img_email_di
        const string SP_SUBMIT = "2ed0a382eb1f4f24b8eade75c321352b_2";  // -h-btn_submit_di
        const string SP_BACK = "95ee01ae25ad0b745be4fdec9698afec_2";    // -h-btn_back

        GameApp app;
        InputField feedbackInput, emailInput;
        Text submitLabel;
        bool submitting;
        string sessionId;

        [Serializable] class ApiResp { public int code; public string message; public bool success; public RespData data; }
        [Serializable] class RespData { public string userCode; public long id; }

        public static SupportView Show(GameApp app) {
            app.CloseModal();
            var go = new GameObject("SupportView", typeof(RectTransform));
            var view = go.AddComponent<SupportView>();
            view.app = app;
            view.Build();
            app.Modal = go;
            TrackedUiPage.Show(go, app, "SupportView", "");
            return view;
        }

        void Build() {
            var canvas = app.Canvas.transform;
            transform.SetParent(canvas, false);
            transform.SetAsLastSibling();           // 页面置顶，覆盖主界面/提现页
            var root = (RectTransform)transform;
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;

            // 页面 = 全屏不透明背景，不是半透明遮罩弹窗
            var pageImg = gameObject.AddComponent<Image>();
            pageImg.sprite = null; pageImg.color = C_PANEL; pageImg.raycastTarget = true;

            // 顶部标题栏（横向铺满）
            var header = new GameObject("Header", typeof(RectTransform));
            var hr = (RectTransform)header.transform;
            hr.SetParent(root, false);
            hr.anchorMin = new Vector2(0, 1); hr.anchorMax = new Vector2(1, 1);
            hr.pivot = new Vector2(.5f, 1); hr.sizeDelta = new Vector2(0, 180);
            hr.anchoredPosition = Vector2.zero;
            var headerImg = header.AddComponent<Image>();
            headerImg.sprite = null; headerImg.color = C_PURPLE; headerImg.raycastTarget = true;
            MakeText(header.transform, "Title", "Support", 56, C_WHITE, new Vector2(0, 0), new Vector2(700, 100), TextAnchor.MiddleCenter, true);
            var back = Rect("btn_back", header.transform, new Vector2(0, .5f), new Vector2(0, .5f),
                new Vector2(108, 108), new Vector2(78, 0));
            // 与 Withdrawal 页一致的新设计返回键；旧 SP_BACK 仅作素材缺失时的 fallback
            // 返回上一层：重新打开提现页（页面导航，而非弹窗关闭）
            WithdrawUi.DesignBackButton(back, app.Ui.Sprite(SP_BACK), () => WithdrawView.Show(app));

            // 内容从标题栏下方开始，按「距页顶距离」流式排布
            const float cw = 940f;
            float y = 250f;                        // 第一个元素顶边距页顶

            TextTop(root, "Heading", "Contact Support", 52, C_PURPLE, 0, y, cw, 76, TextAnchor.MiddleLeft, true);
            y += 76 + 28;

            TextTop(root, "LblFeedback", "Feedback", 36, C_PURPLE, 0, y, cw, 50, TextAnchor.MiddleLeft, true);
            y += 50 + 16;

            feedbackInput = MakeInputTop(root, "Feedback", "Tell us what happened.", 0, y, cw, 340, true);
            y += 340 + 40;

            TextTop(root, "LblEmail", "Email", 36, C_PURPLE, 0, y, cw, 50, TextAnchor.MiddleLeft, true);
            y += 50 + 16;

            emailInput = MakeInputTop(root, "Email", "you@example.com", 0, y, cw, 110, false);
            y += 110 + 44;

            var submit = Top("btn_submit", root, new Vector2(cw, 130), 0, y);
            var submitImg = submit.gameObject.AddComponent<Image>();
            // 精灵原始 458×138，Simple 拉伸会把圆角压扁；用九宫格保持圆角像素不变
            submitImg.sprite = Sliced(SP_SUBMIT, new Vector4(60, 45, 60, 45));
            submitImg.type = Image.Type.Sliced; submitImg.color = C_WHITE;
            submitLabel = MakeText(submit, "Label", "Submit feedback", 44, C_WHITE, Vector2.zero, new Vector2(cw, 110), TextAnchor.MiddleCenter, true);
            var submitBtn = submit.gameObject.AddComponent<Button>();
            submitBtn.targetGraphic = submitImg;
            submitBtn.onClick.AddListener(OnSubmit);
            y += 130 + 56;

            var divider = Top("Divider", root, new Vector2(cw, 3), 0, y);
            var divImg = divider.gameObject.AddComponent<Image>();
            divImg.sprite = null; divImg.color = C_DIVIDER; divImg.raycastTarget = false;
            y += 3 + 44;

            TextTop(root, "LblDirect", "Email us directly", 34, C_PURPLE, 0, y, cw, 50, TextAnchor.MiddleLeft, true);
            y += 50 + 18;
            TextTop(root, "MailLink", MAIL, 34, C_GREEN, 0, y, cw, 50, TextAnchor.MiddleLeft, false);
        }

        /// <summary>顶部锚点节点：yTop 为元素顶边距页面顶部的距离。</summary>
        RectTransform Top(string name, Transform parent, Vector2 size, float x, float yTop) {
            return Rect(name, parent, new Vector2(.5f, 1), new Vector2(.5f, 1), size,
                new Vector2(x, -(yTop + size.y / 2)));
        }

        Text TextTop(Transform parent, string name, string text, int size, Color color,
            float x, float yTop, float w, float h, TextAnchor align, bool bold) {
            var rt = Top(name, parent, new Vector2(w, h), x, yTop);
            var go = rt.gameObject;
            var t = go.AddComponent<Text>();
            t.font = app.Ui.Font ? app.Ui.Font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text; t.fontSize = size; t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = color; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>
        /// original-ui.json 里这些精灵 border 全为 0，Image.Type.Simple 会把 728×99 / 458×138
        /// 的圆角按目标尺寸非等比拉伸。运行时从原纹理重建带 border 的九宫格精灵。
        /// </summary>
        static readonly System.Collections.Generic.Dictionary<string, Sprite> slicedCache =
            new System.Collections.Generic.Dictionary<string, Sprite>();
        Sprite Sliced(string id, Vector4 border) {
            string key = id + ":" + border;
            if (slicedCache.TryGetValue(key, out var cached)) return cached;
            var src = app.Ui.Sprite(id);
            var made = Sprite.Create(src.texture, src.rect, new Vector2(.5f, .5f),
                src.pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
            made.name = src.name + "_sliced";
            slicedCache[key] = made;
            return made;
        }

        RectTransform Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 size, Vector2 pos) {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = size; rt.anchoredPosition = pos;
            return rt;
        }

        Text MakeText(Transform parent, string name, string text, int size, Color color, Vector2 pos, Vector2 wh, TextAnchor align, bool bold) {
            var rt = Rect(name, parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), wh, pos);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = app.Ui.Font ? app.Ui.Font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text; t.fontSize = size; t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = color; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        InputField MakeInputTop(Transform parent, string name, string placeholder,
            float x, float yTop, float w, float h, bool multiline) {
            return MakeInput(Top(name, parent, new Vector2(w, h), x, yTop), placeholder, multiline);
        }

        InputField MakeInput(RectTransform box, string placeholder, bool multiline) {
            var img = box.gameObject.AddComponent<Image>();
            // 精灵原始 728×99：九宫格固定圆角，避免 340 高的反馈框把圆角拉长
            img.sprite = Sliced(SP_INPUT, new Vector4(50, 48, 50, 48));
            img.type = Image.Type.Sliced; img.color = C_WHITE; img.raycastTarget = true;
            var field = box.gameObject.AddComponent<InputField>();
            field.targetGraphic = img;
            field.lineType = multiline ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;

            var txtRt = Rect("Text", box, new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            txtRt.offsetMin = new Vector2(24, 16); txtRt.offsetMax = new Vector2(-24, -16);
            var txt = txtRt.gameObject.AddComponent<Text>();
            txt.font = app.Ui.Font ? app.Ui.Font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 30; txt.color = C_PURPLE; txt.alignment = TextAnchor.UpperLeft;
            txt.supportRichText = false; txt.raycastTarget = true;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap; txt.verticalOverflow = VerticalWrapMode.Truncate;

            var phRt = Rect("Placeholder", box, new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            phRt.offsetMin = new Vector2(24, 16); phRt.offsetMax = new Vector2(-24, -16);
            var ph = phRt.gameObject.AddComponent<Text>();
            ph.font = txt.font; ph.fontSize = 30; ph.fontStyle = FontStyle.Italic;
            ph.color = C_PH; ph.text = placeholder; ph.alignment = TextAnchor.UpperLeft;
            ph.raycastTarget = false; ph.horizontalOverflow = HorizontalWrapMode.Wrap;

            field.textComponent = txt;
            field.placeholder = ph;
            return field;
        }

        // 供自动化验证/程序化调用：设置输入并触发提交
        public void SetEmail(string v) { if (emailInput) emailInput.text = v; }
        public void SetFeedback(string v) { if (feedbackInput) feedbackInput.text = v; }
        public void Submit() { OnSubmit(); }

        void OnSubmit() {
            if (submitting) return;
            var feedback = (feedbackInput ? feedbackInput.text : "").Trim();
            // 与提现页同一套归一化：粘贴/输入法带零宽空格或全角＠时，肉眼看着是合法邮箱却会被判错
            var email = WithdrawView.NormalizeEmail(emailInput ? emailInput.text : "");
            if (emailInput && emailInput.text != email) emailInput.text = email;
            if (feedback.Length == 0 || email.Length == 0) {
                app.Notice("Please fill in both fields.");
                return;
            }
            if (!email.Contains("@") || !email.Contains(".")) {
                app.Notice("Please enter a valid email address.");
                return;
            }
            StartCoroutine(SubmitFlow(email, feedback));
        }

        void SetSubmitting(bool on) {
            submitting = on;
            if (submitLabel) submitLabel.text = on ? "Submitting..." : "Submit feedback";
            if (feedbackInput) feedbackInput.interactable = !on;
            if (emailInput) emailInput.interactable = !on;
        }

        string lastResp, lastErr;
        long lastStatus;

        IEnumerator SubmitFlow(string email, string content) {
            SetSubmitting(true);
            sessionId = LaunchSession.Id;

            // Share the launch home registration with withdrawal and startup.
            string userCode = "";
            yield return HomeExposureService.EnsureUserCode(value => userCode = value);
            if (string.IsNullOrEmpty(userCode)) {
                SetSubmitting(false);
                NetworkErrorToast.Show(gameObject, app, ApiRequestError.Generic());
                yield break;
            }

            // 2) 提交反馈
            string body = "{\"userCode\":\"" + Escape(userCode) + "\",\"email\":\"" + Escape(email) +
                "\",\"content\":\"" + Escape(content) + "\"}";
            yield return Post(ApiEnvironment.Url("user/suggestion/submit"), body);
            SetSubmitting(false);
            if (lastErr != null) {
                NetworkErrorToast.Show(gameObject, app, ApiRequestError.FromResponse("user/suggestion/submit", lastStatus, lastResp, lastErr));
                yield break;
            }
            var resp = Parse(lastResp);
            if (resp != null && resp.code == 200) {
                app.Notice("Thanks! We'll get back to you soon.");
            } else {
                NetworkErrorToast.Show(gameObject, app, ApiRequestError.FromResponse("user/suggestion/submit", lastStatus, lastResp, lastErr));
            }
        }

        static ApiResp Parse(string text) {
            if (string.IsNullOrEmpty(text)) return null;
            try { return JsonUtility.FromJson<ApiResp>(text); }
            catch { return null; }
        }

        static string Escape(string s) {
            if (s == null) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r");
        }

        // ---- HTTP 与会话工具 ----
        IEnumerator Post(string url, string body) {
            lastResp = null; lastErr = null; lastStatus = 0;
            if (!ApiEnvironment.IsHttpUrl(url)) { lastErr = "API base URL is not configured."; yield break; }
            var req = new UnityWebRequest(url, "POST");
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            ApiCredentials.Apply(req);
            req.SetRequestHeader("X-Session-Id", sessionId);
            req.timeout = 15;
            using(var httpLog=NetworkDebugLog.Begin(req)){
                yield return httpLog.Send();
                httpLog.Complete();
            }
#if UNITY_2020_1_OR_NEWER
            bool failed = req.result != UnityWebRequest.Result.Success;
#else
            bool failed = req.isNetworkError || req.isHttpError;
#endif
            lastStatus = req.responseCode;
            lastResp = req.downloadHandler.text;
            if (failed) lastErr = req.error;
            req.Dispose();
        }

    }
}
