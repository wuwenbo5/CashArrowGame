using System;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
 public class MainBroadcast:MonoBehaviour {
  readonly System.Random random=new System.Random();
  readonly BroadcastClock clock=new BroadcastClock();
  Text label;
  RectTransform textRect;
  GameObject[] avatars;
  BroadcastTables tables;
  Vector2 home;
  float distance;
  string language;
  bool initialized;
  public string CurrentMessage=>label?label.text:"";
  public int MessageCount{get;private set;}

  public void Initialize(GameObject main,string selectedLanguage){
   label=OriginalUi.Find(main.transform,"m_textBroadcastText").GetComponent<Text>();
   textRect=label.rectTransform;
   var background=OriginalUi.Find(main.transform,"m_imgBroadcastBg").GetComponent<Image>();
   background.raycastTarget=false;
   if(!background.GetComponent<RectMask2D>())background.gameObject.AddComponent<RectMask2D>();
   // The exported text and background are siblings: place text under the intended mask.
   textRect.SetParent(background.transform,false);
   home=textRect.anchoredPosition;
   distance=Mathf.Max(textRect.rect.height+10,30);
   avatars=new GameObject[4];
   for(int i=0;i<avatars.Length;i++){
    var avatar=OriginalUi.Find(textRect,"m_imgT"+(i+1));avatars[i]=avatar?avatar.gameObject:null;
    if(avatar)foreach(var graphic in avatar.GetComponentsInChildren<Graphic>(true))graphic.raycastTarget=false;
   }
   tables=JsonUtility.FromJson<BroadcastTables>(Resources.Load<TextAsset>("Recovery/Data/tables").text);
   language=selectedLanguage;
   label.raycastTarget=false;label.supportRichText=true;
   clock.Reset();MessageCount=0;NextMessage();initialized=true;
  }
  void NextMessage(){
   string name=BroadcastRules.PickName(tables.RandomNames==null?null:tables.RandomNames.rows,random);
   int amount=BroadcastRules.Amounts[random.Next(BroadcastRules.Amounts.Length)];
   string template=BroadcastRules.Localized(tables,"commonText_Withdraw",language).Replace("${1}","{1}");
   CountryMoney.Set(label,string.Format(System.Globalization.CultureInfo.InvariantCulture,template,name,CountryMoney.Coins(amount)));
   label.resizeTextForBestFit=false;label.horizontalOverflow=HorizontalWrapMode.Overflow;label.verticalOverflow=VerticalWrapMode.Overflow;label.fontSize=30;
   Canvas.ForceUpdateCanvases();
   float width=textRect.rect.width,preferred=label.preferredWidth;
   if(preferred>width)label.fontSize=Mathf.Clamp(Mathf.FloorToInt(width/preferred*30),20,30);
   int selected=random.Next(avatars.Length);
   for(int i=0;i<avatars.Length;i++)if(avatars[i])avatars[i].SetActive(i==selected);
   MessageCount++;
  }
  void Update(){
   if(!initialized)return;
   int changes=clock.Advance(Time.unscaledDeltaTime);
   for(int i=0;i<changes;i++)NextMessage();
   textRect.anchoredPosition=home+Vector2.up*clock.Offset(distance);
  }
  void OnDestroy(){initialized=false;}
  public void RefreshCountry(){if(initialized)NextMessage();}
 }
}
