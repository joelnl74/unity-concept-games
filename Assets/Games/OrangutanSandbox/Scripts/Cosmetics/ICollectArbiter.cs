using System;

namespace OrangutanSandbox
{
    /// <summary>
    /// Decides whether a player may take something. Alone the answer comes at once; in co-op it is the host that decides, for
    /// each player separately. Asking twice is harmless: the owner keeps a set.
    /// </summary>
    public interface ICollectArbiter
    {
        void Ask(CollectRequest request, Action<CollectRequest, CollectVerdict> answer);
    }
}
