using UnityEngine;
using Overload.Core;
using static Overload.Presentation.ProceduralSprites;
using static UnityEngine.Mathf;

namespace Overload.Presentation
{
    public sealed class ArenaRenderer
    {
        readonly SpriteRenderer dial, sweep, background;
        readonly SpriteRenderer[] trim=new SpriteRenderer[192];
        int count, zone;
        float blend=1;
        Color previous=Color.white, edgeFrom=Hex("#46E7FF");
        readonly Color[] tint={Color.white,Hex("#FFC067"),Hex("#FF6173")};
        readonly Color[] rail={Hex("#46E7FF"),Hex("#FFAB45"),Hex("#FF3962")};
        readonly Color aqua = Hex("#46E7FF");
        readonly Vec2 center = new Vec2(640,340);

        public ArenaRenderer(ProceduralSprites art, Constants c)
        {
            Color deep = Hex("#050B19"), middle = Hex("#0E233C"), edge = Hex("#142A44");
            var rng = new SeededRng(736);
            // A neutral luminance map lets all three zones share a single texture.
            var field = Make("Outer harbor", c.width,c.height,(x,y) => {
                int dx = Abs(x-640), dy = Abs(y-340);
                float d = Sqrt(dx*dx+dy*dy);
                float vignette = Clamp01(1 - d/770);
                Color bg = Color.Lerp(deep,middle,vignette);
                if (dx>584 || dy>296) return new Color(.102f,.102f,.102f,1);
                if (dx%48<2 || dy%48<2) bg += new Color(.013f,.027f,.041f,0);
                if ((dx+1)%96<3 && (dy+1)%96<3) bg += new Color(.08f,.16f,.20f,0);
                if (Abs(d-258)<.65f || Abs(d-176)<.5f || Abs(d-92)<.5f) bg += new Color(.03f,.07f,.085f,0);
                if (dx==dy && d>176 && d<258) bg += new Color(.04f,.08f,.10f,0);
                int gap = Min(584-dx,296-dy);
                if (gap<16) bg = Color.Lerp(bg,aqua,.065f*Pow(1-gap/16f,2));
                if ((dx>523 && dy>284 || dy>249 && dx>572) && (dx+dy)%10<5)
                    bg = Color.Lerp(bg,aqua,.20f);
                if (rng.Value() < .0011f) bg = Color.Lerp(bg,aqua,.18f + rng.Value()*.4f);
                float shade=bg.b;
                return new Color(shade,shade,shade,1);
            });
            tint[0]=Hex("#447FFF");
            previous=tint[0];
            background=art.New(field,-50);
            Draw(background,new Vec2(640,360),1280,720,previous);
            dial = art.New(art.Rotor,-49);
            sweep = art.New(art.Rotor,-48);
            void Bar(float x, float y, float w, float h, float alpha) =>
                Draw(trim[count++]=art.New(art.Solid,-45), new Vec2(x,y), w,h,Fade(aqua,alpha));
            for (int s=-1; s<=1; s+=2)
            {
                float x=640+s*584, y=340+s*296;
                Bar(x,340,2,592,.45f);
                Bar(640,y,1168,2,.45f);
                Bar(x+s*6,340,2,90,.9f);
                for(int k=-10;k<=10;k++) Bar(x+s*13,340+k*24,k%5==0?12:5,2,.38f);
                for(int k=-21;k<=21;k++) Bar(640+k*24,y+s*6,2,k%4==0?7:3,.38f);
                for(int j=-1;j<=1;j+=2)
                {
                    Bar(x-s*27,340+j*296,56,4,.95f);
                    Bar(x,340+j*273,4,46,.95f);
                    Bar(x-s*14,340+j*282,5,5,.9f);
                    Bar(640+j*370,y,126,3,.75f);
                }
            }
        }

        public void Render(float t,int nextZone)
        {
            if(zone!=nextZone)
            {
                previous=background.color;
                edgeFrom=Color.Lerp(edgeFrom,rail[zone],SmoothStep(0,1,blend));
                zone=nextZone;
                blend=0;
            }
            if(blend<1)
            {
                blend=Clamp01(t/1.2f);
                float k=SmoothStep(0,1,blend);
                background.color=Color.Lerp(previous,tint[zone],k);
                var edge=Color.Lerp(edgeFrom,rail[zone],k);
                for(int i=0;i<count;i++) trim[i].color=Fade(edge,trim[i].color.a);
            }
            Color aqua=Color.Lerp(edgeFrom,rail[zone],SmoothStep(0,1,blend));
            Draw(dial,center,548,548,Fade(aqua,.035f),t*2);
            Draw(sweep,center,182,182,Fade(aqua,.08f),-t*9);
        }
    }
}
