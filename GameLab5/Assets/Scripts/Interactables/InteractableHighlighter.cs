using UnityEngine;

public class InteractableHighlighter : MonoBehaviour
{
    [Header("3D Mesh Outline Materials")]
    [SerializeField] private Material _outlineMask;
    [SerializeField] private Material _outline;

    [Header("2D Sprite Outline Material")]
    [Tooltip("Material con el shader Custom/SpriteOutline. Si no se asigna o el SpriteRenderer usa el material por defecto, se asigna automáticamente.")]
    [SerializeField] private Material _spriteOutline;

    private MeshRenderer[] _renderers;
    private Material[][] _normalMaterials;
    private Material[][] _highlightMaterials;

    private SpriteRenderer[] _spriteRenderers;
    private MaterialPropertyBlock _spritePropertyBlock;

    private bool _isHighlighted;
    private static Material _fallbackSpriteOutlineMaterial;

    private static readonly int OutlineEnabledId = Shader.PropertyToID("_OutlineEnabled");
    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _fallbackSpriteOutlineMaterial = null;
    }

    private void Awake()
    {
        // 1. Inicializar MeshRenderers 3D
        _renderers = GetComponentsInChildren<MeshRenderer>(true);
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

        // 2. Inicializar SpriteRenderers 2D/3D con control por booleano (_OutlineEnabled)
        _spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        if (_spriteRenderers.Length > 0)
        {
            _spritePropertyBlock = new MaterialPropertyBlock();
            Material targetSpriteMat = GetSpriteOutlineMaterial();

            for (int i = 0; i < _spriteRenderers.Length; i++)
            {
                SpriteRenderer sr = _spriteRenderers[i];
                if (sr == null) continue;

                // Si el SpriteRenderer no tiene aún un material con _OutlineEnabled, asignamos el de SpriteOutline
                if ((sr.sharedMaterial == null || !sr.sharedMaterial.HasProperty(OutlineEnabledId)) && targetSpriteMat != null)
                {
                    sr.sharedMaterial = targetSpriteMat;
                }

                sr.GetPropertyBlock(_spritePropertyBlock);
                _spritePropertyBlock.SetFloat(OutlineEnabledId, 0f);
                sr.SetPropertyBlock(_spritePropertyBlock);
            }
        }
    }

    public void SetHighlight(bool active)
    {
        if (active == _isHighlighted) return; // already has (or doesn't have) the outline
        _isHighlighted = active;

        // Conmutar MeshRenderers 3D
        if (_renderers != null)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                {
                    _renderers[i].sharedMaterials = active ? _highlightMaterials[i] : _normalMaterials[i];
                }
            }
        }

        // Conmutar booleano _OutlineEnabled en SpriteRenderers
        if (_spriteRenderers != null && _spriteRenderers.Length > 0)
        {
            if (_spritePropertyBlock == null)
            {
                _spritePropertyBlock = new MaterialPropertyBlock();
            }

            float outlineEnabled = active ? 1f : 0f;
            for (int i = 0; i < _spriteRenderers.Length; i++)
            {
                SpriteRenderer sr = _spriteRenderers[i];
                if (sr == null) continue;

                sr.GetPropertyBlock(_spritePropertyBlock);
                _spritePropertyBlock.SetFloat(OutlineEnabledId, outlineEnabled);
                sr.SetPropertyBlock(_spritePropertyBlock);
            }
        }
    }

    private Material GetSpriteOutlineMaterial()
    {
        if (_spriteOutline != null)
        {
            return _spriteOutline;
        }

        if (_fallbackSpriteOutlineMaterial == null)
        {
            Shader shader = Shader.Find("Custom/SpriteOutline");
            if (shader == null)
            {
                Debug.LogWarning("[InteractableHighlighter] Shader 'Custom/SpriteOutline' was not found. Falling back to default sprite shader.", this);
                shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            }
            if (shader != null)
            {
                _fallbackSpriteOutlineMaterial = new Material(shader)
                {
                    name = "SpriteOutline_Runtime",
                    hideFlags = HideFlags.HideAndDontSave
                };

                Material ref3D = GetReference3DOutlineMaterial();
                if (ref3D != null && ref3D.HasProperty(OutlineColorId))
                {
                    _fallbackSpriteOutlineMaterial.SetColor(OutlineColorId, ref3D.GetColor(OutlineColorId));
                }
            }
        }

        return _fallbackSpriteOutlineMaterial;
    }

    private Material GetReference3DOutlineMaterial()
    {
        if (_outline != null && _outline.HasProperty(OutlineColorId))
            return _outline;
        if (_outlineMask != null && _outlineMask.HasProperty(OutlineColorId))
            return _outlineMask;
        return null;
    }
}
