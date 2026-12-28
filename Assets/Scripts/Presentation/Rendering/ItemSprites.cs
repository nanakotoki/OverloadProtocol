using UnityEngine;
using Overload.Core;

namespace Overload.Presentation
{
    // Share the vector rasterizer, edge treatment and antialiasing with the weapon set.
    public sealed partial class WeaponSpriteFactory
    {
        internal static Sprite[] MakeItems()
        {
            var pen=new Painter();
            var items=new Sprite[16];
            for(int i=0;i<items.Length;i++)
            {
                pen.DrawItem((Gear)i);
                items[i]=pen.Finish(((Gear)i).ToString(),i/4+1);
            }
            return items;
        }

        sealed partial class Painter
        {
            void Bolt(int x,int y)
            {
                Poly(White,x+5,y+25,x-17,y-3,x-3,y-3,x-9,y-25,x+18,y+6,x+4,y+6);
            }
            void Lens(byte c)
            {
                Disc(Ink,64,64,46); Disc(Trim,64,64,40); Disc(Ink,64,64,34);
                Disc(c,64,64,26); Disc(Ink,64,64,19);
                Disc(White,47,82,5);
            }
            public void DrawItem(Gear item)
            {
                System.Array.Clear(pixels,0,pixels.Length);
                switch(item)
                {
                    case Gear.Coolant:
                        Box(Trim,46,99,36,14);
                        Poly(Ink,47,97,81,97,81,86,97,73,97,25,85,15,43,15,31,25,31,73,47,86);
                        Poly(Cool,38,59,58,66,90,55,90,27,82,21,46,21,38,27);
                        Box(White,47,33,6,22); Box(Edge,44,73,40,5); Box(Plate,50,86,27,7);
                        Disc(White,75,46,5);
                        break;
                    case Gear.Claw:
                        Pair(Plate,18,64,18,42,48,19,86,19,108,47,77,33,54,36,38,53,38,64);
                        Pair(Heat,44,25,83,22,99,39,78,30,52,32);
                        Socket(30,64,17,Cool);
                        Poly(Trim,50,64,71,43,93,64,71,85);
                        Box(White,65,58,12,12);
                        break;
                    case Gear.Plate:
                        Poly(Trim,21,99,64,112,107,99,99,42,64,13,29,42);
                        Poly(Steel,30,91,64,101,98,91,91,48,64,25,37,48);
                        Poly(Plate,64,100,98,91,91,48,64,25);
                        for(int y=0;y<=20;y+=20)
                            Poly(White,42,74-y,64,65-y,86,74-y,86,82-y,64,73-y,42,82-y);
                        break;
                    case Gear.Thruster:
                        Poly(Trim,32,39,32,82,64,113,96,82,96,39,77,50,51,50);
                        Poly(Ink,51,46,51,90,64,104,77,90,77,46);
                        Box(Plate,47,47,34,9); Disc(Cool,64,78,9);
                        Poly(Cool,48,39,64,11,80,39); Box(White,59,30,10,11);
                        break;
                    case Gear.Lens:
                        Lens(Cool);
                        Box(White,58,58,12,12);
                        Pair(White,61,11,67,11,67,36,61,36);
                        Box(White,11,61,25,6); Box(White,92,61,25,6);
                        break;
                    case Gear.Glass:
                        Poly(Trim,16,75,38,100,90,100,112,75,64,16);
                        Poly(Indigo,20,74,108,74,64,20);
                        Poly(Cool,39,73,89,73,64,21);
                        Poly(White,42,77,64,98,86,77);
                        Poly(Ink,76,98,57,69,66,63,55,42,78,66,68,71);
                        break;
                    case Gear.Mines:
                        for(int i=0;i<4;i++)
                        {
                            Box(Plate,24+i*23,28,11,72);
                            Box(Plate,28,24+i*23,72,11);
                        }
                        Socket(64,64,40,Trim);
                        Disc(Heat,64,64,20); Disc(White,64,64,9);
                        break;
                    case Gear.Shield:
                        Box(Trim,38,20,52,82); Box(Edge,50,102,28,10);
                        Box(Ink,43,25,42,72);
                        for(int i=0;i<3;i++) Box(Cool,47,30+i*22,34,14);
                        Poly(White,61,71,84,79,105,71,101,47,84,33,67,47);
                        Poly(Steel,69,66,84,71,97,66,94,50,84,41,74,50);
                        break;
                    case Gear.Combo:
                        for(int i=0;i<3;i++)
                        {
                            int y=i*26;
                            Poly(i==2?White:Trim,24,17+y,64,38+y,104,17+y,104,34+y,64,55+y,24,34+y);
                        }
                        break;
                    case Gear.Deflect:
                        Poly(Trim,20,32,20,94,46,110,46,17);
                        Box(White,31,43,6,47);
                        Poly(Cool,99,99,46,64,85,40,78,29,109,33,101,59,93,50,67,64,106,90);
                        Disc(Heat,98,96,10);
                        break;
                    case Gear.Med:
                        Poly(White,15,15,45,56,57,44);
                        Poly(Trim,31,49,73,91,91,73,49,31);
                        Poly(Crimson,43,52,68,77,79,66,54,41);
                        Poly(White,60,93,69,102,102,69,93,60);
                        Poly(Plate,77,85,97,105,105,97,85,77);
                        Poly(White,85,106,93,114,114,93,106,85);
                        break;
                    case Gear.Magnet:
                        Disc(Trim,64,57,43); Disc(0,64,57,21);
                        Box(0,43,57,42,22); Box(Trim,21,54,22,47); Box(Trim,85,54,22,47);
                        Box(White,21,86,22,15); Box(White,85,86,22,15);
                        Poly(Cool,65,111,50,78,62,78,58,58,79,89,66,89);
                        break;
                    case Gear.Battery:
                        for(int i=0;i<2;i++)
                        {
                            int x=20+i*48;
                            Box(Trim,x,24,40,77); Box(Edge,x+9,101,22,8);
                            Box(i==0?Steel:Indigo,x+4,28,32,69); Bolt(x+20,65);
                        }
                        break;
                    case Gear.Interest:
                        Box(Plate,25,25,78,78);
                        for(int i=0;i<4;i++)
                        {
                            Box(Trim,35+i*17,14,7,100); Box(Trim,14,35+i*17,100,7);
                        }
                        Box(Ink,29,29,70,70); Socket(64,64,31,Trim);
                        Disc(Heat,64,64,19); Poly(White,54,64,64,78,74,64,64,50);
                        break;
                    case Gear.Cloak:
                        Poly(Trim,14,33,39,93,64,110,89,93,114,33,83,45,64,18,45,45);
                        Poly(Indigo,39,38,49,87,64,99,80,87,89,39,64,26);
                        Poly(Ink,45,71,64,87,83,71,64,45);
                        Pair(White,50,69,61,65,61,60,50,63);
                        Box(Cool,69,61,9,7);
                        break;
                    case Gear.Execution:
                        Lens(Crimson);
                        Poly(White,49,64,64,83,79,64,64,45);
                        Pair(Trim,15,35,15,14,36,14,36,20,21,20,21,35);
                        Pair(Trim,113,35,113,14,92,14,92,20,107,20,107,35);
                        break;
                }
                Outline();
            }
        }
    }
}
