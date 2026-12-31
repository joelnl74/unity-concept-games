using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>Whatever can be carried can be shown in the backpack, and has an ID of its own for saves.</summary>
    public static class PropChecks
    {
        public static void CheckAssets(List<ScriptableObject> configs, List<Finding> found)
        {
            List<PropDefinition> props = configs.OfType<PropDefinition>().ToList();
            foreach (PropDefinition prop in props)
            {
                Missing(prop, "Id", prop.Id, "give it one such as prop.toolbox.", found);
                Missing(prop, "Display Name", prop.DisplayName, "write what the player reads.", found);
                Missing(prop, "Use", prop.Use, "write one line about what it is good for.", found);
                Missing(prop, "Icon", prop.Icon != null ? prop.Icon.name : "", "choose a square picture, such as one from UI/Icons.", found);
            }
            foreach (IGrouping<string, PropDefinition> same in props.Where(p => !string.IsNullOrWhiteSpace(p.Id)).GroupBy(p => p.Id).Where(g => g.Count() > 1))
            {
                found.Add(Finding.On(same.Last(), nameof(PropDefinition), FindingSeverity.Error, "Id", "\"" + same.Key + "\" is used by " + same.Count() + " props.", "give the newer one another ID."));
            }
        }

        private static void Missing(PropDefinition prop, string field, string value, string repair, List<Finding> found)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                found.Add(Finding.On(prop, nameof(PropDefinition), FindingSeverity.Error, field, "it is empty, and the backpack needs it.", repair));
            }
        }
    }
}
