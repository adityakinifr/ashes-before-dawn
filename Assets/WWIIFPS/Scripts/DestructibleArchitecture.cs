using System.Collections.Generic;
using UnityEngine;

namespace WWIIFPS
{
    public static class DestructibleArchitecture
    {
        private static readonly Dictionary<int, int> DamageByStructure = new Dictionary<int, int>();
        private static Material interiorMaterial;
        private static Material breachMaterial;
        private static Material masonryMaterial;
        private static Material crackMaterial;

        public static bool TryApplyShellDamage(RaycastHit hit)
        {
            Transform structure = FindStructure(hit.collider != null ? hit.collider.transform : null);
            if (structure == null)
            {
                return false;
            }

            int id = structure.gameObject.GetHashCode();
            DamageByStructure.TryGetValue(id, out int existingDamage);
            if (existingDamage >= 5)
            {
                return false;
            }
            DamageByStructure[id] = existingDamage + 1;

            float scale = Random.Range(0.62f, 0.80f);
            CreateRecessedBreach(hit.point, hit.normal, scale, existingDamage);
            CreateCracks(hit.point, hit.normal, scale);
            CreateBrokenMasonry(hit.point, hit.normal, scale);
            return true;
        }

        private static Transform FindStructure(Transform candidate)
        {
            for (int depth = 0; candidate != null && depth < 8; depth++, candidate = candidate.parent)
            {
                string lowerName = candidate.name.ToLowerInvariant();
                if (lowerName.Contains("stone house") || lowerName.Contains("italian house") ||
                    lowerName.Contains("church") || lowerName.Contains("south gate") ||
                    lowerName.Contains("building") || lowerName.Contains("bell tower"))
                {
                    return candidate;
                }
            }
            return null;
        }

        private static void CreateRecessedBreach(Vector3 point, Vector3 normal, float scale, int variation)
        {
            const int segments = 18;
            Vector3[] rimVertices = new Vector3[segments * 2];
            Vector2[] rimUv = new Vector2[rimVertices.Length];
            int[] rimTriangles = new int[segments * 6];
            Vector3[] capVertices = new Vector3[segments + 1];
            int[] capTriangles = new int[segments * 3];
            capVertices[0] = new Vector3(0f, 0f, 0.008f);
            for (int i = 0; i < segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                float jag = 0.76f + Mathf.PerlinNoise(i * 0.67f + variation * 2.3f, 4.8f) * 0.42f;
                float outerX = Mathf.Cos(angle) * 0.54f * scale * jag;
                float outerY = Mathf.Sin(angle) * 0.44f * scale * jag;
                float innerJag = 0.76f + Mathf.PerlinNoise(i * 0.51f + 9.2f,
                    variation * 1.7f + 2.1f) * 0.40f;
                float innerX = Mathf.Cos(angle) * 0.40f * scale * innerJag;
                float innerY = Mathf.Sin(angle) * 0.31f * scale * innerJag;
                rimVertices[i] = new Vector3(outerX, outerY, 0f);
                rimVertices[segments + i] = new Vector3(innerX, innerY, 0.012f);
                rimUv[i] = new Vector2(outerX / (1.2f * scale) + 0.5f,
                    outerY / (1.0f * scale) + 0.5f);
                rimUv[segments + i] = new Vector2(innerX / (1.2f * scale) + 0.5f,
                    innerY / (1.0f * scale) + 0.5f);
                capVertices[i + 1] = new Vector3(innerX * 1.04f, innerY * 1.04f, 0.008f);

                int next = (i + 1) % segments;
                int triangle = i * 6;
                rimTriangles[triangle] = i;
                rimTriangles[triangle + 1] = next;
                rimTriangles[triangle + 2] = segments + next;
                rimTriangles[triangle + 3] = i;
                rimTriangles[triangle + 4] = segments + next;
                rimTriangles[triangle + 5] = segments + i;
                capTriangles[i * 3] = 0;
                capTriangles[i * 3 + 1] = i + 1;
                capTriangles[i * 3 + 2] = next + 1;
            }

            Mesh rimMesh = new Mesh { name = "Chipped Limestone Breach Rim" };
            rimMesh.vertices = rimVertices;
            rimMesh.uv = rimUv;
            rimMesh.triangles = rimTriangles;
            rimMesh.RecalculateNormals();
            rimMesh.RecalculateBounds();
            Mesh capMesh = new Mesh { name = "Shadowed Breach Interior" };
            capMesh.vertices = capVertices;
            capMesh.triangles = capTriangles;
            capMesh.RecalculateNormals();
            capMesh.RecalculateBounds();

            GameObject breach = new GameObject("75 mm Recessed Masonry Breach");
            breach.transform.position = point + normal * 0.013f;
            breach.transform.rotation = Quaternion.LookRotation(normal);
            breach.transform.Rotate(0f, 0f, Random.Range(0f, 360f), Space.Self);

            GameObject shadow = new GameObject("Shadow Inside Broken Wall");
            shadow.transform.SetParent(breach.transform, false);
            shadow.AddComponent<MeshFilter>().sharedMesh = capMesh;
            shadow.AddComponent<MeshRenderer>().sharedMaterial = GetInteriorMaterial();
            GameObject reveal = new GameObject("Fractured Dark Masonry Reveal");
            reveal.transform.SetParent(breach.transform, false);
            reveal.AddComponent<MeshFilter>().sharedMesh = rimMesh;
            reveal.AddComponent<MeshRenderer>().sharedMaterial = GetBreachMaterial();
            Object.Destroy(breach, 180f);
        }

