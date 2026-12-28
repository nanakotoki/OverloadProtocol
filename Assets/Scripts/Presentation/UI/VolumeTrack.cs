using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Overload.Presentation
{
    // The full rail is a fixed click target. +/- buttons and rail use the same 5% steps.
    public sealed class VolumeTrack : MonoBehaviour, IPointerClickHandler
    {
        public Action<int> Set;
        public void OnPointerClick(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left) return;
            var rect=(RectTransform)transform;
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,e.position,e.pressEventCamera,out var local))
                Set(5*Mathf.RoundToInt(20*Mathf.InverseLerp(rect.rect.xMin,rect.rect.xMax,local.x)));
        }
    }
}
