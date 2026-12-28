using System;
using Overload.Core;
using UnityEngine;
using UnityEngine.UI;
using static Overload.Presentation.ProceduralSprites;

namespace Overload.Presentation
{
    public abstract class StationView
    {
        protected readonly UiFactory ui;
        protected readonly ProceduralSprites art;
        protected readonly RectTransform root;
        protected readonly Color navy=Hex("#101F35"), ink=Hex("#091428"), edge=Hex("#263F5B"),
            dim=Hex("#A1B9D0"), gold=Hex("#FFD467"), mint=Hex("#51ECCA"), white=Color.white,
            rose=Hex("#FF8197"), cyan=Hex("#65DDFF");
        protected readonly Color[] tier={ Hex("#9CB6D1"),Hex("#5DBFFF"),Hex("#CB91FF"),Hex("#FF8059") };
        protected GameSimulation game;
        protected readonly Action changed;
        public bool Visible => root.gameObject.activeSelf;
        public void Hide() => root.gameObject.SetActive(false);
        protected StationView(UiFactory factory,ProceduralSprites sprites,Action onChange)
        {
            ui=factory; art=sprites; changed=onChange;
            var block=ui.Plate(640,360,1280,720,Hex("#020916EF"));
            block.raycastTarget=true;
            root=block.rectTransform;
            Hide();
        }
        protected Image Box(float x,float y,float w,float h,Color c,Sprite sprite=null) =>
            ui.Plate(x,y,w,h,c,sprite,root);
        protected Text TextAt(float x,float y,float w,float h,int size,Color tint,string value="",bool left=false) =>
            ui.Label(value,x,y,w,h,size,tint,left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter,root);
        protected Text ButtonAt(float x,float y,float w,float h,string label,Action click) =>
            ui.Click(label,x,y,w,h,click,root);
        protected Color Tint(int style) => style==4 ? mint:Hex(game.Data.Sets[style].color);
        protected string StyleName(int style) => style==4?"通用":game.Data.Sets[style].name;
        protected static void Display(Text label,string value,Color tint)
        {
            label.text=value; label.color=tint;
        }
    }

    public sealed class DraftAndEventView : StationView
    {
        readonly Text title, subtitle, skip;
        readonly Text[] tag=new Text[3], name=new Text[3], body=new Text[3], option=new Text[3], level=new Text[3];
        readonly Image[] accent=new Image[3], icon=new Image[3], rotor=new Image[3];
        readonly Sprite[] symbols;
        public DraftAndEventView(UiFactory factory,ProceduralSprites sprites,Action onChange)
            :base(factory,sprites,onChange)
        {
            symbols=new[]{art.Bolt,art.Enemies[5],art.Ship,art.Enemies[1],art.Cross};
            title=TextAt(640,83,990,56,34,white);
            subtitle=TextAt(640,133,960,32,17,dim);
            for(int i=0;i<3;i++)
            {
                int k=i;
                float x=640+(i-1)*362;
                Box(x,380,338,402,edge);
                Box(x,380,336,400,navy);
                accent[i]=Box(x,180,336,4,cyan);
                tag[i]=TextAt(x-66,215,160,28,16,cyan,"",true);
                level[i]=TextAt(x+91,215,132,28,15,dim);
                rotor[i]=Box(x,288,100,100,cyan,art.Rotor);
                icon[i]=Box(x,288,58,58,white,art.Bolt);
                name[i]=TextAt(x,365,310,44,25,white);
                body[i]=TextAt(x,445,283,108,18,dim);
                option[i]=ButtonAt(x,536,284,48,"",()=>Choose(k));
            }
            skip=ButtonAt(640,636,190,40,"跳过本次选择",()=>Choose(-1));
        }

        void Choose(int i)
        {
            bool ok=game.PhaseState==RunPhase.Draft?game.ChooseDraft(i):game.ChooseProtocol(i);
            if(ok) changed();
        }

        public void Show(GameSimulation sim)
        {
            game=sim;
            root.gameObject.SetActive(true);
            bool draft=game.PhaseState==RunPhase.Draft;
            var protocol=game.Data.Protocols[game.ProtocolIndex];
            title.text=draft?"选择核心模块":protocol.name;
            subtitle.text=$"第 {game.WaveNumber} 波完成    /    HP  {game.Player.Hp} / {game.MaxHp}    /    废料  {game.Player.Scrap}    /    "+
                (game.BossReward>0?$"首领奖励 +{game.BossReward}    /    ":"")+
                (draft?"免费选择一项":"奇遇终端    选择一项协议");
            skip.gameObject.SetActive(draft);
            // The button plate precedes its label in the factory hierarchy.
            root.GetChild(skip.transform.GetSiblingIndex()-1).gameObject.SetActive(draft);
            for(int i=0;i<3;i++)
            {
                int id=game.Draft[i];
                var m=game.Data.Modules[Math.Max(0,id)];
                int style=draft?m.style:i==0?1:i==1?3:4;
                Color c=Tint(style);
                accent[i].color=icon[i].color=c;
                rotor[i].color=Fade(c,.55f);
                icon[i].sprite=symbols[style];
                if(draft)
                {
                    bool match=style<4 && game.Tags[style]>0;
                    Display(tag[i],StyleName(style)+(match?"  /  协同":""),c);
                    level[i].text=id<0?"":"当前  "+game.Stacks[id]+" / "+m.cap+" 层";
                    name[i].text=id<0?"暂无模块":m.name;
                    body[i].text=id<0?"":m.description.TrimEnd('。');
                    Display(option[i],id<0?"已满级":$"装配   +1   /   第 {game.Stacks[id]+1} 层",c);
                }
                else
                {
                    Display(tag[i],"协议   0"+(i+1),c);
                    level[i].text="";
                    name[i].text=i==0?"方案 A":i==1?"方案 B":"方案 C";
                    body[i].text=protocol.choices[i].TrimEnd('。').Replace("，","，\n");
                    bool ok=game.CanChoose(i);
                    Display(option[i],ok?"执行协议":"条件不足",ok?c:dim);
                }
            }
        }
    }
}
