using System;
using System.Collections;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
    /// <summary>
    /// 提现主页面，布局与交互对齐 ArrowTrek 的 CashView：
    /// 余额卡 → 提现方式下拉 → 行内账户编辑 → 8 档位（2 列 × 4 行）→ 确认。
    /// 档位只做展示与选中态，提现条件由余额与选中档位判定；确认前校验平台/账户/邮箱/余额，
    /// 通过后进入平台费说明页（WithdrawFeeView）→ 等待支付页（WithdrawWaitView，接真实接口）。
    /// 纯代码构建的全屏页面（不是弹窗），紫色主题沿用当前工程配色。
    /// </summary>
    public class WithdrawView : MonoBehaviour {
        GameApp app;
        WithdrawUi ui;
        RectTransform root;
        Text balanceLabel, methodLabel, accountLabel;
        InputField accountInput;
        Image methodLogo;
        GameObject dropdown, dropdownMask, accountError, toast;
        float lastEmailTipAt = -100f;
        const int EMAIL_MAX_LEN = 100;
        const string MSG_EMPTY = "Please enter your email.";
        const string MSG_INVALID = "Please enter a valid email address.";
        const string MSG_BALANCE = "Insufficient balance to withdraw this amount.";
        // 与 ArrowTrek ValidateUtil.isEmail 同一套规则：本地段字符白名单、域名至少两段、
        // 顶级域 2~24 位纯字母、长度上限 100；不做 RFC 5322 全量校验。
        static readonly Regex EMAIL_RE = new Regex(
            @"^[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+(?:\.[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+)*@(?:[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z]{2,24}\z",
            RegexOptions.CultureInvariant);
        readonly GameObject[] tierSel = new GameObject[8];
        readonly Text[] tierLabels = new Text[8];
        int selectedTier;
        string curMethod = "";
        public static WithdrawView Show(GameApp app) {
            string from = app.Modal ? TrackedUiPage.FindPage(app.Modal.transform) : "GameScene";
            app.CloseModal();
            var go = new GameObject("WithdrawView", typeof(RectTransform));
            var view = go.AddComponent<WithdrawView>();
            view.app = app;
            view.ui = new WithdrawUi(app);
            view.Build();
            app.Modal = go;
            TrackedUiPage.Show(go, app, "CashView", from);
            return view;
        }

        void Build() {
            transform.SetParent(app.Canvas.transform, false);
            transform.SetAsLastSibling();
            root = (RectTransform)transform;
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var page = gameObject.AddComponent<Image>();
            page.sprite = null; page.color = WithdrawUi.C_PANEL; page.raycastTarget = true;

            BuildHeader();
            float y = 220f;
            const float cw = 940f;

            // ---- 余额卡 ----
            var card = ui.Top("BalanceCard", root, new Vector2(cw, 300), 0, y);
            var cardImg = ui.SlicedImage(card, WithdrawUi.SP_CURRENT, new Vector4(60, 60, 60, 60), Color.white);
            cardImg.raycastTarget = false;
            ui.Text(card, "Tag", "Current Balance", 36, WithdrawUi.C_PURPLE,
                new Vector2(60, 105), new Vector2(700, 60), TextAnchor.MiddleLeft, true);
            balanceLabel = ui.Text(card, "Value", "$0.00", 72, WithdrawUi.C_PURPLE,
                new Vector2(0, -25), new Vector2(cw - 80, 130), TextAnchor.MiddleCenter, true);
            y += 300 + 40;

            // ---- 提现方式 ----
            ui.TextTop(root, "MethodTitle", "Withdrawal Method", 34, WithdrawUi.C_PURPLE,
                0, y, cw, 50, TextAnchor.MiddleLeft, true);
            y += 50 + 12;
            var row = ui.Top("MethodRow", root, new Vector2(cw, 118), 0, y);
            ui.SlicedImage(row, WithdrawUi.SP_INPUT, new Vector4(50, 48, 50, 48), Color.white);
            // 选中渠道后展示为「icon + 渠道名字」，icon 靠左、名字紧随其后
            methodLabel = ui.Text(row, "Name", "Select a method", 36, WithdrawUi.C_PURPLE,
                new Vector2(-50, 0), new Vector2(440, 90), TextAnchor.MiddleLeft, true);
            var logoRt = ui.Rect("Logo", row, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(170, 80), new Vector2(-370, 0));
            methodLogo = logoRt.gameObject.AddComponent<Image>();
            methodLogo.preserveAspect = true; methodLogo.raycastTarget = false;
            ui.Text(row, "Chevron", "▼", 30, WithdrawUi.C_PURPLE,
                new Vector2(400, 0), new Vector2(60, 60), TextAnchor.MiddleCenter, true);
            ui.Button(row, row.GetComponent<Image>(), ToggleDropdown, track: false);
            y += 118 + 24;

            // ---- 账户（行内编辑）----
            accountLabel = ui.TextTop(root, "AccountTitle", "Email", 34, WithdrawUi.C_PURPLE,
                0, y, cw, 50, TextAnchor.MiddleLeft, true);
            y += 50 + 12;
            var accRow = ui.Top("AccountRow", root, new Vector2(cw, 110), 0, y);
            accountInput = ui.MakeInput(accRow, "Enter your email", 32);
            accountInput.characterLimit = EMAIL_MAX_LEN;
            accountInput.onValueChanged.AddListener(_ => HideEmailError());
            accountInput.onEndEdit.AddListener(_ => SaveAccount());
            // 邮箱校验失败时显示的红色圆角描边（默认隐藏），重新输入即消失
            var errRt = ui.Rect("Error", accRow, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            errRt.offsetMin = errRt.offsetMax = Vector2.zero;
            var errImg = errRt.gameObject.AddComponent<Image>();
            errImg.sprite = WithdrawUi.RoundRectOutline((int)cw, 110, 24, 6, new Color(0.92f, 0.25f, 0.30f, 1f));
            errImg.type = Image.Type.Simple; errImg.color = Color.white; errImg.raycastTarget = false;
            accountError = errRt.gameObject;
            accountError.SetActive(false);
            y += 110 + 36;

            // ---- 8 档位：2 列 × 4 行 ----
            const float tw = 440f, th = 112f, gapX = 24f, gapY = 18f;
            for (int i = 0; i < 8; i++) {
                float x = (i % 2 == 0 ? -1 : 1) * (tw + gapX) / 2f;
                float yTop = y + (i / 2) * (th + gapY);
                var tier = ui.Top("Tier_" + WithdrawUi.TIERS[i], root, new Vector2(tw, th), x, yTop);
                var bgRt = ui.Rect("Background", tier, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
                // 档位背景改用纯色圆角，不再用带阴影/渐变的精灵图
                var bgImg = bgRt.gameObject.AddComponent<Image>();
                bgImg.sprite = WithdrawUi.SolidRoundRect((int)tw, (int)th, 24, new Color(1f, 0.80f, 0.25f, 1f));
                bgImg.type = Image.Type.Simple; bgImg.color = Color.white; bgImg.raycastTarget = false;
                var selRt = ui.Rect("sel", tier, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                selRt.offsetMin = selRt.offsetMax = Vector2.zero;
                // 选中态为纯色圆角描边环
                var selImg = selRt.gameObject.AddComponent<Image>();
                selImg.sprite = WithdrawUi.RoundRectOutline((int)tw, (int)th, 24, 5, WithdrawUi.C_GREEN_BRIGHT);
                selImg.type = Image.Type.Simple; selImg.color = Color.white; selImg.raycastTarget = false;
                tierSel[i] = selRt.gameObject;
                tierLabels[i] = ui.Text(tier, "Label", CountryMoney.Tier(WithdrawUi.TIERS[i]), 40,
                    WithdrawUi.C_PURPLE, Vector2.zero, new Vector2(tw - 60, th), TextAnchor.MiddleCenter, true);
                var hit = tier.gameObject.AddComponent<Image>();
                hit.color = Color.clear; hit.raycastTarget = true;
                int idx = i;
                ui.Button(tier, hit, () => SelectTier(idx), track: false);
            }
            y += 4 * th + 3 * gapY + 40;

            // ---- 确认按钮 ----
            var confirm = ui.Top("Confirm", root, new Vector2(cw, 130), 0, y);
            var cimg = ui.SlicedImage(confirm, WithdrawUi.SP_SUBMIT, new Vector4(60, 45, 60, 45), Color.white);
            ui.Text(confirm, "Label", "Confirm", 46, Color.white, Vector2.zero,
                new Vector2(cw, 110), TextAnchor.MiddleCenter, true);
            ui.Button(confirm, cimg, OnConfirm, "Confirm");

            BuildDropdown();
            RefreshBalance();
            RefreshAmounts();
            SelectTier(Math.Max(0, Array.IndexOf(WithdrawUi.TIERS, app.Save.withdrawTier)));
            curMethod = app.Save.withdrawMethod;
            RefreshMethodRow();
            RefreshAccountRow();
        }

        void BuildHeader() {
            var header = new GameObject("Header", typeof(RectTransform));
            var hr = (RectTransform)header.transform;
            hr.SetParent(root, false);
            hr.anchorMin = new Vector2(0, 1); hr.anchorMax = new Vector2(1, 1);
            hr.pivot = new Vector2(.5f, 1); hr.sizeDelta = new Vector2(0, 180);
            hr.anchoredPosition = Vector2.zero;
            var hi = header.AddComponent<Image>();
            hi.sprite = null; hi.color = WithdrawUi.C_PURPLE; hi.raycastTarget = true;
            ui.Text(header.transform, "Title", "Withdrawal", 56, Color.white,
                Vector2.zero, new Vector2(700, 100), TextAnchor.MiddleCenter, true);

            // 返回：紫晶圆角返回键（docs/design/withdraw-back，108×108 / R36 / 白色 chevron）
            // 素材已按 3x 存入 Recovery/Textures；缺素材时退回原 btn_return，避免空白按钮。
            var back = ui.Rect("btn_back", header.transform, new Vector2(0, .5f), new Vector2(0, .5f),
                new Vector2(108, 108), new Vector2(78, 0));
            WithdrawUi.DesignBackButton(back, app.Ui.Sprite(WithdrawUi.SP_RETURN), () => app.CloseModal());

            // Support：自定义圆角背景，两端圆弧半径 36
            var sup = ui.Rect("btn_support", header.transform, new Vector2(1, .5f), new Vector2(1, .5f),
                new Vector2(220, 108), new Vector2(-133, 0));
            var si = sup.gameObject.AddComponent<Image>();
            si.sprite = WithdrawUi.RoundRect(220, 108, 36,
                new Color(0.50f, 0.38f, 0.94f, 1f),   // 顶部亮紫高光
                new Color(0.30f, 0.21f, 0.73f, 1f),   // 底部深紫
                new Color(0.82f, 0.76f, 1f, 1f));     // 浅紫内描边
            si.type = Image.Type.Simple;
            si.color = Color.white; si.raycastTarget = true;
            ui.Text(sup, "Label", "Support", 34, Color.white, Vector2.zero,
                new Vector2(200, 80), TextAnchor.MiddleCenter, true);
            ui.Button(sup, si, () => app.Support(), "Support");
        }

        /// <summary>下拉面板与全屏点击层：展开时压在方式行之上，点空白处收起。</summary>
        void BuildDropdown() {
            dropdownMask = ui.Rect("DropdownMask", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var maskRt = (RectTransform)dropdownMask.transform;
            maskRt.offsetMin = maskRt.offsetMax = Vector2.zero;
            var maskImg = dropdownMask.AddComponent<Image>();
            maskImg.color = Color.clear; maskImg.raycastTarget = true;
            ui.Button((RectTransform)dropdownMask.transform, maskImg, CloseDropdown, track: false);
            dropdownMask.SetActive(false);

            const float dw = 660f, rowH = 88f, gap = 10f, pad = 16f;
            float h = pad * 2 + 4 * rowH + 3 * gap;
            // 左边缘与 940 宽的选择框对齐：框左缘 -470，下拉宽 660 → 中心 -140
            var box = ui.Top("MethodDropdown", root, new Vector2(dw, h), -140f, 740f);
            dropdown = box.gameObject;
            // 弹窗背景：圆弧形纯色 + 圆弧形浅紫描边
            var bg = box.gameObject.AddComponent<Image>();
            bg.sprite = WithdrawUi.SolidRoundRect((int)dw, (int)h, 28, Color.white);
            bg.type = Image.Type.Simple; bg.color = Color.white; bg.raycastTarget = true;
            var boxEdge = ui.Rect("Edge", box, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            boxEdge.offsetMin = boxEdge.offsetMax = Vector2.zero;
            var bei = boxEdge.gameObject.AddComponent<Image>();
            bei.sprite = WithdrawUi.RoundRectOutline((int)dw, (int)h, 28, 3, WithdrawUi.C_PURPLE_LIGHT);
            bei.type = Image.Type.Simple; bei.color = Color.white; bei.raycastTarget = false;
            for (int i = 0; i < 4; i++) {
                var item = ui.Rect("Item_" + i, box, new Vector2(.5f, 1), new Vector2(.5f, 1),
                    new Vector2(dw - 40, rowH), new Vector2(0, -(pad + rowH / 2 + i * (rowH + gap))));
                // item 圆弧形纯色底
                var iimg = item.gameObject.AddComponent<Image>();
                iimg.sprite = WithdrawUi.SolidRoundRect((int)(dw - 40), (int)rowH, 20, WithdrawUi.C_CARD);
                iimg.type = Image.Type.Simple; iimg.color = Color.white; iimg.raycastTarget = true;
                // 选中效果：浅绿圆角底 + 绿色圆角描边（默认隐藏）
                var selBg = ui.Rect("selbg", item, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                selBg.offsetMin = selBg.offsetMax = Vector2.zero;
                var sbi = selBg.gameObject.AddComponent<Image>();
                sbi.sprite = WithdrawUi.SolidRoundRect((int)(dw - 40), (int)rowH, 20,
                    new Color(0.88f, 0.97f, 0.89f, 1f));
                sbi.type = Image.Type.Simple; sbi.color = Color.white; sbi.raycastTarget = false;
                var selEdge = ui.Rect("sel", item, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                selEdge.offsetMin = selEdge.offsetMax = Vector2.zero;
                var sei = selEdge.gameObject.AddComponent<Image>();
                sei.sprite = WithdrawUi.RoundRectOutline((int)(dw - 40), (int)rowH, 20, 4, WithdrawUi.C_GREEN_BRIGHT);
                sei.type = Image.Type.Simple; sei.color = Color.white; sei.raycastTarget = false;
                var logo = ui.Rect("Logo", item, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                    new Vector2(140, 66), new Vector2(-220, 0));
                var limg = logo.gameObject.AddComponent<Image>();
                limg.sprite = WithdrawUi.PlatformIcon(i); limg.preserveAspect = true;
                limg.raycastTarget = false;
                ui.Text(item, "Name", WithdrawUi.PLATFORMS[i], 34, WithdrawUi.C_PURPLE,
                    new Vector2(80, 0), new Vector2(320, rowH), TextAnchor.MiddleLeft, true);
                var check = ui.Rect("Check", item, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                    new Vector2(40, 40), new Vector2(270, 0));
                var cimg = check.gameObject.AddComponent<Image>();
                cimg.sprite = app.Ui.Sprite(WithdrawUi.SP_CHECK); cimg.preserveAspect = true;
                cimg.raycastTarget = false;
                int idx = i;
                ui.Button(item, iimg, () => SelectMethod(idx), track: false);
            }
            dropdown.SetActive(false);
        }

        // ---- 刷新 ----
        void RefreshBalance() {
            CountryMoney.Set(balanceLabel, CountryMoney.Coins(app.Save.gold));
        }

        public void RefreshCountry() { RefreshBalance(); RefreshAmounts(); }

        void RefreshAmounts() {
            for (int i = 0; i < 8; i++)
                CountryMoney.Set(tierLabels[i], CountryMoney.Tier(WithdrawUi.TIERS[i]));
        }

        void SelectTier(int index) {
            selectedTier = Mathf.Clamp(index, 0, 7);
            for (int i = 0; i < 8; i++) tierSel[i].SetActive(i == selectedTier);
            app.Save.withdrawTier = WithdrawUi.TIERS[selectedTier];
            app.Persist();
        }

        void RefreshMethodRow() {
            bool has = !string.IsNullOrEmpty(curMethod);
            methodLabel.text = has ? curMethod : "Select a method";
            methodLogo.enabled = has;
            if (has) {
                int k = Array.IndexOf(WithdrawUi.PLATFORMS, curMethod);
                if (k >= 0) methodLogo.sprite = WithdrawUi.PlatformIcon(k);
            }
            if (dropdown != null) {
                int cur = Array.IndexOf(WithdrawUi.PLATFORMS, curMethod);
                for (int i = 0; i < 4; i++) {
                    var item = dropdown.transform.Find("Item_" + i);
                    if (!item) continue;
                    bool on = has && i == cur;
                    var check = item.Find("Check"); if (check) check.gameObject.SetActive(on);
                    var selbg = item.Find("selbg"); if (selbg) selbg.gameObject.SetActive(on);
                    var sel = item.Find("sel"); if (sel) sel.gameObject.SetActive(on);
                }
            }
        }

        void RefreshAccountRow() {
            accountLabel.text = "Email";
            // 已保存平台 == 当前平台时用存档值，否则用跨平台的公用账号回填
            bool saved = !string.IsNullOrEmpty(curMethod) && app.Save.accountType == curMethod;
            string text = saved ? app.Save.account : app.Save.sharedAccount;
            if (accountInput.text != text) accountInput.text = text;
        }

        void ToggleDropdown() { if (dropdown.activeSelf) CloseDropdown(); else OpenDropdown(); }

        void OpenDropdown() {
            dropdown.SetActive(true); dropdownMask.SetActive(true);
            dropdownMask.transform.SetAsLastSibling();
            dropdown.transform.SetAsLastSibling();
            RefreshMethodRow();
        }

        void CloseDropdown() {
            if (dropdown) dropdown.SetActive(false);
            if (dropdownMask) dropdownMask.SetActive(false);
        }

        void CaptureInlineValue() {
            string text = NormalizeEmail(accountInput ? accountInput.text : "");
            if (accountInput && accountInput.text != text) accountInput.text = text;
            // 非法邮箱不落库，避免切换渠道后把错值回填给别的平台
            if (text != "" && IsEmail(text)) app.Save.sharedAccount = text;
        }

        void SelectMethod(int idx) {
            CaptureInlineValue();
            curMethod = WithdrawUi.PLATFORMS[idx];
            app.Save.withdrawMethod = curMethod;
            app.Persist();
            CloseDropdown();
            RefreshMethodRow();
            RefreshAccountRow();
        }

        /// <summary>失焦落库：只有合法邮箱才写入存档（含跨平台公用账号），非法值保留在输入框给用户改。</summary>
        void SaveAccount() {
            string text = NormalizeEmail(accountInput ? accountInput.text : "");
            if (accountInput && accountInput.text != text) accountInput.text = text;
            if (text == "") return;
            // 失焦时只标红框，不弹「请输入有效邮箱」的提示：WebGL/Android 的 onEndEdit 可能在
            // 输入尚未提交完全时触发，中途态弹提示会让人误以为正确邮箱被判错。提交时再给明确反馈。
            if (!IsEmail(text)) { if (accountError) accountError.SetActive(true); return; }
            HideEmailError();
            app.Save.sharedAccount = text;
            if (!string.IsNullOrEmpty(curMethod)) {
                app.Save.accountType = curMethod;
                app.Save.account = text;
                app.Save.withdrawSubmitted = true;
            }
            app.Persist();
        }

        /// <summary>
        /// 真实输入归一化：复制粘贴、输入法、WebGL 隐藏输入框常夹带零宽空格(U+200B/FEFF)、
        /// 不换行空格、全角＠/．/数字或换行符。肉眼看仍是 123@email.com，逐字符比对却会失败。
        /// 全角 ASCII 转半角、零宽字符丢弃、控制字符转空格，再 Trim。
        /// </summary>
        public static string NormalizeEmail(string value) {
            string text = value ?? "";
            var sb = new StringBuilder(text.Length);
            foreach (char raw in text) {
                char ch = raw;
                if (ch >= '\uFF01' && ch <= '\uFF5E') ch = (char)(ch - 0xFEE0); // 全角 ASCII（含＠．）→ 半角
                else if (ch == '\u3000' || ch == '\u00A0') ch = ' ';             // 全角空格 / NBSP
                if (ch == '\u200B' || ch == '\u200C' || ch == '\u200D' || ch == '\uFEFF' || ch == '\u00AD') continue;
                if (char.IsControl(ch)) ch = ' ';                                  // 换行/回车等 → 空格
                sb.Append(ch);
            }
            return sb.ToString().Trim();
        }

        /// <summary>与 ArrowTrek ValidateUtil.isEmail 等价：归一化后判空/长度/连续点/正则。</summary>
        public static bool IsEmail(string value) {
            string text = NormalizeEmail(value);
            if (text.Length == 0 || text.Length > EMAIL_MAX_LEN) return false;
            if (text.IndexOf("..", StringComparison.Ordinal) >= 0) return false;
            return EMAIL_RE.IsMatch(text);
        }

        /// <summary>诊断日志：输入框原文与归一化结果不一致时打印字符码，便于定位「看着对却过不了」。</summary>
        static void LogNormalization(string raw, string normalized) {
            if (raw == normalized) return;
            var codes = new StringBuilder();
            foreach (char ch in raw) codes.Append(((int)ch).ToString("X4")).Append(' ');
            Debug.Log("EMAIL_NORMALIZED raw_len=" + raw.Length + " codes=" + codes.ToString().Trim()
                + " normalized=" + normalized);
        }

        /// <summary>提交前校验顺序：平台 → 必填 → 邮箱格式 → 余额，任一不过都停在原页。</summary>
        bool OnConfirm() {
            if (string.IsNullOrEmpty(curMethod)) { OpenDropdown(); Debug.Log("WITHDRAW_REJECT reason=method"); return false; }
            string email = NormalizeEmail(accountInput ? accountInput.text : "");
            LogNormalization(accountInput ? accountInput.text : "", email);
            if (accountInput && accountInput.text != email) accountInput.text = email;
            if (email == "") { UiEventService.Click(app, "CashView", "Email"); RejectEmail(MSG_EMPTY, true, true); Debug.Log("WITHDRAW_REJECT reason=empty"); return false; }
            if (!IsEmail(email)) { UiEventService.Click(app, "CashView", "Email"); RejectEmail(MSG_INVALID, true, true); Debug.Log("WITHDRAW_REJECT reason=invalid"); return false; }
            HideEmailError();
            if (app.Save.gold < WithdrawUi.TIERS[selectedTier]) {
                ShowTip(MSG_BALANCE); Debug.Log("WITHDRAW_REJECT reason=balance"); return false;
            }
            SaveAccount();
            Debug.Log("WITHDRAW_ACCEPT email_validated=true");
            WithdrawFeeView.Show(app, WithdrawUi.TIERS[selectedTier], curMethod, email);
            return true;
        }

        /// <summary>提交校验失败反馈：红框 + 提示 + 聚焦；非强制路径 1 秒内只弹一次。</summary>
        void RejectEmail(string message, bool force, bool focus) {
            if (accountError) accountError.SetActive(true);
            if (!force && Time.unscaledTime - lastEmailTipAt < 1f) return;
            lastEmailTipAt = Time.unscaledTime;
            ShowTip(message);
            if (focus) FocusAccount();
        }

        /// <summary>页内轻量提示：不占用 Modal，不会像 GameApp.Notice 那样把提现页关掉。</summary>
        void ShowTip(string message) {
            if (toast) Destroy(toast);
            var box = ui.Rect("Toast", root, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(820, 130), new Vector2(0, 260));
            var img = box.gameObject.AddComponent<Image>();
            img.sprite = WithdrawUi.RoundRect(820, 130, 30,
                new Color(0.38f, 0.26f, 0.82f, 1f),
                new Color(0.27f, 0.18f, 0.64f, 1f),
                new Color(0.82f, 0.76f, 1f, 1f));
            img.type = Image.Type.Simple; img.color = Color.white; img.raycastTarget = false;
            var label = ui.Text(box, "Label", message, 34, Color.white, Vector2.zero,
                new Vector2(780, 110), TextAnchor.MiddleCenter, true);
            label.raycastTarget = false;
            box.SetAsLastSibling();
            toast = box.gameObject;
            StartCoroutine(DismissToast(toast));
        }

        IEnumerator DismissToast(GameObject go) {
            yield return new WaitForSecondsRealtime(2.4f);
            if (go) Destroy(go);
            if (toast == go) toast = null;
        }

        void HideEmailError() { if (accountError) accountError.SetActive(false); }
        void FocusAccount() { if (accountInput) accountInput.ActivateInputField(); }

        // ---- 自动化验证入口（SendMessage）----
        public void SetMethod(string name) {
            int k = Array.IndexOf(WithdrawUi.PLATFORMS, name);
            if (k >= 0) SelectMethod(k);
        }
        public void SetAccount(string value) { if (accountInput) accountInput.text = value; }
        public void SetBalance(string value) {
            float v;
            if (float.TryParse(value, out v)) { app.Save.gold = Mathf.Max(0, v); app.Persist(); RefreshBalance(); }
        }
        public void ChooseTier(int value) {
            int k = Array.IndexOf(WithdrawUi.TIERS, value);
            if (k >= 0) SelectTier(k);
        }
        public void ChooseTier(string value) { int v; if (int.TryParse(value, out v)) ChooseTier(v); }
        public void Confirm() { OnConfirm(); }
        /// <summary>自动化验证入口：把单个邮箱的判定结果打到 Unity 日志供 CDP 断言。</summary>
        public void CheckEmail(string value) {
            Debug.Log("EMAIL_CHECK value=" + (value ?? "") + " valid=" + (IsEmail(value) ? "true" : "false"));
        }
        public string DumpState() {
            return "method=" + curMethod + " tier=" + WithdrawUi.TIERS[selectedTier] +
                " account=" + (accountInput ? accountInput.text : "") + " balance=" + app.Save.gold.ToString("F2") +
                " emailValid=" + IsEmail(accountInput ? accountInput.text : "");
        }
    }
}
