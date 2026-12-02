using System;
using SushiPanic.Game.Feedback;
using UnityEngine;
using UnityEngine.Rendering;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Builds the particle column of the feedback matrix (spec §12): one world-space system per
    /// <see cref="VfxCue"/>, which the <see cref="VfxPlayer"/> asks for bursts. Short, soft and few particles, so a
    /// busy moment never costs much.
    /// </summary>
    internal static class VfxBuilder
    {
        private static readonly Color Cream = new Color32(255, 248, 232, 255);
        private static readonly Color Gold = new Color32(250, 176, 40, 255);
        private static readonly Color Pink = new Color32(255, 128, 160, 255);
        private static readonly Color Dust = new Color32(214, 186, 150, 255);
        private static readonly Color RefusalRed = new Color32(236, 60, 48, 200);
        private static readonly Color[] ConfettiColours =
        {
            new Color32(232, 76, 60, 255), new Color32(252, 200, 64, 255), new Color32(112, 186, 96, 255),
            new Color32(90, 150, 220, 255), new Color32(244, 150, 180, 255),
        };

        public static VfxPlayer Create()
        {
            var root = new GameObject("VFX");
            Material soft = GreyboxPalette.ParticleMaterial("Vfx_Soft", IconPainter.SoftDot(), isAdditive: false);
            // Blended, not additive: the board and the walls are cream, where added light barely shows.
            Material ring = GreyboxPalette.ParticleMaterial("Vfx_Ring", IconPainter.Ring(), isAdditive: false);
            Material sparkle = GreyboxPalette.ParticleMaterial("Vfx_Sparkle", IconPainter.Sparkle(), isAdditive: false);
            Material heart = GreyboxPalette.ParticleMaterial("Vfx_Heart", IconPainter.Heart(), isAdditive: false);
            Material confetti = GreyboxPalette.ParticleMaterial("Vfx_Confetti", IconPainter.Square(), isAdditive: false);
            Material coin = GreyboxPalette.ParticleMaterial("Vfx_Coin", IconPainter.Coin(), isAdditive: false);

            // In VfxCue order: the system and how many particles a burst has.
            (ParticleSystem System, int Count)[] effects =
            {
                (Puff(root.transform, soft), 8),
                (Refusal(root.transform, soft), 1),
                (Ring(root.transform, ring), 1),
                (Sparkles(root.transform, sparkle), 10),
                (Confetti(root.transform, confetti), 40),
                (Burst(root.transform, sparkle), 18),
                (Hearts(root.transform, heart), 4),
                (Coins(root.transform, coin), 5),
                (LevelUp(root.transform, ring), 3),
                (DustPuff(root.transform, soft), 10),
            };

            if (effects.Length != Enum.GetValues(typeof(VfxCue)).Length)
            {
                throw new InvalidOperationException("Every VfxCue needs an effect here, in the enum's order.");
            }

            var player = root.AddComponent<VfxPlayer>();
            var systems = new UnityEngine.Object[effects.Length];
            var counts = new int[effects.Length];
            for (int cue = 0; cue < effects.Length; cue++)
            {
                systems[cue] = effects[cue].System;
                counts[cue] = effects[cue].Count;
            }

            SerializedFields.Set(player, "_effects", systems);
            SerializedFields.Set(player, "_counts", counts);
            return player;
        }

        private static ParticleSystem Puff(Transform parent, Material material)
        {
            ParticleSystem system = Create("Puff", parent, material, lifetime: (0.45f, 0.7f), speed: (0.5f, 1.1f), size: (0.18f, 0.3f), Cream);
            Shape(system, ParticleSystemShapeType.Hemisphere, 0.15f, new Vector3(-90f, 0f, 0f));
            Grow(system, 1f, 1.7f);
            Fade(system, 0.9f);
            ParticleSystem.MainModule main = system.main;
            main.gravityModifier = -0.05f;
            return system;
        }

        private static ParticleSystem Refusal(Transform parent, Material material)
        {
            ParticleSystem system = Create("Refusal", parent, material, lifetime: (0.25f, 0.25f), speed: (0f, 0f), size: (1.3f, 1.3f), RefusalRed);
            Fade(system, 1f);
            return system;
        }

        private static ParticleSystem Ring(Transform parent, Material material)
        {
            ParticleSystem system = Create("Ring", parent, material, lifetime: (0.35f, 0.35f), speed: (0f, 0f), size: (0.5f, 0.5f), Gold);
            Grow(system, 0.8f, 1.4f);
            Fade(system, 1f);
            system.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            return system;
        }

        private static ParticleSystem Sparkles(Transform parent, Material material)
        {
            ParticleSystem system = Create("Sparkles", parent, material, lifetime: (0.3f, 0.5f), speed: (1f, 2.2f), size: (0.08f, 0.15f), Gold);
            Shape(system, ParticleSystemShapeType.Hemisphere, 0.1f, new Vector3(-90f, 0f, 0f));
            Grow(system, 1f, 0.2f);
            Spin(system);
            return system;
        }

        private static ParticleSystem Confetti(Transform parent, Material material)
        {
            ParticleSystem system = Create("Confetti", parent, material, lifetime: (2f, 2.8f), speed: (0.5f, 2f), size: (0.08f, 0.14f), Color.white);
            ParticleSystem.MainModule main = system.main;
            main.gravityModifier = 0.35f;
            main.startColor = Colours(ConfettiColours);
            Shape(system, ParticleSystemShapeType.Box, 0f, new Vector3(90f, 0f, 0f));
            ParticleSystem.ShapeModule shape = system.shape;
            shape.scale = new Vector3(4f, 0.4f, 0.2f);
            shape.randomDirectionAmount = 0.6f;
            Spin(system);
            Fade(system, 0.15f);
            return system;
        }

        private static ParticleSystem Burst(Transform parent, Material material)
        {
            ParticleSystem system = Create("Burst", parent, material, lifetime: (0.5f, 0.8f), speed: (2f, 3.5f), size: (0.12f, 0.22f), Gold);
            Shape(system, ParticleSystemShapeType.Sphere, 0.2f, Vector3.zero);
            Grow(system, 1f, 0.3f);
            Spin(system);
            return system;
        }

        private static ParticleSystem Hearts(Transform parent, Material material)
        {
            ParticleSystem system = Create("Hearts", parent, material, lifetime: (0.9f, 1.2f), speed: (0.4f, 0.8f), size: (0.16f, 0.24f), Pink);
            Shape(system, ParticleSystemShapeType.Cone, 0.2f, new Vector3(-90f, 0f, 0f));
            ParticleSystem.MainModule main = system.main;
            main.gravityModifier = -0.1f;
            Fade(system, 0.6f);
            return system;
        }

        private static ParticleSystem Coins(Transform parent, Material material)
        {
            ParticleSystem system = Create("Coins", parent, material, lifetime: (0.7f, 0.9f), speed: (1.5f, 2.4f), size: (0.16f, 0.22f), Color.white);
            Shape(system, ParticleSystemShapeType.Cone, 0.1f, new Vector3(-90f, 0f, 0f));
            ParticleSystem.ShapeModule shape = system.shape;
            shape.angle = 25f;
            ParticleSystem.MainModule main = system.main;
            main.gravityModifier = 1.2f;
            Fade(system, 0.3f);
            return system;
        }

        private static ParticleSystem LevelUp(Transform parent, Material material)
        {
            ParticleSystem system = Create("Level Up", parent, material, lifetime: (0.6f, 0.9f), speed: (0f, 0f), size: (0.9f, 1.1f), Gold);
            ParticleSystem.VelocityOverLifetimeModule rise = system.velocityOverLifetime;
            rise.enabled = true;
            rise.space = ParticleSystemSimulationSpace.World;
            rise.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            rise.y = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            rise.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            Grow(system, 0.8f, 1.3f);
            Fade(system, 0.8f);
            system.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            return system;
        }

        private static ParticleSystem DustPuff(Transform parent, Material material)
        {
            ParticleSystem system = Create("Dust", parent, material, lifetime: (0.5f, 0.7f), speed: (0.5f, 0.9f), size: (0.14f, 0.24f), Dust);
            Shape(system, ParticleSystemShapeType.Circle, 0.3f, new Vector3(-90f, 0f, 0f));
            Grow(system, 1f, 1.8f);
            Fade(system, 0.7f);
            return system;
        }

        // A world-space system that only emits when asked: no looping, no emission of its own.
        private static ParticleSystem Create(string name, Transform parent, Material material, (float Min, float Max) lifetime,
            (float Min, float Max) speed, (float Min, float Max) size, Color colour)
        {
            var system = new GameObject(name).AddComponent<ParticleSystem>();
            system.transform.SetParent(parent, false);
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.Min, lifetime.Max);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.Min, speed.Max);
            main.startSize = new ParticleSystem.MinMaxCurve(size.Min, size.Max);
            main.startColor = colour;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;

            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        private static void Shape(ParticleSystem system, ParticleSystemShapeType type, float radius, Vector3 rotation)
        {
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = type;
            shape.radius = Mathf.Max(radius, 0.001f);
            shape.rotation = rotation;
        }

        private static void Grow(ParticleSystem system, float from, float to)
        {
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
        }

        // Fades out over the last <paramref name="fadeShare"/> of a particle's life.
        private static void Fade(ParticleSystem system, float fadeShare)
        {
            ParticleSystem.ColorOverLifetimeModule colour = system.colorOverLifetime;
            colour.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, Mathf.Clamp01(1f - fadeShare)), new GradientAlphaKey(0f, 1f) });
            colour.color = gradient;
        }

        private static void Spin(ParticleSystem system)
        {
            ParticleSystem.MainModule main = system.main;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            ParticleSystem.RotationOverLifetimeModule rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
        }

        private static ParticleSystem.MinMaxGradient Colours(Color[] colours)
        {
            var gradient = new Gradient();
            var keys = new GradientColorKey[colours.Length];
            for (int index = 0; index < colours.Length; index++)
            {
                keys[index] = new GradientColorKey(colours[index], index / (float)(colours.Length - 1));
            }

            gradient.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            gradient.mode = GradientMode.Fixed;
            return new ParticleSystem.MinMaxGradient(gradient) { mode = ParticleSystemGradientMode.RandomColor };
        }
    }
}
