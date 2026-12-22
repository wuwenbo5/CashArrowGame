using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
    /// <summary>
    /// 平台费说明页，对齐 ArrowTrek 的 CashFee：申请 → 平台费 → 到账三步，
    /// 展示本次提现金额与说明，点 OK 进入等待支付页（WithdrawWaitView）。
    /// </summary>
    public class WithdrawFeeView : MonoBehaviour {
        GameApp app;
        WithdrawUi ui;
        int cash;
        string plat, email;

        public static WithdrawFeeView Show(GameApp app, int cash, string plat, string email) {
            app.CloseModal();
            var go = new GameObject("WithdrawFeeView", typeof(RectTransform));
            var view = go.AddComponent<WithdrawFeeView>();
            view.app = app; view.ui = new WithdrawUi(app);
            view.cash = cash; view.plat = plat; view.email = email;
            view.Build();
            app.Modal = go;
            TrackedUiPage.Show(go, app, "CashFee", "CashView");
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
            ui.Text(header, "Title", "Platform Fee", 54, Color.white, Vector2.zero,
                new Vector2(700, 100), TextAnchor.MiddleCenter, true);
            var back = ui.Rect("btn_back", header, new Vector2(0, .5f), new Vector2(0, .5f),
                new Vector2(108, 108), new Vector2(78, 0));
            WithdrawUi.DesignBackButton(back, app.Ui.Sprite(WithdrawUi.SP_BACK), () => WithdrawView.Show(app));

            float y = 250f;
            const float cw = 940f;
            // 金额胶囊
            var chip = ui.Top("Chip", root, new Vector2(cw, 200), 0, y);
            var chipImg = ui.SlicedImage(chip, WithdrawUi.SP_CURRENT, new Vector4(60, 60, 60, 60), Color.white);
            chipImg.raycastTarget = false;
            ui.Text(chip, "Amount", "Amount:  " + CountryMoney.Tier(cash), 52, WithdrawUi.C_PURPLE,
                new Vector2(60, 0), new Vector2(700, 100), TextAnchor.MiddleCenter, true);
            y += 200 + 50;

            // 三步
            string[] steps = { "Application", "Platform Fee", "Arrival" };
            float[] ys = { 110f, 0f, -110f };
            var stepsRoot = ui.Top("Steps", root, new Vector2(cw, 340), 0, y);
            ui.Flat(stepsRoot, "Line", new Vector2(6, 210), new Vector2(-300, 0), WithdrawUi.C_PURPLE_LIGHT);
            for (int i = 0; i < 3; i++) {
                var dot = ui.Rect("Dot_" + i, stepsRoot, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                    new Vector2(44, 44), new Vector2(-300, ys[i]));
                var dimg = dot.gameObject.AddComponent<Image>();
                dimg.sprite = null; dimg.color = i == 1 ? WithdrawUi.C_GREEN_BRIGHT : WithdrawUi.C_PURPLE_LIGHT;
                dimg.raycastTarget = false;
                ui.Text(stepsRoot, "Step_" + i, steps[i], 36, WithdrawUi.C_PURPLE,
                    new Vector2(60, ys[i]), new Vector2(560, 80), TextAnchor.MiddleLeft, true);
            }
            y += 340 + 40;

            ui.TextTop(root, "Desc", "A platform fee applies to larger withdrawals. Complete the payment to finish your request.",
                32, WithdrawUi.C_PURPLE, 0, y, cw, 140, TextAnchor.UpperLeft, false);
            y += 140 + 60;

            var ok = ui.Top("OK", root, new Vector2(cw, 130), 0, y);
            var oimg = ui.SlicedImage(ok, WithdrawUi.SP_SUBMIT, new Vector4(60, 45, 60, 45), Color.white);
            ui.Text(ok, "Label", "OK", 46, Color.white, Vector2.zero,
                new Vector2(cw, 110), TextAnchor.MiddleCenter, true);
            ui.Button(ok, oimg, GoPay, "OK");
        }

        void GoPay() { WithdrawWaitView.Show(app, cash, plat, email); }

        // 自动化验证入口
        public void Next() { GoPay(); }
        public string DumpState() { return "cash=" + cash + " plat=" + plat + " email=" + email; }
    }
}
