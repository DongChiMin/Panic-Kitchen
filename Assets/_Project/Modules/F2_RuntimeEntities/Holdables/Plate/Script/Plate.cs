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
    [SerializeField] private Material _cleanMaterial;
    [SerializeField] private Material _dirtyMaterial;

    [Header("Renderer")]
    [SerializeField] private Renderer _renderer;

    private HighlightEmission _highlight;

    public bool IsPickedUp => throw new NotImplementedException();
    void Awake()
    {
        _highlight = GetComponent<HighlightEmission>();
    }

    // Tùy chọn: visual có mesh riêng cho đĩa sạch/bẩn (KayKit). Để trống = đổi material như cũ.
    [Header("Mesh riêng (tùy chọn)")]
    [SerializeField] private GameObject _cleanVisual;
    [SerializeField] private GameObject _dirtyVisual;

    public void SetDirty()
    {
        if (_dirtyVisual != null) { _cleanVisual.SetActive(false); _dirtyVisual.SetActive(true); return; }
        _renderer.sharedMaterial = _dirtyMaterial;
    }

    public void SetClean()
    {
        if (_dirtyVisual != null) { _dirtyVisual.SetActive(false); _cleanVisual.SetActive(true); return; }
        _renderer.sharedMaterial = _cleanMaterial;
    }

    #region IHighlightable implementation
    public void OnHighlight() => _highlight.OnHighlight();
    public void OnUnhighlight() => _highlight.OnUnhighlight();
    #endregion
}
