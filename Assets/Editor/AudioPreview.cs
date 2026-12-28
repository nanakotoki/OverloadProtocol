using System;
using System.IO;
using Overload.Presentation;
using UnityEditor;
using UnityEngine;

namespace Overload.Editor
{
    public static class AudioPreview
    {
        // An offline reference using the game's own synthesis. No microphone, player or imported audio.
        [MenuItem("Overload/Render M5 listening sample")]
        public static void Render()
        {
            const int rate=ProceduralSfx.Rate;
            var output=new float[rate*25];
            void Mix(float[] samples,float start,float volume,float pitch=1)
            {
                int pos=(int)(rate*start);
                for(int i=0;pos+i<output.Length && i*pitch<samples.Length-1;i++)
                {
                    float at=i*pitch;
                    int j=(int)at;
                    output[pos+i]+=Mathf.Lerp(samples[j],samples[j+1],at-j)*volume;
                }
            }
            Mix(ProceduralBgm.Samples(false),0,.25f);
            Mix(ProceduralBgm.Samples(true),8,.25f);
            int index=0;
            foreach(Cue cue in Enum.GetValues(typeof(Cue)))
                Mix(ProceduralSfx.Samples(cue),16.25f+.54f*index++,.75f);
            float[] pickup=ProceduralSfx.Samples(Cue.Pickup);
            for(int j=0;j<8;j++) Mix(pickup,23+.18f*j,.75f,ProceduralSfx.PickupPitch(j));
            float max=0;
            foreach(float x in output) max=Mathf.Max(max,Mathf.Abs(x));
            string path=Path.Combine("Logs","QA","M5Preview.wav");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using(var w=new BinaryWriter(File.Create(path)))
            {
                int size=output.Length*2;
                w.Write(0x46464952); w.Write(36+size); w.Write(0x45564157);
                w.Write(0x20746d66); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(rate); w.Write(rate*2); w.Write((short)2); w.Write((short)16);
                w.Write(0x61746164); w.Write(size);
                foreach(float x in output) w.Write((short)Mathf.RoundToInt(x/max*16000));
            }
            Debug.Log("[M5] Rendered "+path);
        }
    }
}
