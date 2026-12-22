using System;
using UnityEngine;

namespace ArrowReplica {
    /// <summary>
    /// Android in-app checkout bridge. The native side is a port of ArrowTrek's
    /// PayWebViewActivity (WebView + ArrowTrek://.../pay/success|cancel interception).
    /// Native callbacks come back through UnitySendMessage to GameApp.OnAndroidPayResult /
    /// OnAndroidPayPageOpened, because Unity's JNI bridge is callback-friendly that way.
    /// </summary>
    internal static class AndroidPayWeb {
        public static bool Open(string url, string title, string payType) {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (string.IsNullOrEmpty(url)) return false;
            try {
                using (var bridge = new AndroidJavaClass("local.arrowlogic.replica.PayWebBridge")) {
                    bool ok = bridge.CallStatic<bool>("openPayWebView", url, title ?? "Waiting for Payment", payType ?? "");
                    if (!ok) Debug.LogWarning("[AndroidPayWeb] native openPayWebView returned false");
                    return ok;
                }
            } catch (Exception e) {
                Debug.LogWarning("[AndroidPayWeb] open failed: " + e.Message);
                return false;
            }
#else
            // WebGL / macOS player: there is no native WebView checkout. WithdrawWaitView falls
            // back to Application.OpenURL exactly like ArrowTrek's non-Android branch.
            return false;
#endif
        }
    }
}
