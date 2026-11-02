using System;
using PanicKitchen.Core;
using UnityEngine;

[RequireComponent(typeof(HighlightEmission))]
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

    [Header("Renderer")]
    [SerializeField] private Renderer _renderer;

    private HighlightEmission _highlight;

    public bool IsPickedUp => throw new NotImplementedException();
    void Awake()
    {
        _highlight = GetComponent<HighlightEmission>();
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
    public void OnHighlight() => _highlight.OnHighlight();
    public void OnUnhighlight() => _highlight.OnUnhighlight();
    #endregion
}
