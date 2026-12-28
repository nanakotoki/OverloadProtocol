using System;
using UnityEngine;
using UnityEngine.UI;
using Overload.Core;
using static Overload.Presentation.ProceduralSprites;

namespace Overload.Presentation
{
    public sealed class HudView
    {
        readonly Color cyan=Hex("#60E6FF"), green=Hex("#4DE4BE"), gold=Hex("#FFD064"),
            dim=Hex("#86A7C4"), track=Hex("#1B344B");
        readonly Text hp, energy, dash, stats, pulse, pause, audio, caption, arsenal, badges, scrap, clock;
        readonly Text combo;
        int oldCombo=-2;
        int seconds=-1, lastScrap=-1, wave=-1;
        GameSimulation last;
        readonly Image health, charge, cooldown, bossFill, bossTrack;
        readonly Image[] wings=new Image[4];
        int bossHp=-1, bossPhase=-1;
        readonly Text pilotTitle, actionLabel, keyLabel, keyHint;
        readonly Image pilotIcon;
        readonly ProceduralSprites sprites;
        bool ranked;
        int prevCharges=-1;
        int oldHp=-1, oldEnergy=-1, oldDash=-1, oldTime=-1, kills=-1, phases, grazes;
        public void SetMuted(bool value)=>audio.text=value?"恢复":"静音";

        public HudView(UiFactory ui, ProceduralSprites art, GameDatabase db, Action togglePause, Action mute, Action loadout)
        {
            ui.Plate(640,32,1280,64,Hex("#0B0F1AE6"));
            ui.Plate(640,64,1280,1,track);
            sprites=art;
            pilotIcon=ui.Plate(42,32,48,48,cyan,art.Ship);
            pilotTitle=ui.Label(db.Pilot.name,140,21,130,30,17,Color.white,TextAnchor.MiddleLeft);
            hp=ui.Label("",232,21,126,30,16,green,TextAnchor.MiddleRight);
            health=Bar(ui,185,45,220,green);
            ui.Plate(318,32,1,32,track);
            dash=ui.Label("",393,22,135,30,15,cyan);
            cooldown=Bar(ui,393,45,98,cyan);
            caption=ui.Label("",640,21,360,34,20,Color.white);
            clock=ui.Label("",640,46,330,26,16,cyan);
            for (int i=-1;i<=1;i+=2)
            {
                wings[i+1]=ui.Plate(640+i*147,29,46,1,dim);
                wings[i+2]=ui.Plate(640+i*119,29,5,5,cyan);
                wings[i+2].rectTransform.localRotation=Quaternion.Euler(0,0,45);
            }
            bossTrack=ui.Plate(640,45,376,12,Hex("#402035"));
            bossFill=ui.Plate(640,45,376,12,Hex("#FF5267"));
            bossFill.rectTransform.pivot=new Vector2(0,.5f);
            bossFill.rectTransform.anchoredPosition-=new Vector2(188,0);
            ui.Plate(889,32,33,35,gold,art.Bolt);
            pulse=ui.Label("过载",973,21,132,30,16,gold,TextAnchor.MiddleLeft);
            energy=ui.Label("",1078,21,100,30,16,gold,TextAnchor.MiddleRight);
            charge=Bar(ui,1017,45,220,gold);
            audio=ui.Click("静音",1170,32,60,38,mute);
            pause=ui.Click("暂停",1236,32,56,38,togglePause);

            void Key(string key,string hint,int x,int width)
            {
                ui.Plate(x+width/2,698,width,26,Hex("#14283E"));
                ui.Label(key,x+width/2,698,width,26,14,cyan);
                ui.Label(hint,x+width+31,698,56,28,15,Color.white);
            }
            Key("WASD","移动",55,64);
            Key("SPACE","冲刺",195,66);
            Key("E / 右键","过载",337,76);
            ui.Plate(505,698,40,26,Hex("#14283E"));
            keyLabel=ui.Label("",505,698,45,26,14,cyan);
            keyHint=ui.Label("",550,698,53,28,14,Color.white);
            badges=ui.Label("",746,698,344,32,15,gold,TextAnchor.MiddleLeft);
            stats=ui.Label("",1068,698,306,30,14,dim,TextAnchor.MiddleRight);
            arsenal=ui.Label("",370,104,570,29,15,dim,TextAnchor.MiddleLeft);
            combo=ui.Label("",765,104,194,30,15,gold);
            scrap=ui.Label("",974,104,134,30,16,green,TextAnchor.MiddleRight);
            actionLabel=ui.Click("",1120,104,134,34,()=>{ if(ranked) togglePause(); else loadout(); });
            actionLabel.color=cyan;


        }

        Image Bar(UiFactory ui,float x,float y,int w,Color color)
        {
            ui.Plate(x,y,w,8,track);
            var fill=ui.Plate(x,y,w,8,color);
            fill.rectTransform.pivot=new Vector2(0,.5f);
            fill.rectTransform.anchoredPosition-=new Vector2(w*.5f,0);
            for (int i=1;i<10;i++) ui.Plate(x-w/2+i*w*.1f,y,2,8,Hex("#0B1221"));
            return fill;
        }
        static void Fill(Image image,float value) =>
            image.rectTransform.localScale=new Vector3(Mathf.Clamp01(value),1,1);

