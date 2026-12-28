using System;
using UnityEngine;
using UnityEngine.UI;
using Overload.Core;
using static Overload.Presentation.ProceduralSprites;

namespace Overload.Presentation
{
    public sealed class ItemBar
    {
        public static readonly string[] Grades={"普通","精良","稀有","传奇"};
        public static readonly Color[] Colors={Hex("#B6CADA"),Hex("#58BCFF"),Hex("#D296FF"),Hex("#FFCF56")};
        readonly RectTransform[] cells=new RectTransform[16];
        readonly Image[] symbols=new Image[16], stripes=new Image[16];
        readonly Text[] amounts=new Text[16];
        readonly Gear[] keys=new Gear[16];
        readonly Text empty;
        readonly ProceduralSprites art;
        GameSimulation game;
        public ItemBar(UiFactory ui,ProceduralSprites sprites,Transform parent,bool compact,Action<GameSimulation,Gear> show)
        {
            art=sprites;
            float x=compact?355:278, y=compact?452:677, step=compact?38:55;
            if(!compact)
                ui.Label("战术道具",170,y,136,30,17,Hex("#91AAC4"),TextAnchor.MiddleLeft,parent);
            empty=ui.Label("尚未装备战术道具",640,y,560,32,15,Hex("#91AAC4"),parent:parent);
            for(int i=0;i<16;i++)
            {
                int index=i;
                var cell=cells[i]=ui.Plate(x+i*step,y,step-3,42,Hex("#172D46"),null,parent).rectTransform;
                stripes[i]=ui.Plate(640,381,step-4,2,Color.white,null,cell);
                symbols[i]=ui.Plate(640,357,compact?30:36,compact?30:36,Color.white,null,cell);
                float badgeX=compact?646:654;
                ui.Plate(badgeX,373,23,17,Hex("#051226E8"),null,cell);
                amounts[i]=ui.Label("",badgeX,373,26,24,12,Color.white,TextAnchor.MiddleCenter,cell);
                amounts[i].gameObject.AddComponent<Shadow>().effectDistance=new Vector2(1,-1);
                cell.GetComponent<Image>().raycastTarget=true;
                var button=cell.gameObject.AddComponent<Button>();
                button.navigation=new Navigation {mode=Navigation.Mode.None};
                button.onClick.AddListener(()=>show(game,keys[index]));
            }
        }
        public void Show(GameSimulation g)
        {
            game=g;
            int n=0;
            for(int i=0;i<g.Items.Length;i++)
            {
                if(g.Items[i]==0) continue;
                cells[n].gameObject.SetActive(true);
                symbols[n].sprite=art.Items[i];
                stripes[n].color=Colors[g.Data.Items[i].rarity-1];
                amounts[n].text="×"+g.Items[i];
                keys[n++]=(Gear)i;
            }
            empty.enabled=n==0;
            while(n<cells.Length) cells[n++].gameObject.SetActive(false);
        }
    }

    public sealed class ItemPreview
    {
        readonly GameObject panel;
        readonly Text title,grade,body,status;
        readonly Image icon,ring;
        public bool Visible=>panel.activeSelf;
        public ItemPreview(UiFactory ui,ProceduralSprites art)
        {
            var shade=ui.Plate(640,360,1280,720,Hex("#020A19ED"));
            shade.raycastTarget=true;
            panel=shade.gameObject;
            var close=panel.AddComponent<Button>();
            close.navigation=new Navigation {mode=Navigation.Mode.None};
            close.onClick.AddListener(Hide);
            var p=shade.transform;
            var block=ui.Plate(640,360,880,540,Hex("#0D1E35"),null,p);
            block.raycastTarget=true;
            block.gameObject.AddComponent<Button>().navigation=new Navigation {mode=Navigation.Mode.None};
            ui.Label("战术道具    /    装备信息",465,146,440,40,18,Hex("#9FB7D0"),TextAnchor.MiddleLeft,p);
            ui.Click("关闭    [ESC]",951,146,164,44,Hide,p);
            ui.Plate(640,187,792,1,Hex("#284059"),null,p);
            ui.Plate(374,356,246,246,Hex("#071427"),null,p);
            ring=ui.Plate(374,356,231,231,Color.white,art.Rotor,p);
            icon=ui.Plate(374,356,181,181,Color.white,null,p);
            grade=ui.Label("",374,536,270,58,17,Color.white,parent:p);
            title=ui.Label("",788,262,490,58,31,Color.white,TextAnchor.MiddleLeft,p);
            body=ui.Label("",788,381,490,158,20,Hex("#CEE2F7"),TextAnchor.MiddleLeft,p);
            status=ui.Label("",788,519,490,90,18,Hex("#57E8CF"),TextAnchor.MiddleLeft,p);
            Hide();
        }
        public void Hide()=>panel.SetActive(false);
        public void Show(GameSimulation g,Gear key,ProceduralSprites art)
        {
            var d=g.Data.Items[(int)key];
            int n=g.Count(key);
            icon.sprite=art.Items[(int)key];
            title.text=d.name;
            title.color=grade.color=ItemBar.Colors[d.rarity-1];
            ring.color=Fade(grade.color,.7f);
            grade.text=ItemBar.Grades[d.rarity-1]+"     /     基础价格  "+d.price;
            body.text=d.details;
            status.text=$"本局持有   {n} / {d.cap}      ·      不占武器槽";
            panel.SetActive(true);
        }
    }
}
