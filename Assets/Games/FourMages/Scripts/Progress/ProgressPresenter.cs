using System;

namespace ConceptGames.FourMages
{
    /// <summary>Lets you learn a talent after a run. It counts from the next run on.</summary>
    public sealed class ProgressPresenter : IDisposable
    {
        private readonly IProgressView view;
        private readonly ProgressConfig config;
        private readonly ProgressSave save;
        private readonly HeroClass hero;
        private readonly int gained;

        public ProgressPresenter(IProgressView view, ProgressConfig config, ProgressSave save, HeroClass hero, int gained)
        {
            this.view = view;
            this.config = config;
            this.save = save;
            this.hero = hero;
            this.gained = gained;
            view.Chosen += OnChosen;
            Render();
        }

        public void Dispose() => view.Chosen -= OnChosen;

        private void OnChosen(int path)
        {
            HeroProgress progress = save.Of(hero, config);
            Talent talent = HeroProgress.TalentOf(hero, path);
            if (progress.PointsLeft <= 0 || progress.Has(talent))
            {
                return;
            }
            save.Learn(hero, talent);
            save.Save();
            Render();
        }

        private void Render()
        {
            HeroProgress progress = save.Of(hero, config);
            var talents = new TalentViewModel[HeroProgress.TalentsPerClass];
            for (int i = 0; i < talents.Length; i++)
            {
                Talent talent = HeroProgress.TalentOf(hero, i);
                ProgressConfig.TalentText text = config.TextOf(talent);
                bool isLearned = progress.Has(talent);
                talents[i] = new TalentViewModel(
                    text.title, isLearned ? config.LearnedText + "\n" + text.text : text.text, !isLearned && progress.PointsLeft > 0, isLearned);
            }
            view.Render(new ProgressViewModel(
                config.LevelTextOf(hero, progress.Level, gained), config.NextTextOf(save.ExperienceOf(hero)),
                progress.PointsLeft > 0 ? config.ChooseText : string.Empty, talents));
        }
    }
}
