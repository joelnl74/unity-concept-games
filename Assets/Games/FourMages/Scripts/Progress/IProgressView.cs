using System;

namespace ConceptGames.FourMages
{
    /// <summary>The part of the screen after a run that is about your level.</summary>
    public interface IProgressView
    {
        /// <summary>The path, 0 to 2.</summary>
        event Action<int> Chosen;

        void Render(in ProgressViewModel viewModel);
    }
}
