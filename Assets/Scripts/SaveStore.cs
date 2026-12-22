using System;
using System.IO;
using UnityEngine;
using ArrowReplica;
public static class SaveStore {
 public static SaveData Load(string path){foreach(var p in new[]{path,path+".bak"}){try{if(!File.Exists(p))continue;string json=File.ReadAllText(p);if(!json.TrimStart().StartsWith("{"))continue;var s=JsonUtility.FromJson<SaveData>(json);if(s==null)continue;Economy.Normalize(s);return s;}catch(Exception e)when(e is IOException||e is ArgumentException){}}return new SaveData();}
 public static void Write(string path,SaveData s){Economy.Normalize(s);Directory.CreateDirectory(Path.GetDirectoryName(path));string tmp=path+".tmp";File.WriteAllText(tmp,JsonUtility.ToJson(s,true));if(File.Exists(path)){File.Copy(path,path+".bak",true);try{File.Replace(tmp,path,null);return;}catch(PlatformNotSupportedException){}catch(IOException){}}File.Copy(tmp,path,true);File.Delete(tmp);}
}
