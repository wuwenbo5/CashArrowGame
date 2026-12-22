using System;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
    /// <summary>
    /// 等待支付页，对齐 ArrowTrek 的 CashWait：15 分钟倒计时、3-1 商品接口取金额与支付方式、
    /// 选中支付方式后走 3-2 下单接口取收银台地址并打开。
    /// Android：AndroidPayWeb → 原生 PayWebViewActivity（ArrowTrek 移植）返回 success/cancel/fail，
    /// success 时扣金币并弹 WithdrawSuccessView；取消/失败留在本页。
    /// WebGL/编辑器：走 ArrowTrek 同款兜底 Application.OpenURL，无结果回调。
    /// </summary>
    public class WithdrawWaitView : MonoBehaviour {
        const float COUNTDOWN = 15f * 60f;
        GameApp app;
        WithdrawUi ui;
        int cash;
        string plat, email;
        RectTransform methodBox;
        Text amountLabel, timerLabel, statusLabel, payLabel;
        Button payButton;
        WithdrawApi.PaymentMethodData[] methods = new WithdrawApi.PaymentMethodData[0];
        int selected = -1;
        string currency = "USD";
        float amount, timeLeft = COUNTDOWN;
        bool loading, submitting;
        string orderNo = "";
        string lastPayType = "";
        bool checkoutPageOpened;
        PaymentRetentionView retention;
        bool retentionPending, failureHandled;
        public bool RetentionVisible => retention && retention.gameObject.activeInHierarchy;

        void LateUpdate() { ShowPendingRetention(); }
        void ShowPendingRetention() {
            if (retention && (app.UpdatePromptVisible || (app.UserConfig && !app.UserConfig.RetentionEnabled))) CloseRetention();
            if (!retentionPending || RetentionVisible) return;
            if (!app || app.Modal != gameObject || !gameObject.activeInHierarchy) { retentionPending = false; return; }
            if (app.UserConfig && !app.UserConfig.RetentionEnabled) { retentionPending = false; Debug.Log("[PaymentRetention] skipped: whetherRetain=false"); return; }
            if (app.AppPaused || !Application.isFocused || app.UpdatePromptVisible || checkoutOpen || submitting) return;
            retentionPending = false;
            retention = PaymentRetentionView.Show(transform, app, cash,
                () => this && app.Modal == gameObject && !checkoutOpen && !submitting && (!app.UserConfig || app.UserConfig.RetentionEnabled),
                () => { retention = null; statusLabel.text = "Choose a payment method, then tap Pay Now when ready."; RefreshPayButton(); UiEventService.Page(app, "CashWait", "PaymentRetentionPopup", 1); },
                () => { retention = null; RefreshPayButton(); });
            RefreshPayButton();
        }
        public bool CloseRetention() {
            retentionPending = false;
            return retention && retention.Close();
        }


        public static WithdrawWaitView Show(GameApp app, int cash, string plat, string email) {
            app.CloseModal();
            var go = new GameObject("WithdrawWaitView", typeof(RectTransform));
            var view = go.AddComponent<WithdrawWaitView>();
            view.app = app; view.ui = new WithdrawUi(app);
            view.cash = cash; view.plat = plat; view.email = email;
            view.Build();
            app.Modal = go;
            TrackedUiPage.Show(go, app, "CashWait", "CashView", 1);
            return view;
        }

        void Build() {
            transform.SetParent(app.Canvas.transform, false);
            transform.SetAsLastSibling();
            var root = (RectTransform)transform;
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var page = gameObject.AddComponent<Image>();
            page.sprite = null; page.color = WithdrawUi.C_PANEL; page.raycastTarget = true;

            var header = ui.Rect("Header", root, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 180), Vector2.zero);
            ((RectTransform)header).pivot = new Vector2(.5f, 1);
            var hi = header.gameObject.AddComponent<Image>();
            hi.color = WithdrawUi.C_PURPLE; hi.raycastTarget = true;
            ui.Text(header, "Title", "Waiting for Payment", 50, Color.white, Vector2.zero,
                new Vector2(800, 100), TextAnchor.MiddleCenter, true);
            var back = ui.Rect("btn_back", header, new Vector2(0, .5f), new Vector2(0, .5f),
                new Vector2(108, 108), new Vector2(78, 0));
            WithdrawUi.DesignBackButton(back, app.Ui.Sprite(WithdrawUi.SP_BACK), () => WithdrawView.Show(app));

            const float cw = 940f;

            // ===== 上部分：金额卡 + 倒计时（参考 ArrowTrek CashWait 的 card / timer）=====
            // 全用纯色圆角形状绘制（SolidRoundRect / RoundRectOutline），不使用贴图精灵。
            var top = ui.Top("Top", root, new Vector2(cw, 400), 0, 220);
            PaintPanel(top, (int)cw, 400, 36, WithdrawUi.C_CARD, WithdrawUi.C_PURPLE_LIGHT, 4);
            amountLabel = ui.Text(top, "Amount", "$0.00", 96, WithdrawUi.C_PURPLE,
                new Vector2(0, 43), new Vector2(cw - 80, 150), TextAnchor.MiddleCenter, true);
            var timer = ui.Top("Timer", top, new Vector2(440, 76), 0, 286);
            PaintPanel(timer, 440, 76, 38, WithdrawUi.C_WHITE, WithdrawUi.C_PURPLE_LIGHT, 3);
            timerLabel = ui.Text(timer, "Timer", "Time Remaining: 15:00", 30, WithdrawUi.C_PURPLE,
                Vector2.zero, new Vector2(420, 60), TextAnchor.MiddleCenter, true);

            // ===== 下部分：只放支付方式列表的白色圆角面板 =====
            var bottom = ui.Top("Bottom", root, new Vector2(cw, 750), 0, 710);
            PaintPanel(bottom, (int)cw, 750, 36, WithdrawUi.C_WHITE, WithdrawUi.C_PURPLE_LIGHT, 4);
            ui.TextTop(bottom, "MethodTitle", "Select Payment Method", 34, WithdrawUi.C_PURPLE,
                0, 30, 860, 50, TextAnchor.MiddleLeft, true);
            methodBox = ui.Top("Methods", bottom, new Vector2(cw, 620), 0, 90);

            // ===== 页面最底部（底边锚定）：提示文案 + Pay Now =====
            var footer = ui.Rect("Footer", root, new Vector2(.5f, 0f), new Vector2(.5f, 0f),
                new Vector2(cw, 320), new Vector2(0, 170));
            statusLabel = ui.TextTop(footer, "Status", "Loading payment methods...", 30, WithdrawUi.C_PH,
                0, 0, 860, 60, TextAnchor.MiddleCenter, false);

            var pay = ui.Top("Pay", footer, new Vector2(860, 130), 0, 70);
            // 与提现页 Confirm / 费率页 OK 同一张原工程绿色按钮背景（-h-btn_submit_di），
            // 运行时九宫格重建避免横向拉伸导致两端圆弧变形
            var pimg = ui.SlicedImage(pay, WithdrawUi.SP_SUBMIT, new Vector4(60, 45, 60, 45), Color.white);
            payLabel = ui.Text(pay, "Label", "Pay Now", 46, Color.white, Vector2.zero,
                new Vector2(860, 110), TextAnchor.MiddleCenter, true);
            payButton = ui.Button(pay, pimg, OnPay, "Pay Now");

            WithdrawApi.Get(app).RequestGoods(OnGoods, OnGoodsFail);
            loading = true;
            RefreshPayButton();
        }

        void PaintPanel(RectTransform rt, int w, int h, float radius, Color fill, Color edge, float rim) {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = WithdrawUi.SolidRoundRect(w, h, radius, fill);
            img.color = Color.white; img.raycastTarget = false;
            if (rim <= 0f) return;
            var er = ui.Rect("Edge", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var eimg = er.gameObject.AddComponent<Image>();
            eimg.sprite = WithdrawUi.RoundRectOutline(w, h, radius, rim, edge);
            eimg.color = Color.white; eimg.raycastTarget = false;
        }

        void Update() {
            if (timeLeft > 0) {
                timeLeft = Mathf.Max(0, timeLeft - Time.unscaledDeltaTime);
                int s = Mathf.CeilToInt(timeLeft);
                if (timerLabel) timerLabel.text = "Time Remaining: " + (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
            }
        }

        void OnGoods(WithdrawApi.PayInfo info) {
            if (!this) return;
            loading = false;
            amount = info.amount;
            currency = string.IsNullOrEmpty(info.currency) ? "USD" : info.currency;
            methods = info.methods ?? new WithdrawApi.PaymentMethodData[0];
            CountryMoney.Set(amountLabel, amount > 0 ? CountryMoney.Real(amount, currency) : "--");
            BuildMethods();
            Debug.Log("[WithdrawWait] goods ok amount=" + amount.ToString("F2") + " " + currency + " methods=" + methods.Length);
            statusLabel.text = methods.Length > 0
                ? "Choose a payment method to continue."
                : "No payment methods available right now.";
            RefreshPayButton();
        }

        void OnGoodsFail(ApiRequestError error) {
            if (!this || app.Modal != gameObject) return;
            loading = false;
            // Goods never exposes server text, including a coincidental business code 4011.
            var safe = ApiRequestError.Generic("game-order/goods");
            statusLabel.text = safe.UserMessage;
            NetworkErrorToast.Show(gameObject, app, safe);
            Debug.Log("[WithdrawWait] goods request failed");
            RefreshPayButton();
        }

        void BuildMethods() {
            for (int i = methodBox.childCount - 1; i >= 0; i--) Destroy(methodBox.GetChild(i).gameObject);
            int count = Mathf.Min(methods.Length, 5);
            for (int i = 0; i < count; i++) {
                var m = methods[i];
                var row = ui.Rect("Method_" + i, methodBox, new Vector2(.5f, 1), new Vector2(.5f, 1),
                    new Vector2(900, 100), new Vector2(0, -(50 + i * 116)));
                var img = row.gameObject.AddComponent<Image>();
                img.sprite = WithdrawUi.SolidRoundRect(900, 100, 24, WithdrawUi.C_CARD); img.color = Color.white; img.raycastTarget = true;
                var name = string.IsNullOrEmpty(m.paymentName) ? m.paymentCode : m.paymentName;
                var icon = WithdrawUi.PaymentMethodIcon(m.paymentCode);
                if (icon) {
                    var irt = ui.Rect("Icon", row, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                        new Vector2(130, 62), new Vector2(-365, 0));
                    var iimg = irt.gameObject.AddComponent<Image>();
                    iimg.sprite = icon; iimg.color = Color.white; iimg.preserveAspect = true; iimg.raycastTarget = false;
                    ui.Text(row, "Name", name, 34, WithdrawUi.C_PURPLE,
                        new Vector2(0, 0), new Vector2(560, 90), TextAnchor.MiddleLeft, true);
                } else {
                    ui.Text(row, "Name", name, 34, WithdrawUi.C_PURPLE,
                        new Vector2(-40, 0), new Vector2(680, 90), TextAnchor.MiddleLeft, true);
                }
                // 选中态：纯色绿色描边环（无对号图片）
                var sel = ui.Rect("sel", row, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var simg = sel.gameObject.AddComponent<Image>();
                simg.sprite = WithdrawUi.RoundRectOutline(900, 100, 24, 5, WithdrawUi.C_GREEN_BRIGHT);
                simg.color = Color.white; simg.raycastTarget = false;
                sel.gameObject.SetActive(false);
                int idx = i;
                ui.Button(row, img, () => { if (selected == idx) return false; SelectMethod(idx); return true; }, string.IsNullOrEmpty(m.paymentCode) ? name : m.paymentCode);
            }
            if (count > 0) SelectMethod(0);
        }

        void SelectMethod(int idx) {
            selected = idx;
            for (int i = 0; i < methodBox.childCount; i++) {
                var rowImg = methodBox.GetChild(i).GetComponent<Image>();
                if (rowImg) rowImg.sprite = WithdrawUi.SolidRoundRect(900, 100, 24,
                    i == idx ? new Color(.90f, .96f, .88f, 1f) : WithdrawUi.C_CARD);
                var s = methodBox.GetChild(i).Find("sel");
                if (s) s.gameObject.SetActive(i == idx);
            }
            RefreshPayButton();
        }

        void RefreshPayButton() {
            if (payButton) payButton.interactable = !loading && !submitting && !checkoutOpen && !RetentionVisible && selected >= 0;
            if (payLabel) payLabel.text = submitting ? "Submitting..." : "Pay Now";
        }

        bool OnPay() {
            if (loading || submitting || checkoutOpen || RetentionVisible || selected < 0 || selected >= methods.Length) return false;
            retentionPending = false; failureHandled = false;
            var m = methods[selected];
            lastPayType = m.paymentCode;
            submitting = true;
            RefreshPayButton();
            statusLabel.text = "Submitting your order...";
            WithdrawApi.Get(app).SubmitOrder(m.paymentCode, email, currency, OnOrder, OnOrderFail);
            return true;
        }

        bool checkoutOpen, checkoutLeftApp;
        void OnOrder(WithdrawApi.OrderResult res) {
            submitting = false;
            orderNo = res.orderNo;
            checkoutPageOpened = false;
            RefreshPayButton();
            Debug.Log("[WithdrawWait] order created, orderNo=" + orderNo + ", opening checkout " + res.checkoutUrl);
            bool nativeCheckout = false;
            if (ApiEnvironment.IsHttpUrl(res.checkoutUrl)) {
                checkoutOpen = true; checkoutLeftApp = false;
                UiEventService.Page(app, "PayWebViewActivity", "CashWait");
                nativeCheckout = AndroidPayWeb.Open(res.checkoutUrl, "Waiting for Payment", lastPayType);
            }
            if (nativeCheckout) {
                statusLabel.text = "Complete the payment in the checkout page.";
            } else {
                // WebGL / 编辑器 / 原生拉不起来：和 ArrowTrek 的 iOS、编辑器路径一致，退回系统浏览器。
                statusLabel.text = "Order " + res.orderNo + " created. Complete the payment in the opened page.";
                Application.OpenURL(res.checkoutUrl);
            }
            RefreshPayButton();
        }

        /// <summary>Native PayWebViewActivity: the checkout page has actually been shown.</summary>
        public void HandlePayPageOpened() {
            if (!this || app.Modal != gameObject) return;
            checkoutPageOpened = true;
            Debug.Log("[WithdrawWait] pay page opened");
        }

        /// <summary>
        /// Native PayWebViewActivity result (ArrowTrek://.../pay/success|cancel|fail).
        /// success → deduct the withdrawn coins + success dialog; cancel/fail → stay on this page.
        /// </summary>
        public void HandlePayResult(string raw) {
            if (!this || app.Modal != gameObject) {
                Debug.Log("[WithdrawWait] pay result ignored (page no longer active): " + raw);
                return;
            }
            string value = (raw ?? "").Trim().ToLowerInvariant();
            bool success = value == "success";
            bool failed = value == "fail" || value == "failed" || value == "error";
            bool cancelled = value == "cancel" || value == "cancelled" || value == "canceled";
            bool returnedFromCheckout = checkoutPageOpened || !string.IsNullOrEmpty(orderNo);
            checkoutOpen = false; checkoutLeftApp = false; submitting = false;
            checkoutPageOpened = false;
            if (success) {
                CloseRetention();
                float before = app.Save.gold;
                float deduct = Mathf.Max(0f, Mathf.Min(cash, before));
                app.Save.gold = before - deduct;
                app.Persist();
                Debug.Log("[WithdrawWait] pay success orderNo=" + orderNo + " deduct=" + deduct.ToString("F2") + " gold=" + app.Save.gold.ToString("F2"));
                WithdrawSuccessView.Show(app);
                return;
            }
            statusLabel.text = failed ? "Payment failed. Please try again." : "Payment cancelled. You can try again.";
            Debug.Log("[WithdrawWait] payment not successful result=" + value + " orderNo=" + orderNo);
            if ((failed || (cancelled && returnedFromCheckout)) && !failureHandled) { retentionPending = true; failureHandled = true; Debug.Log("[PaymentRetention] queued: result=" + value); }
            RefreshPayButton();
        }

        void CheckoutForeground(bool foreground) {
            if (!checkoutOpen) return;
            if (!foreground) { checkoutLeftApp = true; return; }
            if (!checkoutLeftApp) return;
            checkoutOpen = false; checkoutLeftApp = false;
            RefreshPayButton();
            UiEventService.Page(app, "CashWait", "PayWebViewActivity", 1);
        }
        void OnApplicationPause(bool paused) { CheckoutForeground(!paused); }
        void OnApplicationFocus(bool focused) { CheckoutForeground(focused); }

        void OnOrderFail(ApiRequestError error) {
            if (!this || app.Modal != gameObject) return;
            submitting = false;
            var safe = error ?? ApiRequestError.Generic("game-order/submit");
            statusLabel.supportRichText = false;
            statusLabel.text = safe.UserMessage;
            NetworkErrorToast.Show(gameObject, app, safe);
            Debug.Log("[WithdrawWait] submit request failed http=" + safe.HttpStatus + " code=" + safe.BusinessCode);
            RefreshPayButton();
        }

        // 自动化验证入口（Pay 会真实下单，回归验证不要调用）
        public void Pay() { OnPay(); }
        public string DumpState() {
            return "cash=" + cash + " plat=" + plat + " email=" + email + " amount=" + amount.ToString("F2") +
                " currency=" + currency + " methods=" + methods.Length + " selected=" + selected +
                " loading=" + loading + " orderNo=" + orderNo + " checkoutOpen=" + checkoutOpen +
                " lastPayType=" + lastPayType + " checkoutPageOpened=" + checkoutPageOpened;
        }
    }
}
