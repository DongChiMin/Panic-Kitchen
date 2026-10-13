using System;
using PanicKitchen.Core;
using UnityEngine;

public class Plate : MonoBehaviour,  IHighlightable
{
    public Rigidbody Rigidbody => _rigidbody;
    public Collider Collider => _collider;
    [Header("References")]
    [SerializeField] private Rigidbody _rigidbody;
    [SerializeField] private Collider _collider;

    [Header("Dirty State")]
    [SerializeField] private Color _dirtyColor = Color.brown;
    [SerializeField] private Color _cleanColor = Color.white;


    [Header("Highlight")]
    [SerializeField] private Renderer _renderer;
    [SerializeField] private Color _highlightColor = Color.yellow;
    private MaterialPropertyBlock _propBlock;
    private static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");

    public bool IsPickedUp => throw new NotImplementedException();
    void Awake()
    {
        _propBlock = new MaterialPropertyBlock();
    }

    public void SetDirty()
    {
        _renderer.material.SetColor("_BaseColor", _dirtyColor);
    }

    public void SetClean()
    {
        _renderer.material.SetColor("_BaseColor", _cleanColor);
    }

    #region IHighlightable implementation
    public void OnHighlight()
    {
        _renderer.GetPropertyBlock(_propBlock);

        Color emissionColor = _highlightColor;
        _propBlock.SetColor(EmissionColorID, emissionColor);

        _renderer.SetPropertyBlock(_propBlock);
    }

    public void OnUnhighlight()
    {
        _renderer.GetPropertyBlock(_propBlock);

        Color emissionColor = Color.black;
        _propBlock.SetColor(EmissionColorID, emissionColor);

        _renderer.SetPropertyBlock(_propBlock);
    }
    #endregion
}
