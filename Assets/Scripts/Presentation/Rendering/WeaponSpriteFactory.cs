using Overload.Core;
using UnityEngine;
using static UnityEngine.Mathf;
using static Overload.Presentation.ProceduralSprites;

namespace Overload.Presentation
{
    // Vector layers are scanned once per silhouette. A distance band around the
    // opaque hull provides tier trim independent of the weapon's elemental colour.
    public sealed partial class WeaponSpriteFactory
    {
        const int Size=128, N=Size*2;
        const byte Ink=1, Steel=2, Plate=3, Edge=4, White=5, Cool=6, Heat=7, Violet=8,
            Trim=9, Crimson=10, Indigo=11;
        readonly Sprite[,] sprites=new Sprite[10,4];
        static readonly Color[] tiers={Hex("#94A3B8"),Hex("#38BDF8"),Hex("#C084FC"),Hex("#FACC15")};
        public static Color Tier(int tier)=>tiers[tier-1];
        public Sprite Get(Gun gun,int tier)=>sprites[(int)gun,tier-1];

        public WeaponSpriteFactory()
        {
            var pen=new Painter();
            for(int gun=0;gun<10;gun++)
            {
                pen.Draw((Gun)gun);
                for(int tier=1;tier<=4;tier++)
                    sprites[gun,tier-1]=pen.Finish(((Gun)gun)+" T"+tier,tier);
            }
        }

        sealed partial class Painter
        {
            readonly byte[] pixels=new byte[N*N];
            readonly int[] distance=new int[N*N], cuts=new int[64];
            readonly Color32[] result=new Color32[Size*Size];
            readonly Color[] palette={Color.clear,Hex("#081324"),Hex("#294263"),Hex("#587596"),
                Hex("#B7D7E7"),Hex("#F2FFFF"),Hex("#22F8FF"),Hex("#FF7634"),Hex("#BB83FF"),
                Color.white,Hex("#FF405B"),Hex("#5C3AD4")};

            // Shape coordinates run from 0 to 128, with the barrel facing right.
            void Poly(byte c,params int[] xy)
            {
                int lo=128,hi=0;
                for(int i=1;i<xy.Length;i+=2) { lo=Min(lo,xy[i]); hi=Max(hi,xy[i]); }
                for(int row=Max(0,lo*2);row<Min(hi*2,N);row++)
                {
                    float y=(row+.5f)*.5f;
                    int n=0;
                    for(int i=0,j=xy.Length-2;i<xy.Length;j=i,i+=2)
                    {
                        float a=xy[j+1],b=xy[i+1];
                        if((a>y)==(b>y)) continue;
                        int x=Clamp(CeilToInt(2*(xy[j]+(y-a)*(xy[i]-xy[j])/(b-a))-.5f),0,N);
                        int k=n++;
                        while(k>0 && cuts[k-1]>x) { cuts[k]=cuts[k-1]; k--; }
                        cuts[k]=x;
                    }
                    for(int k=0;k<n;k+=2)
                        for(int x=cuts[k];x<cuts[k+1];x++) pixels[row*N+x]=c;
                }
            }

            void Pair(byte c,params int[] xy)
            {
                Poly(c,xy);
                for(int i=1;i<xy.Length;i+=2) xy[i]=128-xy[i];
                Poly(c,xy);
            }

            void Box(byte c,int x,int y,int w,int h)
            {
                for(int j=y*2;j<(y+h)*2;j++)
                    for(int i=x*2;i<(x+w)*2;i++) pixels[j*N+i]=c;
            }

            void Disc(byte c,int x,int y,int r)
            {
                for(int j=-2*r;j<2*r;j++)
                for(int i=-2*r;i<2*r;i++)
                    if((i+.5f)*(i+.5f)+(j+.5f)*(j+.5f)<4*r*r) pixels[(2*y+j)*N+2*x+i]=c;
            }

            void Socket(int x,int y,int r,byte color)
            {
                Disc(Ink,x,y,r);
                Disc(color,x,y,r-3);
                Disc(Ink,x,y,r-6);
                Disc(White,x,y,r-9);
            }

