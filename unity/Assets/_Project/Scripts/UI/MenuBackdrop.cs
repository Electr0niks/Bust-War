using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.UI
{
    /// <summary>
    /// Behind the main menu (docs/UI.md): the two Bustus face to face over the map, glaring at each other. Its
    /// camera also carries the ears of the menu: before a player exists there is no other AudioListener, so no
    /// music either. All of it is off while this machine has a player.
    /// </summary>
    public sealed class MenuBackdrop : MonoBehaviour
    {
        [SerializeField] private GameObject stage; // camera and busts
        [SerializeField] private Transform blue;
        [SerializeField] private Transform orange;
        [SerializeField] private float leanDeg = 5f;
        [SerializeField] private float leanSec = 7f;
        [SerializeField] private float trembleDeg = 0.35f;

        private Quaternion _blueRest, _orangeRest;

        private void Awake()
        {
            _blueRest = blue.localRotation;
            _orangeRest = orange.localRotation;
        }

        private void Update()
        {
            bool show = LocalPlayer.Root == null;
            if (stage.activeSelf != show) stage.SetActive(show);
            if (!show) return;
            // They lean toward each other in turn, trembling with rage at the closest point.
            float t = Time.unscaledTime * Mathf.PI * 2f / leanSec;
            Lean(blue, _blueRest, Mathf.Max(0f, Mathf.Sin(t)), -1f);
            Lean(orange, _orangeRest, Mathf.Max(0f, -Mathf.Sin(t)), 1f);
        }

        private void Lean(Transform bust, Quaternion rest, float amount, float side)
        {
            float shake = Mathf.Sin(Time.unscaledTime * 40f) * trembleDeg * amount * amount;
            bust.localRotation = Quaternion.Euler(0f, 0f, side * leanDeg * amount + shake) * rest;
        }
    }
}
