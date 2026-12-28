using System.Collections;
using Overload.Core;
using UnityEngine;

namespace Overload.Presentation
{
    public sealed partial class GameBootstrap
    {
        // Measures the game's own stereo mix, never microphone or other applications.
        IEnumerator VerifyAudio(bool full)
        {
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=60;
            var buffer=new float[4096];
            float ReadPeak()
            {
                float result=0;
                for(int c=0;c<2;c++)
                {
                    AudioListener.GetOutputData(buffer,c);
                    for(int i=0;i<buffer.Length;i++)
                    {
                        float sample=buffer[i];
                        if(float.IsNaN(sample) || float.IsInfinity(sample)) return 2;
                        result=Mathf.Max(result,Mathf.Abs(sample));
                    }
                }
                return result;
            }
            float Measure()
            {
                float peak=ReadPeak();
                if(peak>=.999f) Debug.LogError("[AUDIO] output clipped");
                return peak;
            }

            float peakMix=0,peakBoss=0,peakNormal=0,peakMuted=0,peakEffects=0,peakMusic=0;
            var sources=GetComponents<AudioSource>();
            Debug.Log($"[AUDIO] sources={sources.Length} rate={AudioSettings.outputSampleRate} mode={AudioSettings.speakerMode}");
            yield return new WaitForSecondsRealtime(.6f);
            for(int i=0;i<16;i++)
            {
                peakMusic=Mathf.Max(peakMusic,Measure());
                yield return null;
            }
            music.SetVolume(0);
            yield return new WaitForSecondsRealtime(.36f);
            for(int i=0;i<12;i++)
            {
                sound.Play((Cue)i);
                yield return new WaitForSecondsRealtime(.12f);
                peakEffects=Mathf.Max(peakEffects,Measure());
                yield return new WaitForSecondsRealtime(.19f);
            }
            music.SetVolume(.25f);
            sound.Stop();
            sound.SetVolume(0);
            yield return new WaitForSecondsRealtime(.35f);
            float probe=Measure();
            profile.muted=true;
            ApplySettings();
            yield return new WaitForSecondsRealtime(.42f);
            for(int i=0;i<22;i++)
            {
                sound.Play(Cue.Blast);
                peakMuted=Mathf.Max(peakMuted,Measure());
                yield return null;
            }
            profile.muted=false;
            ApplySettings();
            Debug.Log($"[AUDIO] music={peakMusic:F6} sfx={peakEffects:F6} musicOnly={probe:F6} mute={peakMuted:F7} cues={sound.PlayedMask}");
            if(peakMusic<=0 || peakEffects<=0 || probe<=0 || peakMuted>.0001f || sound.PlayedMask!=4095)
                Debug.LogError("[AUDIO] channel check failed");

            int[] waves={1,5,7,10,13,15};
            double start=Time.realtimeSinceStartupAsDouble;
            int phase=-1,cycle=0,steps=0,transitions=0;
            double last=start;
            float debt=0;
            int checkedFrames=0;
            int duration=full?300:18;
            while(Time.realtimeSinceStartupAsDouble-start<duration)
            {
                double now=Time.realtimeSinceStartupAsDouble;
                int section=(int)((now-start)/(full?25:3));
                int w=waves[section%waves.Length];
                if(section!=phase || game.Cleared || game.Player.Hp<=0)
                {
                    if(phase!=section)
                    {
                        Debug.Log($"[AUDIO] t={(now-start):F1} W{w} peak={peakMix:F5} frames={checkedFrames}");
                        transitions++;
                    }
                    phase=section;
                    var sim=new GameSimulation(game.Data,w,seed:(uint)(1+cycle++));
                    int tier=sim.BossWave?2:4;
                    for(int j=0;j<4;j++) sim.Equip(j,(Gun)((cycle+j*3)%10),tier);
                    StartGame(sim);
                }
                debt+=Mathf.Min(.1f,(float)(now-last));
                last=now;
                while(debt>=GameSimulation.Tick)
                {
                    DrawStep(new PlayerInput { Move=Vec2.AtAngle(steps*.012f),Dash=steps%94==0,Pulse=true });
                    steps++;
                    debt-=GameSimulation.Tick;
                }
                float level=Measure();
                peakMix=Mathf.Max(peakMix,level);
                if(game.BossWave) peakBoss=Mathf.Max(peakBoss,level);
                else peakNormal=Mathf.Max(peakNormal,level);
                checkedFrames++;
                yield return null;
            }
            sound.Stop();
            music.SetVolume(0);
            yield return new WaitForSecondsRealtime(.45f);
            float tail=Measure();
            int count=GetComponents<AudioSource>().Length;
            Debug.Log($"[AUDIO] duration={duration} steps={steps} frames={checkedFrames} sections={transitions} normal={peakNormal:F6} boss={peakBoss:F6} tail={tail:F7} sources={sources.Length}->{count}");
            if(count!=sources.Length || tail>.0001f || peakNormal<=0 || peakBoss<=0)
                Debug.LogError("[AUDIO] playback checks failed");
        }
    }
}
