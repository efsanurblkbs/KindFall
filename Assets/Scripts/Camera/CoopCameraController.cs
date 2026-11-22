using System.Collections.Generic;
using UnityEngine;
using KindFall.Player.Dragon;
using KindFall.Player.Princess;

namespace KindFall.CameraSystem
{
    /// <summary>
    /// İki oyunculu yerel Co-Op oyununda (Prenses + Yavru Ejderha) her iki karakteri aynı anda
    /// kadrajda tutan, mesafeye göre otomatik yakınlaşıp uzaklaşan (Zoom In / Zoom Out) 2D kamera kontrolcüsü.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CoopCameraController : MonoBehaviour
    {
        [Header("Takip Edilecek Hedefler")]
        [Tooltip("Boş bırakılırsa sahnedeki PrincessController ve DragonController otomatik eklenir")]
        [SerializeField] private List<Transform> targets = new List<Transform>();

        [Header("Konum & Yumuşatma")]
        [SerializeField] private Vector2 followOffset = new Vector2(0f, 0.8f);
        [SerializeField] private float positionSmoothTime = 0.20f;

        [Header("Dinamik Yakınlaştırma (Zoom In / Out)")]
        [SerializeField] private float minZoom = 4.2f;
        [SerializeField] private float maxZoom = 8.5f;
        [SerializeField] private float zoomPadding = 2.6f;
        [SerializeField] private float zoomSmoothTime = 0.25f;

        [Header("Bölüm Sınırları (Opsiyonel)")]
        [SerializeField] private bool clampToLevelBounds = false;
        [SerializeField] private Vector2 minLevelBounds = new Vector2(-20f, -8f);
        [SerializeField] private Vector2 maxLevelBounds = new Vector2(40f, 16f);

        private Camera cam;
        private Vector3 positionVelocity;
        private float zoomVelocity;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
        }

        private void Start()
        {
            AutoPopulateTargetsIfEmpty();
            SnapToTargets();
        }

        private void SnapToTargets()
        {
            CleanupNullTargets();
            if (targets.Count == 0) return;

            Bounds bounds = CalculateTargetBounds();
            float requiredWidth = bounds.size.x + zoomPadding * 2f;
            float requiredHeight = bounds.size.y + zoomPadding * 2f;
            float sizeFromWidth = requiredWidth / (2f * Mathf.Max(0.1f, cam.aspect));
            float sizeFromHeight = requiredHeight * 0.5f;
            cam.orthographicSize = Mathf.Clamp(Mathf.Max(minZoom, sizeFromWidth, sizeFromHeight), minZoom, maxZoom);

            Vector3 desired = new Vector3(
                bounds.center.x + followOffset.x,
                bounds.center.y + followOffset.y,
                transform.position.z
            );
            if (clampToLevelBounds)
            {
                float halfH = cam.orthographicSize;
                float halfW = halfH * cam.aspect;
                float minX = minLevelBounds.x + halfW;
                float maxX = maxLevelBounds.x - halfW;
                float minY = minLevelBounds.y + halfH;
                float maxY = maxLevelBounds.y - halfH;
                desired.x = minX <= maxX ? Mathf.Clamp(desired.x, minX, maxX) : (minLevelBounds.x + maxLevelBounds.x) * 0.5f;
                desired.y = minY <= maxY ? Mathf.Clamp(desired.y, minY, maxY) : (minLevelBounds.y + maxLevelBounds.y) * 0.5f;
            }
            transform.position = desired;
        }

        private void LateUpdate()
        {
            CleanupNullTargets();
            if (targets.Count == 0) return;

            Bounds bounds = CalculateTargetBounds();
            UpdateCameraZoom(bounds);
            UpdateCameraPosition(bounds);
        }

        /// <summary>
        /// Takip listesine çalışma zamanında yeni bir hedef ekler.
        /// </summary>
        public void AddTarget(Transform target)
        {
            if (target != null && !targets.Contains(target))
            {
                targets.Add(target);
            }
        }

        private void AutoPopulateTargetsIfEmpty()
        {
            if (targets.Count > 0) return;

            PrincessController princess = FindFirstObjectByType<PrincessController>();
            if (princess != null) targets.Add(princess.transform);

            DragonController dragon = FindFirstObjectByType<DragonController>();
            if (dragon != null) targets.Add(dragon.transform);
        }

        private void CleanupNullTargets()
        {
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                if (targets[i] == null) targets.RemoveAt(i);
            }
        }

        private Bounds CalculateTargetBounds()
        {
            Bounds b = new Bounds(targets[0].position, Vector3.zero);
            for (int i = 1; i < targets.Count; i++)
            {
                b.Encapsulate(targets[i].position);
            }
            return b;
        }

        private void UpdateCameraZoom(Bounds bounds)
        {
            float requiredHalfHeight = (bounds.size.y * 0.5f) + zoomPadding;
            float requiredHalfWidth = (bounds.size.x * 0.5f) + zoomPadding;
            float aspect = Mathf.Max(0.5f, cam.aspect);
            float requiredSizeForWidth = requiredHalfWidth / aspect;

            float targetSize = Mathf.Clamp(Mathf.Max(requiredHalfHeight, requiredSizeForWidth), minZoom, maxZoom);
            cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, targetSize, ref zoomVelocity, zoomSmoothTime);
        }

        private void UpdateCameraPosition(Bounds bounds)
        {
            Vector3 desiredPos = new Vector3(
                bounds.center.x + followOffset.x,
                bounds.center.y + followOffset.y,
                transform.position.z
            );

            if (clampToLevelBounds)
            {
                float halfH = cam.orthographicSize;
                float halfW = halfH * cam.aspect;

                float minX = minLevelBounds.x + halfW;
                float maxX = maxLevelBounds.x - halfW;
                float minY = minLevelBounds.y + halfH;
                float maxY = maxLevelBounds.y - halfH;

                desiredPos.x = minX <= maxX ? Mathf.Clamp(desiredPos.x, minX, maxX) : (minLevelBounds.x + maxLevelBounds.x) * 0.5f;
                desiredPos.y = minY <= maxY ? Mathf.Clamp(desiredPos.y, minY, maxY) : (minLevelBounds.y + maxLevelBounds.y) * 0.5f;
            }

            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref positionVelocity, positionSmoothTime);
        }
    }
}
