using ConceptGames;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>The code of a private online game, in the pause menu of the host. A friend may want to join late, or again.</summary>
    public sealed partial class SandboxMenus
    {
        private Button invite;
        private string inviteCode;
        private string inviteText;

        /// <summary>The code to read out and the text to send. Null takes the line away.</summary>
        public void ShowInvite(string code, string text)
        {
            inviteCode = code;
            inviteText = text;
            RefreshInvite();
        }

        private void BindInvite()
        {
            invite = Find<Button>("invite");
            invite.clicked += CopyInvite;
            RefreshInvite();
        }

        private void RefreshInvite()
        {
            if (invite != null)
            {
                invite.style.display = string.IsNullOrEmpty(inviteCode) ? DisplayStyle.None : DisplayStyle.Flex;
                invite.text = "Copy game code  " + inviteCode;
            }
        }

        private void CopyInvite()
        {
            ConceptClipboard.Text = inviteText;
            invite.text = "Copied  " + inviteCode;
        }
    }
}
