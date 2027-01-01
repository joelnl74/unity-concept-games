using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Lets something float around its place, like a ghost light between the graves.</summary>
    public sealed class Wandering : MonoBehaviour
    {
        [SerializeField, Tooltip("The farthest it goes from its place, metres.")]
        private Vector2 reach = new Vector2(1.5f, 0.6f);
        [SerializeField, Min(0f)] private float speed = 0.15f;
        [SerializeField, Tooltip("Gives neighbours their own path.")]
        private float path;

        private Vector3 home;

        private void Awake() => home = transform.localPosition;

        private void Update()
        {
            float time = Time.time * speed;
            var step = new Vector3(Mathf.PerlinNoise(time, path) - 0.5f, Mathf.PerlinNoise(path, time) - 0.5f);
            transform.localPosition = home + Vector3.Scale(step, 2f * (Vector3)reach);
        }
    }
}
