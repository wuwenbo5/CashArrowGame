using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace ArrowReplica {
 [Serializable] public class UiData{public TextureInfo[] textures;public SpriteInfo[] sprites;public PanelInfo[] panels;}
 [Serializable] public class TextureInfo{public string id,name,path;public int width,height,sourceFormat;}
 [Serializable] public class SpriteInfo{public string id,name,texture;public float[] rect,pivot,border;public float ppu;}
 [Serializable] public class PanelInfo{public string name,source;public NodeInfo[] nodes;}
 [Serializable] public class NodeInfo{public int id,parent,order;public string name;public bool active;public float[] anchorMin,anchorMax,position,size,pivot,scale,rotation;public ComponentInfo[] components;}
 [Serializable] public class ComponentInfo{public string type,sprite,font,text;public float[] color,distance;public int imageType,fontSize,fontStyle,minSize,maxSize,alignment,hOverflow,vOverflow;public bool preserve,raycast,bestFit,rich;public float fillAmount,lineSpacing,spacing;public int[] padding;}
 public class OriginalUi {
  public UiData Data;public Font Font;readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
  public OriginalUi(){Data=JsonUtility.FromJson<UiData>(Resources.Load<TextAsset>("Recovery/original-ui").text);Font=Resources.Load<Font>("Recovery/OriginalFont");}
  public Sprite Sprite(string id){if(string.IsNullOrEmpty(id))return null;if(sprites.TryGetValue(id,out var cached))return cached;var s=Data.sprites.FirstOrDefault(v=>v.id==id);if(s==null)throw new Exception("Sprite mapping missing "+id);var t=Data.textures.FirstOrDefault(v=>v.id==s.texture);if(t==null)throw new Exception("Texture mapping missing "+s.texture);var tex=Resources.Load<Texture2D>(t.path);if(!tex)throw new Exception("Texture load failed "+t.path);var r=s.rect;var sprite=UnityEngine.Sprite.Create(tex,new Rect(r[0],r[1],r[2],r[3]),new Vector2(s.pivot[0],s.pivot[1]),s.ppu,0,SpriteMeshType.FullRect,new Vector4(s.border[0],s.border[1],s.border[2],s.border[3]));sprites[id]=sprite;return sprite;}
  public static Color Color(float[] a){return a!=null&&a.Length==4?new Color(a[0],a[1],a[2],a[3]):UnityEngine.Color.white;}
  public GameObject Build(string name,Transform parent){var panel=Data.panels.First(v=>v.name==name);var map=new Dictionary<int,GameObject>();
   foreach(var n in panel.nodes)map[n.id]=new GameObject(n.name,typeof(RectTransform));
   foreach(var n in panel.nodes){var go=map[n.id];var rt=(RectTransform)go.transform;rt.SetParent(n.parent==0?parent:map[n.parent].transform,false);rt.anchorMin=new Vector2(n.anchorMin[0],n.anchorMin[1]);rt.anchorMax=new Vector2(n.anchorMax[0],n.anchorMax[1]);rt.pivot=new Vector2(n.pivot[0],n.pivot[1]);rt.sizeDelta=new Vector2(n.size[0],n.size[1]);rt.anchoredPosition=new Vector2(n.position[0],n.position[1]);rt.localScale=new Vector3(n.scale[0],n.scale[1],n.scale[2]);rt.localRotation=new Quaternion(n.rotation[0],n.rotation[1],n.rotation[2],n.rotation[3]);}
   foreach(var n in panel.nodes){var go=map[n.id];foreach(var c in n.components){
    if(c.type=="Image"){var image=go.AddComponent<Image>();image.color=Color(c.color);image.sprite=Sprite(c.sprite);image.type=(Image.Type)Mathf.Clamp(c.imageType,0,3);image.preserveAspect=c.preserve;image.fillAmount=c.fillAmount;if(image.type==Image.Type.Filled){image.fillMethod=Image.FillMethod.Horizontal;image.fillOrigin=0;}image.raycastTarget=c.raycast;}
    else if(c.type=="Text"){var tx=go.AddComponent<Text>();tx.font=c.font=="sharedassets0.assets_9"?Font:Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");tx.text=c.text;tx.fontSize=c.fontSize;tx.fontStyle=(FontStyle)c.fontStyle;tx.color=Color(c.color);tx.alignment=(TextAnchor)Mathf.Clamp(c.alignment,0,8);tx.resizeTextForBestFit=c.bestFit;tx.resizeTextMinSize=c.minSize;tx.resizeTextMaxSize=c.maxSize;tx.supportRichText=c.rich;tx.horizontalOverflow=(HorizontalWrapMode)c.hOverflow;tx.verticalOverflow=(VerticalWrapMode)c.vOverflow;tx.lineSpacing=c.lineSpacing;tx.raycastTarget=false;}
    else if(c.type=="Button"){var b=go.AddComponent<Button>();b.targetGraphic=go.GetComponent<Graphic>();}
    else if(c.type=="InputField"){var f=go.AddComponent<InputField>();f.targetGraphic=go.GetComponent<Graphic>();}
    else if(c.type=="Outline"){var outline=go.AddComponent<Outline>();outline.effectColor=Color(c.color);outline.effectDistance=new Vector2(c.distance[0],c.distance[1]);}
    else if(c.type=="HorizontalLayoutGroup"){var l=go.AddComponent<HorizontalLayoutGroup>();l.padding=new RectOffset(c.padding[0],c.padding[1],c.padding[2],c.padding[3]);l.spacing=c.spacing;l.childAlignment=(TextAnchor)c.alignment;l.childForceExpandHeight=false;l.childForceExpandWidth=false;l.childControlWidth=false;l.childControlHeight=false;}
   }go.SetActive(n.active);}
   foreach(var n in panel.nodes){var f=map[n.id].GetComponent<InputField>();if(!f)continue;var txt=map[n.id].transform.Find("Text");var ph=map[n.id].transform.Find("Placeholder");if(txt&&txt.GetComponent<Text>())f.textComponent=txt.GetComponent<Text>();if(ph&&ph.GetComponent<Text>())f.placeholder=ph.GetComponent<Text>();}
   foreach(var n in panel.nodes.OrderBy(v=>v.order))map[n.id].transform.SetSiblingIndex(n.order);
   var root=map[panel.nodes.First(v=>v.parent==0).id];root.transform.localScale=Vector3.one;return root;
  }
  public static Transform Find(Transform root,string name){if(root.name==name)return root;foreach(Transform child in root){var r=Find(child,name);if(r)return r;}return null;}
 }
}
