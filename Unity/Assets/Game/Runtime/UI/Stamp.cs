using System;
using UnityEngine;
using UnityEngine.UI;

namespace Abyss
{
    // One retained graphic can draw a textured sprite, a cut brass rim or a progress arc.
    public sealed class Stamp : MaskableGraphic
    {
        public enum Kind { Tile, Frame, Ring, Triangle }
        Kind kind;
        Texture source;
        Rect uv;
        Color inside;
        float cut,border,amount,angle;
        public override Texture mainTexture=>source?source:Texture2D.whiteTexture;
        public void Set(Kind type,Texture tex,Rect region,Color c,Color inner,float corner,float width,float value,float start)
        {
            if(kind==type && tex==source && color==c && uv==region && inside==inner && cut==corner && border==width &&
                amount==value && angle==start)return;
            color=c;
            if(source!=tex){source=tex;SetMaterialDirty();}
            kind=type;uv=region;inside=inner;cut=corner;border=width;amount=value;angle=start;
            SetVerticesDirty();
        }
        void Add(VertexHelper g,float x,float y,Color c,float u=0,float v=0) =>
            g.AddVert(new Vector3(x,y),c,new Vector2(u,v));
        void Segment(VertexHelper g,int i,int j)
        {
            g.AddTriangle(i,j,i+1);g.AddTriangle(j,j+1,i+1);
        }
        protected override void OnPopulateMesh(VertexHelper g)
        {
            g.Clear();
            var rect=rectTransform.rect;
            float x=rect.xMin,y=rect.yMin,w=rect.width,h=rect.height;
            if(w<=0||h<=0)return;
            if(kind==Kind.Tile)
            {
                Add(g,x,y,inside,uv.xMin,uv.yMin);Add(g,x,y+h,color,uv.xMin,uv.yMax);
                Add(g,x+w,y,inside,uv.xMax,uv.yMin);Add(g,x+w,y+h,color,uv.xMax,uv.yMax);
                Segment(g,0,2);return;
            }
            if(kind==Kind.Triangle)
            {
                Add(g,x,y,color);Add(g,x+w*.5f,y+h,color);Add(g,x+w,y,color);g.AddTriangle(0,1,2);return;
            }
            var center=rect.center;
            if(kind==Kind.Ring)
            {
                float radius=Mathf.Min(w,h)*.5f,r2=Mathf.Max(0,radius-border);
                if(amount<.00001f)return;
                int count=Mathf.Max(3,Mathf.CeilToInt(Mathf.Min(1,amount)*84));
                for(int i=0;i<=count;i++)
                {
                    float t=(angle+360*amount*i/count)*Mathf.Deg2Rad;
                    float a=Mathf.Sin(t),b=Mathf.Cos(t);
                    Add(g,center.x+radius*a,center.y+radius*b,color);
                    Add(g,center.x+r2*a,center.y+r2*b,inside);
                    if(i>0)Segment(g,i*2-2,i*2);
                }
                return;
            }
            float thickness=Mathf.Min(border,Mathf.Min(w,h)*.5f);
            float k=Mathf.Clamp(cut,0,Mathf.Min(w,h)*.5f);
            float m=Mathf.Max(0,k-.59f*thickness);
            Color top=color,low=Color.Lerp(color,new Color(.16f,.052f,.13f,color.a),.46f);
            for(int i=0;i<8;i++)
            {
                bool left=i<=2||i==7,lower=i==0||i>=5;
                bool edge=i<=1||i==4||i==5;
                float px=left?x:x+w,py=lower?y:y+h,sx=left?1:-1,sy=lower?1:-1;
                float dx=edge?0:1,dy=edge?1:0;
                Color rim=i switch {1 or 2 or 3=>top,0 or 4=>Color.Lerp(top,low,.5f),_=>low};
                Add(g,px+k*dx*sx,py+k*dy*sy,rim);
                Add(g,px+(thickness+m*dx)*sx,py+(thickness+m*dy)*sy,rim);
                if(i>0)Segment(g,i*2-2,i*2);
            }
            Segment(g,14,0);
            if(inside.a<.0001f)return;
            Add(g,center.x,center.y,inside);
            for(int i=0;i<8;i++)
            {
                UIVertex v=default;g.PopulateUIVertex(ref v,2*i+1);
                var tint=inside;
                if(i==0||i>=5)tint=Color.Lerp(inside,new Color(.013f,.004f,.041f,inside.a),.36f);
                else tint=Color.Lerp(inside,color,.065f);
                tint.a=inside.a;
                Add(g,v.position.x,v.position.y,tint);
                g.AddTriangle(16,17+i,17+(i+1)%8);
            }
        }
    }
}
