using System;
using Overload.Core;
using UnityEngine;
using UnityEngine.UI;
using static Overload.Presentation.ProceduralSprites;

namespace Overload.Presentation
{
    public sealed class PauseAndEndView : StationView
    {
        readonly GameObject pause;
        readonly ItemBar inventory;
        readonly Text heading,subtitle,reward,weapons,modules,honors,toast,caption,quit;
        readonly Text[] values=new Text[4];
        readonly Image emblem,ring;
        readonly SaveData profile;
        readonly Text shake,automatic,mute;
        readonly Text[] percent=new Text[2];
        readonly Image[] fills=new Image[2],knobs=new Image[2];
        bool confirm;
        float until;
        public PauseAndEndView(UiFactory u,ProceduralSprites a,Action replay,Action home,Action resume,SaveData settings,Action<bool> apply,Action<GameSimulation,Gear> preview)
            :base(u,a,home)
        {
            var block=ui.Plate(640,360,1280,720,Hex("#040916ED"));
            block.raycastTarget=true;
            pause=block.gameObject;
            var p=block.transform;
            profile=settings;
            ui.Plate(640,360,700,566,navy,null,p);
            ui.Plate(640,77,700,3,cyan,null,p);
            ui.Label("战斗暂停",464,130,234,56,31,white,TextAnchor.MiddleLeft,p);
            mute=ui.Click("",840,130,192,44,()=>{profile.muted=!profile.muted;apply(false);},p);
            ui.Plate(640,175,590,1,edge,null,p);
            for(int i=0;i<2;i++)
            {
                int k=i;
                int Value()=>k==0?profile.sfxPercent:profile.musicPercent;
                void Set(int n)
                {
                    n=Mathf.Clamp(n,0,100);
                    if(k==0) profile.sfxPercent=n;
                    else profile.musicPercent=n;
                    apply(k==0);
                }
                float y=227+i*80;
                Color color=k==0?cyan:gold;
                ui.Label(k==0?"音效":"音乐",393,y,90,40,19,white,TextAnchor.MiddleLeft,p);
                ui.Click("-",467,y,44,44,()=>Set(Value()-5),p).fontSize=24;
                ui.Click("+",843,y,44,44,()=>Set(Value()+5),p).fontSize=24;
                percent[i]=ui.Label("",907,y,75,40,17,color,parent:p);
                ui.Plate(655,y,286,8,edge,null,p);
                fills[i]=ui.Plate(655,y,286,8,color,null,p);
                knobs[i]=ui.Plate(655,y,19,19,white,art.Disc,p);
                var rail=ui.Plate(655,y,286,46,Color.clear,null,p);
                rail.raycastTarget=true;
                rail.gameObject.AddComponent<VolumeTrack>().Set=Set;
            }
            shake=ui.Click("",487,389,276,50,()=>{profile.shake=!profile.shake; apply(false);},p);
            automatic=ui.Click("",793,389,276,50,()=>{profile.autoPulse=!profile.autoPulse; apply(false);},p);
            inventory=new ItemBar(ui,art,p,true,preview);
            caption=ui.Label("",640,501,644,34,15,dim,parent:p);
            ui.Plate(640,526,590,1,edge,null,p);
            ui.Click("继续战斗   [ESC]",487,569,276,56,resume,p).color=cyan;
            quit=ui.Click("",793,569,276,56,()=>{
                if(confirm) home();
                else { confirm=true; quit.text="确认放弃并返回主菜单"; caption.text="本局不结算碎片，保留图鉴和成就进度"; }
            },p);
            pause.SetActive(false);

            Box(640,151,420,340,Hex("#16638173"),art.Halo);
            ring=Box(640,132,118,118,mint,art.Rotor);
            emblem=Box(640,132,78,78,white,art.Ship);
            for(int k=-1;k<=1;k+=2) Box(640+235*k,132,300,1,edge);
            heading=TextAt(640,224,840,64,44,white);
            subtitle=TextAt(640,278,960,40,18,dim);
            Box(640,346,884,86,navy);
            string[] labels={"首领战胜利","摧毁敌人","释放过载","剩余废料"};
            for(int i=0;i<4;i++)
            {
                float x=310+220*i;
                if(i>0) Box(x-110,346,1,52,edge);
                TextAt(x,327,180,30,15,dim,labels[i]);
                values[i]=TextAt(x,363,190,40,26,white);
            }
            reward=TextAt(640,420,1100,46,23,gold);
            weapons=TextAt(640,463,1100,34,17,cyan);
            modules=TextAt(640,506,1040,58,15,dim);
            honors=TextAt(640,563,1040,54,16,mint);
            ButtonAt(487,631,284,54,"重新出击   /   第 1 波",replay).color=cyan;
            ButtonAt(793,631,284,54,"返回主菜单",home);
            toast=ui.Label("",640,42,1060,48,18,gold);
        }

