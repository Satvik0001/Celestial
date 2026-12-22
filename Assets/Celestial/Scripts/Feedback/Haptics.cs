using System;
using UnityEngine;

namespace Celestial
{
    public enum TouchCue { Tap, Switch, Move, Undo, Hint, Restart, Continue, Blocked, Complete, Unlock }

    // Spacing measures onset to onset. Both native players receive the same rhythm.
    public readonly struct TouchPattern
    {
        public readonly int Duration, Spacing, First, Second, Third;
        public int Count => Third>0 ? 3 : Second>0 ? 2 : 1;
        public int Length => Duration+Spacing*(Count-1);

        public TouchPattern(int duration,int first,int spacing=0,int second=0,int third=0)
        {
            Duration=duration;
            Spacing=spacing;
            First=first;
            Second=second;
            Third=third;
        }

        public TouchPattern Scale(float gain)
        {
            int ScalePulse(int value) => value==0 ? 0 : Mathf.Clamp(Mathf.RoundToInt(value*gain),1,255);
            if (gain<=0) return default;
            return new TouchPattern(Duration,ScalePulse(First),Spacing,ScalePulse(Second),ScalePulse(Third));
        }
    }

    [Serializable]
    public sealed class HapticSettings
    {
        [Tooltip("Strength multiplier on devices with adjustable vibration. Zero mutes the group.")]
        [Range(0,1.25f)] public float controls=1, moves=1, assistance=1, blocked=1, rewards=1;

        public TouchPattern Pattern(TouchCue cue)
        {
            // Amplitudes are on a 0–255 scale. Keep frequent actions brief.
            return cue switch
            {
                TouchCue.Tap      => new TouchPattern(12,72).Scale(controls),
                TouchCue.Switch   => new TouchPattern(16,98).Scale(controls),
                TouchCue.Move     => new TouchPattern(19,130).Scale(moves),
                TouchCue.Undo     => new TouchPattern(14,112,65,70).Scale(assistance),
                TouchCue.Hint     => new TouchPattern(15,74,85,118).Scale(assistance),
                TouchCue.Restart  => new TouchPattern(26,150).Scale(assistance),
                TouchCue.Continue => new TouchPattern(18,95,75,140).Scale(assistance),
                TouchCue.Blocked  => new TouchPattern(26,181,78,132).Scale(blocked),
                TouchCue.Complete => new TouchPattern(26,128,115,193).Scale(rewards),
                TouchCue.Unlock   => new TouchPattern(24,96,108,148,202).Scale(rewards),
                _ => default
            };
        }
    }

    // Resolve button clicks and their results together before touching the motor.
    public sealed class TouchQueue
    {
        TouchCue pending;
        int rank, playing;
        double available, lastStart;

        static int Priority(TouchCue cue) => cue switch
        {
            TouchCue.Tap => 1,
            TouchCue.Switch => 2,
            TouchCue.Move => 3,
            TouchCue.Blocked => 5,
            TouchCue.Complete or TouchCue.Unlock => 6,
            _ => 4
        };

        public void Request(TouchCue cue)
        {
            int priority=Priority(cue);
            if (priority<rank) return;
            rank=priority;
            pending=cue;
        }

        public void Clear()
        {
            rank=playing=0;
            available=lastStart=0;
        }

        public bool Take(double now,HapticSettings settings,out TouchPattern pattern)
        {
            pattern=default;
            if (rank==0) return false;
            if (now<available)
            {
                // Never queue stale taps behind a reward. A rejection can outrank a recent tap.
                if (rank<=playing) { rank=0; return false; }
                if (now-lastStart<.04) return false;
            }
            pattern=settings.Pattern(pending);
            int priority=rank;
            rank=0;
            if (pattern.First==0) return false;
            playing=priority;
            lastStart=now;
            available=now+Math.Max(.055,(pattern.Length+28)*.001);
            return true;
        }
    }
}
