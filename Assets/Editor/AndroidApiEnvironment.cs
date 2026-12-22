using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEditor.Android;

public class AndroidApiEnvironment:IPostGenerateGradleAndroidProject {
 public int callbackOrder=>20;
 const string ApplyLine="apply from: 'arrow-api-environment.gradle'";
 public void OnPostGenerateGradleAndroidProject(string path){Configure(path);}
 public static void Configure(string unityLibraryPath){
  string gradleFile=Path.Combine(unityLibraryPath,"build.gradle");
  string gradle=File.ReadAllText(gradleFile);
  if(!Regex.IsMatch(gradle,"namespace\\s+[\"']com\\.unity3d\\.player[\"']"))throw new InvalidOperationException("API bridge requires the Unity library namespace com.unity3d.player. Update the bridge BuildConfig import if the library namespace is customized.");
  string source=Path.Combine(Application.dataPath,"Editor/Android");
  File.Copy(Path.Combine(source,"ApiEnvironment.gradle"),Path.Combine(unityLibraryPath,"arrow-api-environment.gradle"),true);
  File.Copy(Path.Combine(source,"ApiBridge.pro"),Path.Combine(unityLibraryPath,"arrow-api-bridge.pro"),true);
  string javaDir=Path.Combine(unityLibraryPath,"src/main/java/local/arrowlogic/replica");Directory.CreateDirectory(javaDir);
  File.Copy(Path.Combine(source,"ApiBridge.java.txt"),Path.Combine(javaDir,"ApiBridge.java"),true);
  if(!gradle.Contains(ApplyLine))File.WriteAllText(gradleFile,gradle.TrimEnd()+"\n\n"+ApplyLine+"\n");
 }
}
