using System;
using System.Diagnostics;
using System.Threading;

namespace AutoClickerLite
{
    public class AutoClickEngine
    {
        private Thread _thread;
        private volatile bool _running;

        public bool IsRunning => _running;

        // Raised on the background thread — callers must Invoke back to UI thread.
        public event Action Stopped;

        public void Start(Config config)
        {
            if (_running) return;
            _running = true;

            string button      = config.MouseButton;
            string clickType   = config.ClickType;
            bool   countMode   = config.RepeatMode == "Count";
            int    repeatCount = config.RepeatCount;
            long   intervalMs  = Math.Max(1, config.IntervalMs);

            _thread = new Thread(() =>
            {
                // Raise Windows timer resolution to 1 ms so Thread.Sleep(1) is accurate.
                NativeMethods.timeBeginPeriod(1);
                try
                {
                    var  sw            = Stopwatch.StartNew();
                    long ticksPerMs    = Stopwatch.Frequency / 1000L;
                    long intervalTicks = intervalMs * ticksPerMs;
                    int  remaining     = repeatCount;
                    long next          = sw.ElapsedTicks; // absolute tick of next click

                    while (_running)
                    {
                        // Sleep in 1 ms chunks while >1 ms remains, then spin for sub-ms precision.
                        long left;
                        while ((left = next - sw.ElapsedTicks) > ticksPerMs)
                            Thread.Sleep(1);
                        while (next - sw.ElapsedTicks > 0)
                            Thread.SpinWait(1);

                        NativeMethods.PerformClick(button, clickType);

                        next += intervalTicks;

                        // If system was paused/slow and we're multiple intervals behind,
                        // snap forward to avoid a burst of catch-up clicks.
                        if (sw.ElapsedTicks > next + intervalTicks)
                            next = sw.ElapsedTicks;

                        if (countMode && --remaining <= 0)
                        {
                            _running = false;
                            Stopped?.Invoke();
                            return;
                        }
                    }
                }
                finally
                {
                    NativeMethods.timeEndPeriod(1);
                }
            })
            { IsBackground = true, Name = "AutoClickLoop" };

            _thread.Start();
        }

        public void Stop()
        {
            _running = false;
        }
    }
}
