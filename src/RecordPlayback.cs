using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace AutoClickerLite
{
    public class RecordPlayback
    {
        private NativeMethods.LowLevelMouseProc _hookCallback;
        private IntPtr _hookHandle = IntPtr.Zero;
        private readonly List<RecordedClick> _clicks = new List<RecordedClick>();
        private volatile bool _playingBack;

        public bool IsRecording  { get; private set; }
        public bool IsPlayingBack => _playingBack;
        public int  ClickCount   => _clicks.Count;

        // Fired on the hook thread during recording and on playback thread when done.
        // Callers must Invoke back to the UI thread.
        public event Action ClickCountChanged;
        public event Action PlaybackStopped;

        // Loads an existing click list (e.g. from config) without starting recording.
        public void SetClicks(List<RecordedClick> clicks)
        {
            _clicks.Clear();
            if (clicks != null) _clicks.AddRange(clicks);
            ClickCountChanged?.Invoke();
        }

        public List<RecordedClick> GetClicks() => new List<RecordedClick>(_clicks);

        public void ClearClicks()
        {
            _clicks.Clear();
            ClickCountChanged?.Invoke();
        }

        public void StartRecording()
        {
            if (IsRecording) return;
            _clicks.Clear();
            ClickCountChanged?.Invoke();
            IsRecording = true;
            _hookCallback = HookCallback; // keep reference alive
            using (Process p = Process.GetCurrentProcess())
            using (ProcessModule m = p.MainModule)
                _hookHandle = NativeMethods.SetWindowsHookEx(
                    NativeMethods.WH_MOUSE_LL, _hookCallback,
                    NativeMethods.GetModuleHandle(m.ModuleName), 0);
        }

        public void StopRecording()
        {
            if (!IsRecording) return;
            IsRecording = false;
            if (_hookHandle != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_hookHandle);
                _hookHandle = IntPtr.Zero;
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && IsRecording)
            {
                int msg = wParam.ToInt32();
                if (msg == NativeMethods.WM_LBUTTONDOWN ||
                    msg == NativeMethods.WM_RBUTTONDOWN ||
                    msg == NativeMethods.WM_MBUTTONDOWN)
                {
                    var hs = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
                    string btn = msg == NativeMethods.WM_LBUTTONDOWN ? "Left"
                               : msg == NativeMethods.WM_RBUTTONDOWN ? "Right" : "Middle";
                    _clicks.Add(new RecordedClick { X = hs.pt.x, Y = hs.pt.y, Button = btn });
                    ClickCountChanged?.Invoke();
                }
            }
            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        public void StartPlayback(Config config)
        {
            if (_playingBack || _clicks.Count == 0) return;
            _playingBack = true;

            var snapshot   = new List<RecordedClick>(_clicks);
            string type    = config.ClickType;
            bool countMode = config.RepeatMode == "Count";
            int  remaining = config.RepeatCount;
            bool superclick = config.SuperclickEnabled;
            int  intervalMs = (int)Math.Max(1, config.IntervalMs);

            new Thread(() =>
            {
                while (_playingBack)
                {
                    foreach (RecordedClick click in snapshot)
                    {
                        if (!_playingBack) break;
                        NativeMethods.SetCursorPos(click.X, click.Y);
                        Thread.Sleep(10); // let cursor settle
                        NativeMethods.PerformClick(click.Button, type);
                        Thread.Sleep(superclick ? 0 : intervalMs);
                    }

                    if (countMode)
                    {
                        remaining--;
                        if (remaining <= 0) break;
                    }
                    // UntilStopped: loop continues until StopPlayback() is called
                }

                _playingBack = false;
                PlaybackStopped?.Invoke();
            })
            { IsBackground = true, Name = "PlaybackLoop" }.Start();
        }

        public void StopPlayback() => _playingBack = false;
    }
}
