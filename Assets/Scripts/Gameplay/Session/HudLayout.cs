using UnityEngine;

namespace Match3.Gameplay.Session
{
    // Üst ve alt HUD'u ekrana oturtur: çentik/dinamik ada kartların ve şapkanın üstüne
    // binmesin, alttaki çizgi butonlara girmesin.
    //
    // Canvas'ın kendisinde durur; ölçüler canvas birimidir.
    [RequireComponent(typeof(Canvas))]
    public class HudLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform header;
        [SerializeField] private RectTransform[] footer;

        [Tooltip("Üst bandın en tepesinde zaten boş duran pay. Çentik bundan kısaysa hiçbir şey kaymaz.")]
        [SerializeField] private float freeTop = 119f;

        [Tooltip("Butonların altında zaten boş duran pay.")]
        [SerializeField] private float freeBottom = 95f;

        private Canvas canvas;

        private void OnEnable()
        {
            Apply();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled) Apply();
        }

        private void Apply()
        {
            if (canvas == null) canvas = GetComponent<Canvas>();
            if (header == null || canvas.pixelRect.height <= 0f) return;

            float unit = canvas.scaleFactor;
            float notch = (Screen.height - Screen.safeArea.yMax) / unit;
            float homeBar = Screen.safeArea.yMin / unit;

            float down = Mathf.Max(0f, notch - freeTop);
            float up = Mathf.Max(0f, homeBar - freeBottom);

            header.anchoredPosition = new Vector2(header.anchoredPosition.x, -down);

            foreach (RectTransform part in footer)
            {
                if (part != null) part.anchoredPosition = new Vector2(part.anchoredPosition.x, up);
            }
        }
    }
}
