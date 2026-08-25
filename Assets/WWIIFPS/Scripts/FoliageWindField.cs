using System.Collections.Generic;
using UnityEngine;

namespace WWIIFPS
{
    public sealed class FoliageWindField : MonoBehaviour
    {
        private struct Plant
        {
            public Transform Transform;
            public Quaternion RestRotation;
            public float Phase;
            public float Strength;
            public float Speed;
        }

        private readonly List<Plant> plants = new List<Plant>(128);

        private void Start()
        {
            plants.Clear();
            foreach (Transform child in transform)
            {
                string plantName = child.name;
                if (!IsVegetation(plantName))
                {
                    continue;
                }

                int hash = Mathf.Abs(plantName.GetHashCode());
                float height = Mathf.Max(child.localScale.y, 0.25f);
                bool tree = plantName.Contains("Tree") || plantName.Contains("Cypress");
                plants.Add(new Plant
                {
                    Transform = child,
                    RestRotation = child.localRotation,
                    Phase = hash % 997 * 0.017f,
                    Strength = (tree ? 0.42f : 0.72f) * Mathf.Clamp(height, 0.45f, 1.6f),
                    Speed = 0.55f + hash % 31 * 0.012f
                });
            }
        }

        private void Update()
        {
            float gust = Mathf.Sin(Time.time * 0.17f) * 0.34f +
                         Mathf.Sin(Time.time * 0.071f + 1.7f) * 0.22f;
            for (int i = 0; i < plants.Count; i++)
            {
                Plant plant = plants[i];
                if (plant.Transform == null)
                {
                    continue;
                }

                float sway = Mathf.Sin(Time.time * plant.Speed + plant.Phase) * plant.Strength;
                float flutter = Mathf.Sin(Time.time * 1.83f + plant.Phase * 1.37f) *
                                plant.Strength * 0.16f;
                plant.Transform.localRotation = plant.RestRotation *
                    Quaternion.Euler(sway + gust * plant.Strength, 0f, flutter);
            }
        }

        private static bool IsVegetation(string name)
        {
            return name.Contains("Rosemary") || name.Contains("Myrtle") ||
                   name.Contains("Overgrowth") || name.Contains("Underbrush") ||
                   name.Contains("Fig and Ivy") || name.Contains("Olive Tree") ||
                   name.Contains("Cypress");
        }
    }
}
