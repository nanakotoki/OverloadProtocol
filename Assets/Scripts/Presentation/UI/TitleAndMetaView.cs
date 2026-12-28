using System;
using Overload.Core;
using UnityEngine;
using UnityEngine.UI;
using static Overload.Presentation.ProceduralSprites;

namespace Overload.Presentation
{
    public sealed class TitleAndMetaView : StationView
    {
        readonly GameDatabase db;
        readonly SaveData profile;
        readonly Action launch;
        readonly RectTransform home,tech,codex;
        readonly Text balance,notice,go,reset,summary;
        readonly Text[] state=new Text[4],mode=new Text[2],upgrade=new Text[6],levels=new Text[6],steps=new Text[6],
            tabs=new Text[4],entry=new Text[10],body=new Text[10],number=new Text[10];
        readonly Image[] edges=new Image[4],modeLine=new Image[2],chips=new Image[18],rows=new Image[10],markers=new Image[10];
        readonly RectTransform[] icons=new RectTransform[4];
        int section,category,page;
        public int Pilot {get; private set;}
        public bool Demo {get; private set;}

        public TitleAndMetaView(UiFactory u,ProceduralSprites a,GameDatabase data,SaveData save,
            Action play,Action training,Action commit,Action quit):base(u,a,commit)
        {
            db=data;
            profile=save;
            launch=play;
            Box(640,360,1280,720,Hex("#060E1D"));
            Box(252,80,930,740,Hex("#09344B98"),art.Halo);
            Box(1080,626,960,840,Hex("#221A4964"),art.Halo);
            for(int i=0;i<26;i++) Box(i*52,360,1,720,Hex("#40719517"));
            for(int j=0;j<15;j++) Box(640,j*52,1280,1,Hex("#40719517"));
            Box(640,106,1152,1,edge);
            Box(96,57,70,70,cyan,art.Rotor);
            Box(96,57,40,40,white,art.Bolt);
            TextAt(300,45,302,52,34,white,"过 载 协 议",true);
            TextAt(300,81,302,26,15,cyan,"OVERLOAD    /    PROTOCOL",true);
            balance=TextAt(896,57,270,46,20,gold);
            var back=ButtonAt(1129,57,174,44,"退出游戏",()=>{ if(section==0) quit(); else Page(0); });

            RectTransform Layer()=>Box(640,360,1280,720,Color.clear).rectTransform;
            Text Label(Transform p,string v,float x,float y,float w,float h,int size,Color c,bool left=false)
                =>ui.Label(v,x,y,w,h,size,c,left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter,p);
            home=Layer();
            tech=Layer();
            codex=Layer();
            backLabel=back;
            Label(home,"01    /    选择战役",185,157,242,48,20,dim,true);
            string[] modes={"标准战役     15 波     /     12–15 分钟","快速演示     8 波     /     约 6 分钟"};
            for(int i=0;i<2;i++)
            {
                int k=i;
                float x=514+i*478;
                mode[i]=ui.Click(modes[i],x,157,448,54,()=>{Demo=k==1; Refresh();},home);
                modeLine[i]=ui.Plate(x,183,448,3,cyan,null,home);
            }
            Label(home,"02    /    选择机体",185,222,242,42,20,dim,true);
            for(int i=0;i<4;i++)
            {
                int k=i;
                var p=db.Pilots[i];
                Color c=Hex(p.color);
                float x=201+i*292.5f;
                edges[i]=ui.Plate(x,410,275,326,edge,null,home);
                var hit=ui.Click("",x,410,271,322,()=>{ Pilot=k; Refresh(); },home);
                home.GetChild(hit.transform.GetSiblingIndex()-1).GetComponent<Image>().color=navy;
                ui.Plate(x,321,240,190,Fade(c,.34f),art.Halo,home);
                ui.Plate(x,321,119,119,Fade(c,.56f),art.Rotor,home);
                icons[i]=ui.Plate(x,321,78,78,c,art.Pilots[i],home).rectTransform;
                Label(home,"0"+(i+1),x-109,272,42,28,15,c);
                Label(home,p.name,x,397,259,40,24,white);
                Label(home,$"生命  {p.hp}     /     速度  {p.speed}",x,435,259,28,16,dim);
                string weapon=p.randomModule?"随机武器 + 随机模块":db.Weapons[Array.FindIndex(db.Weapons,w=>w.id==p.weapon)].name;
                Label(home,weapon,x,466,259,26,16,c);
                Label(home,p.description,x,508,260,54,15,dim);
                state[i]=Label(home,"",x,550,260,28,15,white);
            }
            ui.Click("核心科技树",168,641,208,58,()=>Page(1),home);
            ui.Click("战术图鉴与成就",418,641,250,58,()=>Page(2),home);
            ui.Click("训练配置",654,641,180,58,training,home);
            ui.Plate(1000,641,432,60,cyan,null,home);
            go=ui.Click("",1000,641,428,56,Play,home);
            go.fontSize=21;
            notice=Label(home,"",1000,597,460,32,15,gold);

            Label(tech,"核心科技树",212,154,296,44,26,white,true);
            Label(tech,"每项最多 3 级    /    升级后从下一局生效",943,154,546,42,17,dim);
            for(int i=0;i<6;i++)
            {
                int k=i;
                float x=250+i%3*390,y=286+i/3*210;
                ui.Plate(x,y,370,192,navy,null,tech);
                var t=db.Meta.tech[i];
                Label(tech,t.name,x-68,y-58,188,38,22,white,true);
                levels[i]=Label(tech,"",x+113,y-58,110,30,17,cyan);
                for(int j=0;j<3;j++) chips[i*3+j]=ui.Plate(x-110+j*110,y-28,104,5,edge,null,tech);
                steps[i]=Label(tech,"",x,y+2,350,44,16,dim);
                upgrade[i]=ui.Click("",x,y+54,324,46,()=>{ if(profile.Buy(db.Meta,k)) { changed(); Refresh(); } },tech);
            }
            reset=ui.Click("",640,650,478,54,()=>{ profile.Reset(db.Meta); changed(); Refresh(); },tech);
            string[] labels={"武器","模块","敌人","成就"};
            for(int i=0;i<4;i++)
            {
                int k=i;
                tabs[i]=ui.Click(labels[i],196+i*296,154,262,50,()=>{category=k;page=0;Refresh();},codex);
            }
            for(int i=0;i<10;i++)
            {
                float x=344+i%2*592,y=230+i/2*86;
                rows[i]=ui.Plate(x,y,560,76,navy,null,codex);
                markers[i]=ui.Plate(x-278,y,4,76,cyan,null,codex);
                entry[i]=Label(codex,"",x-82,y-17,356,34,18,white,true);
                body[i]=Label(codex,"",x,y+15,520,39,14,dim,true);
                number[i]=Label(codex,"",x+178,y-17,184,30,15,mint);
            }
            ui.Click("上一页",176,651,222,48,()=>{page=Math.Max(0,page-1);Refresh();},codex);
            summary=Label(codex,"",640,651,670,44,17,dim);
            ui.Click("下一页",1104,651,222,48,()=>{page=Math.Min((Count-1)/10,page+1);Refresh();},codex);
        }
        readonly Text backLabel;
        int Count=>category==0?10:category==1?20:category==2?11:12;
        public void Show()
        {
            root.gameObject.SetActive(true);
            Page(0);
        }
        public void Tick(float time)
        {
            if(section==0) icons[Pilot].localRotation=Quaternion.Euler(0,0,time*32);
        }
        public void Back()=>Page(0);
        void Page(int id)
        {
            section=id;
            backLabel.text=id==0?"退出游戏":"返回主菜单";
            home.gameObject.SetActive(id==0);
            tech.gameObject.SetActive(id==1);
            codex.gameObject.SetActive(id==2);
            Refresh();
        }
        void Play()
        {
            if(profile.Available(Pilot)) launch();
            else if(profile.Unlock(db)) { changed(); Refresh(); }
        }
        void Refresh()
        {
            balance.text="核心碎片     "+profile.shards;
            if(section==2) { Browse(); return; }
            if(section==1)
            {
                reset.text="免费重置科技    /    返还 "+profile.Invested(db.Meta)+" 碎片";
                for(int i=0;i<6;i++)
                {
                    int lv=profile.levels[i];
                    var t=db.Meta.tech[i];
                    levels[i].text="等级   "+lv+" / 3";
                    for(int j=0;j<3;j++) chips[i*3+j].color=j<lv?mint:edge;
                    steps[i].text=t.description+"   "+(lv==0?"无":t.labels[lv-1])+(lv<3?"   >   "+t.labels[lv]:"");
                    Display(upgrade[i],lv==3?"已满级":"升级    /    "+db.Meta.prices[lv]+" 碎片",
                        lv==3?gold:profile.shards>=db.Meta.prices[lv]?mint:dim);
                }
                return;
            }
            for(int i=0;i<2;i++)
            {
                bool selected=Demo==(i==1);
                mode[i].color=selected?cyan:dim;
                modeLine[i].color=selected?cyan:edge;
            }
            for(int i=0;i<4;i++)
            {
                bool chosen=i==Pilot;
                Color c=Hex(db.Pilots[i].color);
                edges[i].color=chosen?c:edge;
                Display(state[i],profile.Available(i)?chosen?"已选择":"可出击":"待解锁",profile.Available(i)?chosen?c:dim:gold);
                if(!chosen) icons[i].localRotation=Quaternion.identity;
            }
            bool unlocked=profile.Available(Pilot);
            int cost=db.Pilots[3].unlockCost;
            notice.text=unlocked?"":profile.shards<cost?"碎片不足，通关任意模式也可解锁":"通关任意模式也可免费解锁";
            Display(go,unlocked?"开始出击     /     "+(Demo?"快速演示":"标准战役")+"   >>":"永久解锁    /    "+cost+" 碎片",unlocked?cyan:gold);
        }
        void Browse()
        {
            int mask=category==0?profile.guns:category==1?profile.modules:profile.enemies;
            int total=0;
            for(int k=0;k<Count;k++) if(category==3?profile.progress[k]>=db.Meta.achievements[k].target:(mask & (1<<k))!=0) total++;
            summary.text=(category==3?"成就达成  ":"图鉴收录  ")+total+" / "+Count+"      第 "+(page+1)+" / "+((Count+9)/10)+" 页      累计击杀 "+profile.totalKills;
            for(int j=0;j<10;j++)
            {
                int i=j+page*10;
                rows[j].enabled=markers[j].enabled=entry[j].enabled=body[j].enabled=number[j].enabled=i<Count;
                if(i>=Count) continue;
                bool known=(mask & (1<<i))!=0;
                string name,desc,flag=known?"已收录":"未发现";
                if(category==0)
                {
                    var w=db.Weapons[i];
                    name=w.name;
                    string tags="";
                    for(int t=0;t<4;t++) if(w.Has((Style)t)) tags+=db.Sets[t].name+"  ";
                    desc=tags+"    伤害  "+string.Join(" / ",w.damage)+"     射程  "+w.range;
                }
                else if(category==1) { var m=db.Modules[i]; name=m.name;desc=m.description; }
                else if(category==2)
                {
                    var e=db.Enemies[i]; name=e.name;
                    desc=(i>=8?"首领":"常规")+"    基础生命 "+e.hp+"     移速 "+e.speed+"     伤害 "+e.damage+"     废料 "+e.scrap;
                }
                else
                {
                    var a=db.Meta.achievements[i];
                    name=a.name;desc=a.description;
                    known=profile.progress[i]>=a.target;
                    flag=(known?"已达成    ":"")+profile.progress[i]+" / "+a.target;
                }
                entry[j].text=name;
                body[j].text=desc;
                markers[j].color=number[j].color=known?mint:dim;
                number[j].text=flag;
            }
        }
    }
}
