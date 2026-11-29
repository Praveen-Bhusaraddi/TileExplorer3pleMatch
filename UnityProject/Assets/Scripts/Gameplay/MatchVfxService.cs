using UnityEngine;

namespace TileExplorer.Gameplay
{
    /// <summary>
    /// Pooled world-space particle sparkle burst controller played when triple matches clear from the tray.
    /// </summary>
    public sealed class MatchVfxService : MonoBehaviour
    {
        private const int PoolSize = 4;

        [SerializeField] private Material particleMaterial;
        [SerializeField] private int particlesPerBurst = 22;

        private ParticleSystem[] pool;
        private int nextIndex;

        private void Awake()
        {
            InitializePool();
        }

        /// <summary>
        /// Emits a golden & pastel triple-match burst around the specified world position.
        /// </summary>
        public void PlayMatchBurst(Vector3 worldPos)
        {
            if (pool == null || pool.Length == 0)
            {
                InitializePool();
            }

            ParticleSystem ps = pool[nextIndex];
            nextIndex = (nextIndex + 1) % pool.Length;
            if (ps == null)
            {
                return;
            }

            ps.transform.position = worldPos + new Vector3(0f, 0.25f, 0f);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Play(true);
        }

        private void InitializePool()
        {
            if (pool != null)
            {
                return;
            }

            pool = new ParticleSystem[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                pool[i] = CreateBurstInstance(i);
            }
        }

        private ParticleSystem CreateBurstInstance(int index)
        {
            var go = new GameObject($"MatchBurst_{index:D2}");
            go.transform.SetParent(transform, false);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.72f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
            main.gravityModifier = 0.25f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = particlesPerBurst;

            var startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.00f, 0.90f, 0.30f, 1f),
                new Color(0.55f, 0.95f, 1.00f, 1f));
            startColor.mode = ParticleSystemGradientMode.TwoColors;
            main.startColor = startColor;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, (short)Mathf.Max(8, particlesPerBurst))
            });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.28f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.7f),
                new Keyframe(0.25f, 1.1f),
                new Keyframe(1f, 0f)));

            var psRenderer = go.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
                psRenderer.sortingOrder = 20;
                if (particleMaterial != null)
                {
                    psRenderer.sharedMaterial = particleMaterial;
                }
            }

            return ps;
        }
    }
}
