using UnityEngine;

namespace Game031
{
    public sealed class FloorBreakEffects : MonoBehaviour
    {
        [SerializeField] private Material debrisMaterial;
        [SerializeField, Min(0f)] private float width = 4f;
        [SerializeField, Min(1)] private int count = 48;

        public void PlayDebris()
        {
            var burst = new GameObject("Floor debris");
            burst.transform.position = transform.position;
            var particles = burst.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var renderer = burst.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = debrisMaterial;
            renderer.sortingLayerName = "Platforms";
            renderer.sortingOrder = 5;

            var main = particles.main;
            main.loop = false;
            main.duration = 0.1f;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.gravitySource = ParticleSystemGravitySource.Physics2D;
            main.gravityModifier = 1.8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.23f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color32(85, 43, 26, 255), new Color32(193, 124, 66, 255));

            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            var spin = particles.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-8f, 8f);

            particles.Play();
            for (int i = 0; i < count; i++)
            {
                float x = ((i + Random.value) / count - 0.5f) * width;
                particles.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(x, Random.Range(-0.65f, 0f), 0f),
                    velocity = new Vector3(Random.Range(-2f, 2f), Random.Range(0.3f, 4f), 0f)
                }, 1);
            }
        }
    }
}
