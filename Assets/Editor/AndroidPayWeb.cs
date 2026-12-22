using System;
using System.IO;
using System.Xml;
using UnityEngine;
using UnityEditor.Android;

/// <summary>
/// Injects the ArrowTrek checkout activity + main-activity deep-link hooks into the generated
/// Android Gradle project. Runs after Unity/AndroidAnalytics have produced their manifests.
/// </summary>
public sealed class AndroidPayWeb : IPostGenerateGradleAndroidProject {
    public int callbackOrder => 35;

    const string AndroidNs = "http://schemas.android.com/apk/res/android";
    const string UnityActivity = "com.unity3d.player.UnityPlayerActivity";
    const string PlayerActivity = "local.arrowlogic.replica.ArrowPlayerActivity";
    const string PayActivity = "local.arrowlogic.replica.PayWebViewActivity";

    public void OnPostGenerateGradleAndroidProject(string path) { Configure(path); }

    public static void Configure(string module) {
        string source = Path.Combine(Application.dataPath, "Editor/Android");
        string javaDir = Path.Combine(module, "src/main/java/local/arrowlogic/replica");
        Directory.CreateDirectory(javaDir);
        foreach (string name in new[] { "PayWebViewActivity", "ArrowPlayerActivity", "PayWebBridge" })
            File.Copy(Path.Combine(source, name + ".java.txt"), Path.Combine(javaDir, name + ".java"), true);

        File.Copy(Path.Combine(source, "PayWeb.gradle"), Path.Combine(module, "arrow-payweb.gradle"), true);
        string gradle = Path.Combine(module, "build.gradle"), gtext = File.ReadAllText(gradle);
        const string apply = "apply from: 'arrow-payweb.gradle'";
        if (!gtext.Contains(apply)) File.WriteAllText(gradle, gtext.TrimEnd() + "\n\n" + apply + "\n");

        string manifest = Path.Combine(module, "src/main/AndroidManifest.xml");
        var doc = new XmlDocument();
        doc.Load(manifest);
        var root = doc.DocumentElement;

        XmlElement app = null;
        foreach (XmlNode n in root.ChildNodes) if (n.Name == "application") app = (XmlElement)n;
        if (app == null) throw new Exception("AndroidPayWeb: <application> missing in generated manifest");

        XmlElement main = null, pay = null;
        foreach (XmlNode n in app.ChildNodes) {
            if (n.Name != "activity") continue;
            var e = (XmlElement)n;
            string name = e.GetAttribute("name", AndroidNs);
            if (name == UnityActivity || name == PlayerActivity) main = e;
            if (name == PayActivity) pay = e;
        }
        if (main == null) throw new Exception("AndroidPayWeb: main Unity activity missing");
        main.SetAttribute("name", AndroidNs, PlayerActivity);
        if (main.GetAttribute("launchMode", AndroidNs) != "singleTask")
            main.SetAttribute("launchMode", AndroidNs, "singleTask");

        // Return path of the external-browser Google Pay fallback: ArrowTrek://.../pay/success|cancel.
        bool hasPayFilter = false;
        foreach (XmlNode f in main.ChildNodes) {
            if (f.Name != "intent-filter") continue;
            foreach (XmlNode d in f.ChildNodes)
                if (d.Name == "data" && ((XmlElement)d).GetAttribute("scheme", AndroidNs).Equals("arrowtrek", StringComparison.OrdinalIgnoreCase))
                    hasPayFilter = true;
        }
        if (!hasPayFilter) {
            var f = doc.CreateElement("intent-filter");
            AddChildWithAndroidAttribute(doc, f, "action", "name", "android.intent.action.VIEW");
            AddChildWithAndroidAttribute(doc, f, "category", "name", "android.intent.category.DEFAULT");
            AddChildWithAndroidAttribute(doc, f, "category", "name", "android.intent.category.BROWSABLE");
            AddData(doc, f, "ArrowTrek", "/pay");
            AddData(doc, f, "arrowtrek", "/pay");
            main.AppendChild(f);
        }

        if (pay == null) {
            pay = doc.CreateElement("activity");
            pay.SetAttribute("name", AndroidNs, PayActivity);
            pay.SetAttribute("exported", AndroidNs, "false");
            pay.SetAttribute("screenOrientation", AndroidNs, "portrait");
            pay.SetAttribute("configChanges", AndroidNs, "orientation|keyboardHidden|screenSize|screenLayout|smallestScreenSize");
            pay.SetAttribute("theme", AndroidNs, "@android:style/Theme.DeviceDefault.Light.NoActionBar");
            pay.SetAttribute("enableOnBackInvokedCallback", AndroidNs, "true");
            pay.SetAttribute("maxAspectRatio", AndroidNs, "2.65");
            app.AppendChild(pay);
        }

        // Chrome/Google Pay package visibility on Android 11+ (same three actions as ArrowTrek manifest).
        XmlElement queries = null;
        foreach (XmlNode n in root.ChildNodes) if (n.Name == "queries") queries = (XmlElement)n;
        if (queries == null) {
            queries = doc.CreateElement("queries");
            root.InsertBefore(queries, app);
        }
        foreach (string action in new[] {
            "org.chromium.intent.action.PAY",
            "org.chromium.intent.action.IS_READY_TO_PAY",
            "org.chromium.intent.action.UPDATE_PAYMENT_DETAILS" }) {
            bool exists = false;
            foreach (XmlNode i in queries.ChildNodes) {
                if (i.Name != "intent") continue;
                foreach (XmlNode a in i.ChildNodes)
                    if (a.Name == "action" && ((XmlElement)a).GetAttribute("name", AndroidNs) == action) exists = true;
            }
            if (exists) continue;
            var intent = doc.CreateElement("intent");
            AddChildWithAndroidAttribute(doc, intent, "action", "name", action);
            queries.AppendChild(intent);
        }
        doc.Save(manifest);
    }

    static void AddChildWithAndroidAttribute(XmlDocument doc, XmlElement parent, string tag, string attr, string value) {
        var e = doc.CreateElement(tag);
        e.SetAttribute(attr, AndroidNs, value);
        parent.AppendChild(e);
    }

    static void AddData(XmlDocument doc, XmlElement filter, string scheme, string pathPrefix) {
        var d = doc.CreateElement("data");
        d.SetAttribute("scheme", AndroidNs, scheme);
        d.SetAttribute("host", AndroidNs, "com.game.arrowtrek");
        d.SetAttribute("pathPrefix", AndroidNs, pathPrefix);
        filter.AppendChild(d);
    }
}
