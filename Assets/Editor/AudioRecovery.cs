using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;
public static class AudioRecovery {
 [DllImport("__Internal",EntryPoint="FMOD_System_Create")] static extern int Create(out IntPtr sys);
 [DllImport("__Internal",EntryPoint="_ZN4FMOD6System9setOutputE15FMOD_OUTPUTTYPE")] static extern int Output(IntPtr s,int o);
 [DllImport("__Internal",EntryPoint="_ZN4FMOD6System4initEijPv")] static extern int Init(IntPtr s,int channels,uint flags,IntPtr extra);
 [DllImport("__Internal",EntryPoint="_ZN4FMOD6System11createSoundEPKcjP22FMOD_CREATESOUNDEXINFOPPNS_5SoundE")] static extern int Sound(IntPtr s,string file,uint mode,IntPtr extra,out IntPtr sound);
 [DllImport("__Internal",EntryPoint="_ZN4FMOD5Sound9getFormatEP15FMOD_SOUND_TYPEP17FMOD_SOUND_FORMATPiS5_")] static extern int Format(IntPtr s,out int type,out int fmt,out int ch,out int bits);
 [DllImport("__Internal",EntryPoint="_ZN4FMOD5Sound9getLengthEPjj")] static extern int Length(IntPtr s,out uint length,uint unit);
 [DllImport("__Internal",EntryPoint="_ZN4FMOD5Sound11getDefaultsEPfS1_S1_Pi")] static extern int Defaults(IntPtr s,out float freq,out float vol,out float pan,out int pri);
 [DllImport("__Internal",EntryPoint="_ZN4FMOD5Sound8readDataEPvjPj")] static extern int Read(IntPtr s,byte[] data,uint len,out uint read);
 [DllImport("__Internal",EntryPoint="_ZN4FMOD5Sound7releaseEv")] static extern int Release(IntPtr s);
 [DllImport("__Internal",EntryPoint="_ZN4FMOD5Sound11getSubSoundEiPPS0_")] static extern int SubSound(IntPtr s,int index,out IntPtr child);
 [DllImport("__Internal",EntryPoint="_ZN4FMOD5Sound4lockEjjPPvS2_PjS3_")] static extern int Lock(IntPtr s,uint off,uint len,out IntPtr p1,out IntPtr p2,out uint n1,out uint n2);
 [DllImport("__Internal",EntryPoint="_ZN4FMOD5Sound6unlockEPvS1_jj")] static extern int Unlock(IntPtr s,IntPtr p1,IntPtr p2,uint n1,uint n2);
 [DllImport("__Internal",EntryPoint="_ZN4FMOD6System7releaseEv")] static extern int Close(IntPtr s);
 static void OK(int rc,string op){if(rc!=0)throw new Exception(op+" FMOD="+rc);}
 public static void Decode(){
  OK(Create(out var sys),"create");try{OK(Output(sys,2),"no sound output");OK(Init(sys,16,0,IntPtr.Zero),"init");
  string src=Path.GetFullPath("../base-analysis-20261130/analysis/audio");
  foreach(var file in Directory.GetFiles(src,"*.fsb")){
   OK(Sound(sys,file,0x100,IntPtr.Zero,out var sound),"sound "+file);
   try{OK(SubSound(sound,0,out var child),"subsound");OK(Format(child,out int type,out int fmt,out int ch,out int bits),"format");OK(Length(child,out uint len,4),"length");OK(Defaults(child,out float rate,out _,out _,out _),"defaults");
    var b=new byte[len];OK(Lock(child,0,len,out var p1,out var p2,out uint n1,out uint n2),"lock PCM");Marshal.Copy(p1,b,0,(int)n1);if(n2>0)Marshal.Copy(p2,b,(int)n1,(int)n2);OK(Unlock(child,p1,p2,n1,n2),"unlock PCM");uint got=n1+n2;Debug.Log($"DECODE {Path.GetFileName(file)} format={fmt} ch={ch} bits={bits} rate={rate} length={len} read={got}");
    if(got==0)throw new Exception("Empty decoded audio");
    string dest="Assets/Resources/Recovery/Audio/"+Path.GetFileNameWithoutExtension(file)+".wav";
    using(var w=new BinaryWriter(File.Create(dest))){w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write((int)got+36);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)(fmt==5?3:1));w.Write((short)ch);w.Write((int)rate);w.Write((int)rate*ch*bits/8);w.Write((short)(ch*bits/8));w.Write((short)bits);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write((int)got);w.Write(b,0,(int)got);}
   }finally{Release(sound);}
  }}finally{Close(sys);}AssetDatabase.Refresh();
 }
}
