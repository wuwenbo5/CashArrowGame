using System;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
 public static class PrivacyPrompt {
  public static GameObject Show(Transform canvas,OriginalUi ui,PrivacyPromptConfig config,Action onContinue){
   var loading=ui.Build("uilaunchloadingpanel",canvas);
   var gradient=OriginalUi.Find(loading.transform,"Image").gameObject.AddComponent<LaunchGradient>();gradient.raycastTarget=false;
   GameApp.Text(loading,"m_textLoading","Loading...");GameApp.Text(loading,"m_textProgress","0%");
   OriginalUi.Find(loading.transform,"m_imgProgressBar").GetComponent<Image>().fillAmount=0;

   var overlay=Rect("PrivacyOverlay",loading.transform,Vector2.zero,Vector2.zero);
   overlay.anchorMin=Vector2.zero;overlay.anchorMax=Vector2.one;overlay.offsetMin=overlay.offsetMax=Vector2.zero;
   overlay.gameObject.AddComponent<Image>().color=new Color(0,0,0,.6f);
   var panel=Rect("PrivacyDialog",overlay,new Vector2(930,410),Vector2.zero);
   var surface=panel.gameObject.AddComponent<Image>();surface.color=new Color(.96f,.96f,.96f);
   var shadow=panel.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,0,0,.45f);shadow.effectDistance=new Vector2(0,-8);

   var body=Rect("PrivacyBody",panel,new Vector2(834,210),new Vector2(0,66));
   var prefix=Label("PrivacyPrefix",body,config.prefix,new Vector2(834,66),Vector2.zero,54);
   prefix.rectTransform.anchorMin=prefix.rectTransform.anchorMax=new Vector2(0,1);prefix.rectTransform.pivot=new Vector2(0,1);prefix.rectTransform.anchoredPosition=Vector2.zero;
   float prefixWidth=prefix.preferredWidth;
   var link=Label("PrivacyPolicyLink",body,config.linkText,new Vector2(834-prefixWidth,66),new Vector2(prefixWidth,0),54);
   link.rectTransform.anchorMin=link.rectTransform.anchorMax=new Vector2(0,1);link.rectTransform.pivot=new Vector2(0,1);link.rectTransform.anchoredPosition=new Vector2(prefixWidth,0);
   link.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,link.preferredWidth);
   link.color=Color.blue;link.raycastTarget=true;
   var linkButton=link.gameObject.AddComponent<Button>();linkButton.targetGraphic=link;
   linkButton.onClick.AddListener(()=>{if(PrivacyConsent.IsValidPolicyUrl(config.privacyPolicyUrl))Application.OpenURL(config.privacyPolicyUrl);});
   var underline=Rect("Underline",link.transform,new Vector2(0,2),new Vector2(0,7));underline.anchorMin=new Vector2(0,0);underline.anchorMax=new Vector2(1,0);underline.pivot=new Vector2(.5f,0);
   var underlineImage=underline.gameObject.AddComponent<Image>();underlineImage.color=Color.blue;underlineImage.raycastTarget=false;
   var suffix=Label("PrivacySuffix",body,config.suffix,new Vector2(834,132),new Vector2(0,-64),54);
   suffix.rectTransform.anchorMin=suffix.rectTransform.anchorMax=new Vector2(0,1);suffix.rectTransform.pivot=new Vector2(0,1);suffix.rectTransform.anchoredPosition=new Vector2(0,-64);

   var divider=Rect("Divider",panel,new Vector2(930,1),new Vector2(0,-43));var dividerImage=divider.gameObject.AddComponent<Image>();dividerImage.color=new Color(.84f,.84f,.84f);dividerImage.raycastTarget=false;
   var buttonRect=Rect("PrivacyContinue",panel,new Vector2(930,161),new Vector2(0,-124.5f));
   var buttonImage=buttonRect.gameObject.AddComponent<Image>();buttonImage.color=new Color(.96f,.96f,.96f);
   var button=buttonRect.gameObject.AddComponent<Button>();button.targetGraphic=buttonImage;
   var caption=Label("ContinueLabel",buttonRect,config.continueText,new Vector2(900,100),Vector2.zero,44);caption.alignment=TextAnchor.MiddleCenter;
   bool completed=false;
   button.onClick.AddListener(()=>{if(completed)return;completed=true;button.interactable=false;onContinue();if(Application.isPlaying)UnityEngine.Object.Destroy(loading);else UnityEngine.Object.DestroyImmediate(loading);});
   return loading;
  }
  static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position){
   var go=new GameObject(name,typeof(RectTransform));var rt=(RectTransform)go.transform;rt.SetParent(parent,false);rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.sizeDelta=size;rt.anchoredPosition=position;return rt;
  }
  static Text Label(string name,Transform parent,string value,Vector2 size,Vector2 position,int fontSize){
   var rt=Rect(name,parent,size,position);var text=rt.gameObject.AddComponent<Text>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=fontSize;text.color=Color.black;text.alignment=TextAnchor.UpperLeft;text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;text.text=value;return text;
  }
 }
}
