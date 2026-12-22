using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
    /// <summary>
    /// Result dialog shown after the Android checkout reports success. Mirrors ArrowTrek's CashSuccess
    /// (lan 102-104): Request Submitted / Your withdrawal request has been submitted successfully! /
    /// Please wait while we process it. + OK back to WithdrawView.
    /// </summary>
    public class WithdrawSuccessView : MonoBehaviour {
        public static WithdrawSuccessView Show(GameApp app) {
            app.CloseModal();
            var go = new GameObject("WithdrawSuccessView", typeof(RectTransform));
            var view = go.AddComponent<WithdrawSuccessView>();
            view.Build(app);
            app.Modal = go;
            TrackedUiPage.Show(go, app, "CashSuccess", "CashWait", 1);
            return view;
        }

        void Build(GameApp app) {
            var ui = new WithdrawUi(app);
            var root = (RectTransform)transform;
            transform.SetParent(app.Canvas.transform, false);
            transform.SetAsLastSibling();
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var dim = gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, .62f); dim.raycastTarget = true;

            var card = ui.Rect("Card", root, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(860, 760), Vector2.zero);
            var ci = card.gameObject.AddComponent<Image>();
            ci.sprite = WithdrawUi.SolidRoundRect(860, 760, 36, WithdrawUi.C_WHITE);
            ci.color = Color.white; ci.raycastTarget = true;
            var edge = ui.Rect("Edge", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var ei = edge.gameObject.AddComponent<Image>();
            ei.sprite = WithdrawUi.RoundRectOutline(860, 760, 36, 5, WithdrawUi.C_PURPLE_LIGHT);
            ei.color = Color.white; ei.raycastTarget = false;

            ui.Text(card, "Title", "Request Submitted", 52, WithdrawUi.C_PURPLE,
                new Vector2(0, 300), new Vector2(760, 90), TextAnchor.MiddleCenter, true);

            var badge = ui.Rect("CheckCircle", card, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(180, 180), new Vector2(0, 110));
            var bimg = badge.gameObject.AddComponent<Image>();
            bimg.sprite = WithdrawUi.SolidRoundRect(180, 180, 90, new Color(.86f, .95f, .88f, 1f));
            bimg.color = Color.white; bimg.raycastTarget = false;
            ui.Text(badge, "Mark", "✓", 96, WithdrawUi.C_GREEN_BRIGHT, Vector2.zero,
                new Vector2(180, 160), TextAnchor.MiddleCenter, true);

            ui.Text(card, "Body", "Your withdrawal request\nhas been submitted successfully!", 36, WithdrawUi.C_PURPLE,
                new Vector2(0, -50), new Vector2(760, 160), TextAnchor.MiddleCenter, true);
            ui.Text(card, "Sub", "Please wait while we process it.", 28, WithdrawUi.C_PH,
                new Vector2(0, -180), new Vector2(760, 60), TextAnchor.MiddleCenter, false);

            var ok = ui.Rect("OK", card, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(480, 120), new Vector2(0, -290));
            var oi = ok.gameObject.AddComponent<Image>();
            oi.sprite = WithdrawUi.SolidRoundRect(480, 120, 36, WithdrawUi.C_GREEN_BRIGHT);
            oi.color = Color.white; oi.raycastTarget = true;
            ui.Text(ok, "Label", "OK", 44, Color.white, Vector2.zero,
                new Vector2(480, 110), TextAnchor.MiddleCenter, true);
            ui.Button(ok, oi, () => WithdrawView.Show(app), "OK");
        }
    }
}
