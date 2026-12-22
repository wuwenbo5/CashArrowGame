using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ArrowReplica {
    /// <summary>
    /// 提现支付接口封装，对齐 ArrowTrek 的 HWL_Pay / HWL_Report：
    ///   GET  game-order/goods   查商品金额与支付方式（3-1）
    ///   POST game-order/submit  下单取收银台地址（3-2）
    ///   POST track/game-event   首页登记换 userCode（两个订单接口的前置）
    /// 请求统一带 X-Api-Key 与 X-Session-Id；业务成功判定只看 code === 200。
    /// </summary>
    public class WithdrawApi : MonoBehaviour {
        public static string API_BASE => ApiEnvironment.BaseUrl;
        public static string API_KEY => ApiCredentials.TrackPay;
        public static string KEY_USER_CODE => "ArrowReplica.supportUserCode." + ApiEnvironment.BaseUrl;
        public const string KEY_DEVICE_ID = "ArrowReplica.deviceId";

        [Serializable] public class PaymentMethodData { public string paymentCode, paymentName, paymentIcon; public int styleType; }
        [Serializable] public class GoodsData {
            public float price; public string currency, goodsName, countryCode, userCode;
            public PaymentMethodData[] paymentMethods;
        }
        [Serializable] class GoodsResp { public int code; public string message; public GoodsData data; }
        [Serializable] class OrderData { public string orderNo, checkoutUrl; }
        [Serializable] class OrderResp { public int code; public string message; public OrderData data; }

        public class PayInfo {
            public float amount;
            public string currency = "USD";
            public PaymentMethodData[] methods = new PaymentMethodData[0];
        }
        public class OrderResult { public string orderNo, checkoutUrl; }

        static WithdrawApi instance;
        string sessionId;
        string lastResp, lastErr;
        long lastStatus;

        public static WithdrawApi Get(GameApp app) {
            if (instance) return instance;
            var go = new GameObject("WithdrawApi");
            go.transform.SetParent(app.Canvas.transform, false);
            instance = go.AddComponent<WithdrawApi>();
            return instance;
        }

        /// <summary>3-1 查询商品：返回价格、币种与服务端下发的支付方式。</summary>
        public void RequestGoods(Action<PayInfo> ok, Action<ApiRequestError> fail) {
            StartCoroutine(GoodsFlow(ok, fail));
        }

        /// <summary>3-2 提交订单：拿到 orderNo 与三方收银台地址。</summary>
        public void SubmitOrder(string payType, string email, string currency, Action<OrderResult> ok, Action<ApiRequestError> fail) {
            StartCoroutine(OrderFlow(payType, email, currency, ok, fail));
        }

        IEnumerator GoodsFlow(Action<PayInfo> ok, Action<ApiRequestError> fail) {
            sessionId = LaunchSession.Id;
            string userCode = "";
            yield return EnsureUserCode(v => userCode = v);
            var q = new StringBuilder();
            Append(q, "androidId", DeviceId());
            Append(q, "deviceTime", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString());
            if (!string.IsNullOrEmpty(userCode)) Append(q, "userCode", userCode);
            Append(q, "countryCode", CountryService.Current.CountryCode);
            Append(q, "appLanguage", DeviceLocale.Read().language);
            string url = ApiEnvironment.Url("game-order/goods?" + q);
            yield return Get(url);
            if (lastErr != null) { fail(ApiRequestError.FromResponse("game-order/goods", lastStatus, lastResp, lastErr)); yield break; }
            GoodsResp resp = null;
            try { resp = JsonUtility.FromJson<GoodsResp>(lastResp); } catch { }
            if (resp == null || resp.code != 200 || resp.data == null) {
                fail(ApiRequestError.FromResponse("game-order/goods", lastStatus, lastResp));
                yield break;
            }
            var d = resp.data;
            if (!string.IsNullOrEmpty(d.userCode)) CacheUserCode(d.userCode);
            ok(new PayInfo {
                amount = d.price,
                currency = string.IsNullOrEmpty(d.currency) ? "USD" : d.currency,
                methods = d.paymentMethods ?? new PaymentMethodData[0],
            });
        }

        IEnumerator OrderFlow(string payType, string email, string currency, Action<OrderResult> ok, Action<ApiRequestError> fail) {
            sessionId = LaunchSession.Id;
            string userCode = "";
            yield return EnsureUserCode(v => userCode = v);
            string body = "{\"androidId\":\"" + Escape(DeviceId()) + "\"," +
                "\"deviceTime\":" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "," +
                "\"userCode\":\"" + Escape(userCode) + "\"," +
                "\"countryCode\":\"" + Escape(CountryService.Current.CountryCode) + "\"," +
                "\"payType\":\"" + Escape(payType) + "\"," +
                "\"email\":\"" + Escape(email) + "\"," +
                "\"currency\":\"" + Escape(currency) + "\"," +
                "\"appLanguage\":\"" + Escape(CountryService.ReportingLanguage) + "\"}";
            yield return Post(ApiEnvironment.Url("game-order/submit"), body);
            if (lastErr != null) { fail(ApiRequestError.FromResponse("game-order/submit", lastStatus, lastResp, lastErr)); yield break; }
            OrderResp resp = null;
            try { resp = JsonUtility.FromJson<OrderResp>(lastResp); } catch { }
            if (resp == null || resp.code != 200 || resp.data == null ||
                string.IsNullOrEmpty(resp.data.orderNo) || string.IsNullOrEmpty(resp.data.checkoutUrl)) {
                fail(ApiRequestError.FromResponse("game-order/submit", lastStatus, lastResp));
                yield break;
            }
            ok(new OrderResult { orderNo = resp.data.orderNo, checkoutUrl = resp.data.checkoutUrl });
        }

        /// <summary>Share the single launch registration; payment cannot create a second game-event.</summary>
        IEnumerator EnsureUserCode(Action<string> done) {
            yield return HomeExposureService.EnsureUserCode(done);
        }

        public static void CacheUserCode(string code) {
            PlayerPrefs.SetString(KEY_USER_CODE, code);
            PlayerPrefs.Save();
        }

        IEnumerator Get(string url) {
            lastResp = null; lastErr = null; lastStatus = 0;
            if (!ApiEnvironment.IsHttpUrl(url)) { lastErr = "API base URL is not configured."; yield break; }
            var req = new UnityWebRequest(url, "GET");
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            ApiCredentials.Apply(req);
            req.SetRequestHeader("X-Session-Id", sessionId);
            req.timeout = 15;
            using(var httpLog=NetworkDebugLog.Begin(req)){
                yield return httpLog.Send();
                httpLog.Complete();
            }
            Finish(req);
        }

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
            Finish(req);
        }

        void Finish(UnityWebRequest req) {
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

        static void Append(StringBuilder sb, string name, string value) {
            if (string.IsNullOrEmpty(value)) return;
            if (sb.Length > 0) sb.Append('&');
            sb.Append(name).Append('=').Append(Uri.EscapeDataString(value));
        }

        public static string Escape(string s) {
            if (s == null) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r");
        }

        public static string NewSessionId() { return LaunchSession.Id; }

        public static string DeviceId() {
            if (NativeAnalytics.IsAndroid) return NativeAnalytics.AndroidId();
            string id = PlayerPrefs.GetString(KEY_DEVICE_ID, "");
            if (string.IsNullOrEmpty(id)) {
                id = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(KEY_DEVICE_ID, id);
                PlayerPrefs.Save();
            }
            return id;
        }
    }
}
