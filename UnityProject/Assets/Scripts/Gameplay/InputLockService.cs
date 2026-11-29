using System;

namespace TileExplorer.Gameplay
{
    /// <summary>
    /// Reference-counted input lock preventing concurrent taps during overlapping animations.
    /// </summary>
    public sealed class InputLockService
    {
        private int lockDepth;

        public bool IsLocked => lockDepth > 0;
        public int LockDepth => lockDepth;

        public event Action<bool> LockStateChanged;

        public LockScope Acquire()
        {
            PushLock();
            return new LockScope(this);
        }

        public void PushLock()
        {
            bool wasLocked = IsLocked;
            lockDepth++;
            if (!wasLocked)
            {
                LockStateChanged?.Invoke(true);
            }
        }

        public void PopLock()
        {
            if (lockDepth <= 0)
            {
                return;
            }

            lockDepth--;
            if (lockDepth == 0)
            {
                LockStateChanged?.Invoke(false);
            }
        }

        public void ForceClear()
        {
            if (lockDepth == 0)
            {
                return;
            }

            lockDepth = 0;
            LockStateChanged?.Invoke(false);
        }

        public readonly struct LockScope : IDisposable
        {
            private readonly InputLockService owner;

            internal LockScope(InputLockService owner)
            {
                this.owner = owner;
            }

            public void Dispose()
            {
                owner?.PopLock();
            }
        }
    }
}
