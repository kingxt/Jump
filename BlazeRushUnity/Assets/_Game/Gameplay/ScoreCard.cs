using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    // Compose at a fixed size independently of the device, safe area and active scene.
    public static class ScoreCard
    {
        public const int Width=1080, Height=1440;
        static readonly Color Ink=new Color32(15,12,40,255);
        static readonly Color Gold=new Color32(255,171,38,255);
        static readonly Color Cream=new Color32(255,251,217,255);

        internal static string Save(PanelText copy,int meters,bool weekly)
        {
            // Receivers can read attachments asynchronously after the chooser closes.
            string folder=Path.Combine(Application.temporaryCachePath,"score-cards");
            Directory.CreateDirectory(folder);
            var expiry=DateTime.UtcNow.AddDays(-1);
            foreach(var old in new DirectoryInfo(folder).EnumerateFiles("Cinderhop-*.jpg"))
                if(old.LastWriteTimeUtc<expiry) old.Delete();
            var path=Path.Combine(folder,$"Cinderhop-{meters}m-{Guid.NewGuid():N}.jpg");
            File.WriteAllBytes(path,Render(copy,meters,weekly));
            return path;
        }

        public static byte[] Render(PanelText copy,int meters,bool weekly)
        {
            var brand=Resources.Load<Material>("ShareBrand");
            if(!brand || !brand.shader.isSupported || !brand.GetTexture("_Art") || !brand.GetTexture("_Icon")) throw new InvalidOperationException("Missing share artwork");
            var font=Resources.Load<Font>(copy.boldFont);
            var digits=Resources.Load<Font>("BlazeDigits");
            var previous=RenderTexture.active;
            var target=RenderTexture.GetTemporary(Width,Height,0,RenderTextureFormat.ARGB32);
            var paint=new Material(brand);
            Texture2D image=null;
            GL.PushMatrix();
            try
            {
                RenderTexture.active=target;
                GL.LoadPixelMatrix(0,Width,Height,0);
                paint.SetPass(0);
                GL.Begin(GL.QUADS);
                Box(0,0,Width,Height,Color.white);
                GL.End();

                Line(paint,font,copy.gameTitle,150,638,646,111,.15f,Cream,Gold,7);
                Line(paint,font,copy.strapline,40,644,620,221,0,Cream,Cream,2);
                float label=Line(paint,font,weekly?copy.weekly:copy.height,49,550,540,1040,0,Cream,Cream,3);
                paint.SetTexture("_Atlas",Texture2D.whiteTexture);
                paint.SetPass(1);
                GL.Begin(GL.QUADS);
                float half=label*.5f+38;
                Box(540-half-120,1038,120,4,Gold);
                Box(540+half,1038,120,4,Gold);
                GL.End();
                Line(paint,digits,meters.ToString(CultureInfo.InvariantCulture)+" m",249,940,540,1197,0,Cream,Gold,8);
                Line(paint,font,copy.tagline,43,916,540,1355,0,Color.white,Color.white,0);
                image=new Texture2D(Width,Height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                return image.EncodeToJPG(94);
            }
            finally
            {
                GL.PopMatrix();
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
                Release(image);
                Release(paint);
            }
        }

        static void Release(UnityEngine.Object obj)
        {
            if(Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }

        static void Point(Vector2 uv,float x,float y)
        {
            GL.TexCoord2(uv.x,uv.y);
            GL.Vertex3(x,y,0);
        }

        static void Box(float x,float y,float w,float h,Color color)
        {
            GL.Color(color);
            Point(Vector2.zero,x,y);
            Point(Vector2.right,x+w,y);
            Point(Vector2.one,x+w,y+h);
            Point(Vector2.up,x,y+h);
        }

        // Center on visible ink, not the font's em box. Collect UVs after the final
        // size request because Unity can rebuild a dynamic atlas when the size changes.
        static float Line(Material paint,Font font,string text,int size,float limit,float cx,float cy,
            float lean,Color top,Color bottom,float stroke)
        {
            var glyphs=new CharacterInfo[text.Length];
            float left,right,low,high;
            while(true)
            {
                font.RequestCharactersInTexture(text,size,FontStyle.Normal);
                left=low=float.MaxValue; right=high=float.MinValue;
                float pen=0;
                for(int i=0;i<text.Length;i++)
                {
                    if(!font.GetCharacterInfo(text[i],out var g,size,FontStyle.Normal))
                        throw new InvalidOperationException("Missing share glyph: "+text[i]);
                    glyphs[i]=g;
                    if(g.glyphWidth>0)
                    {
                        left=Mathf.Min(left,pen+g.minX);
                        right=Mathf.Max(right,pen+g.maxX);
                        low=Mathf.Min(low,g.minY); high=Mathf.Max(high,g.maxY);
                    }
                    pen+=g.advance;
                }
                float width=right-left+(high-low)*lean;
                if(width<=limit || size<=12) break;
                size=Mathf.Max(12,Mathf.FloorToInt(size*limit/width));
            }
            paint.SetTexture("_Atlas",font.material.mainTexture);
            paint.SetPass(1);
            GL.Begin(GL.QUADS);
            void Draw(float dx,float dy,Color a,Color b)
            {
                float x=cx-(left+right)*.5f+dx;
                float baseline=cy+(low+high)*.5f+dy;
                foreach(var g in glyphs)
                {
                    if(g.glyphWidth>0)
                    {
                        float upper=x+lean*(g.maxY-(low+high)*.5f);
                        float lower=x+lean*(g.minY-(low+high)*.5f);
                        GL.Color(Color.Lerp(a,b,Mathf.InverseLerp(high,low,g.maxY)));
                        Point(g.uvTopLeft,upper+g.minX,baseline-g.maxY);
                        Point(g.uvTopRight,upper+g.maxX,baseline-g.maxY);
                        GL.Color(Color.Lerp(a,b,Mathf.InverseLerp(high,low,g.minY)));
                        Point(g.uvBottomRight,lower+g.maxX,baseline-g.minY);
                        Point(g.uvBottomLeft,lower+g.minX,baseline-g.minY);
                    }
                    x+=g.advance;
                }
            }
            if(stroke>0)
            {
                for(int k=0;k<16;k++)
                {
                    float a=k*Mathf.PI/8;
                    Draw(stroke*Mathf.Cos(a),stroke*(.75f+Mathf.Sin(a)),Ink,Ink);
                }
                if(stroke>4) Draw(0,stroke,new Color32(214,70,7,255),new Color32(158,40,8,255));
            }
            Draw(0,0,top,bottom);
            GL.End();
            return right-left;
        }
    }
}
