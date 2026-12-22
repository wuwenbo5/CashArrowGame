using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using ArrowReplica;

public static class ApiEnvironmentVerification {
 public static void Run(Action<bool,string> check){
  int nativeReads=0,errors=0;Action<string> error=message=>errors++;
  check(ApiEnvironment.Resolve(false,()=>{nativeReads++;return "";},error)==ApiEnvironment.TestBaseUrl&&nativeReads==0,"non Android API environment uses test without reading the native bridge");
  check(ApiEnvironment.Resolve(true,()=>"https://apap.arrowsweep.win/api///",error)=="https://apap.arrowsweep.win/api/","Android API environment uses the native production URL with one trailing slash");
  check(ApiEnvironment.Resolve(true,()=>"https://tete.arrowsweep.win/api/",error)==ApiEnvironment.TestBaseUrl,"Android API environment accepts the native debug URL");
  check(ApiEnvironment.Resolve(true,()=>"",error)==""&&errors==1,"missing Android build config fails closed instead of selecting the test server");
  check(ApiEnvironment.Resolve(true,()=>{throw new InvalidOperationException("missing bridge");},error)==""&&errors==2,"missing Android Java bridge reports a configuration error without crashing gameplay");
  check(ApiEnvironment.NormalizeBaseUrl("relative/api")==""&&ApiEnvironment.NormalizeBaseUrl("file:///tmp/api")==""&&ApiEnvironment.NormalizeBaseUrl("https://")=="","API configuration rejects relative file and incomplete URLs");
  check(ApiEnvironment.NormalizeBaseUrl("https://example.test/api?env=debug")==""&&ApiEnvironment.NormalizeBaseUrl("https://example.test/api#debug")=="","API base configuration rejects query and fragment suffixes");
  check(ApiEnvironment.Url("/track/game-event")==ApiEnvironment.TestBaseUrl+"track/game-event"&&WithdrawApi.API_BASE==ApiEnvironment.BaseUrl,"endpoint construction and withdrawal API share the selected environment");
  foreach(var type in new[]{typeof(WithdrawApi),typeof(SupportView)}){
   var go=new GameObject("InvalidApiUrlVerification");var component=go.AddComponent(type);
   foreach(string method in type==typeof(WithdrawApi)?new[]{"Get","Post"}:new[]{"Post"}){
    object[] args=method=="Get"?new object[]{""}:new object[]{"","{}"};
    var flow=(IEnumerator)type.GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(component,args);
    check(!flow.MoveNext()&&(string)type.GetField("lastErr",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(component)=="API base URL is not configured.",type.Name+" "+method+" rejects invalid API configuration before sending HTTP");
   }
   UnityEngine.Object.DestroyImmediate(go);
  }
  string fixture=Path.GetFullPath("validation/api-environment-gradle"),module=Path.Combine(fixture,"unityLibrary");Directory.CreateDirectory(module);
  File.WriteAllText(Path.Combine(fixture,"settings.gradle"),"pluginManagement { repositories { google(); mavenCentral(); gradlePluginPortal() } }\ndependencyResolutionManagement { repositories { google(); mavenCentral() } }\nrootProject.name='ArrowApiEnvironmentVerification'\ninclude ':unityLibrary'\n");
  File.WriteAllText(Path.Combine(fixture,"build.gradle"),"plugins { id 'com.android.library' version '7.4.2' apply false }\n");
  File.WriteAllText(Path.Combine(fixture,"gradle.properties"),"org.gradle.jvmargs=-Xmx1024m\nandroid.suppressUnsupportedCompileSdk=36\n");
  File.WriteAllText(Path.Combine(fixture,"local.properties"),"sdk.dir="+Path.Combine(EditorApplication.applicationContentsPath,"PlaybackEngines/AndroidPlayer/SDK").Replace("\\","/")+"\n");
  File.WriteAllText(Path.Combine(module,"build.gradle"),"apply plugin: 'com.android.library'\nandroid { namespace 'com.unity3d.player'; compileSdkVersion 36; buildToolsVersion '36.0.0'; defaultConfig { minSdkVersion 24 }; compileOptions { sourceCompatibility JavaVersion.VERSION_11; targetCompatibility JavaVersion.VERSION_11 } }\n");
  AndroidApiEnvironment.Configure(module);AndroidApiEnvironment.Configure(module);
  string gradle=File.ReadAllText(Path.Combine(module,"build.gradle"));
  check(gradle.Split(new[]{"apply from: 'arrow-api-environment.gradle'"},StringSplitOptions.None).Length==2,"Android export config hook is idempotent");
  check(File.Exists(Path.Combine(module,"src/main/java/local/arrowlogic/replica/ApiBridge.java"))&&File.Exists(Path.Combine(module,"arrow-api-bridge.pro")),"Android export includes the native API bridge and release keep rule");
  Directory.CreateDirectory(Path.Combine(module,"src/main"));File.WriteAllText(Path.Combine(module,"src/main/AndroidManifest.xml"),"<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\" />\n");
 }
}
