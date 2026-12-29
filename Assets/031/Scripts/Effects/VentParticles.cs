using UnityEngine;

namespace Game031
{
    // Build the column in local space so an instant jet fills even a long collider
    // on its first frame. No waiting for simulated particles to reach the tip.
    internal sealed class VentParticles
    {
        private const float Pixel = 1f / 16f;
        // Five ribbons, up to 38 droplets, 70 flecks, a crest and two fans of spray.
        private const int Capacity = 5 * 101 + 38 + 70 + 12 + 2 * 18;
        private readonly ParticleSystem system;
        private readonly ParticleSystem spray;
        private float drops;
        private readonly System.Random random;
        private readonly ParticleSystem.Particle[] buffer = new ParticleSystem.Particle[Capacity];
        private readonly Color32 rim, middle, core, glint;
        private readonly float speed;
        private int count;

        internal VentParticles(ParticleSystem system, bool lava)
        {
            this.system = system;
            random = new System.Random(system.GetInstanceID());
            spray = CreateSpray(system);
            var main = system.main;
            main.maxParticles = Capacity;
            main.startSize3D = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            speed = lava ? 4.5f : 7f;
            rim = lava ? new Color32(194, 51, 40, 255) : new Color32(41, 103, 178, 225);
            middle = lava ? new Color32(255, 103, 32, 255) : new Color32(48, 180, 218, 235);
            core = lava ? new Color32(255, 185, 49, 255) : new Color32(102, 235, 238, 245);
            glint = lava ? new Color32(255, 243, 145, 255) : new Color32(225, 255, 250, 255);
        }

        internal void Warn(float mouth, float width, float wait)
        {
            count = 0;
            for (int i = 0; i < 7; i++)
            {
                float t = Mathf.Repeat(i * 0.38f - wait * 2.8f, 1f);
                float x = Mathf.Sin(13f * i) * width * 0.6f;
                Add(x, mouth + t * (0.6f - wait), Pixel, Pixel, i % 2 == 0 ? core : middle);
            }
            system.SetParticles(buffer, count);
        }

        internal void Draw(float mouth, float width, float length, float time, bool loose)
        {
            count = 0;
            if (loose) DrawLoose(mouth, width, length, time);
            else DrawRibbons(mouth, width, length, time);
            system.SetParticles(buffer, count);
            EmitSpray(mouth, width, length);
        }

        private void DrawLoose(float mouth, float width, float length, float time)
        {
            // Stagger the paths so even an instant eruption is filled on its first tick.
            int amount = Mathf.Clamp(Mathf.CeilToInt(length * width * 68f), 6, Capacity);
            for (int i = 0; i < amount; i++)
            {
                float seed = i * 0.618034f;
                float travel = length * Mathf.Repeat(seed, 1f) + time * speed * (1f + 0.38f * Mathf.Sin(i * 7f));
                float phase = Mathf.Repeat(travel, length) / length;
                float lane = Mathf.Repeat(i * 0.75488f, 1f) - 0.5f;
                // Keep the core tall. Outer droplets lose height and peel away
                // at different points, with a stable peak for each flight.
                float flight = Mathf.Floor(travel / length);
                float variation = Mathf.Repeat(i * 0.414214f + flight * 0.381966f, 1f);
                float edgeWeight = Mathf.SmoothStep(0f, 1f, (Mathf.Abs(lane) - 0.09f) / 0.41f);
                float peak = 1f - edgeWeight * (0.12f + 0.28f * variation);
                float crest = Mathf.InverseLerp(0.78f, 1f, phase);
                float height = peak * (phase - 0.15f * edgeWeight * crest * crest);
                float spread = Mathf.Sin(i * 19f + travel * 2f) * height * 0.24f;
                float x = width * (lane * (1f + edgeWeight * crest) + spread);
                float size = Pixel * (1 + (i * 13 % 5)) * (1f - 0.55f * crest);
                float edge = Mathf.Abs(lane) + 0.11f * Mathf.Sin(travel * 3f + i);
                Color32 color = edge > 0.43f ? rim : edge > 0.26f ? middle : edge > 0.08f ? core : glint;
                Add(x, mouth + length * height, size, size, color);
            }
        }

