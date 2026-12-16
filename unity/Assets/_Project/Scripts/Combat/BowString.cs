using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>The string of a bow in hand: its middle goes back with the draw, and the arrow with it.</summary>
    public sealed class BowString : MonoBehaviour
    {
        [SerializeField] private LineRenderer line;
        [SerializeField] private Transform arrow;
        [SerializeField] private float pullM = 0.26f;

        private Vector3 _middle;
        private Vector3 _arrowRest;

        /// <summary>Where the fingers hold the string, in the world.</summary>
        public Vector3 Nock => line.transform.TransformPoint(line.GetPosition(1));

        private void Awake()
        {
            _middle = line.GetPosition(1);
            _arrowRest = arrow.localPosition;
        }

        /// <summary>Draw 0..1; the arrow only shows when there is one to shoot.</summary>
        public void Show(float draw, bool hasArrow)
        {
            Vector3 back = Vector3.back * (pullM * draw);
            line.SetPosition(1, _middle + back);
            arrow.localPosition = _arrowRest + back;
            if (arrow.gameObject.activeSelf != hasArrow) arrow.gameObject.SetActive(hasArrow);
        }
    }
}
