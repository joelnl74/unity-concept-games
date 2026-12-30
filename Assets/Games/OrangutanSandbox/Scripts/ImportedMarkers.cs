using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Remembers which markers of the Blender model were already turned into scene objects, so that the menu "Add New
    /// Markers From Blender" never brings back something that was deleted here on purpose.
    /// </summary>
    public class ImportedMarkers : MonoBehaviour
    {
        [Tooltip("Names of markers in Level.fbx. Remove one to have it added again.")]
        public List<string> Names = new List<string>();
    }
}