        private static void CreateCracks(Vector3 point, Vector3 normal, float scale)
        {
            Vector3 tangent = Vector3.Cross(normal, Vector3.up);
            if (tangent.sqrMagnitude < 0.05f) tangent = Vector3.Cross(normal, Vector3.right);
            tangent.Normalize();
            Vector3 bitangent = Vector3.Cross(normal, tangent).normalized;
            int crackCount = Random.Range(4, 7);
            for (int crack = 0; crack < crackCount; crack++)
            {
                float angle = crack / (float)crackCount * Mathf.PI * 2f + Random.Range(-0.20f, 0.20f);
                Vector3 radial = tangent * Mathf.Cos(angle) + bitangent * Mathf.Sin(angle);
                float length = Random.Range(0.58f, 0.98f) * scale;
                Vector3 sideways = tangent * Random.Range(-0.09f, 0.09f) * scale;
                LineRenderer line = new GameObject("Radiating Shell Crack").AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = 5;
                line.SetPosition(0, point + normal * 0.027f + radial * 0.34f * scale);
                line.SetPosition(1, point + normal * 0.028f + radial * length * 0.48f + sideways);
                line.SetPosition(2, point + normal * 0.029f + radial * length * 0.67f - sideways * 0.40f);
                line.SetPosition(3, point + normal * 0.030f + radial * length * 0.84f + sideways * 0.28f);
                line.SetPosition(4, point + normal * 0.031f + radial * length);
                line.startWidth = 0.008f * scale;
                line.endWidth = 0.0012f;
                line.numCornerVertices = 1;
                line.sharedMaterial = GetCrackMaterial();
                Object.Destroy(line.gameObject, 180f);
            }
        }

        private static void CreateBrokenMasonry(Vector3 point, Vector3 normal, float scale)
        {
            Vector3 tangent = Vector3.Cross(normal, Vector3.up);
            if (tangent.sqrMagnitude < 0.05f) tangent = Vector3.Cross(normal, Vector3.right);
            tangent.Normalize();
            Vector3 bitangent = Vector3.Cross(normal, tangent).normalized;
            const int fragmentCount = 10;
            for (int i = 0; i < fragmentCount; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector3 radial = tangent * Mathf.Cos(angle) + bitangent * Mathf.Sin(angle);
                bool thrown = i >= 6;
                float radius = thrown ? Random.Range(0.06f, 0.22f) : Random.Range(0.34f, 0.50f);
                GameObject stone = new GameObject(thrown
                    ? "Falling Irregular Masonry Fragment" : "Broken Limestone Edge Wedge");
                stone.name = thrown ? "Falling Masonry Fragment" : "Broken Breach Edge Stone";
                stone.transform.position = point + radial * radius * scale + normal *
                    (thrown ? Random.Range(0.08f, 0.18f) : Random.Range(0.025f, 0.060f));
                float width = Random.Range(0.045f, 0.11f) * scale;
                stone.transform.localScale = new Vector3(width,
                    width * Random.Range(0.55f, 1.10f), width * Random.Range(0.48f, 0.88f));
                stone.transform.rotation = Random.rotation;
                Mesh fragmentMesh = CreateIrregularFragmentMesh();
                stone.AddComponent<MeshFilter>().sharedMesh = fragmentMesh;
                stone.AddComponent<MeshRenderer>().sharedMaterial = GetMasonryMaterial();

                if (thrown)
                {
                    MeshCollider fragmentCollider = stone.AddComponent<MeshCollider>();
                    fragmentCollider.sharedMesh = fragmentMesh;
                    fragmentCollider.convex = true;
                    Rigidbody body = stone.AddComponent<Rigidbody>();
                    body.mass = Random.Range(0.45f, 1.8f);
                    body.linearDamping = 0.24f;
                    body.angularDamping = 0.12f;
                    body.AddForce(normal * Random.Range(1.2f, 2.8f) + Vector3.up * Random.Range(0.3f, 1.4f) +
                        tangent * Random.Range(-0.8f, 0.8f), ForceMode.Impulse);
                    body.AddTorque(Random.insideUnitSphere * 3.2f, ForceMode.Impulse);
                    Object.Destroy(stone, 16f);
                }
                else
                {
                    Object.Destroy(stone, 180f);
                }
            }
        }

