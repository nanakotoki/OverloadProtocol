using System;
using Overload.Core;
using UnityEngine;
using static System.MathF;

namespace Overload.Presentation
{
    public enum Cue { Arc, Flak, Missile, Blade, Laser, Hit, Blast, Pickup, Dash, Graze, Pulse, Merge }

    public sealed class ProceduralSfx
    {
        public const int Rate=32000;
        const float Tau=2*PI;
        static readonly float[] length={.13f,.19f,.24f,.16f,.15f,.065f,.30f,.18f,.19f,.21f,.63f,.54f};
        // Voice budgets are peak amplitudes after normalization, including overlapping tails.
        static readonly int[] copies={1,1,1,1,1,2,2,3,1,1,1,1};
        static readonly float[] peak={.044f,.065f,.047f,.05f,.035f,.025f,.055f,.028f,.05f,.034f,.102f,.059f};
        static readonly float[] spacing={.065f,.09f,.1f,.09f,.075f,.033f,.08f,.034f,.12f,.054f,.3f,.16f};
        static readonly int[] scale={0,2,4,7,9,12,14,16};
        readonly AudioSource[][] voices=new AudioSource[12][];
        readonly AudioClip[] bank=new AudioClip[12];
        readonly double[] next=new double[12];
        readonly float[] gain=new float[12];
        double pickupTime=double.NegativeInfinity;
        int step;
        float volume;
        public int PlayedMask {get; private set;}

        public ProceduralSfx(GameObject host)
        {
            for(int i=0;i<bank.Length;i++)
            {
                var pcm=Samples((Cue)i);
                var clip=bank[i]=AudioClip.Create("OP "+(Cue)i,pcm.Length,1,Rate,false);
                clip.SetData(pcm,0);
                var group=voices[i]=new AudioSource[copies[i]];
                for(int j=0;j<group.Length;j++)
                {
                    var v=group[j]=host.AddComponent<AudioSource>();
                    v.playOnAwake=false;
                    v.spatialBlend=0;
                    v.clip=clip;
                }
            }
        }

        static float Tone(float f,float t)=>Sin(Tau*f*t);
        public static float[] Samples(Cue kind)
        {
            int k=(int)kind;
            var pcm=new float[(int)(Rate*length[k])];
            var rng=new SeededRng((uint)(639+k));
            float low=0,slow=0,max=0;
            for(int i=0;i<pcm.Length;i++)
            {
                float t=i/(float)Rate,u=i/(float)(pcm.Length-1);
                float n=rng.Value()*2-1;
                low+=.32f*(n-low);
                slow+=.065f*(low-slow);
                float band=low-slow;
                float a;
                switch(kind)
                {
                    case Cue.Arc:
                        a=(.45f*Sin(Tau*(1680-3900*t)*t+1.9f*Tone(186,t))+band)*(.65f+.35f*Tone(49,t))*Exp(-18*t);
                        break;
                    case Cue.Flak:
                        a=(1.9f*low+.72f*Tone(164-340*t,t))*Exp(-22*t)+.52f*band*Exp(-85*Abs(t-.036f));
                        break;
                    case Cue.Missile:
                        a=(.85f*band+.33f*Tone(118+1060*t,t))*Sin(PI*Pow(u,.58f));
                        break;
                    case Cue.Blade:
                        a=(band+.28f*Tone(1840-4800*t,t))*Sin(PI*u)*Exp(-6*t);
                        break;
                    case Cue.Laser:
                        a=(Tone(956-2150*t,t)+.27f*Tone(1912-4300*t,t))*Exp(-22*t);
                        break;
                    case Cue.Hit:
                        a=(1.4f*band+Tone(455-3020*t,t))*Exp(-62*t);
                        break;
                    case Cue.Blast:
                        a=(3.6f*slow+Tone(101-116*t,t)+.62f*low*Exp(-22*t))*Exp(-13*t);
                        break;
                    case Cue.Pickup:
                        a=(Tone(587.33f,t)+.37f*Tone(1181,t)*Exp(-17*t))*Exp(-19*t);
                        break;
                    case Cue.Dash:
                        a=(2*slow+.52f*Tone(516-1250*t,t))*Sin(PI*u)*Exp(-5*t);
                        break;
                    case Cue.Graze:
                        a=(Tone(1568,t)+.32f*Tone(2352,t))*Exp(-16*t);
                        break;
                    case Cue.Pulse:
                        float phase=Tau*(48*t+2.8f*(1-Exp(-46*t)));
                        a=(Sin(phase)+.39f*Sin(phase*2)+.15f*Sin(phase*3))*Exp(-5.7f*t)+low*Exp(-12*t);
                        break;
                    default:
                        a=Tone(293.66f,t)+.78f*Tone(369.99f,t)+.68f*Tone(440,t)+.5f*Tone(880,t)*Exp(-8*t);
                        a*=Exp(-5.5f*t);
                        break;
                }
                pcm[i]=a*Min(1,t/.002f)*Min(1,(1-u)*12);
                max=Max(max,Abs(pcm[i]));
            }
            for(int i=0;i<pcm.Length;i++) pcm[i]*=peak[k]/max;
            return pcm;
        }

