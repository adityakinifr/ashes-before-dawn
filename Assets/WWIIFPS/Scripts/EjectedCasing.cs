using UnityEngine;

namespace WWIIFPS
{
    public static class EjectedCasing
    {
        private static Material brassMaterial;

        public static void Spawn(Vector3 position, Vector3 right, Vector3 forward)
        {
            GameObject casing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            casing.name = "Ejected .303 Brass";
            casing.transform.position = position;
            casing.transform.localScale = new Vector3(0.008f, 0.026f, 0.008f);
            casing.transform.rotation = Quaternion.LookRotation(forward, right) *
                Quaternion.Euler(0f, 0f, 90f);
            casing.GetComponent<Renderer>().sharedMaterial = GetBrassMaterial();

            Collider collider = casing.GetComponent<Collider>();
            if (collider != null) collider.material = null;
            Rigidbody body = casing.AddComponent<Rigidbody>();
            body.mass = 0.014f;
            body.linearDamping = 0.08f;
            body.angularDamping = 0.04f;
            body.AddForce(right.normalized * Random.Range(0.70f, 1.15f) +
                          Vector3.up * Random.Range(0.55f, 0.90f) +
                          forward.normalized * Random.Range(-0.12f, 0.20f), ForceMode.Impulse);
            body.AddTorque(Random.insideUnitSphere * 0.42f, ForceMode.Impulse);
            Object.Destroy(casing, 12f);
        }

        private static Material GetBrassMaterial()
        {
            if (brassMaterial != null) return brassMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            brassMaterial = new Material(shader) { name = "Runtime .303 Brass" };
            brassMaterial.SetColor("_BaseColor", new Color(0.42f, 0.29f, 0.07f));
            brassMaterial.SetFloat("_Metallic", 0.82f);
            brassMaterial.SetFloat("_Smoothness", 0.52f);
            return brassMaterial;
        }
    }
}
