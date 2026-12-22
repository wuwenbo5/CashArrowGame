using UnityEngine;
using UnityEngine.UI;
namespace ArrowReplica {
 public class FirstLevelTutorial:MonoBehaviour {
  GameObject hand;
  TutorialHandGraphic handAnimation;
  public bool HandVisible=>gameObject.activeInHierarchy&&hand&&hand.activeSelf;
  public static FirstLevelTutorial Create(OriginalUi ui,Transform parent){
   var panel=ui.Build("uitutorialpanel",parent);
   panel.transform.SetAsLastSibling();
   var tutorial=panel.AddComponent<FirstLevelTutorial>();
   tutorial.hand=OriginalUi.Find(panel.transform,"m_goGuide").gameObject;
   tutorial.handAnimation=tutorial.hand.AddComponent<TutorialHandGraphic>();tutorial.handAnimation.Initialize();
   // Both the hand and banner let the existing game receive pointer events.
   foreach(var graphic in panel.GetComponentsInChildren<Graphic>(true))graphic.raycastTarget=false;
   panel.SetActive(false);return tutorial;
  }
  public void EnterLevel(int stage){gameObject.SetActive(stage==1);hand.SetActive(stage==1);if(stage==1)handAnimation.ResetAnimation();}
  public void ArrowPressed(){if(gameObject.activeSelf)hand.SetActive(false);}
 }
}
