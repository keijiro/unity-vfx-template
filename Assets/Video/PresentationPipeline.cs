using System.Collections;
using Rvm.CoreML;
using UnityEngine;

namespace VideoProcessing {

[RequireComponent(typeof(MatteGenerator))]
public sealed class PresentationPipeline : MonoBehaviour
{
    [SerializeField, HideInInspector] Shader _shader = null;

    [SerializeField] VideoInput _source = null;
    [SerializeField] VideoView _view = null;

    MatteGenerator _generator;
    RenderTexture _composite;
    Material _material;
    string _lastError;

    void OnEnable()
    {
        _generator = GetComponent<MatteGenerator>();
        _material = new Material(_shader);
        _source.SynchronizationResetRequested += ResetInput;
        _view.SourceSelectionChanged += _source.SelectSource;
        _view.Initialize();
        StartCoroutine(InitializeSource());
    }

    IEnumerator InitializeSource()
    {
        // iOS lists no cameras until the user grants access.
        if (Application.platform == RuntimePlatform.IPhonePlayer &&
            !Application.HasUserAuthorization(UserAuthorization.WebCam))
            yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);

        _source.Initialize();
        _view.SetSources(_source.SourceNames, _source.SelectedSourceIndex);
        _source.SelectSource(_source.SelectedSourceIndex);
    }

    void OnDisable()
    {
        StopAllCoroutines();
        if (_view != null)
        {
            _view.SourceSelectionChanged -= _source.SelectSource;
            _view.SetComposite(null);
            _view.Release();
        }
        if (_source != null)
        {
            _source.SynchronizationResetRequested -= ResetInput;
            _source.Release();
        }
        Destroy(_composite);
        _composite = null;
        Destroy(_material);
    }

    void ResetInput()
    {
        _generator.Reset();
        _view.SetPreview(null);
        _view.SetComposite(null);

        // Reset clears RVM's recurrent state but leaves the previous pixels
        // in the output until the first result from the new source arrives.
        var output = _generator.Output;
        if (output == null) return;
        var previous = RenderTexture.active;
        RenderTexture.active = output;
        GL.Clear(false, true, Color.clear);
        RenderTexture.active = previous;
    }

    void LateUpdate()
    {
        if (_generator.LastError != _lastError)
        {
            _lastError = _generator.LastError;
            if (!string.IsNullOrEmpty(_lastError))
                Debug.LogError($"RVM inference failed: {_lastError}", this);
        }

        if (_source.TryGetFrame(out var frame))
        {
            _view.SetPreview(frame);
            _generator.Process(frame);
        }

        // RVM pairs each matte with its own RGB frame in the RGBA output.
        var output = _generator.Output;
        if (output == null) return;

        if (_composite == null)
            _composite = new RenderTexture(output.width, output.height, 0)
                { name = "Video Composite" };

        Graphics.Blit(output, _composite, _material);
        _view.SetComposite(_composite);
    }
}

} // namespace VideoProcessing
