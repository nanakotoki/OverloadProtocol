using System;
using UnityEngine;
using Overload.Core;
using static UnityEngine.Mathf;

namespace Overload.Presentation
{
    // All art is generated once. Coordinates and sprite sizes are in logical pixels.
    public sealed class ProceduralSprites
    {
        public readonly Sprite Solid, Halo, Ring, Disc, Rotor, Cross, Ship, Bolt, Arrow;
        public readonly Transform Root;
        public readonly Sprite[] Items=WeaponSpriteFactory.MakeItems();
        public readonly Sprite[] Pilots=new Sprite[4];
        public readonly Sprite[] Enemies = new Sprite[8];
        public readonly Sprite Saw, Slash;
        public static Color Hex(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out Color c)) throw new ArgumentException(hex);
            return c;
        }
        public static Color Fade(Color c, float alpha) { c.a = Clamp01(alpha); return c; }
        public static Vector3 World(Vec2 p) => new Vector3(p.x, p.y, 0) * .01f;

        public ProceduralSprites(Transform root)
        {
            Root = root;
            Solid = Make("Plate", 4, 4, (x,y) => Color.white);
            Halo = Mask("Bloom", 128, (x,y,r,a) => Pow(Max(0, 1 - r), 3));
            Disc = Mask("Disk", 64, (x,y,r,a) => Clamp01((.94f - r) * 32));
            Ring = Mask("Ring", 256, (x,y,r,a) => Clamp01((.029f - Abs(r - .95f)) * 100));
            Rotor = Mask("Gimbal", 192, (x,y,r,a) =>
                Band(r,.90f,.046f) * Clamp01((Cos(4*a) + .62f)*30) +
                Band(r,.72f,.018f) * Clamp01((Cos(20*a) + .5f)*6));
            Cross = Mask("Scatter drone", 192, (x,y,r,a) => {
                float u = Max(Abs(x),Abs(y)), v = Min(Abs(x),Abs(y));
                float shell = Min(Min(.95f-u, .21f-v), Min(1.05f-u-v,u-.39f));
                float cut = Min(.13f-v, Min(u-.46f,.72f-u));
                return Clamp01(Min(shell,-cut)*70) + Band(r,.31f,.045f);
            });
            Ship = Mask("Volt", 192, (x,y,r,a) =>
                Band(r,.79f,.058f) * Clamp01((Cos(3*a)+.88f)*12) +
                Band(r,.55f,.038f) + Clamp01((.29f-r)*50) +
                Clamp01((.98f-r)*50)*Clamp01((r-.84f)*50)*Clamp01((.08f-Abs(y))*50));
            Pilots[0]=Ship;
            Pilots[1]=Mask("Bastion",192,(x,y,r,a)=>{
                float h=r*Cos(Repeat(a,PI/3)-PI/6)/Cos(PI/6);
                return Band(h,.82f,.12f)+Band(h,.55f,.036f)+Clamp01((.3f-h)*40);
            });
            Pilots[2]=Mask("Phantom",192,(x,y,r,a)=>{
                float d=Abs(x)*1.44f+Abs(y);
                return Band(d,.89f,.08f)+Band(d,.62f,.026f)+Clamp01((.39f-d)*45);
            });
            Pilots[3]=Mask("Experiment",192,(x,y,r,a)=>{
                float petal=Cos(a*3-r*3.2f);
                return Band(r,.26f,.06f)+Clamp01((petal-.07f)*20)*Clamp01((r-.38f)*44)*Clamp01((.95f-r)*50);
            });
            for(int i=0;i<8;i++)
            {
                int type=i;
                Enemies[i]=type==6 ? Cross : Mask("Enemy "+i,96,(x,y,r,a)=>{
                    if(type==4) return Band(r,.85f,.07f)+Band(r,.57f,.06f);
                    if(type==5) return Band(r,.7f+.18f*Cos(8*a),.12f);
                    if(type==7) return Max(Triangle(x+.27f,y),Triangle(x-.26f,y));
                    int sides=type==0?3:type==1?4:type==2?6:5;
                    float sector=2*PI/sides;
                    float d=r*Cos(Repeat(a,sector)-sector*.5f)/Cos(sector*.5f);
                    return Band(d,.78f,type==3?.19f:.105f)+Band(d,.42f,.05f);
                });
            }
            Saw=Mask("Saw",96,(x,y,r,a)=>Band(r,.72f+.14f*Sin(a*12),.11f)+Band(r,.42f,.08f));
            Slash=Mask("Slash",256,(x,y,r,a)=>Clamp01((1.222f-Abs(a))*8)*
                (Band(r,.92f,.038f)+.55f*Clamp01((.94f-r)*11)*Pow(r,5)));
            Bolt = Mask("Charge", 96, (x,y,r,a) => {
                float u = x - y*.52f;
                float upper = Min(y+.12f, Min(u+.31f, .17f-u-.18f*y));
                float lower = Min(.12f-y, Min(.31f-u, .17f+u+.18f*y));
                return Clamp01(Min(.93f-Abs(y),Max(upper,lower))*45);
            });
            Arrow = Mask("Vector", 96, (x,y,r,a) =>
                Clamp01(Min(.74f-x-Abs(y), x+.1f+Abs(y)*.44f)*40));
        }

        static float Triangle(float x,float y) =>
            Band(Max(-x-.24f,x*.5f+Abs(y)*.58f-.24f),0,.06f);
        static float Band(float value, float center, float width) => Clamp01((width-Abs(value-center))*72);
        static Sprite Mask(string name, int size, Func<float,float,float,float,float> fn) =>
            Make(name, size, size, (x,y) => {
                float u = (x+.5f)*2/size - 1, v = (y+.5f)*2/size - 1;
                return Fade(Color.white, fn(u,v,Sqrt(u*u+v*v),Atan2(v,u)));
            });

        public static Sprite Make(string name, int w, int h, Func<int,int,Color> pixel)
        {
            var tex = new Texture2D(w,h,TextureFormat.RGBA32,false) {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[w*h];
            for (int y=0; y<h; y++)
                for (int x=0; x<w; x++) pixels[y*w+x] = pixel(x,y);
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            var sprite = Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }

        public SpriteRenderer New(Sprite sprite, int order)
        {
            var sr = new GameObject(sprite.name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            sr.transform.SetParent(Root, false);
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }
        public static void Draw(SpriteRenderer sr, Vec2 center, float width, float height, Color tint, float angle=0)
        {
            if (width <= 0 || tint.a <= 0) { sr.enabled = false; return; }
            sr.enabled = true;
            sr.color = tint;
            sr.transform.SetPositionAndRotation(World(center),Quaternion.Euler(0,0,angle));
            sr.transform.localScale = new Vector3(width/sr.sprite.rect.width,height/sr.sprite.rect.height,1);
        }
        public static void Line(SpriteRenderer sr, Vec2 a, Vec2 b, float width, Color tint)
        {
            Vec2 d = b-a;
            Draw(sr,(a+b)*.5f,d.Length+1,width,tint,Atan2(d.y,d.x)*Rad2Deg);
        }
    }
}
