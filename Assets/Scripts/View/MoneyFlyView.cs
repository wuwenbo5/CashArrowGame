using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace ArrowReplica {
 // Screen-space UI effects live outside the board's RectMask2D and never receive input.
 public class MoneyFlyView:MonoBehaviour {
  public const int MoneyCount=7;
  public const float ScatterDuration=.35f,FlyDuration=.55f,TextDuration=2f;
  public bool Paused;
  public int Started{get;private set;}
  public int Completed{get;private set;}
  public int ActiveCount=>bursts.Count;
  public int ActiveCoins{get{int count=0;foreach(var b in bursts)foreach(var c in b.coins)if(c.gameObject.activeSelf)count++;return count;}}
  public bool Idle=>bursts.Count==0;
  public float LastArrivalError{get;private set;}
  public bool HasMoved{get;private set;}
  class Burst {public float age;public Vector2 origin;public RectTransform target;public RectTransform[] coins;public Vector2[] scattered;public Text label;public bool arrived;}
  readonly List<Burst> bursts=new List<Burst>();
  OriginalUi ui;RectTransform layer,pulseTarget;Vector3 pulseScale;float pulseAge=-1;
  public void Initialize(OriginalUi original){ui=original;layer=(RectTransform)transform;}
  Vector2 Local(Vector3 world)=>layer.InverseTransformPoint(world);
  public void Play(Vector3 worldOrigin,RectTransform target,float reward){
   if(reward<=0||!target)return;
   var b=new Burst{origin=Local(worldOrigin),target=target,coins=new RectTransform[MoneyCount],scattered=new Vector2[MoneyCount]};
   var r=layer.rect;b.origin=new Vector2(Mathf.Clamp(b.origin.x,r.xMin+230,r.xMax-230),Mathf.Clamp(b.origin.y,r.yMin+150,r.yMax-150));
   for(int i=0;i<MoneyCount;i++){
    var go=new GameObject("FlyingMoney",typeof(RectTransform),typeof(Image));var rt=(RectTransform)go.transform;rt.SetParent(layer,false);rt.sizeDelta=new Vector2(80,80);rt.anchoredPosition=b.origin;var im=go.GetComponent<Image>();im.sprite=ui.Sprite("31ea4fcce798a2f4b896a050b767cfa7_2");im.preserveAspect=true;im.raycastTarget=false;
    float angle=(i*360f/MoneyCount+Started*31)*Mathf.Deg2Rad;b.scattered[i]=b.origin+new Vector2(Mathf.Cos(angle)*180,Mathf.Sin(angle)*120);b.coins[i]=rt;
   }
   var textGo=new GameObject("ArrowReward",typeof(RectTransform),typeof(Text),typeof(Outline));textGo.transform.SetParent(layer,false);var tx=textGo.GetComponent<Text>();tx.font=ui.Font;CountryMoney.Set(tx,"+"+CountryMoney.Coins(reward));tx.fontSize=50;tx.alignment=TextAnchor.MiddleCenter;tx.color=new Color(1,.67869f,.2f);tx.raycastTarget=false;tx.horizontalOverflow=HorizontalWrapMode.Overflow;tx.verticalOverflow=VerticalWrapMode.Overflow;tx.rectTransform.sizeDelta=new Vector2(300,85);tx.rectTransform.anchoredPosition=b.origin+new Vector2(50,-20);var outline=textGo.GetComponent<Outline>();outline.effectColor=new Color(.3f,.12f,.04f);outline.effectDistance=new Vector2(2,-2);b.label=tx;bursts.Add(b);Started++;
  }
  void Update(){if(Paused)return;float dt=Time.deltaTime;
   for(int j=bursts.Count-1;j>=0;j--){var b=bursts[j];b.age+=dt;if(!b.target){DestroyBurst(b);bursts.RemoveAt(j);continue;}Vector2 end=Local(b.target.position);
    for(int i=0;i<b.coins.Length;i++){
     float t=b.age;Vector2 pos;float scale;
     if(t<ScatterDuration){float u=1-Mathf.Pow(1-t/ScatterDuration,3);pos=Vector2.Lerp(b.origin,b.scattered[i],u);scale=Mathf.Lerp(.35f,1,u);}
     else{float u=Mathf.Clamp01((t-ScatterDuration)/FlyDuration);pos=Vector2.Lerp(b.scattered[i],end,u*u);scale=Mathf.Lerp(1,.45f,u);}
     b.coins[i].anchoredPosition=pos;b.coins[i].localScale=Vector3.one*scale;
     if(Vector2.Distance(pos,b.origin)>5)HasMoved=true;
     if(t>=ScatterDuration+FlyDuration)b.coins[i].gameObject.SetActive(false);
    }
    if(!b.arrived&&b.age>=ScatterDuration+FlyDuration){b.arrived=true;LastArrivalError=Vector2.Distance(b.coins[0].anchoredPosition,end);Pulse(b.target);}
    float textT=Mathf.Clamp01(b.age/TextDuration);b.label.rectTransform.anchoredPosition=b.origin+new Vector2(50,-20+100*textT);var color=b.label.color;color.a=1-Mathf.Clamp01((textT-.65f)/.35f);b.label.color=color;
    if(b.age>=TextDuration){DestroyBurst(b);bursts.RemoveAt(j);Completed++;}
   }
   if(pulseTarget&&pulseAge>=0){pulseAge+=dt;float u=Mathf.Clamp01(pulseAge/.36f);pulseTarget.localScale=pulseScale*(1+.18f*Mathf.Sin(u*Mathf.PI));if(u>=1){pulseTarget.localScale=pulseScale;pulseTarget=null;pulseAge=-1;}}
  }
  void Pulse(RectTransform target){RestorePulse();pulseTarget=target;pulseScale=target.localScale;pulseAge=0;}
  void RestorePulse(){if(pulseTarget)pulseTarget.localScale=pulseScale;pulseTarget=null;pulseAge=-1;}
  static void DestroyBurst(Burst b){foreach(var c in b.coins)if(c){c.gameObject.SetActive(false);Object.Destroy(c.gameObject);}if(b.label){b.label.gameObject.SetActive(false);Object.Destroy(b.label.gameObject);}}
  public void Clear(){foreach(var b in bursts)DestroyBurst(b);bursts.Clear();RestorePulse();}
  void OnDisable(){Clear();}
 }
}
