using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Renders the 3D view at low resolution with hard-edged upscaling. The HUD stays sharp.
/// The pipeline asset is shared with the project, so its values are always put back.
/// </summary>
public class PixelFilter : MonoBehaviour
{
    const float TargetHeight = 360f;

    UniversalRenderPipelineAsset pipeline;
    float originalScale;
    UpscalingFilterSelection originalFilter;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        GameObject go = new GameObject("PixelFilter");
        DontDestroyOnLoad(go);
        go.AddComponent<PixelFilter>();
    }

    void Update()
    {
        var current = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (current != pipeline)
        {
            Restore();
            pipeline = current;
            if (pipeline == null) return;
            originalScale = pipeline.renderScale;
            originalFilter = pipeline.upscalingFilter;
        }
        if (pipeline == null) return;

        bool on = GameSettings.PixelFilter;
        float scale = on ? Mathf.Clamp(TargetHeight / Screen.height, 0.25f, 1f) : originalScale;
        UpscalingFilterSelection filter = on ? UpscalingFilterSelection.Point : originalFilter;
        if (!Mathf.Approximately(pipeline.renderScale, scale)) pipeline.renderScale = scale;
        if (pipeline.upscalingFilter != filter) pipeline.upscalingFilter = filter;
    }

    void OnDestroy() => Restore();

    void Restore()
    {
        if (pipeline == null) return;
        pipeline.renderScale = originalScale;
        pipeline.upscalingFilter = originalFilter;
        pipeline = null;
    }
}
