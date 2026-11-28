using UnityEngine;

namespace Shredsquatch.Procedural
{
    /// <summary>
    /// Simple component to spin coins.
    /// </summary>
    public class CoinSpinner : MonoBehaviour
    {
        [SerializeField] private float _spinSpeed = 180f;

        private void Update()
        {
            transform.Rotate(0, _spinSpeed * Time.deltaTime, 0);
        }
    }
}
