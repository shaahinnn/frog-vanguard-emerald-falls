using UnityEngine;
using UnityEngine.EventSystems;

namespace EmeraldFalls
{
    public sealed class VanguardTooltip : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
    {
        public VanguardMenuView view;
        public string caption;
        public void OnPointerEnter(PointerEventData data){if(view)view.ShowTooltip(caption);}
        public void OnPointerExit(PointerEventData data){if(view)view.HideTooltip();}
        void OnDisable(){if(view)view.HideTooltip();}
    }
}
