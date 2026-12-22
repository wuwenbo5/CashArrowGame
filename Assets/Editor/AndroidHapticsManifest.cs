using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;
public class AndroidHapticsManifest:IPostGenerateGradleAndroidProject {
 public int callbackOrder=>10;
 public void OnPostGenerateGradleAndroidProject(string path){
  string file=Path.Combine(path,"src/main/AndroidManifest.xml");var xml=XDocument.Load(file);XNamespace android="http://schemas.android.com/apk/res/android";
  if(!xml.Root.Elements("uses-permission").Any(e=>(string)e.Attribute(android+"name")=="android.permission.VIBRATE"))xml.Root.AddFirst(new XElement("uses-permission",new XAttribute(android+"name","android.permission.VIBRATE")));
  xml.Save(file);
 }
}
