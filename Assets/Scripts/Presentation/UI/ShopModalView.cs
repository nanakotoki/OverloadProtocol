using System;
using Overload.Core;
using UnityEngine;
using UnityEngine.UI;
using static Overload.Presentation.ProceduralSprites;

namespace Overload.Presentation
{
    public sealed class ShopModalView : StationView
    {
        readonly Text modules, wallet,refresh,next,stats,badges,status,autoLabel,selection,sell,merge;
        readonly Text[] slot=new Text[4],hint=new Text[6],name=new Text[6],detail=new Text[6],
            buy=new Text[6],locked=new Text[6],style=new Text[6];
        readonly Image[] frame=new Image[4],stripe=new Image[6],symbol=new Image[6],ring=new Image[6];
        readonly RectTransform[] cards=new RectTransform[6];
        readonly RectTransform[] buyArea=new RectTransform[6],lockArea=new RectTransform[6];
        readonly Sprite[] icons;
        readonly ItemBar inventory;
        readonly GameObject menu;
        bool auto=true;
        int chosen;
        string note="点击已装备的武器可出售或合成";

        public ShopModalView(UiFactory factory,ProceduralSprites sprites,Action onChange,Action<GameSimulation,Gear> preview)
            :base(factory,sprites,onChange)
        {
            icons=new[]{art.Bolt,art.Rotor,art.Arrow,art.Enemies[0],art.Enemies[1],
                art.Ring,art.Slash,art.Saw,art.Enemies[7],art.Cross};
            Box(640,380,1120,660,ink);
            inventory=new ItemBar(ui,art,root,false,preview);
            Box(640,84,1120,68,navy);
            TextAt(210,84,210,44,26,white,"波间补给站",true);
            wallet=TextAt(410,84,210,36,21,mint);
            autoLabel=ButtonAt(643,84,175,40,"",()=>{ auto=!auto; Render(); });
            refresh=ButtonAt(820,84,150,40,"",()=>ActionResult(game.Refresh(),"商品已刷新"));
            next=ButtonAt(1045,84,260,44,"",()=>{ if(game.ContinueRun()) changed(); });
            next.color=mint;
            for(int i=0;i<4;i++)
            {
                int k=i;
                float x=185+i*181;
                frame[i]=Box(x,198,170,130,edge);
                slot[i]=ButtonAt(x,198,166,126,"",()=>Select(k));
            }
            Box(1005,198,344,130,navy);
            stats=TextAt(1005,178,320,72,15,white);
            badges=TextAt(1005,235,320,46,15,gold);
            status=TextAt(640,285,1060,32,16,dim);
            modules=TextAt(640,308,1070,24,14,mint);
            var row=Box(640,486,1080,326,Color.clear).gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing=16;
            row.childAlignment=TextAnchor.MiddleCenter;
            row.childControlWidth=row.childControlHeight=false;
            row.childForceExpandWidth=row.childForceExpandHeight=false;
            for(int i=0;i<6;i++)
            {
                int k=i;
                var card=cards[i]=ui.Plate(640,360,258,326,navy,null,row.transform).rectTransform;
                stripe[i]=ui.Plate(640,210,258,26,edge,null,card);
                hint[i]=ui.Label("",640,210,155,26,15,gold,parent:card);
                ring[i]=ui.Plate(640,273,91,91,dim,art.Rotor,card);
                symbol[i]=ui.Plate(640,273,50,50,white,icons[i],card);
                name[i]=ui.Label("",640,339,155,36,18,white,parent:card);
                style[i]=ui.Label("",640,371,155,27,15,dim,parent:card);
                detail[i]=ui.Label("",640,415,155,56,15,dim,parent:card);
                detail[i].fontSize=14;
                detail[i].rectTransform.sizeDelta=new Vector2(159,69);
                var inspect=ui.Plate(640,275,145,94,Color.clear,null,card);
                inspect.raycastTarget=true;
                var button=inspect.gameObject.AddComponent<Button>();
                button.navigation=new Navigation {mode=Navigation.Mode.None};
                button.onClick.AddListener(()=>{ if(game.Shop[k].IsItem) preview(game,game.Shop[k].Item); });
                buy[i]=ui.Click("",596,483,146,48,()=>Purchase(k),card);
                buyArea[i]=(RectTransform)card.GetChild(card.childCount-2);
                locked[i]=ui.Click("",719,483,76,48,()=>ActionResult(game.ToggleLock(k),"锁定的商品会保留至下次刷新"),card);
                lockArea[i]=(RectTransform)card.GetChild(card.childCount-2);
            }
            var modal=Box(640,360,1280,720,Hex("#040B19DC"));
            modal.raycastTarget=true;
            menu=modal.gameObject;
            ui.Plate(640,360,544,225,navy,null,menu.transform);
            selection=ui.Label("",640,312,510,78,22,white,TextAnchor.MiddleCenter,menu.transform);
            sell=ui.Click("",482,402,144,52,()=>ActionResult(game.Sell(chosen),"已出售"),menu.transform);
            merge=ui.Click("",640,402,144,52,()=>ActionResult(game.Merge(chosen),"合成成功"),menu.transform);
            ui.Click("返回",798,402,144,52,()=>menu.SetActive(false),menu.transform);
            menu.SetActive(false);
        }
        void Select(int index)
        {
            if(index>=game.SlotCount) return;
            var s=game.Slots[index];
            chosen=index;
            selection.text=game.Data.Weapons[(int)s.Gun].name+"   /   T"+s.Tier+"\n"+Summary(s.Gun,s.Tier);
            sell.text="出售  +"+game.SalePrice(index);
            bool ok=game.Match(s.Gun,s.Tier,index)>=0;
            Display(merge,ok?"合成 T"+(s.Tier+1):"无法合成",ok?gold:dim);
            menu.SetActive(true);
        }
        void ActionResult(bool success,string value)
        {
            menu.SetActive(false);
            note=success?value:"条件不足，操作未执行";
            changed();
        }
        void Purchase(int i)
        {
            var offer=game.Shop[i];
            if(!offer.Available) return;
            if(offer.IsItem)
            {
                if(!game.CanBuy(i))
                {
                    note=game.Count(offer.Item)>=game.Data.Items[(int)offer.Item].cap?"道具层数已满":
                        game.Player.Scrap<offer.Cost?"废料不足":game.SlotCount==0?"请先装备武器":"生命上限不足";
                    Render();
                    return;
                }
                bool bought=game.Buy(i);
                ActionResult(bought,"已装备   /   "+game.Data.Items[(int)offer.Item].name+"   ×"+game.Count(offer.Item));
                return;
            }
            string message="购买成功";
            if(offer.Available && game.Match(offer.Gun,offer.Tier)>=0 && (auto || game.SlotCount==4))
                message="合成成功   /   "+game.Data.Weapons[(int)offer.Gun].name;
            ActionResult(game.Buy(i,auto),message);
        }

