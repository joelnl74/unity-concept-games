using System;
using UnityEngine;

namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// A random number that only the host of a party gets to see. It tells the host that a newcomer is the guest who
    /// just lost the connection. It stays on this computer, so it also works after a crash.
    /// </summary>
    internal static class ReturnKey
    {
        private const string SaveKey = "FourMages.ReturnKey";

        /// <param name="profile">A second player on the same computer has another one.</param>
        public static Guid Load(string profile)
        {
            if (Guid.TryParse(PlayerPrefs.GetString(SaveKey + profile), out Guid key))
            {
                return key;
            }
            key = Guid.NewGuid();
            PlayerPrefs.SetString(SaveKey + profile, key.ToString());
            PlayerPrefs.Save();
            return key;
        }
    }
}
