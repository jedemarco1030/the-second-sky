using UnityEngine;

namespace SecondSky
{
    /// <summary>
    /// Draws the painted bay behind the harbor on a quad pinned to the far end of the camera.
    /// An orthographic camera shows a skybox as one flat colour, so the sky, moon, lighthouse
    /// and distant town live in this layer instead, as they do in the Godot prototype's Sky canvas.
    ///
    /// The painting scrolls sideways at Godot's rate (2 px of a 640 px screen per metre), and
    /// is offset so the fractured moon sits inside the signal archway when the camera frames
    /// the public stairs.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class SkyBackdrop : MonoBehaviour
    {
        public const float GodotParallax = 2f / 640f;
        private static readonly int ScrollId = Shader.PropertyToID("_Scroll");
        private static readonly int ScaleId = Shader.PropertyToID("_Scale");

        [SerializeField] private Material material;
        [SerializeField] private FollowCamera follow;
        [Tooltip("Painting size in screens; the extra width is the parallax travel.")]
        [SerializeField] private float scale = 1.2f;
        [Tooltip("Centre of the fractured moon in the painting (UV, origin bottom-left).")]
        [SerializeField] private float moonU = 0.605f;
        [SerializeField] private Vector3 alignPoint;
        [SerializeField] private Vector3 alignFocus;
        [SerializeField] private Renderer quad;

        private Camera _camera;
        private MaterialPropertyBlock _block;

        public void Configure(Material painting, FollowCamera camera, Vector3 archCentre, Vector3 stairFocus)
        {
            material = painting;
            follow = camera;
            alignPoint = archCentre;
            alignFocus = stairFocus;
            if (quad == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "Backdrop";
                DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(transform, false);
                quad = go.GetComponent<Renderer>();
                quad.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                quad.receiveShadows = false;
                quad.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                quad.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
            quad.sharedMaterial = material;
            Refresh();
        }

        private void LateUpdate() => Refresh();

        /// <summary>Fits the quad to the current view and updates the scroll. Call after changing size or aspect.</summary>
        public void Refresh()
        {
            if (quad == null || follow == null) return;
            if (_camera == null) _camera = GetComponent<Camera>();
            float height = 2f * _camera.orthographicSize;
            float width = height * _camera.aspect;

            var t = quad.transform;
            t.localPosition = new Vector3(0f, 0f, _camera.farClipPlane * 0.95f);
            t.localRotation = Quaternion.identity;
            t.localScale = new Vector3(width, height, 1f);

            float scroll = AlignedScroll(width) - GodotParallax * (follow.Focus.x - alignFocus.x);
            _block ??= new MaterialPropertyBlock();
            quad.GetPropertyBlock(_block);
            _block.SetFloat(ScrollId, Mathf.Clamp(scroll, 1f - scale, 0f));
            _block.SetFloat(ScaleId, scale);
            quad.SetPropertyBlock(_block);
        }

        /// <summary>Scroll that puts the moon on the archway's screen column when the camera is at the stair focus.</summary>
        private float AlignedScroll(float viewWidth)
        {
            var right = Quaternion.Euler(0f, follow.Yaw, 0f) * Vector3.right;
            float archScreenX = 0.5f + Vector3.Dot(alignPoint - alignFocus, right) / viewWidth;
            return archScreenX - moonU * scale;
        }
    }
}
