using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace VideoProcessing {

[RequireComponent(typeof(PanelRenderer))]
public sealed class VideoView : MonoBehaviour
{
    const float MobileReferenceDpi = 160;

    readonly List<string> _sourceChoices = new();
    PanelRenderer _panelRenderer;
    DropdownField _sourceDropdown;
    VisualElement _screen;
    Image _composite;
    Image _preview;
    Texture _input;
    bool _controlsHidden;
    int _uiVersion = -1;
    int _selectedSourceIndex = -1;

    internal event Action<int> SourceSelectionChanged;

    internal void Initialize()
    {
        _uiVersion = -1;
        _panelRenderer = GetComponent<PanelRenderer>();

        // The panel's 96 DPI reference suits a desktop display, but an iPhone
        // 15 Pro Max reports 460 DPI, which scales the layout 4.8x and leaves
        // it a 580 x 270 canvas. Treating a UI pixel as an iOS point (about
        // 1/160 inch) gives the layout room. The check is false in the Editor,
        // so the shared asset is never modified there.
        if (Application.platform == RuntimePlatform.IPhonePlayer)
            _panelRenderer.panelSettings.referenceDpi = MobileReferenceDpi;

        _panelRenderer.RegisterUIReloadCallback(OnUIReload);
    }

    internal void Release()
    {
        if (_panelRenderer != null)
            _panelRenderer.UnregisterUIReloadCallback(OnUIReload);
        _panelRenderer = null;
        _input = null;
        UnbindUI();
    }

    internal void SetSources(IReadOnlyList<string> choices, int selectedIndex)
    {
        _sourceChoices.Clear();
        if (choices != null)
        {
            for (var index = 0; index < choices.Count; index++)
                _sourceChoices.Add(choices[index]);
        }
        _selectedSourceIndex = selectedIndex;
        BindSourceDropdown();
    }

    internal void SetSelectedSource(int index)
    {
        _selectedSourceIndex = index;
        if (_sourceDropdown == null) return;
        if (index >= 0 && index < _sourceChoices.Count)
            _sourceDropdown.SetValueWithoutNotify(_sourceChoices[index]);
        else
            _sourceDropdown.SetValueWithoutNotify(string.Empty);
    }

    internal void SetComposite(Texture frame)
    {
        if (_composite == null) return;
        _composite.image = frame;
        _composite.MarkDirtyRepaint();
    }

    internal void SetPreview(Texture input)
    {
        _input = input;
        if (_preview == null) return;
        if (_preview.image != input)
        {
            _preview.image = input;
            ResizePreview();
        }
        // Both video and camera sources update the same texture in place.
        if (!_controlsHidden) _preview.MarkDirtyRepaint();
    }

    void ResizePreview()
    {
        if (_input == null) return;
        var size = _screen.layout.size;
        var scale = Mathf.Min(size.x / _input.width, size.y / _input.height) * 0.25f;
        _preview.style.width = _input.width * scale;
        _preview.style.height = _input.height * scale;
    }

    void OnScreenResize(GeometryChangedEvent evt) => ResizePreview();

    void OnScreenClick(ClickEvent evt)
    {
        if (evt.target != _screen || evt.button != 0) return;
        _controlsHidden = !_controlsHidden;
        _screen.EnableInClassList("controls-hidden", _controlsHidden);
    }

    void OnUIReload(PanelRenderer renderer, VisualElement root, int version)
    {
        if (root == null || version == _uiVersion) return;
        _uiVersion = version;

        UnbindUI();
        _screen = root.Q("root");
        _screen.RegisterCallback<ClickEvent>(OnScreenClick);
        _screen.RegisterCallback<GeometryChangedEvent>(OnScreenResize);
        _screen.EnableInClassList("controls-hidden", _controlsHidden);
        _composite = root.Q<Image>("compositeImage");
        _composite.scaleMode = ScaleMode.ScaleToFit;
        _preview = root.Q<Image>("inputPreview");
        _preview.pickingMode = PickingMode.Position;
        SetPreview(_input);
        _sourceDropdown = root.Q<DropdownField>("sourceDropdown");

        BindSourceDropdown();
    }

    void UnbindUI()
    {
        if (_screen != null)
        {
            _screen.UnregisterCallback<ClickEvent>(OnScreenClick);
            _screen.UnregisterCallback<GeometryChangedEvent>(OnScreenResize);
        }
        _screen = null;
        _composite = null;
        _preview = null;
        if (_sourceDropdown != null)
            _sourceDropdown.UnregisterValueChangedCallback(OnSourceDropdownChanged);
        _sourceDropdown = null;
    }

    void BindSourceDropdown()
    {
        if (_sourceDropdown == null) return;

        _sourceDropdown.UnregisterValueChangedCallback(OnSourceDropdownChanged);
        _sourceDropdown.choices = new List<string>(_sourceChoices);
        _sourceDropdown.SetEnabled(_sourceChoices.Count > 0);
        SetSelectedSource(_selectedSourceIndex);
        _sourceDropdown.RegisterValueChangedCallback(OnSourceDropdownChanged);
    }

    void OnSourceDropdownChanged(ChangeEvent<string> change)
    {
        _selectedSourceIndex = _sourceDropdown.index;
        SourceSelectionChanged?.Invoke(_selectedSourceIndex);
    }
}

} // namespace VideoProcessing
