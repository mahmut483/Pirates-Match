using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Match3.Shared;

namespace Match3.Menu
{
    // Butona basılınca hedefi küçültür ve dokunma sesini çalar, bırakınca eski boyutuna döndürür.
    // Butonun kendisine eklenir; hedef boşsa butonun kendisi küçülür.
    public class ButtonPressScale : MonoBehaviour,
        IPointerDownHandler,
        IPointerUpHandler
    {
        [SerializeField] private RectTransform target;

        [SerializeField, Range(0.5f, 1f)] private float pressedScale = 0.9f;

        private Vector3 normalScale;
        private Selectable selectable;

        private void Awake()
        {
            if (target == null) target = (RectTransform)transform;

            normalScale = target.localScale;
            selectable = GetComponent<Selectable>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            target.localScale = normalScale * pressedScale;

            // Ses oynatıcısı yalnızca oyun sahnesinde var; kapalı buton ses çıkarmaz.
            bool isEnabled = selectable == null || selectable.IsInteractable();
            if (isEnabled && SfxPlayer.Instance != null) SfxPlayer.Instance.PlayClick();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            target.localScale = normalScale;
        }
    }
}
