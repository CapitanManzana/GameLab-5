using UnityEngine;

public class InteractableHighlighter : MonoBehaviour
{
    [SerializeField] private Material _outlineMask;
    [SerializeField] private Material _outline;

    private Renderer[] _renderers;
    private Material[][] _normalMaterials;
    private Material[][] _highlightMaterials;
    private bool _isHighlighted;

    public bool IsHighlighted => _isHighlighted;

    private void Awake()
    {
        _renderers = GetComponentsInChildren<MeshRenderer>();
        _normalMaterials = new Material[_renderers.Length][];
        _highlightMaterials = new Material[_renderers.Length][];

        for (int i = 0; i < _renderers.Length; i++)
        {
            Material[] original = _renderers[i].sharedMaterials;
            _normalMaterials[i] = original;

            Material[] withOutline = new Material[original.Length + 2];
            original.CopyTo(withOutline, 0);
            withOutline[original.Length] = _outlineMask;
            withOutline[original.Length + 1] = _outline;
            _highlightMaterials[i] = withOutline;
        }
    }

    public void SetHighlight(bool active)
    {
        if (active == _isHighlighted) return;   // already has (or doesn't have) the outline
        _isHighlighted = active;

        for (int i = 0; i < _renderers.Length; i++)
            _renderers[i].sharedMaterials = active ? _highlightMaterials[i] : _normalMaterials[i];
    }
}