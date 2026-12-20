using UnityEngine;
using UnityEngine.UI;

namespace Abyss
{
    // One world-space label is measured in metres and can be occluded normally by scenery.
    public sealed class Lettering
    {
        public readonly Transform root;
        readonly Text text;
        readonly int height;
        public Lettering(Font family,Transform parent,Vector3 position,Quaternion orientation,float w,float h,
            TextAnchor align=TextAnchor.MiddleCenter,int pixels=72,bool outline=true)
        {
            var obj=new GameObject("Надпись",typeof(RectTransform),typeof(Canvas));
            root=obj.transform;root.SetParent(parent,false);
            root.localPosition=position;root.localRotation=orientation;
            height=pixels;
            root.localScale=Vector3.one*h/pixels;
            var canvas=obj.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
            ((RectTransform)root).sizeDelta=new Vector2(w/h*pixels,pixels);
            var phrase=new GameObject("Текст",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));
            var area=(RectTransform)phrase.transform;
            area.SetParent(root,false);area.anchorMin=Vector2.zero;area.anchorMax=Vector2.one;
            area.offsetMin=area.offsetMax=Vector2.zero;
            text=phrase.GetComponent<Text>();text.font=family;
            text.fontSize=height-6;text.fontStyle=FontStyle.Bold;
            text.alignment=align;text.raycastTarget=false;text.supportRichText=false;
            text.resizeTextForBestFit=true;text.resizeTextMaxSize=height-6;
            text.resizeTextMinSize=12;
            if(outline)
            {
                var shade=phrase.AddComponent<Shadow>();shade.effectColor=new Color(.017f,.008f,.026f,.95f);
                shade.effectDistance=new Vector2(1.7f,-3.3f);
            }
        }
        public string Value=>text.text;
        public void Set(string line,Color c)
        {
            if(text.text!=line)text.text=line;
            if(text.color!=c)text.color=c;
        }
        public void Active(bool value)
        {
            if(root.gameObject.activeSelf!=value)root.gameObject.SetActive(value);
        }
    }
}
