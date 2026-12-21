using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace Abyss
{
    // Design units are independent of the window aspect and the URP quality scale.
    public sealed class Ink : IDisposable
    {
        public const TextAnchor C=TextAnchor.MiddleCenter,L=TextAnchor.MiddleLeft,R=TextAnchor.MiddleRight;
        public static readonly Color
            gold=ConvertSpace.Hex("ffc86d"),cream=ConvertSpace.Hex("ffebc4"),honey=ConvertSpace.Hex("ffdb90"),
            faint=ConvertSpace.Hex("bd9f86"),red=ConvertSpace.Hex("ff5951"),aqua=ConvertSpace.Hex("72ffe0"),
            brass=ConvertSpace.Hex("936039"),plum=ConvertSpace.Hex("24141f"),night=ConvertSpace.Hex("130e18"),
            brown=ConvertSpace.Hex("482531"),milk=ConvertSpace.Hex("fff6df");
        public static Color A(Color c,float a){c.a*=Mathf.Clamp01(a);return c;}
        readonly GameApp game;
        readonly Canvas canvas;
        readonly Font face,title,number;
        sealed class Node
        {
            public RectTransform area;
            public Text text;
            public Shadow shadow;
            public Stamp stamp;
            public GameObject word,shape;
            public bool active;
        }
        readonly List<Node> pool=new List<Node>();
        int used,visible;
        Vector2? hover,priorHover;
        float scale;
        public float W,H,MX,MY,Scroll;
        public float X=>W*.5f;
        public float Y=>H*.5f;
        public bool pressed,down,release,secondary,available;
#if ABYSS_QA
        readonly Camera top;
#endif
        public Font Title=>title;
        public Font Face=>face;
        public Font Digits=>number;
        public float Alpha=1;
        public Ink(GameApp app)
        {
            game=app;
            app.Stage.eye.cullingMask&=~((1<<5)|(1<<29));
            var go=new GameObject("Интерфейс",typeof(RectTransform),typeof(Canvas));
            go.layer=5;
            go.transform.SetParent(app.transform,false);
            canvas=go.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
#if ABYSS_QA
            // A hidden window has no presentable swapchain. Capture both layers into the same target.
            if(game.IsQA)
            {
                var rig=new GameObject("Камера съёмки интерфейса",typeof(Camera));
                top=rig.GetComponent<Camera>();top.enabled=false;
                top.transform.SetParent(app.transform,false);
                var view=top.GetUniversalAdditionalCameraData();
                view.renderPostProcessing=false;
                view.renderShadows=false;
                top.allowHDR=false;top.allowMSAA=false;
                top.cullingMask=1<<5;top.nearClipPlane=.1f;top.farClipPlane=4;top.orthographic=true;
                top.clearFlags=CameraClearFlags.SolidColor;
                top.backgroundColor=Color.black;
                canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=top;
                canvas.transform.localPosition=Vector3.forward;
            }
#endif
            canvas.pixelPerfect=false;
            Font Choose(params string[] family)
            {
                var f=Font.CreateDynamicFontFromOSFont(family,22);
                return f?f:game.Art.font;
            }
            face=Choose("Trebuchet MS","Segoe UI","Arial");
            title=Choose("Georgia","Cambria","Times New Roman");
            number=Choose("Arial Narrow","Bahnschrift","Arial");
        }
        public void Dispose()
        {
            foreach(var font in new[]{face,title,number})if(font && font!=game.Art.font)Object.Destroy(font);
        }
        public void Start(bool input,float hud=1)
        {
            used=0;Alpha=1;hover=null;
            int width=Screen.width,height=Screen.height;
#if ABYSS_QA
            if(top && game.Stage.eye.targetTexture)
            {
                var scene=game.Stage.eye.targetTexture;
                width=scene.width;height=scene.height;
            }
#endif
            scale=Mathf.Min(width/1280f,height/720f)*hud;
            W=width/scale;H=height/scale;
            canvas.scaleFactor=scale;
#if ABYSS_QA
            if(top)
            {
                top.orthographicSize=H*.005f;
                top.aspect=W/H;
                var area=(RectTransform)canvas.transform;
                area.sizeDelta=new Vector2(W,H);
                area.localScale=new Vector3(.01f,.01f,.01f);
            }
#endif
            available=input;
            var m=Mouse.current;
            MX=MY=-10000;pressed=down=release=secondary=false;Scroll=0;
            if(m==null || !input || game.IsQA)return;
            var p=m.position.ReadValue();
            MX=p.x/scale;MY=H-p.y/scale;
            pressed=m.leftButton.wasPressedThisFrame;down=m.leftButton.isPressed;
            release=m.leftButton.wasReleasedThisFrame;
            secondary=m.rightButton.wasPressedThisFrame;
            Scroll=Mathf.Clamp(m.scroll.y.ReadValue(),-1,1);
        }
        public void Finish()
        {
            if(hover.HasValue && hover!=priorHover)game.LocalSound(new Core.Pulse{name="hover"});
            priorHover=hover;
            for(int i=used;i<visible;i++){pool[i].area.gameObject.SetActive(false);pool[i].active=false;}
            visible=used;
        }
#if ABYSS_QA
        public void TraceImage(RenderTexture rt)
        {
            if(used==0)return;
            top.targetTexture=rt;
            top.Render();
            top.targetTexture=null;
        }
#endif
        Node Use(float x,float y,float w,float h,bool type,float angle)
        {
            if(used==pool.Count)
            {
                var root=new GameObject("Слой "+used,typeof(RectTransform));
                root.layer=5;
                RectTransform box=(RectTransform)root.transform;
                box.SetParent(canvas.transform,false);
                box.anchorMin=box.anchorMax=Vector2.up;
                pool.Add(new Node{area=box,active=true});
            }
            Node n=pool[used++];
            if(!n.active){n.area.gameObject.SetActive(true);n.active=true;}
            if((type && !n.word) || (!type && !n.shape))
            {
                var go=new GameObject(type?"Строка":"Рисунок",typeof(RectTransform),typeof(CanvasRenderer));
                go.layer=5;
                var rect=(RectTransform)go.transform;
                rect.SetParent(n.area,false);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
                rect.offsetMin=rect.offsetMax=Vector2.zero;
                if(type)
                {
                    n.word=go;n.text=go.AddComponent<Text>();
                    n.text.raycastTarget=false;n.text.supportRichText=false;
                    n.text.horizontalOverflow=HorizontalWrapMode.Overflow;
                    n.text.verticalOverflow=VerticalWrapMode.Overflow;
                    n.text.alignByGeometry=false;
                    n.shadow=go.AddComponent<Shadow>();
                    n.shadow.effectDistance=new Vector2(1.2f,-1.7f);
                    n.shadow.effectColor=new Color(.014f,.004f,.02f,.95f);
                }
                else{n.shape=go;n.stamp=go.AddComponent<Stamp>();n.stamp.raycastTarget=false;}
            }
            if(n.word && n.word.activeSelf!=type)n.word.SetActive(type);
            if(n.shape && n.shape.activeSelf==type)n.shape.SetActive(!type);
            Vector2 size=new Vector2(w,h),pos=new Vector2(x+w*.5f,-y-h*.5f);
            if(n.area.sizeDelta!=size)n.area.sizeDelta=size;
            if(n.area.anchoredPosition!=pos)n.area.anchoredPosition=pos;
            var rot=Quaternion.Euler(0,0,-angle);
            if(n.area.localRotation!=rot)n.area.localRotation=rot;
            return n;
        }
        public bool Over(float x,float y,float w,float h)=>available && MX>=x && MX<x+w && MY>=y && MY<y+h;
        public bool Click(float x,float y,float w,float h,bool audible=true)
        {
            if(!pressed || !Over(x,y,w,h))return false;
            pressed=false;
            if(audible)game.LocalSound(new Core.Pulse{name="click"});
            return true;
        }
        public void Text(string s,float x,float y,float w,float h,int size,Color c,TextAnchor anchor=C,bool bold=true,
            Font font=null,bool italic=false,bool shadow=true,float angle=0,bool shrink=false)
        {
            if(string.IsNullOrEmpty(s) || c.a<=0 || Alpha<=0)return;
            var n=Use(x,y,w,h,true,angle);
            var t=n.text;
            if(n.shadow.enabled!=shadow)n.shadow.enabled=shadow;
            t.font=font?font:face;
            t.fontStyle=italic?(bold?FontStyle.BoldAndItalic:FontStyle.Italic):(bold?FontStyle.Bold:FontStyle.Normal);
            t.fontSize=size;
            t.resizeTextForBestFit=shrink;
            t.horizontalOverflow=shrink?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow;
            if(shrink){t.resizeTextMinSize=10;t.resizeTextMaxSize=size;t.verticalOverflow=VerticalWrapMode.Truncate;}
            else t.verticalOverflow=VerticalWrapMode.Overflow;
            t.alignment=anchor;t.color=A(c,Alpha);t.text=s;
        }
        public void Rect(float x,float y,float w,float h,Color c,float angle=0,Color? bottom=null)
        {
            if(w<=0||h<=0||c.a<=0 && !bottom.HasValue)return;
            Use(x,y,w,h,false,angle).stamp.Set(Stamp.Kind.Tile,null,default,A(c,Alpha),A(bottom??c,Alpha),0,0,1,0);
        }
        public void Img(Texture tex,float x,float y,float w,float h,Color? tint=null,Rect? uv=null,float angle=0)
        {
            if(!tex)return;
            Color c=A(tint??Color.white,Alpha);
            Use(x,y,w,h,false,angle).stamp.Set(Stamp.Kind.Tile,tex,uv??new Rect(0,0,1,1),c,c,0,0,1,0);
        }
        public void Icon(int index,float cx,float cy,float size,Color? c=null)
        {
            int u=index%5,v=4-index/5;
            Img(game.Art.icons,cx-size*.5f,cy-size*.5f,size,size,c,new Rect(.2f*u+.003f,.2f*v+.003f,.194f,.194f));
        }
        public void Frame(float x,float y,float w,float h,Color stroke,Color center,float corner=6,float thickness=2)
        {
            if(w<=0 || h<=0)return;
            Use(x,y,w,h,false,0).stamp.Set(Stamp.Kind.Frame,null,default,A(stroke,Alpha),A(center,Alpha),corner,thickness,1,0);
        }
        public void Triangle(float cx,float cy,float w,float h,float angle,Color c)=>
            Use(cx-w*.5f,cy-h*.5f,w,h,false,angle).stamp.Set(Stamp.Kind.Triangle,null,default,A(c,Alpha),default,0,0,1,0);
        public void Ring(float cx,float cy,float radius,float thickness,Color c,float amount=1,float angle=0,Color? inner=null)
        {
            if(radius<=0 || amount<=0)return;
            Use(cx-radius,cy-radius,radius*2,radius*2,false,0).stamp.Set(Stamp.Kind.Ring,null,default,
                A(c,Alpha),A(inner??c,Alpha),0,thickness,Mathf.Min(amount,1),angle);
        }
        public void Disc(float cx,float cy,float r,Color c)=>Ring(cx,cy,r,r,c);
        public void Line(float ax,float ay,float bx,float by,float thickness,Color c)
        {
            float dx=bx-ax,dy=by-ay,d=Mathf.Sqrt(dx*dx+dy*dy);
            Rect((ax+bx-d)*.5f,(ay+by-thickness)*.5f,d,thickness,c,Mathf.Atan2(dy,dx)*Mathf.Rad2Deg);
        }
        public void Separator(float x,float cy,float w,Color? color=null)
        {
            var c=color??brass;
            Rect(x,cy-1,w*.5f-9,1.5f,c);Rect(x+w*.5f+9,cy-1,w*.5f-9,1.5f,c);
            Rect(x+w*.5f-3,cy-3,6,6,gold,45);
            Rect(x+1,cy-2,4,4,c,45);Rect(x+w-4,cy-2,4,4,c,45);
        }
        public bool Button(string label,float x,float y,float w,float h,bool hot=false,bool enabled=true,int size=20)
        {
            bool over=enabled && Over(x,y,w,h);
            if(over)hover=new Vector2(x,y);
            var rim=over?cream:hot?gold:brass;
            float a=Alpha;if(!enabled)Alpha*=.54f;
            Frame(x,y+3,w,h,A(night,.84f),A(night,.86f),8);
            Frame(x,y,w,h,rim,over?ConvertSpace.Hex("754032"):hot?ConvertSpace.Hex("693228"):brown,8,2);
            if((over||hot) && w>34+label.Length*size*.61f)
            {
                Rect(x+10,y+h*.5f-2.5f,5,5,rim,45);
                Rect(x+w-15,y+h*.5f-2.5f,5,5,rim,45);
            }
            Text(label,x+7,y,w-14,h,size,over?milk:hot?honey:cream,C,true,null,false,true,0,true);
            Alpha=a;
            return enabled && Click(x,y,w,h);
        }
        public void KeyChip(string name,float cx,float cy,float width=36,bool active=false)
        {
            Frame(cx-width*.5f,cy-13,width,27,active?cream:brass,A(plum,.94f),4,1.5f);
            Text(name,cx-width*.5f+2,cy-14,width-4,27,16,active?gold:cream,C,true,null,false,true,0,true);
        }
    }
}
