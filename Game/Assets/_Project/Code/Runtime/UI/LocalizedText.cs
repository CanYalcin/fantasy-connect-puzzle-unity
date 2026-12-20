using TMPro;
using UnityEngine;

namespace Game.Runtime.UI
{
    /// <summary>A label that never changes except for the language. <see cref="Shell"/> refreshes all of them.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private TextId m_Id;

        public TextId Id => m_Id;

        public void Refresh() => GetComponent<TMP_Text>().text = Texts.Get(m_Id);
    }
}
