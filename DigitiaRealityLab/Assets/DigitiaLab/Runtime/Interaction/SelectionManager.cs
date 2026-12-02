using System;
using Digitia.Lab.Core;
using UnityEngine;

namespace Digitia.Lab.Interaction
{
    /// <summary>Tracks the currently selected lab object.</summary>
    [DisallowMultipleComponent]
    public sealed class SelectionManager : MonoBehaviour
    {
        LabObject selected;

        public LabObject Selected => selected != null && selected.isActiveAndEnabled ? selected : null;
        public event Action<LabObject> SelectionChanged;

        public void Select(LabObject target)
        {
            if (target == selected) return;
            selected = target;
            SelectionChanged?.Invoke(Selected);
        }

        public void Clear() => Select(null);

        void Update()
        {
            // Destroyed or despawned objects drop out of the selection.
            if (!ReferenceEquals(selected, null) && (selected == null || !selected.isActiveAndEnabled))
            {
                selected = null;
                SelectionChanged?.Invoke(null);
            }
        }
    }
}
