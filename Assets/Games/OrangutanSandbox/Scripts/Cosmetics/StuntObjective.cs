namespace OrangutanSandbox
{
    /// <summary>Land the signature stunt: out of the moving cart, over the holds and back into it.</summary>
    public sealed class StuntObjective : CosmeticObjective
    {
        private SandboxGame heard;
        private bool isLanded;

        protected override bool Advance(SandboxGame game)
        {
            if (heard != game)
            {
                StopListening();
                heard = game;
                heard.StuntLanded += OnStuntLanded;
            }
            return isLanded;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            StopListening();
        }

        private void OnStuntLanded(UnityEngine.Vector3 where) => isLanded = true;

        private void StopListening()
        {
            if (heard != null)
            {
                heard.StuntLanded -= OnStuntLanded;
            }
            heard = null;
        }
    }
}
