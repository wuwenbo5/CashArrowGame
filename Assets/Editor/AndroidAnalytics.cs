using System;
using System.IO;
using System.Xml;
using UnityEngine;
using UnityEditor.Android;

public sealed class AndroidAnalytics:IPostGenerateGradleAndroidProject {
 public int callbackOrder=>30;
 public void OnPostGenerateGradleAndroidProject(string path){Configure(path);}
 public static void Configure(string module){
  string source=Path.Combine(Application.dataPath,"Editor/Android");
  File.Copy(Path.Combine(source,"Analytics.gradle"),Path.Combine(module,"arrow-analytics.gradle"),true);
  File.Copy(Path.Combine(source,"Analytics.pro"),Path.Combine(module,"arrow-analytics.pro"),true);
  string java=Path.Combine(module,"src/main/java/local/arrowlogic/replica");Directory.CreateDirectory(java);
  foreach(string name in new[]{"AnalyticsBridge","AttributionState"})File.Copy(Path.Combine(source,name+".java.txt"),Path.Combine(java,name+".java"),true);
  string tests=Path.Combine(module,"src/test/java/local/arrowlogic/replica");Directory.CreateDirectory(tests);
  File.Copy(Path.Combine(source,"AttributionStateTest.java.txt"),Path.Combine(tests,"AttributionStateTest.java"),true);
  string gradle=Path.Combine(module,"build.gradle"),text=File.ReadAllText(gradle);const string apply="apply from: 'arrow-analytics.gradle'";
  if(!text.Contains(apply))File.WriteAllText(gradle,text.TrimEnd()+"\n\n"+apply+"\n");
  // Unity uses PREFER_SETTINGS, so adding a module repository would be ignored.
  string settings=Path.Combine(Path.GetDirectoryName(module),"settings.gradle"),settingsText=File.ReadAllText(settings);
  const string repository="https://maven-android.solar-engine.com/repository/se_sdk_for_android/";
  if(!settingsText.Contains(repository))File.WriteAllText(settings,settingsText.TrimEnd()+"\n\ndependencyResolutionManagement { repositories { maven { url '"+repository+"'; content { includeGroupByRegex 'com[.]reyun.*' } } } }\n");
  string manifest=Path.Combine(module,"src/main/AndroidManifest.xml");var xml=new XmlDocument();xml.Load(manifest);
  var root=xml.DocumentElement;const string ns="http://schemas.android.com/apk/res/android";
  foreach(string name in new[]{"android.permission.INTERNET","android.permission.ACCESS_NETWORK_STATE","com.google.android.gms.permission.AD_ID"}){
   bool found=false;foreach(XmlNode node in root.ChildNodes)if(node.Name=="uses-permission"&&node.Attributes?["name",ns]?.Value==name)found=true;
   if(!found){var node=xml.CreateElement("uses-permission");node.SetAttribute("name",ns,name);root.PrependChild(node);}
  }
  xml.Save(manifest);
 }
}
