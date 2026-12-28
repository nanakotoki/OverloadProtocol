using System.Collections;
using System.IO;
using Overload.Core;
using UnityEngine;
using static Overload.Presentation.ProceduralSprites;

namespace Overload.Presentation
{
    public sealed partial class GameBootstrap
    {
        // Explicit -opSmoke -opWeapons only. The gallery uses the exact sprites mounted in battle.
        IEnumerator VerifyWeapons(UiFactory ui)
        {
            Directory.CreateDirectory("Logs/QA/M8");
            yield return ClickReady(654,641);
            for(int gun=0;gun<10;gun++)
            for(int tier=1;tier<=4;tier++)
            {
                if(!loadout.Open) OpenPanel();
                // Let uGUI register the re-enabled controls before the first raycast.
                yield return ClickReady(103,467);
                Press(175+gun%5*232,212+gun/5*51);
                Press(110+(tier-1)*96,319);
                Press(1022,652);
                var sprite=entities.Armoury.Get((Gun)gun,tier);
                string key=((Gun)gun)+"-T"+tier;
                if(loadout.Open || !game.TrainingMode || game.Slots[0].Gun!=(Gun)gun || game.Slots[0].Tier!=tier ||
                    sprite.rect.width!=128 || sprite.rect.height!=128)
                    Debug.LogError("[M8] selection failed "+key);
                int fire=-1;
                for(int frame=0;frame<155;frame++)
                {
                    DrawStep(new PlayerInput { Move=frame<6?new Vec2(1,0):default });
                    if(game.Slots[0].FireCount>0 && fire<0) fire=frame;
                    if(fire>=0 && frame-fire==(gun==(int)Gun.Blade?5:gun==(int)Gun.Turret?2:0))
                        yield return Snapshot("M8/"+key);
                    if(tier==4 && gun==(int)Gun.Rail && game.Slots[0].AimTime>0 && game.Slots[0].AimTime<=.09f && game.Slots[0].AimTime>.074f && fire<0)
                        yield return Snapshot("M8/RailCharge");
                    if(tier==4 && fire>=0 && frame-fire==8)
                        yield return Snapshot("M8/"+key+"-Follow");
                    if(frame%30==0) yield return null;
                }
                var s=game.Slots[0];
                if(fire<0 || s.TotalDamageDealt<=0) Debug.LogError("[M8] no firing or damage "+key);
                Debug.Log($"[M8] {key} frame={fire} fired={s.FireCount} damage={s.TotalDamageDealt} kills={s.TotalKills}");
                if(gun==(int)Gun.Saw && tier==4)
                {
                    DrawStep(new PlayerInput { Move=new Vec2(1,0),Dash=true });
                    yield return Snapshot("M8/SawDash");
                }
            }
            for(int n=1;n<=4;n++)
            {
                var g=new GameSimulation(game.Data);
                for(int k=0;k<n;k++) g.Equip(k,k==0?Gun.Arc:k==1?Gun.Prism:k==2?Gun.Flak:Gun.Mortar,k+1);
                StartGame(g);
                for(int j=0;j<18;j++) DrawStep(default);
                yield return Snapshot("M8/Slots"+n);
                if(n==4)
                {
                    for(int j=0;j<27;j++) DrawStep(default);
                    yield return Snapshot("M8/Volley");
                    long bytes=System.GC.GetAllocatedBytesForCurrentThread();
                    for(int j=0;j<30;j++) entities.Render(game,elapsed);
                    bytes=System.GC.GetAllocatedBytesForCurrentThread()-bytes;
                    Debug.Log($"[M8] 30 warm entity renders allocatedBytes={bytes}");
                }
            }
            DrawArmoury(ui);
            yield return Snapshot("M8/Armoury");
        }

        void DrawArmoury(UiFactory ui)
        {
            ui.Plate(640,360,1280,720,Hex("#07111F"));
            Color muted=Hex("#92AAC4"), cyan=Hex("#55ECFF");
            ui.Plate(40,49,5,32,cyan);
            ui.Label("过载协议    /    武器阶数",309,48,500,52,26,Color.white,TextAnchor.MiddleLeft);
            ui.Label("OVERLOAD   /   PROTOCOL      +      ARMOURY     01 – 10",929,48,626,36,16,cyan,TextAnchor.MiddleRight);
            ui.Plate(640,86,1200,1,Hex("#233B59"));
            for(int i=0;i<10;i++)
            {
                float x=148+i*115;
                ui.Label((i+1).ToString("D2"),x,114,110,23,13,muted);
                ui.Label(game.Data.Weapons[i].name,x,141,114,26,15,Color.white);
                for(int t=1;t<=4;t++)
                {
                    int y=232+(t-1)*129;
                    Color rim=WeaponSpriteFactory.Tier(t);
                    if(i==0) ui.Label("T"+t,55,y,60,36,21,rim);
                    ui.Plate(x,y,111,122,Color.Lerp(Hex("#0C1B30"),rim,.045f));
                    ui.Plate(x,y+60,111,2,Fade(rim,.65f));
                    ui.Plate(x,y,108,108,Color.white,entities.Armoury.Get((Gun)i,t));
                }
            }
        }
    }
}
