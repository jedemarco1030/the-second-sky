using UnityEngine;

namespace SecondSky
{
    /// <summary>
    /// Soft ground-contact blob under a character. The sun's shadow map can't resolve the few centimetres
    /// where feet meet stone at this camera distance, so this anchors characters to the ground.
    /// It ray-casts down each frame so it follows stairs, the quay and the pier deck.
    /// </summary>
    public sealed class ContactShadow : MonoBehaviour
    {
        public float radius = 0.42f;
        public float opacity = 0.55f;
        public LayerMask ground = ~0;

        private Transform _blob;
        private Material _material;

        public void Build(Material material)
        {
            _material = material;
            var quad = new GameObject("ContactShadow", typeof(MeshFilter), typeof(MeshRenderer));
            quad.transform.SetParent(transform, false);
            quad.GetComponent<MeshFilter>().sharedMesh = QuadMesh();
            var r = quad.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _blob = quad.transform;
            Place();
        }

        private void LateUpdate() => Place();

        private void Place()
        {
            if (_blob == null) _blob = transform.Find("ContactShadow");
            if (_blob == null) return;
            Vector3 origin = transform.position + Vector3.up * 0.6f;
            float height = 0f;
            Vector3 normal = Vector3.up;
            foreach (var hit in Physics.RaycastAll(origin, Vector3.down, 2.5f, ground, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.collider is CharacterController) continue;
                if (height == 0f || hit.distance < height) { height = hit.distance; normal = hit.normal; }
            }
            float groundY = height > 0f ? origin.y - height : transform.position.y;
            float lift = Mathf.Clamp01(1f - (transform.position.y - groundY) / 1.2f);
            _blob.position = new Vector3(transform.position.x, groundY + 0.015f, transform.position.z);
            _blob.rotation = Quaternion.FromToRotation(Vector3.up, normal);
            _blob.localScale = Vector3.one * radius * 2f * Mathf.Lerp(0.7f, 1f, lift);
        }

        private static Mesh _quad;

        private static Mesh QuadMesh()
        {
            if (_quad != null) return _quad;
            _quad = new Mesh { name = "ContactShadowQuad" };
            _quad.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) };
            _quad.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            _quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            _quad.RecalculateNormals();
            _quad.RecalculateBounds();
            return _quad;
        }
    }
}