        public void RefreshSettings()
        {
            Display(mute,profile.muted?"恢复全部声音":"全部静音",profile.muted?gold:dim);
            Display(shake,profile.shake?"屏幕震动     开":"屏幕震动     关",profile.shake?mint:dim);
            Display(automatic,profile.autoPulse?"满槽自动过载     开":"满槽自动过载     关",profile.autoPulse?mint:dim);
            for(int i=0;i<2;i++)
            {
                int value=i==0?profile.sfxPercent:profile.musicPercent;
                percent[i].text=value+"%";
                float width=286*value*.01f;
                var fill=fills[i].rectTransform;
                fill.sizeDelta=new Vector2(width,8);
                fill.anchoredPosition=new Vector2(512-640+width*.5f,fill.anchoredPosition.y);
                knobs[i].rectTransform.anchoredPosition=new Vector2(512-640+width,fill.anchoredPosition.y);
            }
        }

        public void Pause(bool value,bool campaign,GameSimulation current)
        {
            pause.SetActive(value);
            if(value) inventory.Show(current);
            RefreshSettings();
            confirm=!campaign;
            caption.text=campaign?"点击音量条或加减按钮调节，设置自动保存":"训练模式不计入战役奖励";
            quit.text=campaign?"放弃本局":"返回主菜单";
        }

        public void Dismiss()=>toast.text="";
        public void Notify(string text)
        {
            toast.text=text;
            until=Time.unscaledTime+3.8f;
        }
        public void Tick()
        {
            if(Time.unscaledTime>until && toast.text.Length>0) toast.text="";
        }

        public void Show(GameSimulation g,bool campaign)
        {
            bool win=g.PhaseState==RunPhase.Complete;
            emblem.sprite=art.Pilots[g.PilotIndex];
            ring.color=Hex(g.Pilot.color);
            Display(heading,win?"战 役 胜 利":"机 体 损 毁",win?white:rose);
            subtitle.text=g.Pilot.name+"     /     "+(g.Demo?"快速演示":"标准战役")+
                $"   {g.WaveReached} / {g.WaveCount}     /     "+(win?"核心监察官已摧毁":g.Data.Waves[g.WaveNumber-1].zone);
            values[0].text=g.BossesKilled.ToString();
            values[1].text=g.Kills.ToString();
            values[2].text=g.Pulses.ToString();
            values[3].text=g.Player.Scrap.ToString();
            reward.text=campaign?"本局核心碎片    +"+g.Achievements.Earned:"训练模式    /    不结算碎片";
            string list="",mods="",badges="";
            for(int i=0;i<g.SlotCount;i++)
            {
                var s=g.Slots[i];
                list+=(i==0?"":"     /     ")+"T"+s.Tier+" "+g.Data.Weapons[(int)s.Gun].name;
            }
            for(int i=0;i<20;i++) if(g.Stacks[i]>0)
                mods+=g.Data.Modules[i].name+" ×"+g.Stacks[i]+"    ";
            for(int i=0;i<12;i++) if((g.Achievements.Unlocked & (1<<i))!=0)
                badges+=g.Data.Meta.achievements[i].name+"    ";
            weapons.text=list;
            modules.text=mods;
            honors.text=badges.Length==0?"":"新成就    /    "+badges;
            root.gameObject.SetActive(true);
            if(badges.Length>0) Notify("成就解锁    /    "+badges);
        }
    }
}