        public void Pause(bool paused)
        {
            pause.text=paused?"继续":"暂停";
        }

        public void Render(GameSimulation game,bool campaign=false)
        {
            var p=game.Player;
            if(last!=game || wave!=game.WaveNumber)
            {
                ranked=campaign;
                actionLabel.text=campaign?(game.Demo?$"快速   {game.WaveReached} / 8":$"标准   {game.WaveReached} / 15"):"配置  [TAB]";
                keyLabel.text=campaign?"ESC":"R";
                keyHint.text=campaign?"暂停":"重置";
                pilotIcon.sprite=sprites.Pilots[game.PilotIndex];
                pilotIcon.color=Hex(game.Pilot.color);
                pilotTitle.text=game.Pilot.name;
                last=game;
                wave=game.WaveNumber;
                oldHp=bossHp=bossPhase=-1;
                clock.enabled=!game.BossWave;
                foreach(var wing in wings) wing.enabled=!game.BossWave;
                bossTrack.enabled=bossFill.enabled=game.BossWave;
                caption.fontSize=game.BossWave?16:20;
                string names="", sets="";
                for(int i=0;i<game.SlotCount;i++)
                {
                    var s=game.Slots[i];
                    names+=(i==0?"":"    ")+"T"+s.Tier+" "+game.Data.Weapons[(int)s.Gun].name;
                }
                for(int k=0;k<4;k++) if(game.Tags[k]>=2)
                    sets+=game.Data.Sets[k].name+" "+game.Tags[k]+"/4    ";
                badges.text=sets;
                arsenal.text=names;
                caption.text=game.TrainingMode?"外环数据港  /  三靶训练":
                    "第 "+game.WaveNumber+" 波  /  "+(game.Practice<0?game.Data.Waves[game.WaveNumber-1].zone:game.Data.Enemies[game.Practice].name);
                seconds=-1;
            }
            if(game.BossWave && (game.BossHp!=bossHp || game.BossPhase!=bossPhase))
            {
                bossHp=game.BossHp;
                bossPhase=game.BossPhase;
                string phase=game.BossType==Species.Drill?"三连冲锋":
                    game.BossType==Species.Twins?(bossPhase==1?"连线":"狂暴"):
                    bossPhase==1?"P1 扫射":bossPhase==2?"P2 十字":"P3 追猎";
                caption.text=$"W{wave}   {game.BossData.name}   /   {phase}     {bossHp} / {game.BossMaxHp}";
                Fill(bossFill,(float)bossHp/game.BossMaxHp);
            }
            if(!game.BossWave && seconds!=Mathf.CeilToInt(game.Remaining))
            {
                seconds=Mathf.CeilToInt(game.Remaining);
                clock.text=game.TrainingMode?"OVERLOAD   PROTOCOL":seconds>0?$"00 : {seconds:D2}":"清除残敌";
            }
            int chain=game.Count(Gear.Combo)>0 ? game.Combo : -1;
            if(oldCombo!=chain)
            {
                oldCombo=chain;
                combo.text=chain<0?"":"无伤连击   "+chain+" / "+game.Data.Items[(int)Gear.Combo].limit;
            }
            if(lastScrap!=p.Scrap)
            {
                lastScrap=p.Scrap;
                scrap.text="废料   "+lastScrap;
            }
            int max=game.Data.Rules.maxEnergy;
            if(oldHp!=p.Hp)
            {
                oldHp=p.Hp;
                hp.text=$"HP  {p.Hp} / {game.MaxHp}";
                Fill(health,(float)p.Hp/game.MaxHp);
            }
            int value=Mathf.FloorToInt(p.Energy);
            int time=Mathf.Max(0,Mathf.CeilToInt(p.Overclock*10));
            if(oldEnergy!=value || oldTime!=time)
            {
                oldTime=time;
                oldEnergy=value;
                energy.text=$"{value} / {max}";
                pulse.text=value>=max?"[E] 过载就绪":time>0?$"超频  {time*.1f:0.0} 秒":"过载";
                Fill(charge,p.Energy/max);
            }
            if(value>=max) charge.color=Color.Lerp(gold,Color.white,.45f+.45f*Mathf.Sin(Time.time*8));
            else charge.color=gold;
            int remaining=Mathf.Max(0,Mathf.CeilToInt(p.Cooldown*10));
            if(remaining!=oldDash || prevCharges!=game.DashCharges)
            {
                oldDash=remaining;
                prevCharges=game.DashCharges;
                dash.text=remaining==0?"冲刺就绪":$"冲刺  {remaining*.1f:0.0} 秒";
                if(game.Pilot.dashes>1)
                    dash.text=prevCharges==2?"冲刺  2 / 2":$"冲刺 {prevCharges}   {remaining*.1f:0.0} 秒";
            }
            Fill(cooldown,1-p.Cooldown/game.DashCooldown);
            if(kills!=game.Kills || phases!=game.Phases || grazes!=game.Grazes)
            {
                kills=game.Kills; phases=game.Phases; grazes=game.Grazes;
                stats.text=$"穿敌  {phases:D2}   /   擦弹  {grazes:D2}   /   摧毁  {kills:D2}";
            }
        }
    }
}
