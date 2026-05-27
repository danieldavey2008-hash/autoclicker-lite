using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace AutoClickerLite
{
    public class HotkeyManager : IDisposable
    {
        private readonly Form _owner;
        private readonly Dictionary<int, Action> _callbacks = new Dictionary<int, Action>();
        private readonly Dictionary<string, int> _nameToId  = new Dictionary<string, int>();
        private int _nextId = 0x2000;
        private bool _disposed;

        public HotkeyManager(Form owner) => _owner = owner;

        // Registers (or re-registers) a named hotkey. No modifier keys — bare key only.
        public void Register(string name, Keys key, Action callback)
        {
            Unregister(name);

            int id = _nextId++;
            if (NativeMethods.RegisterHotKey(_owner.Handle, id, 0, (uint)key))
            {
                _callbacks[id] = callback;
                _nameToId[name] = id;
            }
        }

        public void Unregister(string name)
        {
            if (!_nameToId.TryGetValue(name, out int id)) return;
            NativeMethods.UnregisterHotKey(_owner.Handle, id);
            _callbacks.Remove(id);
            _nameToId.Remove(name);
        }

        // Call from MainForm.WndProc when WM_HOTKEY arrives.
        public void ProcessMessage(int id)
        {
            if (_callbacks.TryGetValue(id, out Action action))
                action();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            foreach (int id in _nameToId.Values)
                NativeMethods.UnregisterHotKey(_owner.Handle, id);
            _callbacks.Clear();
            _nameToId.Clear();
        }
    }
}
