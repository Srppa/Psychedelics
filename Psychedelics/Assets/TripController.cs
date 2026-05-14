using UnityEngine;

public class IntensityController : MonoBehaviour
{
    [SerializeField] private AnimationCurve intensityCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private float duration = 3f;

    private float _elapsed;
    private bool _playing;

    public void Play() { _elapsed = 0f; _playing = true; }
    public void Stop() { _playing = false; }

    void Update()
    {
        if (!_playing) return;

        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / duration);
        float intensity = intensityCurve.Evaluate(t);

        ApplyIntensity(intensity);

        if (t >= 1f) _playing = false;
    }

    void ApplyIntensity(float intensity)
    {
        // Drive whatever you need here, e.g.:
        // myLight.intensity = intensity;
        // myRenderer.material.SetFloat("_Intensity", intensity);
    }
}