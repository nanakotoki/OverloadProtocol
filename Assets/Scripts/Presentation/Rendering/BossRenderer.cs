using Overload.Core;
using UnityEngine;
using static Overload.Presentation.ProceduralSprites;
using static UnityEngine.Mathf;

namespace Overload.Presentation
{
    public sealed partial class EntityRenderer
    {
        void DrawHazards(GameSimulation game)
        {
            var c=db.Rules;
            for(int i=0;i<game.PadCount;i++)
            {
                Vec2 p=game.Pads[i];
                float r=c.chargeRadius;
                S(art.Disc,p,2*r,Fade(mint,.11f),-15);
                Circle(p,r,mint,-12);
                S(art.Rotor,p,r*1.85f,Fade(mint,.48f),-11,time*42);
                S(art.Bolt,p,37,Fade(mint,.75f+.22f*Sin(4*time)),-10);
                if(game.ChargingPad!=i) continue;
                for(int j=0;j<36*game.PadProgress/c.chargeSeconds;j++)
                {
                    float a=PI*.5f-j*PI/18;
                    Draw(Take(art.Solid,-9),p+Vec2.AtAngle(a)*(r+6),5,9,gold,a*Rad2Deg);
                }
            }
            if(game.Inset>0)
            {
                float w=game.Inset;
                for(int k=-1;k<=1;k+=2)
                {
                    float y=340+k*(296-w), x=640+k*(584-w);
                    Color band=Fade(red,.22f+.06f*Sin(11*time));
                    Draw(Take(art.Solid,-13),new Vec2(x+k*w*.5f,340),w,592,band);
                    Draw(Take(art.Solid,-13),new Vec2(640,y+k*w*.5f),1168,w,band);
                    L(new Vec2(x,44+w),new Vec2(x,636-w),4,red,-10);
                    L(new Vec2(56+w,y),new Vec2(1224-w,y),4,red,-10);
                }
            }
            if(game.BossWave && game.BossType==Species.Twins && game.BossAlive==2 && !game.Enemies[0].Active)
            {
                Vec2 start=game.Enemies[0].Pos, span=game.Enemies[1].Pos-start;
                for(int j=0;j<24;j++) L(start+span*(j/24f),start+span*((j+.55f)/24),2,gold,-4);
            }
            for(int i=0;i<game.BeamCount;i++)
            {
                var beam=game.Beams[i];
                Vec2 a=beam.A,b=beam.B;
                if(beam.Preview)
                {
                    float gap=4+24*(1-game.FenceProgress);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Vec2 v=new Vec2(0,gap*side);
                        L(a+v,b+v,2,Fade(orange,.88f),-5);
                    }
                    for(int j=0;j<36;j++)
                        L(a+(b-a)*(j/36f),a+(b-a)*((j+.62f)/36),3,gold,-4);
                    continue;
                }
                L(a,b,25,Fade(red,.19f),-4);
                L(a,b,2*c.beamRadius,red,-3);
                L(a,b,2.2f,Color.white,-2);
                for(int j=0;j<7;j++) S(art.Halo,a+(b-a)*Repeat(time*.58f+j/7f,1),42,red,-1);
            }
        }

        void Polygon(Vec2 p,float radius,int sides,float angle,Color color,float width,int layer)
        {
            Vec2 first=p+Vec2.AtAngle(angle)*radius;
            for(int k=1;k<=sides;k++)
            {
                Vec2 next=p+Vec2.AtAngle(angle+2*PI*k/sides)*radius;
                L(first,next,width,color,layer);
                first=next;
            }
        }

        void AimRay(GameSimulation game,Vec2 p,Vec2 dir)
        {
            Vec2 end=p+dir*game.DistanceToEdge(p,dir);
            L(p,end,10,Fade(red,.2f),0);
            L(p,end,2.5f,red,1);
        }

        void BossView(GameSimulation g,EnemyEntity e)
        {
            Vec2 p=e.Pos;
            float r=e.Radius;
            Color hue=e.Twin==1 ? twinRed:colors[(int)e.Type];
            if(e.Type==Species.Twins && g.BossAlive==1) hue=orange;
            if(e.Flash>0) hue=Color.white;
            float wind=Clamp01(e.Warning/g.BossData.warning);
            S(art.Halo,p,6*r,Fade(hue,.85f),0);
            if(e.Type==Species.Drill)
            {
                Vec2 dir=e.Warning>0 || e.Rush>0 ? e.Aim : (g.Player.Pos-p).Unit;
                Vec2 side=new Vec2(-dir.y,dir.x);
                if(e.Warning>0)
                {
                    Vec2 end=p+dir*g.DistanceToEdge(p,dir);
                    L(p,end,2*r,Fade(red,.21f+.18f*(1-wind)),-4);
                    L(p+side*r,end+side*r,3,red,-3);
                    L(p-side*r,end-side*r,3,red,-3);
                    for(int j=0;j<8;j++)
                        S(art.Arrow,p+(end-p)*Repeat(time*.7f+j/8f,1),31,Fade(orange,.85f),-1,Angle(dir));
                }
                S(art.Disc,p,1.8f*r,dark,2);
                for(int k=-1;k<=1;k+=2)
                {
                    Vec2 wing=p-dir*26+side*(k*33);
                    L(wing,p+dir*43,9,hue,3);
                    L(wing,p-dir*9,6,orange,3);
                    L(p-dir*22+side*(k*18),p+dir*19,4,gold,4);
                    if(e.Rush>0) L(wing,wing-dir*53,6,Fade(orange,.7f),1);
                }
                S(art.Arrow,p,45,Color.white,5,Angle(dir));
            }
            else if(e.Type==Species.Twins)
            {
                if(e.Warning>0)
                {
                    if(e.Cycle%2==0) AimRay(g,p,e.Aim);
                    else
                    {
                        int n=g.BossData.shots;
                        for(int k=0;k<n;k++)
                        {
                            Vec2 d=Vec2.AtAngle(Angle(e.Aim)*Deg2Rad+2*PI*k/n);
                            L(p+d*r,p+d*(r+32*(1-wind)),3,red,1);
                        }
                    }
                }
                S(art.Solid,p,r*1.43f,dark,2,45);
                Polygon(p,r,4,0,hue,6,3);
                Polygon(p,r*.64f,4,0,hue,2,4);
                S(art.Solid,p,14,Color.white,5,45);
                S(art.Rotor,p,96,Fade(hue,.75f),4,time*(e.Twin==0?72:-72));
            }
            else
            {
                if(e.Warning>0)
                    for(int k=-1;k<=1;k++) AimRay(g,p,g.FanDirection(e.Aim,k));
                S(art.Disc,p,2.04f*r,dark,2);
                for(int j=0;j<3;j++)
                    Polygon(p,r*(1-j*.24f),8,time*(j==1?-1.3f:.58f+j),j==1?gold:hue,5-j,3+j);
                S(art.Rotor,p,r*2.8f,Fade(hue,.69f),5,-time*49);
                S(art.Disc,p,27,hue,6);
                S(art.Solid,p,13,Color.white,7,45);
            }
            if(e.Mark>0) S(art.Cross,p+new Vec2(0,r+15),19,red,8);
            if(e.Shock>0) S(art.Rotor,p,r*2.4f,Fade(blue,.84f),7,100*time);
        }
    }
}
