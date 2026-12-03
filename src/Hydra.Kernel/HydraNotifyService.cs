using System;

namespace Hydra.Kernel
{
    public enum HydraNoticeLevel
    {
        Info,
        Success,
        Warning,
        Empathy
    }

    public sealed class HydraNoticeEventArgs : EventArgs
    {
        public string Title { get; }
        public string Message { get; }
        public HydraNoticeLevel Level { get; }
        public DateTime Timestamp { get; }

        public HydraNoticeEventArgs(string title, string message, HydraNoticeLevel level)
        {
            Title = title;
            Message = message;
            Level = level;
            Timestamp = DateTime.Now;
        }
    }

    public sealed class HydraNotifyService
    {
        public event EventHandler<HydraNoticeEventArgs> NoticePublished;

        public void Push(string title, string message, HydraNoticeLevel level = HydraNoticeLevel.Info)
        {
            NoticePublished?.Invoke(this, new HydraNoticeEventArgs(title, message, level));
        }

        public void PushEmpathyPause(string reason)
        {
            Push("PAUSA EMPÁTICA", $"{reason} — Roma e Pavia não se fizeram num dia.", HydraNoticeLevel.Empathy);
        }
    }
}