        string Summary(Gun gun,int level)
        {
            var w=game.Data.Weapons[(int)gun];
            int t=level-1;
            int count=gun==Gun.Flak || gun==Gun.Missile?w.count[t]:1;
            float cooldown=gun==Gun.Turret?w.interval:w.cooldown[t];
            float dps=w.damage[t]*count/cooldown*game.AttackRate*(w.Has(Style.Blast)?game.BlastRate:1)*(1+game.Player.GlobalBonus+game.ItemPower);
            return (gun==Gun.Turret?"单塔 ":"基础 ")+$"DPS  {dps:0}";
        }
        public void Show(GameSimulation sim)
        {
            if(!Visible) note=sim.LastInterest>0?"炼金转化芯片   /   利息 +"+sim.LastInterest+" 废料":"点击装备管理武器    /    点击道具图标查看详情";
            game=sim;
            root.gameObject.SetActive(true);
            Render();
        }
        static void Layout(RectTransform rect,Text label,float x,float width)
        {
            label.rectTransform.anchoredPosition=rect.anchoredPosition=new Vector2(x,-123);
            label.rectTransform.sizeDelta=rect.sizeDelta=new Vector2(width,48);
            label.fontSize=width<100?14:16;
        }
        void Render()
        {
            inventory.Show(game);
            wallet.text="废料   "+game.Player.Scrap;
            refresh.text=game.RefreshCost==0?"免费刷新":"刷新  ("+game.RefreshCost+")";
            refresh.color=game.RefreshCost<=game.Player.Scrap?white:dim;
            Display(autoLabel,auto?"自动合成   开":"自动合成   关",auto?cyan:dim);
            next.text=game.SlotCount>0?(game.Demo?"快速 "+(game.WaveReached+1)+"/8    W"+game.NextWave+"   >>":"开始第 "+game.NextWave+" 波   >>"):"请先装备武器";
            status.text=note;
            float width=(1080+16f)/game.Shop.Length-16;
            for(int j=0;j<cards.Length;j++)
            {
                bool active=j<game.Shop.Length;
                cards[j].gameObject.SetActive(active);
                if(!active) continue;
                cards[j].sizeDelta=new Vector2(width,326);
                stripe[j].rectTransform.sizeDelta=new Vector2(width,26);
                // The longest name needs room for seven Han characters plus its tier.
                name[j].rectTransform.sizeDelta=new Vector2(width-10,36);
                name[j].fontSize=width<190?16:18;
                float lockWidth=width>240?76:54;
                float buyWidth=width-lockWidth-28;
                Layout(buyArea[j],buy[j],-width*.5f+10+buyWidth*.5f,buyWidth);
                Layout(lockArea[j],locked[j],width*.5f-10-lockWidth*.5f,lockWidth);
            }
            var list=new System.Text.StringBuilder();
            for(int id=0;id<game.Stacks.Length;id++)
            {
                if(game.Stacks[id]==0) continue;
                if(list.Length>0) list.Append("   /   ");
                list.Append(game.Data.Modules[id].name).Append(" ×").Append(game.Stacks[id]);
            }
            modules.text=list.ToString();
            modules.resizeTextForBestFit=true;
            modules.resizeTextMinSize=10;
            modules.resizeTextMaxSize=14;
            stats.text=$"HP  {game.Player.Hp} / {game.MaxHp}     伤害  +{game.Player.GlobalBonus+game.ItemPower:P0}    暴击  {game.CritChance:P0}\n"+
                $"攻速  {game.AttackRate:P0}    爆破攻速  {game.BlastRate*game.AttackRate:P0}\n冲刺  {game.DashCooldown:0.00} 秒    充能  {game.ChargeRate:P0}";
            badges.text="";
            for(int i=0;i<4;i++)
            {
                badges.text+=(i==2?"\n":"")+StyleName(i)+"  "+game.Tags[i]+"/4"+(game.Tags[i]>=2?" 激活":"")+"      ";
                if(i<game.SlotCount)
                {
                    var s=game.Slots[i];
                    frame[i].color=tier[s.Tier-1];
                    Display(slot[i],$"T{s.Tier}    /    0{i+1}\n\n"+game.Data.Weapons[(int)s.Gun].name+
                        "\n"+Summary(s.Gun,s.Tier),frame[i].color);
                }
                else { frame[i].color=edge; Display(slot[i],"空槽   0"+(i+1),dim); }
            }
            for(int i=0;i<game.Shop.Length;i++)
            {
                var o=game.Shop[i];
                ring[i].enabled=symbol[i].enabled=o.Available;
                if(!o.Available)
                {
                    stripe[i].color=edge;
                    hint[i].text=detail[i].text=style[i].text=locked[i].text=buy[i].text="";
                    Display(name[i],"已售出",dim);
                    continue;
                }
                if(o.IsItem)
                {
                    var d=game.Data.Items[(int)o.Item];
                    int n=game.Count(o.Item);
                    Color tint=ItemBar.Colors[d.rarity-1];
                    stripe[i].color=Color.Lerp(navy,tint,.2f);
                    Display(hint[i],"战术道具   /   "+ItemBar.Grades[d.rarity-1],tint);
                    symbol[i].sprite=art.Items[(int)o.Item];
                    symbol[i].color=white;
                    symbol[i].rectTransform.sizeDelta=new Vector2(76,76);
                    ring[i].color=Fade(tint,.64f);
                    Display(name[i],d.name,tint);
                    Display(style[i],$"已购  {n} / {d.cap}",dim);
                    detail[i].text=d.description;
                    Display(buy[i],n==d.cap?"已满":"购买  "+o.Cost,game.CanBuy(i)?mint:dim);
                    Display(locked[i],o.Locked?"解锁":"锁定",o.Locked?gold:white);
                    continue;
                }
                symbol[i].rectTransform.sizeDelta=new Vector2(50,50);
                var w=game.Data.Weapons[(int)o.Gun];
                bool match=game.Match(o.Gun,o.Tier)>=0;
                stripe[i].color=match?Hex("#634623"):edge;
                Display(hint[i],match?$"可合成 T{o.Tier+1}！":"T"+o.Tier,match?gold:tier[o.Tier-1]);
                symbol[i].sprite=icons[(int)o.Gun];
                Display(name[i],"T"+o.Tier+"   "+w.name,tier[o.Tier-1]);
                string tags="";
                for(int j=0;j<4;j++)
                {
                    if(!w.Has((Style)j)) continue;
                    if(tags.Length==0) symbol[i].color=style[i].color=Tint(j);
                    tags+=StyleName(j)+"  ";
                }
                ring[i].color=Fade(symbol[i].color,.6f);
                style[i].text=tags;
                detail[i].text=Summary(o.Gun,o.Tier)+"\n射程  "+Mathf.RoundToInt(w.range*game.Reach)+" 像素";
                Display(buy[i],!match && game.SlotCount>=4?"槽位已满":"购买  "+o.Cost,game.CanBuy(i)?mint:dim);
                Display(locked[i],o.Locked?"解锁":"锁定",o.Locked?gold:white);
            }
        }
    }
}
