using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// =========================================================================================================
/// SEAM LINE (GUIDED STITCHING CLICK TARGET)
/// =========================================================================================================
/// Simple interactive seam component for the Stitches minigame.
/// Shows a guided line that the player clicks to sew torn garment sections together.
/// 
/// PURPOSE:
/// - Attached to the dotted seam line on the tabletop repair UI.
/// - When clicked, changes its visual appearance to a sewn seam, plays a sound,
///   and notifies <see cref="StitchesPuzzle.OnPieceSewn"/>.
/// =========================================================================================================
/// </summary>
public class SeamLine : MonoBehaviour, IPointerClickHandler
{
    [Header("Puzzle Reference")]
    [Tooltip("The StitchesPuzzle controller managing this minigame.")]
    [SerializeField] private StitchesPuzzle _stitchesPuzzle;

    [Header("Visuals")]
    [Tooltip("Color of the seam after being sewn.")]
    [SerializeField] private Color _sewnColor = new Color(0.2f, 0.8f, 0.4f, 1f);

    [Tooltip("Sound played when stitching the seam.")]
    [SerializeField] private AudioClip _stitchSound;

    // Runtime state
    private Image _image;
    private bool _isSewn = false;

    private void Awake()
    {
        _image = GetComponent<Image>();

        if (_stitchesPuzzle == null)
        {
            _stitchesPuzzle = FindAnyObjectByType<StitchesPuzzle>();
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_isSewn) return;

        SewSeam();
    }

    /// <summary>
    /// Sews the seam, updates visuals, and notifies the StitchesPuzzle.
    /// </summary>
    public void SewSeam()
    {
        _isSewn = true;

        if (_image != null)
        {
            _image.color = _sewnColor;
        }

        if (_stitchSound != null)
        {
            AudioSource.PlayClipAtPoint(_stitchSound, Camera.main != null ? Camera.main.transform.position : Vector3.zero);
        }

        if (_stitchesPuzzle != null)
        {
            _stitchesPuzzle.OnPieceSewn();
        }
    }
}
