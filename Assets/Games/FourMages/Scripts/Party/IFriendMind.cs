namespace ConceptGames.FourMages
{
    /// <summary>How the computer plays one class: what it does with its four buttons, and when it goes another way.</summary>
    public interface IFriendMind
    {
        /// <param name="command">Already holds where a careful friend would walk and whether it would dodge.</param>
        MageCommand Think(Battle battle, MageCommand command, float deltaSeconds);

        /// <summary>It lies on the floor. Whatever it was about to do is over.</summary>
        void Forget();
    }
}
