using UnityEngine;
using UnityEngine.UI;

namespace Drumset
{
    /// <summary>
    /// The score panel of a play-along session: one text block on a world-space canvas. It hides itself
    /// when there is nothing to show.
    /// </summary>
    public class PlayAlongHud : MonoBehaviour
    {
        [SerializeField] private Text text;

        /// <summary>Sets the text component. Used by the editor scene builder.</summary>
        public void Configure(Text newText)
        {
            text = newText;
        }

        /// <summary>Shows the content (rich text allowed), or hides the panel for an empty string.</summary>
        public void Show(string content)
        {
            bool visible = !string.IsNullOrEmpty(content);
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);

            if (visible && text != null && text.text != content) text.text = content;
        }
    }
}
