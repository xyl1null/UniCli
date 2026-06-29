using System;
using UnityEditor;

namespace UniCli.Server.Editor
{
    [Flags]
    public enum GuardCondition
    {
        NotPlaying = 1,
        NotCompiling = 2,
        NotPlayingOrCompiling = NotPlaying | NotCompiling,
    }

    public sealed class EditorStateGuard
    {
        private readonly object _stateLock = new();
        private string _activeCommand;
        private string _commandBlockReason;
        private DateTime _commandBlockUntilUtc;

        public GuardScope BeginScope(string commandName, GuardCondition condition)
        {
            var blockReason = GetCommandBlockReason();
            if (!string.IsNullOrEmpty(blockReason))
                throw new InvalidOperationException($"Cannot execute '{commandName}' while {blockReason}.");

            if ((condition & GuardCondition.NotPlaying) != 0 && EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException($"Cannot execute '{commandName}' while in Play Mode.");

            if ((condition & GuardCondition.NotCompiling) != 0 && EditorApplication.isCompiling)
                throw new InvalidOperationException($"Cannot execute '{commandName}' while compiling.");

            _activeCommand = commandName;
            return new GuardScope(this);
        }

        public void BlockNewCommands(string reason, TimeSpan duration)
        {
            if (duration <= TimeSpan.Zero)
            {
                ClearCommandBlock();
                return;
            }

            lock (_stateLock)
            {
                _commandBlockReason = reason;
                _commandBlockUntilUtc = DateTime.UtcNow.Add(duration);
            }
        }

        public void ClearCommandBlock()
        {
            lock (_stateLock)
            {
                _commandBlockReason = null;
                _commandBlockUntilUtc = default;
            }
        }

        public string GetCommandBlockReason()
        {
            lock (_stateLock)
            {
                if (string.IsNullOrEmpty(_commandBlockReason))
                    return null;

                if (DateTime.UtcNow < _commandBlockUntilUtc)
                    return _commandBlockReason;

                _commandBlockReason = null;
                _commandBlockUntilUtc = default;
                return null;
            }
        }

        public readonly struct GuardScope : IDisposable
        {
            private readonly EditorStateGuard _guard;

            internal GuardScope(EditorStateGuard guard) => _guard = guard;

            public void Dispose()
            {
                if (_guard != null)
                    _guard._activeCommand = null;
            }
        }
    }
}