        // Independent, world-space particles can finish falling after the collider closes.
        private static ParticleSystem CreateSpray(ParticleSystem source)
        {
            var obj = new GameObject("Falling droplets");
            obj.transform.SetParent(source.transform, false);
            var ps = obj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            var original = source.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = original.sharedMaterial;
            renderer.sortingLayerID = original.sortingLayerID;
            renderer.sortingOrder = original.sortingOrder + 1;
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravitySource = ParticleSystemGravitySource.Physics2D;
            main.gravityModifier = 1.65f;
            main.maxParticles = 160 + Capacity;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            ps.Play();
            return ps;
        }

        internal void ClearSpray()
        {
            if (spray) spray.Clear();
            drops = 0f;
        }

        private float Next() => (float)random.NextDouble();

        internal void Release(float lifetime)
        {
            if (lifetime <= 0f) return;

            // Transfer the last live frame into the independent gravity simulation.
            // The next jet or warning can then start without clearing these drops.
            Transform origin = system.transform;
            for (int i = 0; i < count; i++)
            {
                if (Next() >= 0.8f) continue;
                var particle = buffer[i];
                Vector3 size = particle.startSize3D;
                Vector3 velocity = origin.TransformDirection(
                    (Next() - 0.5f) * 3.6f, speed * (0.35f + Next() * 0.65f), 0f);
                spray.Emit(new ParticleSystem.EmitParams
                {
                    position = origin.TransformPoint(particle.position),
                    velocity = velocity,
                    startSize = Mathf.Clamp(Mathf.Min(size.x, size.y), Pixel, 4f * Pixel),
                    startColor = particle.startColor,
                    startLifetime = lifetime * (0.7f + Next() * 0.6f)
                }, 1);
            }
        }

        private void EmitSpray(float mouth, float width, float length)
        {
            drops += Time.fixedDeltaTime * (32f + width * 28f) * Mathf.Min(1f, length);
            while (drops >= 1f)
            {
                drops--;
                float side = Next() < 0.5f ? -1f : 1f;
                float y = mouth + length * (1f - 0.42f * Next() * Next());
                Transform origin = system.transform;
                Vector3 start = origin.TransformPoint(side * width * Next() * 0.5f, y, 0f);
                Vector3 velocity = origin.TransformDirection(side * (0.6f + 2.8f * Next()), 0.7f + Next() * 3f, 0f);
                float height = Mathf.Max(0f, start.y - origin.position.y + 0.45f);
                float gravity = Mathf.Max(0.1f, -Physics2D.gravity.y * 1.65f);
                float fall = (velocity.y + Mathf.Sqrt(velocity.y * velocity.y + 2f * gravity * height)) / gravity;
                spray.Emit(new ParticleSystem.EmitParams
                {
                    position = start,
                    velocity = velocity,
                    startSize = Pixel * random.Next(1, 4),
                    startLifetime = Mathf.Max(0.05f, fall * (Next() < 0.38f ? 0.98f : 0.25f + Next() * 0.48f)),
                    startColor = Next() < 0.3f ? glint : Next() < 0.5f ? core : middle
                }, 1);
            }
        }