            public void Draw(Gun gun)
            {
                System.Array.Clear(pixels,0,pixels.Length);
                switch(gun)
                {
                    case Gun.Arc:
                        Pair(Ink,10,48,34,48,41,41,67,41,76,48,106,48,121,59,99,61,71,60,64,67,10,67);
                        Pair(Edge,12,50,28,50,22,60,12,60);
                        Pair(Plate,27,58,40,44,64,44,71,52,104,52,110,56,59,56,55,61,27,61);
                        Pair(Trim,62,47,104,47,115,54,102,54,96,51,69,51);
                        Box(Cool,26,62,84,4);
                        for(int i=0;i<3;i++)
                        {
                            int x=34+11*i;
                            Poly(Ink,x,84,x+8,84,x+16,44,x+8,44);
                            Poly(Cool,x+2,82,x+7,82,x+14,46,x+9,46);
                            Box(White,x+6,59,4,10);
                        }
                        Pair(White,80,57,110,57,103,60,80,60);
                        break;
                    case Gun.Tesla:
                        Pair(Ink,19,47,41,27,63,27,73,36,101,36,80,46,61,46,58,66,19,66);
                        Pair(Trim,34,39,45,29,62,29,71,37,91,37,78,41,65,41,57,35,46,35);
                        Poly(Plate,16,48,39,34,62,48,62,80,39,94,16,80);
                        Poly(Ink,22,51,39,41,54,51,54,77,39,87,22,77);
                        Box(Cool,26,59,50,10);
                        for(int j=0;j<3;j++) Box(j==1?White:Trim,40+j*10,47+j*2,5,34-j*4);
                        Disc(Ink,85,64,26); Disc(Trim,85,64,23);
                        Disc(Indigo,85,64,19); Disc(Cool,88,65,15); Disc(White,90,68,10);
                        Pair(Cool,73,46,83,29,85,35,106,27,82,42,82,36);
                        break;
                    case Gun.Rail:
                        Box(Ink,33,52,80,24);
                        Pair(Trim,43,53,109,53,119,59,76,59,68,57,44,57);
                        Pair(Plate,32,48,54,48,62,58,40,58);
                        Box(Cool,32,62,87,4);
                        Poly(Ink,8,64,33,39,57,64,33,89);
                        Poly(Edge,12,64,33,44,52,64,33,84);
                        Poly(Steel,18,64,33,50,46,64,33,78);
                        Poly(Trim,23,64,33,54,43,64,33,74);
                        Box(Plate,56,74,12,9);
                        Poly(Ink,45,81,52,88,78,88,78,78,45,78);
                        Box(Edge,52,82,17,4); Box(Cool,73,79,6,10);
                        for(int i=0;i<3;i++) Box(White,53+i*6,49,3,7);
                        Pair(White,107,52,117,52,121,60,111,60);
                        break;
                    case Gun.Flak:
                        Box(Ink,15,41,61,46);
                        Box(Plate,18,45,25,38);
                        for(int i=0;i<3;i++) Box(Heat,21+i*7,49,4,30);
                        Pair(Ink,48,37,84,37,110,26,110,62,48,62);
                        Pair(Plate,57,41,89,41,103,34,103,56,57,56);
                        Pair(Trim,78,42,109,28,109,59,99,59,99,39,82,46);
                        Pair(Heat,66,49,106,45,106,55,66,55);
                        Pair(White,102,36,108,33,108,56,102,56);
                        Pair(Ink,29,30,47,22,61,27,72,60,72,66,47,66);
                        Pair(Trim,32,32,48,25,56,28,64,59,49,59);
                        Pair(Steel,38,34,51,30,58,56,50,56);
                        Socket(54,64,13,Heat);
                        break;
                    case Gun.Missile:
                        Poly(Ink,16,39,28,27,86,27,100,41,100,87,86,101,28,101,16,89);
                        Pair(Trim,19,40,30,29,86,29,94,38,35,38,19,49);
                        Box(Plate,22,47,19,34); Box(Edge,25,48,6,32);
                        for(int i=0;i<4;i++)
                        {
                            int x=53+i%2*31, y=49+i/2*30;
                            Poly(Steel,x-15,y,x-8,y-14,x+9,y-14,x+17,y,x+9,y+14,x-8,y+14);
                            Disc(Ink,x,y,12);
                            Disc(Heat,x,y,9);
                            Poly(Heat,x,y-9,x+23,y,x,y+9);
                            Poly(White,x-4,y+1,x+14,y,x-2,y+6);
                        }
                        break;
                    case Gun.Mortar:
                        Pair(Ink,14,50,27,36,66,36,76,27,86,27,86,66,14,66);
                        Pair(Plate,18,53,30,40,52,40,65,55,65,66,18,66);
                        Pair(Trim,29,42,55,42,62,49,24,49);
                        Box(Ink,21,58,44,12); Box(Violet,25,62,42,4);
                        Box(Trim,69,30,12,68); Box(White,69,42,4,44);
                        Box(Indigo,78,34,7,60);
                        Disc(Ink,102,64,16); Disc(Violet,102,64,13);
                        Disc(Indigo,102,64,10); Disc(White,106,68,5);
                        break;
                    case Gun.Blade:
                        Box(Ink,9,57,40,14);
                        for(int i=0;i<4;i++) Box(i==0?Trim:Plate,10+6*i,58,3,12);
                        Poly(Ink,26,64,39,35,55,64,39,93);
                        Pair(Trim,30,64,39,39,45,54,39,49,35,64);
                        Poly(Trim,40,64,57,48,100,52,121,64,100,76,57,80);
                        Poly(Cool,44,64,58,52,98,55,118,64,98,73,58,76);
                        Poly(White,42,64,59,58,116,64,59,70);
                        Socket(39,64,11,Trim);
                        break;
                    case Gun.Saw:
                        for(int k=0;k<8;k++)
                        {
                            float a=k*PI/4;
                            int[] tooth={28,-16,44,-19,55,9,39,2,29,17};
                            for(int j=0;j<tooth.Length;j+=2)
                            {
                                int x=tooth[j],y=tooth[j+1];
                                tooth[j]=64+RoundToInt(x*Cos(a)-y*Sin(a));
                                tooth[j+1]=64+RoundToInt(x*Sin(a)+y*Cos(a));
                            }
                            Poly(Trim,tooth);
                        }
                        Disc(Ink,64,64,37); Disc(Edge,64,64,32); Disc(Steel,64,64,28);
                        for(int k=0;k<8;k++)
                            Disc(Ink,64+RoundToInt(24*Cos(k*PI/4)),64+RoundToInt(24*Sin(k*PI/4)),4);
                        Socket(64,64,19,Cool);
                        break;
                    case Gun.Prism:
                        Pair(Ink,13,49,41,23,56,23,36,56,36,66,13,66);
                        Pair(Trim,17,50,43,26,49,26,30,52,30,64,17,64);
                        Box(White,22,57,23,14);
                        Poly(Ink,49,20,118,64,49,108);
                        Poly(Violet,53,27,111,64,53,101);
                        Poly(Indigo,61,36,80,64,61,92);
                        Poly(Trim,53,27,111,64,80,64);
                        Poly(White,53,101,80,64,111,64);
                        Poly(Cool,60,84,80,64,93,64);
                        Disc(White,65,64,7);
                        break;
                    case Gun.Turret:
                        Poly(Ink,13,64,37,18,82,35,82,93,37,110);
                        Pair(Trim,16,64,38,22,79,38,72,45,43,35,26,64);
                        Pair(Plate,16,64,33,40,33,52,26,64);
                        Pair(Ink,49,40,72,40,83,44,111,44,111,61,49,61);
                        Pair(Edge,68,46,107,46,107,56,68,56);
                        Pair(Trim,91,43,113,43,113,60,102,60,102,49,91,49);
                        Pair(Cool,68,53,112,53,112,57,68,57);
                        Socket(53,64,24,Plate); Socket(53,64,16,Trim);
                        break;
                }
                Outline();
            }

