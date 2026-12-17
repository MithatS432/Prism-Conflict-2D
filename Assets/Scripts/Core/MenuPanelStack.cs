using System.Collections.Generic;
using UnityEngine;

namespace PrismConflict.Core
{
    /// <summary>
    /// Stack of open menu panels. Only the top panel is shown when hiding covered panels is enabled.
    /// </summary>
    public sealed class MenuPanelStack
    {
        private readonly Stack<GameObject> _panels = new Stack<GameObject>();
        private readonly bool _hideCoveredPanels;

        public MenuPanelStack(bool hideCoveredPanels)
        {
            _hideCoveredPanels = hideCoveredPanels;
        }

        public int Count => _panels.Count;
        public GameObject Top => _panels.Count > 0 ? _panels.Peek() : null;

        public void Push(GameObject panel)
        {
            if (panel == null || Top == panel)
                return;

            if (_hideCoveredPanels && Top != null)
                Top.SetActive(false);

            _panels.Push(panel);
            panel.SetActive(true);
        }

        public void Pop()
        {
            if (_panels.Count == 0)
                return;

            GameObject closed = _panels.Pop();

            if (closed != null)
                closed.SetActive(false);

            if (Top != null)
                Top.SetActive(true);
        }

        public void Clear()
        {
            while (_panels.Count > 0)
            {
                GameObject panel = _panels.Pop();

                if (panel != null)
                    panel.SetActive(false);
            }
        }
    }
}
