using System.Collections.Generic;
using UnityEngine;

public class HighliterController : MonoBehaviour
{
    [Tooltip("Maximum distance to detect and highlight interactable objects you are looking at.")]
    [SerializeField] private float _radius = 3f;

    [Tooltip("SphereCast radius for forgiving volumetric detection of small interactables.")]
    [SerializeField] private float _raycastRadius = 0.2f;

    [Tooltip("Layers considered interactable.")]
    [SerializeField] private LayerMask _interactableLayers;

    [Tooltip("Layers that block line of sight (e.g. walls, environment). If 0, defaults to non-interactable geometry.")]
    [SerializeField] private LayerMask _occlusionLayers;

    private readonly HashSet<InteractableHighlighter> _current = new HashSet<InteractableHighlighter>();
    private readonly HashSet<InteractableHighlighter> _previous = new HashSet<InteractableHighlighter>();
    private Camera _mainCamera;

    private void Awake()
    {
        if (_interactableLayers == 0)
        {
            int interactableLayer = LayerMask.NameToLayer("Interactable");
            if (interactableLayer >= 0)
            {
                _interactableLayers = 1 << interactableLayer;
            }
        }

        if (_occlusionLayers == 0)
        {
            _occlusionLayers = ~_interactableLayers;
        }
    }

    private void Update()
    {
        CheckLookedAtObject();
    }

    private void OnDisable()
    {
        ClearAllHighlights();
    }

    private void OnDestroy()
    {
        ClearAllHighlights();
    }

    private void ClearAllHighlights()
    {
        foreach (InteractableHighlighter h in _previous)
        {
            if (h != null)
            {
                h.SetHighlight(false);
            }
        }
        _previous.Clear();
        _current.Clear();
    }

    private void CheckLookedAtObject()
    {
        _current.Clear();

        // If player is inspecting an object or interacting with UI / dialog, don't highlight
        if (PlayerController.Instance != null && PlayerController.Instance.IsInteracting)
        {
            UpdateHighlights();
            return;
        }

        if (UIManager.Instance != null && (UIManager.Instance.IsBookOpen || UIManager.Instance.IsEscapeMenuOpen))
        {
            UpdateHighlights();
            return;
        }

        if (DialogController.Instance != null && DialogController.Instance.IsTalking)
        {
            UpdateHighlights();
            return;
        }

        // Obtain camera and aiming ray
        if (_mainCamera == null || !_mainCamera.isActiveAndEnabled)
        {
            _mainCamera = Camera.main;
        }

        Transform camTransform = _mainCamera != null ? _mainCamera.transform : transform;
        Ray ray = _mainCamera != null
            ? _mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
            : new Ray(camTransform.position, camTransform.forward);

        InteractableHighlighter targetHighlighter = null;

        // 1. First check if PlayerController has already resolved an interactable in sight
        if (PlayerController.Instance != null)
        {
            if (PlayerController.Instance.CurrentInteractable is MonoBehaviour mb)
            {
                targetHighlighter = mb.GetComponentInParent<InteractableHighlighter>();
                if (targetHighlighter == null)
                {
                    targetHighlighter = mb.GetComponentInChildren<InteractableHighlighter>();
                }
            }

            if (targetHighlighter != null)
            {
                _current.Add(targetHighlighter);
            }

            UpdateHighlights();
            return;
        }

        // 2. Direct precision raycast (bullseye check)
        if (targetHighlighter == null)
        {
            if (Physics.Raycast(ray, out RaycastHit hit, _radius, _interactableLayers, QueryTriggerInteraction.Collide))
            {
                if (!IsOccluded(ray.origin, hit.point, hit.distance))
                {
                    targetHighlighter = hit.collider.GetComponentInParent<InteractableHighlighter>();
                    if (targetHighlighter == null)
                    {
                        targetHighlighter = hit.collider.GetComponentInChildren<InteractableHighlighter>();
                    }
                }
            }
        }

        // 3. Volumetric fallback (SphereCast) for forgiving aim on small objects
        if (targetHighlighter == null && _raycastRadius > 0f)
        {
            RaycastHit[] hits = Physics.SphereCastAll(ray, _raycastRadius, _radius, _interactableLayers, QueryTriggerInteraction.Collide);
            if (hits != null && hits.Length > 0)
            {
                float bestDistance = float.MaxValue;
                for (int i = 0; i < hits.Length; i++)
                {
                    RaycastHit candidate = hits[i];
                    if (candidate.collider == null) continue;

                    Vector3 targetPoint = candidate.point != Vector3.zero ? candidate.point : candidate.collider.bounds.center;
                    float dist = Vector3.Distance(ray.origin, targetPoint);

                    if (IsOccluded(ray.origin, targetPoint, dist)) continue;

                    InteractableHighlighter candidateHighlighter = candidate.collider.GetComponentInParent<InteractableHighlighter>();
                    if (candidateHighlighter == null)
                    {
                        candidateHighlighter = candidate.collider.GetComponentInChildren<InteractableHighlighter>();
                    }

                    if (candidateHighlighter != null && dist < bestDistance)
                    {
                        bestDistance = dist;
                        targetHighlighter = candidateHighlighter;
                    }
                }
            }
        }

        if (targetHighlighter != null)
        {
            _current.Add(targetHighlighter);
        }

        UpdateHighlights();
    }

    private bool IsOccluded(Vector3 origin, Vector3 targetPoint, float distance)
    {
        if (distance <= 0.1f) return false;

        Vector3 dir = (targetPoint - origin).normalized;
        int mask = _occlusionLayers.value != 0 ? _occlusionLayers.value : ~_interactableLayers.value;

        return Physics.Raycast(origin, dir, distance - 0.05f, mask, QueryTriggerInteraction.Ignore);
    }

    private void UpdateHighlights()
    {
        foreach (InteractableHighlighter h in _current)
        {
            if (h != null && !_previous.Contains(h))
            {
                h.SetHighlight(true);
            }
        }

        foreach (InteractableHighlighter h in _previous)
        {
            if (h != null && !_current.Contains(h))
            {
                h.SetHighlight(false);
            }
        }

        _previous.Clear();
        foreach (var h in _current)
        {
            if (h != null)
            {
                _previous.Add(h);
            }
        }
    }
}