        private void DrawRibbons(float mouth, float width, float length, float time)
        {
            // Five moving ribbons of unequal speed, with a bright, broken center.
            int rows = Mathf.Clamp(Mathf.CeilToInt(length * 4f), 1, 100);
            float step = length / rows;
            for (int lane = -2; lane <= 2; lane++)
            {
                int band = Mathf.Abs(lane);
                float flow = time * speed * (1f - 0.16f * band) + lane * 0.37f;
                int shift = Mathf.FloorToInt(flow / step);
                float offset = Mathf.Repeat(flow, step);
                for (int j = -1; j < rows; j++)
                {
                    float low = Mathf.Max(0f, j * step + offset);
                    float high = Mathf.Min(length, (j + 1) * step + offset);
                    if (high <= low) continue;
                    float y = (low + high) * 0.5f;
                    float phase = (j - shift) * 7.31f + lane * 4.81f;
                    float noise = Mathf.Sin(phase) * Mathf.Cos(phase * 2.3f);
                    float sway = Mathf.Sin(y * 4f - time * 10f) * 0.07f * y / length;
                    float x = width * (lane * 0.2f + sway);
                    float w = width * (0.22f + (band == 2 ? noise * 0.15f : 0f));
                    Color32 tint = band == 2 ? (noise > 0.3f ? middle : rim) :
                                   band == 1 ? (noise > 0.1f ? core : middle) :
                                   noise > 0.08f ? glint : core;
                    Add(x, mouth + y, w, high - low, tint);
                }
            }

            // A broken foamy lip hides the flat ends of the five ribbons.
            float scale = Mathf.Min(1f, length * 2f);
            for (int i = 0; i < 12; i++)
            {
                float u = (i - 5.5f) / 5.5f;
                float wave = Mathf.Sin(15f * time + i * 2.4f);
                float y = length + (wave * 0.09f - u * u * 0.12f) * scale;
                Add(u * width * 0.63f, mouth + y, width * 0.22f, Pixel * 3f * scale,
                    i % 3 == 0 ? glint : core);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float lift = 0.9f + 0.25f * Mathf.Sin(time * speed + side);
                for (int i = 0; i < 18; i++)
                {
                    float t = Mathf.Repeat(i * 0.618f + time * speed * 0.28f, 1f);
                    float x = side * (0.28f * width + t * (0.58f + 0.12f * Mathf.Sin(i)));
                    float y = length + (lift - 1.65f * t) * t * scale;
                    if (y <= 0f) continue;
                    float size = Pixel * (t < 0.36f ? 2f : 1f);
                    Add(x, mouth + y, size, size, t < 0.26f ? glint : t < 0.58f ? core : middle);
                }
            }

            // Ballistic spray at the crown, and tiny sparks or droplets breaking off the sides.
            int spray = width > 0.75f ? 38 : 24;
            for (int i = 0; i < spray; i++)
            {
                float t = Mathf.Repeat(i * 0.618f + time * (1.45f + (i % 5) * 0.19f), 1f);
                float side = i % 2 == 0 ? -1f : 1f;
                float size = Pixel * (i % 3 == 0 && t < 0.7f ? 2f : 1f);
                float x = side * (0.15f * width + t * (width + (i % 5) * 0.13f));
                float y = length + t * (1.6f + (i % 4) * 0.25f - 3.2f * t) * scale;
                if (y > 0f)
                    Add(x, mouth + y, size, size, t < 0.35f ? glint : i % 3 == 0 ? middle : core);
            }
            int flecks = Mathf.Min(70, Mathf.FloorToInt(length * 5f));
            for (int i = 0; i < flecks; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float y = Mathf.Repeat(i * 1.77f + time * speed * 0.8f, length);
                float x = side * (width * 0.57f + Pixel * (1f + Mathf.Sin(i * 7f + y)) * 2f);
                Add(x, mouth + y, Pixel, i % 3 == 0 ? Pixel * 2f : Pixel, i % 4 == 0 ? glint : middle);
            }
        }

        private void Add(float x, float y, float w, float h, Color32 color)
        {
            buffer[count++] = new ParticleSystem.Particle
            {
                position = new Vector3(x, y, 0f),
                startSize3D = new Vector3(w, h, Pixel),
                startColor = color,
                startLifetime = 1f,
                remainingLifetime = 1f
            };
        }
    }
}