        private static Mesh CreateIrregularFragmentMesh()
        {
            Vector3[] vertices =
            {
                new Vector3(-0.55f, -0.42f, -0.38f), new Vector3(0.46f, -0.50f, -0.30f),
                new Vector3(0.58f, 0.34f, -0.44f), new Vector3(-0.42f, 0.55f, -0.28f),
                new Vector3(-0.48f, -0.36f, 0.42f), new Vector3(0.40f, -0.46f, 0.52f),
                new Vector3(0.52f, 0.43f, 0.34f), new Vector3(-0.60f, 0.38f, 0.46f)
            };
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] += Random.insideUnitSphere * 0.11f;
            int[] triangles =
            {
                0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7,
                0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5,
                2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7
            };
            Mesh mesh = new Mesh { name = "Irregular Fractured Limestone Chunk" };
            mesh.vertices = vertices;
            Vector2[] uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
                uv[i] = new Vector2(vertices[i].x + 0.5f, vertices[i].y + 0.5f);
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material GetInteriorMaterial()
        {
            if (interiorMaterial != null) return interiorMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            interiorMaterial = new Material(shader) { name = "Runtime Unlit Masonry Interior" };
            interiorMaterial.SetColor("_BaseColor", new Color(0.016f, 0.014f, 0.012f));
            interiorMaterial.SetFloat("_Smoothness", 0f);
            return interiorMaterial;
        }

        private static Material GetBreachMaterial()
        {
            if (breachMaterial != null) return breachMaterial;
            Material authored = FindLoadedMaterial("ABD_DarkStone");
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            breachMaterial = authored != null
                ? new Material(authored) { name = "Runtime Deep Masonry Breach" }
                : new Material(shader) { name = "Runtime Deep Masonry Breach" };
            breachMaterial.SetColor("_BaseColor", new Color(0.22f, 0.19f, 0.15f));
            breachMaterial.SetFloat("_Smoothness", 0.02f);
            return breachMaterial;
        }

        private static Material GetMasonryMaterial()
        {
            if (masonryMaterial != null) return masonryMaterial;
            Material authored = FindLoadedMaterial("ABD_WeatheredStone");
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            masonryMaterial = authored != null
                ? new Material(authored) { name = "Runtime Broken Limestone" }
                : new Material(shader) { name = "Runtime Broken Limestone" };
            masonryMaterial.SetColor("_BaseColor", new Color(0.68f, 0.62f, 0.52f));
            masonryMaterial.SetFloat("_Smoothness", 0.03f);
            return masonryMaterial;
        }

        private static Material GetCrackMaterial()
        {
            if (crackMaterial != null) return crackMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            crackMaterial = new Material(shader) { name = "Runtime Masonry Crack" };
            crackMaterial.SetColor("_BaseColor", new Color(0.045f, 0.038f, 0.031f, 0.82f));
            return crackMaterial;
        }

        private static Material FindLoadedMaterial(string materialName)
        {
            foreach (Material material in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (material != null && material.name == materialName)
                    return material;
            }
            return null;
        }
    }
}
