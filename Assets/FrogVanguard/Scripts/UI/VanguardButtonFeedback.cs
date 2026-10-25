using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EmeraldFalls
{
    /// <summary>Visible keyboard focus uses the same treatment as pointer hover.</summary>
    public sealed class VanguardButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Graphic accent;
        public RectTransform face;
        public Color normal = new Color(.28f, .62f, .47f, .4f), focused = new Color(.98f, .83f, .43f, 1);
        bool hovered, selected, pressed;
        float scale = 1;
        Selectable selectable;
        void Awake() { selectable = GetComponent<Selectable>(); }
        void OnEnable() { pressed = false; hovered = false; selected = false; scale = 1; }
        public void OnPointerEnter(PointerEventData e) { hovered = true; }
        public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }
        public void OnSelect(BaseEventData e) { selected = true; VanguardAudio.Play("UI", .16f, true); }
        public void OnDeselect(BaseEventData e) { selected = false; pressed = false; }
        public void OnPointerDown(PointerEventData e) { pressed = true; }
        public void OnPointerUp(PointerEventData e) { pressed = false; }
        void Update()
        {
            bool available = selectable && selectable.IsInteractable();
            float target = available ? pressed ? .975f : hovered || selected ? 1.018f : 1 : 1;
            scale = Mathf.Lerp(scale, target, 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
            if (face) face.localScale = Vector3.one * scale;
            if (accent) accent.color = !available ? new Color(.25f, .29f, .28f, .3f) : hovered || selected ? focused : normal;
        }
    }
}