            // Two-pass chamfer distance at twice the output resolution.
            void Outline()
            {
                for(int i=0;i<distance.Length;i++)
                    distance[i]=pixels[i]==0 ? 1000 : 0;
                for(int pass=0;pass<2;pass++)
                {
                    int dir=pass==0?1:-1;
                    for(int y=1;y<N-1;y++)
                    for(int x=1;x<N-1;x++)
                    {
                        int i=pass==0 ? y*N+x : N*N-1-y*N-x;
                        int v=i-dir*N;
                        int a=Min(distance[v],distance[i-dir])+3;
                        int b=Min(distance[v-1],distance[v+1])+4;
                        distance[i]=Min(distance[i],Min(a,b));
                    }
                }
            }

            Color Sample(int i,int tier)
            {
                if(pixels[i]!=0) return palette[pixels[i]];
                int d=distance[i];
                if(d<=6) return palette[Ink];
                if(d<=18) return tier==4?palette[Crimson]:palette[Trim];
                if(tier==3 && d<=24) return palette[Ink];
                if(tier>=3 && d<=31) return tier==4?palette[Trim]:palette[Violet];
                Color halo=palette[Trim];
                halo.a=Clamp01(1-d/54f)*(tier==1?.15f:.47f);
                return halo;
            }

            public Sprite Finish(string label,int tier)
            {
                palette[Trim]=Tier(tier);
                for(int y=0;y<Size;y++)
                for(int x=0;x<Size;x++)
                {
                    int i=(y*N+x)*2;
                    Color c=(Sample(i,tier)+Sample(i+1,tier)+Sample(i+N,tier)+Sample(i+N+1,tier))*.25f;
                    result[y*Size+x]=c;
                }
                var texture=new Texture2D(Size,Size,TextureFormat.RGBA32,true) {
                    name=label, filterMode=FilterMode.Trilinear, wrapMode=TextureWrapMode.Clamp
                };
                texture.SetPixels32(result);
                texture.Apply(true,true);
                var sprite=Sprite.Create(texture,new Rect(0,0,Size,Size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                sprite.name=texture.name;
                return sprite;
            }
        }
    }
}
