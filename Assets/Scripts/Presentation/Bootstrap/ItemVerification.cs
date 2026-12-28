using System.Collections;
using System.IO;
using Overload.Core;
using UnityEngine;
using static Overload.Presentation.ProceduralSprites;

namespace Overload.Presentation
{
    public sealed partial class GameBootstrap
    {
        // Explicit QA mode. Use normal shop actions, with fixed offers for complete catalogue coverage.
        IEnumerator VerifyItems(UiFactory ui)
        {
            Directory.CreateDirectory("Logs/QA/M9");
            var g=new GameSimulation(game.Data,1,seed:10);
            StartGame(g);
            KitForProfile();
            for(int i=0;i<4000 && !g.Cleared;i++)
            {
                DrawStep(new PlayerInput { Move=Vec2.AtAngle(.012f*i),Pulse=true });
                if(i%120==0) yield return null;
            }
            if(!g.ChooseDraft(-1)) { Debug.LogError("[M9] no draft"); yield break; }
            g.Player.Scrap=2000;
            RefreshIntermission();
            yield return Snapshot("M9/Shop");
            var original=g.Shop[3];
            yield return ClickReady(1120,609);
            yield return ClickReady(820,84);
            if(!original.IsItem || !g.Shop[3].Locked || original.Item!=g.Shop[3].Item) Debug.LogError("[M9] lock");
            yield return ClickReady(1120,609);
            yield return ClickReady(1051,394);
            if(!itemPreview.Visible) Debug.LogError("[M9] preview");
            yield return Snapshot("M9/Offer");
            yield return ClickReady(950,146);
            for(int i=0;i<18;i++)
            {
                int k=i%16;
                var d=g.Data.Items[k];
                g.Shop[3]=new Offer { IsItem=true,Item=(Gear)k,Cost=d.price };
                RefreshIntermission();
                int balance=g.Player.Scrap,n=g.Items[k];
                if(i==6 || i==15) yield return Snapshot("M9/Card"+i);
                yield return ClickReady(1010,609);
                if(g.Items[k]!=n+1 || g.Player.Scrap!=balance-d.price || g.SlotCount!=4 || g.Shop[3].Available)
                    Debug.LogError("[M9] buy "+d.id);
            }
            yield return ClickReady(820,84);
            yield return Snapshot("M9/Inventory");
            yield return ClickReady(608,677);
            if(!itemPreview.Visible) Debug.LogError("[M9] bar click");
            yield return Snapshot("M9/MineInfo");
            yield return ClickReady(1190,348);
            if(itemPreview.Visible) Debug.LogError("[M9] backdrop");
            yield return ClickReady(1045,84);
            if(g.WaveNumber!=2) Debug.LogError("[M9] continue");
            for(int i=0;i<740;i++)
            {
                DrawStep(new PlayerInput { Move=Vec2.AtAngle(.028f*i),Dash=i==100 });
                if(i==110) yield return Snapshot("M9/Cloak");
                if(i==303) yield return Snapshot("M9/Combo");
                if(i%90==0) yield return null;
            }
            yield return Snapshot("M9/Magnet");
            TogglePause();
            yield return Snapshot("M9/Pause");
            yield return ClickReady(355,452);
            if(!itemPreview.Visible) Debug.LogError("[M9] pause click");
            yield return Snapshot("M9/Stack");
            yield return ClickReady(950,146);
            if(!paused || itemPreview.Visible) Debug.LogError("[M9] modal state");
            Debug.Log($"[M9] verified 16 items / 18 purchases / {g.SlotCount} guns / {g.Combo} combo / wave {g.WaveNumber}");
            ui.Plate(640,360,1280,720,Hex("#07111F"));
            ui.Label("过载协议    /    战术道具",320,48,534,52,27,Color.white,TextAnchor.MiddleLeft);
            ui.Label("OVERLOAD   /   PROTOCOL       +       TACTICAL   GEAR",929,48,600,38,16,Hex("#62EEFF"),TextAnchor.MiddleRight);
            for(int i=0;i<16;i++)
            {
                var d=g.Data.Items[i];
                int x=194+i%4*297,y=160+i/4*151;
                var tone=ItemBar.Colors[d.rarity-1];
                ui.Plate(x,y,282,135,Color.Lerp(Hex("#0A192C"),tone,.06f));
                ui.Plate(x-140,y,3,135,tone);
                ui.Plate(x-77,y,103,103,Color.white,entities.ItemSprite(i));
                ui.Label(d.name,x+55,y-29,157,38,19,Color.white,TextAnchor.MiddleLeft);
                ui.Label(ItemBar.Grades[d.rarity-1]+"    /    "+d.price+" 废料",x+55,y+6,157,28,15,tone,TextAnchor.MiddleLeft);
                ui.Label("上限   ×"+d.cap,x+55,y+35,157,25,15,Hex("#98AFC9"),TextAnchor.MiddleLeft);
            }
            yield return Snapshot("M9/Items");
        }
    }
}
