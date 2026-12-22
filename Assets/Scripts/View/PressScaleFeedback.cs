using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArrowReplica {
    /// <summary>Micro-interaction for the Withdraw back button: press = 0.94 scale, release = restore.</summary>
    public class PressScaleFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler {
        public float pressedScale = .94f;
        public Image image;
        public Sprite normalSprite, pressedSprite;
        Vector3 restScale;
        bool held;

        void Awake() { restScale = transform.localScale; }

        public void OnPointerDown(PointerEventData eventData) {
            held = true;
            transform.localScale = restScale * pressedScale;
            if (image && pressedSprite) image.sprite = pressedSprite;
        }
        public void OnPointerUp(PointerEventData eventData) { Restore(); }
        public void OnPointerExit(PointerEventData eventData) { Restore(); }
        void OnDisable() { Restore(); }
        void Restore() {
            if (!held) return;
            held = false;
            transform.localScale = restScale;
            if (image && normalSprite) image.sprite = normalSprite;
        }
    }
}
