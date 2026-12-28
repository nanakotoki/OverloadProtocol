using System;
using UnityEngine;
using UnityEngine.UI;

namespace Overload.Presentation
{
    public sealed class UiFactory
    {
        readonly Font font;
        public readonly RectTransform Root;

        public UiFactory(Camera camera, Font font)
        {
            this.font = font;
            var go = new GameObject("Overload HUD",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            Root = (RectTransform)go.transform;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            canvas.sortingOrder = 100;
            Root.sizeDelta = new Vector2(1280,720);
            Root.localScale = Vector3.one * .01f;
            Root.SetParent(camera.transform,false);
            Root.localPosition = new Vector3(0,0,5);
        }

        // Center anchors. All view coordinates are measured from the top left.
        static RectTransform Box(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rect.SetParent(parent,false);
            rect.sizeDelta = new Vector2(w,h);
            rect.anchoredPosition = new Vector2(x-640,360-y);
            return rect;
        }

        public Image Plate(float x,float y,float w,float h,Color color,Sprite sprite=null,Transform parent=null)
        {
            var img = Box("Panel",parent?parent:Root,x,y,w,h).gameObject.AddComponent<Image>();
            img.color=color;
            img.raycastTarget=false;
            img.sprite=sprite;
            return img;
        }
        public Text Label(string value, float x,float y,float w,float h,int size,Color color,
            TextAnchor anchor=TextAnchor.MiddleCenter, Transform parent=null)
        {
            var text = Box(value,parent?parent:Root,x,y,w,h).gameObject.AddComponent<Text>();
            text.font=font;
            text.fontSize=size;
            text.color=color;
            text.alignment=anchor;
            text.text=value;
            text.raycastTarget=false;
            text.supportRichText=false;
            return text;
        }

        public Text Click(string value,float x,float y,float w,float h,Action action,Transform parent=null)
        {
            var plate=Plate(x,y,w,h,ProceduralSprites.Hex("#183044"),null,parent);
            plate.raycastTarget=true;
            var button=plate.gameObject.AddComponent<Button>();
            button.targetGraphic=plate;
            button.navigation=new Navigation { mode=Navigation.Mode.None };
            button.onClick.AddListener(()=>action());
            return Label(value,x,y,w,h,16,Color.white,TextAnchor.MiddleCenter,parent);
        }
    }
}
