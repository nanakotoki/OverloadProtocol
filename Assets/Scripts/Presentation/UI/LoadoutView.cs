using System;
using Overload.Core;
using UnityEngine;
using UnityEngine.UI;
using static Overload.Presentation.ProceduralSprites;

namespace Overload.Presentation
{
    // M1 practice controls. No purchases or persistent upgrades are applied.
    public sealed class LoadoutView
    {
        readonly UiFactory ui;
        readonly GameDatabase data;
        readonly GameObject panel;
        readonly Text[] slots=new Text[4], tiers=new Text[4], waves=new Text[15], species=new Text[9];
        readonly Text heading, launch, summary;
        readonly Color active=Hex("#5AF5D1"), dim=Hex("#9BB6D5"), gold=Hex("#FFD264");
        readonly Gun[] guns=new Gun[4];
        readonly int[] levels={1,1,1,1};
        readonly Gun[,] kits={
            {Gun.Arc,Gun.Tesla,Gun.Rail,Gun.Arc},
            {Gun.Flak,Gun.Missile,Gun.Mortar,Gun.Flak},
            {Gun.Blade,Gun.Saw,Gun.Turret,Gun.Blade},
            {Gun.Prism,Gun.Rail,Gun.Turret,Gun.Prism}
        };
        int slot, count=1, wave=1, practice=-1;
        public bool Open => panel.activeSelf;

        public LoadoutView(UiFactory ui,GameDatabase data,Action start,Action back)
        {
            this.ui=ui;
            this.data=data;
            panel=ui.Plate(640,360,1280,720,Hex("#050B17FC")).gameObject;
            panel.GetComponent<Image>().raycastTarget=true;
            heading=Label("",320,49,510,27,Color.white);
            Click("返回   [TAB]",1134,50,162,42,back);
            Label("01    武器槽   /   点击槽位后选择武器与阶数",345,100,560,16,dim);
            for(int i=0;i<4;i++)
            {
                int index=i;
                slots[i]=Click("",204+i*291,150,276,55,()=>{slot=Math.Min(index,count); Refresh();});
            }
            for(int i=0;i<10;i++)
            {
                int index=i;
                var w=data.Weapons[i];
                var label=Click((i+1)%10+"    "+w.name,175+(i%5)*232,212+51*(i/5),218,43,()=>{
                    guns[slot]=(Gun)index; count=Math.Max(count,slot+1); Refresh();
                });
                for(int k=0;k<4;k++) if(w.Has((Style)k))
                {
                    label.color=Hex(data.Sets[k].color); break;
                }
            }
            for(int i=0;i<4;i++)
            {
                int index=i;
                tiers[i]=Click("T"+(i+1),110+i*96,319,87,40,()=>{levels[slot]=index+1; Refresh();});
                Click(data.Sets[i].name+"套装",714+i*142,319,129,40,()=>{
                    for(int j=0;j<4;j++) { guns[j]=kits[index,j]; levels[j]=levels[slot]; }
                    count=4; slot=0; Refresh();
                }).color=Hex(data.Sets[i].color);
            }
            Click("移除",514,319,118,40,()=>{
                if(count<=1 || slot>=count) return;
                for(int j=slot;j<count-1;j++) { guns[j]=guns[j+1]; levels[j]=levels[j+1]; }
                count--; slot=Math.Min(slot,count-1); Refresh();
            });
            summary=Label("",640,372,1150,17,gold);
            Label("02    训练波次   /   常规波清场后可继续",350,425,570,17,dim);
            int col=0;
            for(int i=0;i<=14;i++)
            {
                if(i>0 && !data.Waves[i-1].Regular) continue;
                int index=i;
                waves[i]=Click(i==0?"三靶":"W"+i,103+col++*89.5f,467,79,42,()=>{
                    wave=index;
                    if(wave==0) practice=-1;
                    Refresh();
                });
            }
            Label("03    敌人   /   指定兵种可替换当前波次的刷怪组合",418,522,705,17,dim);
            for(int i=0;i<9;i++)
            {
                int index=i;
                species[i]=Click(i==0?"原始组合":data.Enemies[i-1].name,122+i*129.5f,566,120,42,()=>{
                    practice=index-1;
                    if(wave==0 && practice>=0) wave=1;
                    Refresh();
                });
            }
            Label("快捷键     1 - 0   切换首槽武器       T   切换阶数       Q   切换敌人",405,653,680,16,dim);
            launch=Click("",1022,652,380,54,start);
            launch.color=active;
            panel.SetActive(false);
        }

        Text Label(string text,float x,float y,float w,int size,Color tint) =>
            ui.Label(text,x,y,w,40,size,tint,TextAnchor.MiddleLeft,panel.transform);
        Text Click(string text,float x,float y,float w,float h,Action click) =>
            ui.Click(text,x,y,w,h,click,panel.transform);

        void Refresh()
        {
            string tags="";
            for(int i=0;i<4;i++)
            {
                slots[i].text="0"+(i+1)+"    "+(i<count?"T"+levels[i]+"  "+data.Weapons[(int)guns[i]].name:"空槽");
                slots[i].color=slot==i?active:i<count?Color.white:dim;
                tiers[i].color=levels[slot]==i+1?gold:dim;
                int n=0;
                for(int j=0;j<count;j++) if(data.Weapons[(int)guns[j]].Has((Style)i)) n++;
                tags+=data.Sets[i].name+"   "+n+"/4"+(n>=4?"  四件激活":n>=2?"  两件激活":"")+"         ";
            }
            summary.text=tags;
            for(int i=0;i<waves.Length;i++) if(waves[i]) waves[i].color=i==wave?active:dim;
            for(int i=0;i<9;i++) species[i].color=i==practice+1?active:dim;
            launch.text=wave==0?"开始三靶训练  >>":"开始第 "+wave+" 波    /    "+data.Waves[wave-1].zone+"  >>";
        }

        public void Show(GameSimulation game)
        {
            wave=game.TrainingMode?0:game.WaveNumber;
            practice=game.Practice;
            count=game.SlotCount;
            slot=0;
            for(int i=0;i<count;i++) { guns[i]=game.Slots[i].Gun; levels[i]=game.Slots[i].Tier; }
            heading.text="战斗训练   /   装备配置";
            if(game.Cleared)
            {
                heading.text="第 "+wave+" 波清场   /   废料 "+game.Player.Scrap;
                do { wave++; } while(wave<=14 && !data.Waves[wave-1].Regular);
                if(wave>14) wave=1;
            }
            else if(game.Player.Hp<=0)
            {
                heading.text="机体损毁   /   击杀 "+game.Kills+"    废料 "+game.Player.Scrap;
                wave=1;
                count=1; guns[0]=Gun.Arc; levels[0]=1;
            }
            Refresh();
            panel.SetActive(true);
        }
        public void Hide() => panel.SetActive(false);
        public GameSimulation Create()
        {
            var game=new GameSimulation(data,wave,practice);
            for(int i=0;i<count;i++) game.Equip(i,guns[i],levels[i]);
            return game;
        }
    }
}
