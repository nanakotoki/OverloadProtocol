using System;
using Overload.Core;
using UnityEngine;
using static System.MathF;

namespace Overload.Presentation
{
    public sealed class ProceduralBgm
    {
        public const int Seconds=8;
        public static int Bpm(bool boss)=>boss?138:118;
        readonly AudioSource[] tracks=new AudioSource[2];
        float volume,mix;
        public bool Boss {get; private set;}

        public ProceduralBgm(GameObject host)
        {
            for(int i=0;i<2;i++)
            {
                bool boss=i==1;
                float[] pcm=Samples(boss);
                var clip=AudioClip.Create("OP pulse "+Bpm(boss),pcm.Length,1,ProceduralSfx.Rate,false);
                clip.SetData(pcm,0);
                var v=tracks[i]=host.AddComponent<AudioSource>();
                v.playOnAwake=false;
                v.loop=true;
                v.volume=0;
                v.spatialBlend=0;
                v.clip=clip;
            }
        }

        // Quarter-note events keep their native tempo. Neither tempo divides 8 s evenly,
        // so a short release and pickup fill close the bar over a continuous periodic drone.
        public static float[] Samples(bool boss)
        {
            const int rate=ProceduralSfx.Rate;
            const float tau=2*PI;
            var pcm=new float[Seconds*rate];
            int[] bass=boss?new[]{0,0,3,0,-2,0,7,5,0,0,3,7,-2,-2,3,0,5,0,0}
                :new[]{0,0,7,0,3,3,10,5,0,0,12,7,-2,5,3,0};
            int[] accents=boss?new[]{12,19,15,24,19,22,14,15}:new[]{19,24,15,22,12,26,19,15};
            float beat=60f/Bpm(boss);
            float root=boss?49f:55f;
            var rng=new SeededRng(boss?414u:518u);
            float peak=0,last=0;
            for(int i=0;i<pcm.Length;i++)
            {
                float t=i/(float)rate;
                int q=(int)(t/beat);
                float offset=t-q*beat;
                float step=beat*.25f;
                int n=(int)(t/step);
                float f=root*Pow(2,bass[q%bass.Length]/12f);
                float local=offset;
                float env=Min(1,local*125)*Min(1,(beat-local)*32)*Exp(-4*local);
                float sub=(Sin(tau*f*local)+.33f*Sin(tau*f*2*local)+.14f*Sin(tau*f*3*local))*env;
                float kd=boss?beat*.5f:beat;
                float k=t%kd;
                float kick=Sin(tau*(46*k+3.15f*(1-Exp(-39*k))))*Exp(-21*k)*Min(1,k*950)*Min(1,(kd-k)*130);
                float p=t-n*step;
                float noise=rng.Value()*2-1;
                float tick=(noise-last)*Exp(-88*p)*Min(1,p*1100);
                last=noise;
                float hat=tick*(n%4==2?.102f:boss?.053f:.021f);
                float snare=q%2==1?.26f*Exp(-29*local)*(noise+Sin(tau*182*local))*Min(1,local*660):0;
                float h=root*2*Pow(2,accents[(q+n/2)%8]/12f);
                float arp=n%4==1 || n%4==3 && boss
                    ?.22f*Sin(tau*h*p)*Exp(-22*p)*Min(1,p*220)*Min(1,(step-p)*120):0;
                float fade=Min(1,t*600)*Min(1,(Seconds-t)*7);
                float pad=.084f*Sin(tau*root*t)+.035f*Sin(tau*(root*2+.25f)*t);
                float value=pad+fade*(.65f*kick+.53f*sub+snare+hat+arp);
                pcm[i]=value;
                peak=Max(peak,Abs(value));
            }
            for(int i=0;i<pcm.Length;i++) pcm[i]*=.218f/peak;
            return pcm;
        }

        public void Select(bool boss)
        {
            Boss=boss;
            var v=tracks[boss?1:0];
            if(!v.isPlaying) v.Play();
        }
        public void SetVolume(float value)
        {
            volume=value;
            tracks[0].volume=volume*(1-mix);
            tracks[1].volume=volume*mix;
        }
        public void Update(float dt)
        {
            float target=Boss?1:0;
            if(mix==target) return;
            mix=Mathf.MoveTowards(mix,target,dt/.48f);
            SetVolume(volume);
            if(mix==target) tracks[Boss?0:1].Stop();
        }
        public void Dispose()
        {
            foreach(var v in tracks)
            {
                v.Stop();
                UnityEngine.Object.Destroy(v.clip);
            }
        }
    }
}
