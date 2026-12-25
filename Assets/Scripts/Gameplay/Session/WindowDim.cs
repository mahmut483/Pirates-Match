using UnityEngine;

namespace Match3.Gameplay.Session
{
    // Pencere açıkken arkasındaki oyunu karartır. Karartma pencerenin kardeşi: pencerenin
    // yaylanarak açılma animasyonuyla büyüyüp küçülmez.
    public class WindowDim : MonoBehaviour
    {
        [SerializeField] private GameObject dim;

        private void OnEnable()
        {
            if (dim != null) dim.SetActive(true);
        }

        private void OnDisable()
        {
            if (dim != null) dim.SetActive(false);
        }
    }
}
