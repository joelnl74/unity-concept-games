using System;
using System.Collections.Generic;

namespace OrangutanSandbox.Tests
{
    /// <summary>A host that answers when the test says so.</summary>
    public sealed class SlowArbiter : ICollectArbiter
    {
        private Action<CollectRequest, CollectVerdict> answer;

        public List<CollectRequest> Asked { get; } = new List<CollectRequest>();

        public void Ask(CollectRequest request, Action<CollectRequest, CollectVerdict> answer)
        {
            Asked.Add(request);
            this.answer = answer;
        }

        public void Answer(int request, CollectVerdict verdict) => answer(Asked[request], verdict);
    }
}