        public static float PickupPitch(int index)=>Pow(2,scale[Math.Clamp(index,0,scale.Length-1)]/12f);
        public static int PickupStep(int previous,double interval)=>interval>.4+1e-7?0:Math.Min(previous+1,scale.Length-1);

        public void SetVolume(float value)
        {
            volume=value;
            for(int i=0;i<voices.Length;i++) foreach(var v in voices[i]) v.volume=volume*gain[i];
        }
        public void Stop()
        {
            foreach(var group in voices) foreach(var v in group) v.Stop();
            Array.Clear(next,0,next.Length);
            pickupTime=double.NegativeInfinity;
        }
        public void Dispose()
        {
            Stop();
            foreach(var clip in bank) UnityEngine.Object.Destroy(clip);
        }

        public void Play(Cue cue,float pitch=1,float strength=1)
        {
            int i=(int)cue;
            double now=AudioSettings.dspTime;
            if(cue==Cue.Pickup)
            {
                step=PickupStep(step,now-pickupTime);
                pickupTime=now;
                pitch=PickupPitch(step);
            }
            if(volume<=0 || now<next[i]) return;
            foreach(var v in voices[i])
            {
                if(v.isPlaying) continue;
                v.pitch=Min(3,pitch);
                gain[i]=Mathf.Clamp01(strength);
                v.volume=volume*gain[i];
                v.Play();
                PlayedMask|=1<<i;
                next[i]=now+spacing[i];
                break;
            }
        }

        public void Feed(CombatEvent e,GameDatabase db)
        {
            switch(e.Kind)
            {
                case EventKind.WeaponFired:
                    switch(e.Gun)
                    {
                        case Gun.Flak: Play(Cue.Flak); break;
                        case Gun.Missile: case Gun.Mortar: Play(Cue.Missile); break;
                        case Gun.Saw: Play(Cue.Blade,1.45f,.55f); break;
                        case Gun.Turret: Play(Cue.Flak,1.6f,.55f); break;
                        case Gun.Prism: Play(Cue.Laser,1.22f,.62f); break;
                        default: Play(Cue.Arc); break;
                    }
                    break;
                case EventKind.Lightning: Play(Cue.Arc,.85f); break;
                case EventKind.Slash: Play(Cue.Blade); break;
                case EventKind.Beam: Play(Cue.Laser,e.Gun==Gun.Rail?.72f:1); break;
                case EventKind.DamageDealt: Play(Cue.Hit,e.Critical?1.5f:e.Wall?.65f:1); break;
                case EventKind.PlayerDamaged: Play(Cue.Flak,.56f); break;
                case EventKind.DrillImpact: case EventKind.WallImpact: Play(Cue.Blast,.71f); break;
                case EventKind.EnemyKilled: case EventKind.Explosion: Play(Cue.Blast,e.Kind==EventKind.Explosion?.92f:1.4f); break;
                case EventKind.ScrapPickedUp: Play(Cue.Pickup); break;
                case EventKind.PlayerDashed: Play(Cue.Dash); break;
                case EventKind.PhaseThroughTriggered: case EventKind.GrazeTriggered:
                case EventKind.ZoneCharged: case EventKind.BeamCrossed: Play(Cue.Graze); break;
                case EventKind.OverloadTriggered: case EventKind.BossDefeated: Play(Cue.Pulse); break;
                case EventKind.BossPhaseChanged: Play(Cue.Pulse,1.35f); break;
                case EventKind.WeaponMerged: Play(Cue.Merge); break;
                case EventKind.SetTriggered: Play(Cue.Graze,.58f+.14f*e.Style,.47f); break;
                case EventKind.ItemTriggered:
                    Play((Gear)e.Style==Gear.Mines?Cue.Blast:(Gear)e.Style==Gear.Deflect?Cue.Arc:Cue.Pickup,
                        .75f+.045f*e.Style,.58f);
                    break;
                case EventKind.ModuleTriggered:
                    int style=db.Modules[e.Style].style;
                    Play(style==0?Cue.Arc:style==1?Cue.Blast:style==2?Cue.Dash:style==3?Cue.Laser:Cue.Graze,
                        .8f+.1f*(e.Style%4),.42f);
                    break;
            }
        }
    }
}
