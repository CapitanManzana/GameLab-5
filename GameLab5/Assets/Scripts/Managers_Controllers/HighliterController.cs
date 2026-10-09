using System.Collections.Generic;
using UnityEngine;

public class HighliterController : MonoBehaviour
{
    [SerializeField] private float _radius = 3f;
    [SerializeField] private float _checkInterval = 0.2f;
    [SerializeField] private LayerMask _interactableLayers;

    private float _elapsedTime = 0f;
    private readonly Collider[] _hits = new Collider[32]; // To store the colliders of the interactubles that are inside the radius
    private HashSet<InteractableHighlighter> _current = new HashSet<InteractableHighlighter>();
    private HashSet<InteractableHighlighter> _previous = new HashSet<InteractableHighlighter>();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        _elapsedTime += Time.deltaTime;
        if ( _elapsedTime >= _checkInterval )
        {
            _elapsedTime = 0f;
            CheckNearbyObjects();
        }
    }

    private void CheckNearbyObjects()
    {
        int count = Physics.OverlapSphereNonAlloc(
            transform.position, _radius, _hits, _interactableLayers, QueryTriggerInteraction.Collide);
        _current.Clear();

        for (int i = 0; i < count; i++)
        {
            InteractableHighlighter h = _hits[i].GetComponentInParent<InteractableHighlighter>();
            if (h != null) _current.Add(h);
        }

        foreach (InteractableHighlighter h in _current)
            if (!_previous.Contains(h)) h.SetHighlight(true);

        foreach (InteractableHighlighter h in _previous)
            if (h != null && !_current.Contains(h)) h.SetHighlight(false);

        (_previous, _current) = (_current, _previous);
    }
}
