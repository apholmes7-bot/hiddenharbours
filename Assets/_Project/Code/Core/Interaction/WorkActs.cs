using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>What the tool does when it meets the work. True: there is more of it, while the key is held.</summary>
    public delegate bool WorkDeed();

    /// <summary>A figure that can be asked to do a <see cref="WorkMoveDef"/>.</summary>
    public interface IWorkFigure
    {
        bool IsWorking { get; }

        /// <summary>Could he begin now: his hands free, or full only of what can go on his back.</summary>
        bool CanWork { get; }

        /// <summary>Begin. False: he could not, and nothing has happened.</summary>
        bool TryWork(WorkMoveDef move, Vector2 at, WorkDeed contact);
    }

    /// <summary>Who works, by actor key. The same door for every module, as <see cref="HandActs"/> is for the hand.</summary>
    public static class WorkActs
    {
        private static readonly Dictionary<string, IWorkFigure> Figures = new(StringComparer.Ordinal);

        public static void Register(string actorKey, IWorkFigure figure)
        {
            if (!string.IsNullOrEmpty(actorKey) && figure != null) Figures[actorKey] = figure;
        }

        public static void Unregister(string actorKey, IWorkFigure figure)
        {
            if (!string.IsNullOrEmpty(actorKey) && Figures.TryGetValue(actorKey, out IWorkFigure f) && ReferenceEquals(f, figure))
                Figures.Remove(actorKey);
        }

        public static IWorkFigure FigureOf(in InteractActor actor)
        {
            if (!Figures.TryGetValue(actor.PlayerKey, out IWorkFigure f)) return null;
            return f is UnityEngine.Object o && o == null ? null : f;
        }

        /// <summary>He is at work: his key means that and nothing else.</summary>
        public static bool IsBusy(in InteractActor actor) => FigureOf(actor) is { IsWorking: true };

        public static void Reset() => Figures.Clear();
    }

    /// <summary>The clock of one piece of work, without a figure: when he comes, takes up the tool, strikes and puts it up.</summary>
    public sealed class WorkActRun
    {
        public enum Stage { Idle, Coming, TakingUp, Working, PuttingUp }

        private float _coming;
        private bool _struck;

        public Stage Now { get; private set; }
        public WorkMoveDef Move { get; private set; }
        public float Seconds { get; private set; }
        public bool Active => Now != Stage.Idle;
        public bool Shown => Now > Stage.Coming;

        public void Begin(WorkMoveDef move)
        {
            Move = move;
            Now = Stage.Coming;
            Seconds = _coming = 0f;
            _struck = false;
        }

        public void Stop() => Now = Stage.Idle;

        /// <summary>One step. A press is one turn at least; held, he goes on while there is more. Returns true on the step the tool meets the work; answer it with <see cref="Struck"/>.</summary>
        public bool Step(float seconds, bool close, bool held)
        {
            switch (Now)
            {
                case Stage.Coming:
                    _coming += seconds;
                    if (close || _coming >= Move.ComeLimitSeconds) { Now = Stage.TakingUp; Seconds = 0f; }
                    return false;
                case Stage.TakingUp:
                    Seconds += seconds;
                    if (Seconds < Move.ReadySeconds) return false;
                    Seconds -= Move.ReadySeconds;
                    Now = Stage.Working;   // a tap is one turn of the work
                    _struck = false;
                    return false;
                case Stage.Working:
                    Seconds += seconds;
                    if (!_struck && Seconds >= Move.ContactSeconds) { _struck = true; return true; }
                    if (Seconds < Move.LoopSeconds) return false;
                    Seconds -= Move.LoopSeconds;
                    if (_more && held) _struck = false; else PutUp();
                    return false;
                case Stage.PuttingUp:
                    Seconds += seconds;
                    if (Seconds >= Move.ReadySeconds) Stop();
                    return false;
                default: return false;
            }
        }

        private bool _more;

        public void Struck(bool more) => _more = more;

        private void PutUp() { Now = Stage.PuttingUp; Seconds = 0f; }

        /// <summary>The clip to draw now, and which of its frames.</summary>
        public string Clip => Now == Stage.Working ? Move.LoopClip : Move.ReadyClip;

        public int Frame(int frames)
        {
            if (Now == Stage.Working) return HandActRun.FrameAt(Seconds, Move.LoopSeconds, frames);
            int at = HandActRun.FrameAt(Seconds, Move.ReadySeconds, frames);
            return Now == Stage.PuttingUp ? frames - 1 - at : at;
        }
    }
}
