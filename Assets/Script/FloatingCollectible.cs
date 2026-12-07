using UnityEngine;

public class FloatingCollectible : MonoBehaviour
{
    public float spinSpeed = 55f;
    public float bobAmplitude = 0.08f;
    public float bobSpeed = 2f;

    private Vector3 baseCenter;
    private Vector3 baseOffsetFromCenter;
    private Quaternion baseRotation;
    private float phaseOffset;
    private bool initialized;

    public void Initialize()
    {
        if (initialized)
        {
            return;
        }

        // Disable legacy/hand-keyed Animator and Animation components before they can override transforms
        Animator[] animators = GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < animators.Length; i++)
        {
            animators[i].enabled = false;
        }

        Animation[] legacyAnimations = GetComponentsInChildren<Animation>(true);
        for (int i = 0; i < legacyAnimations.Length; i++)
        {
            legacyAnimations[i].Stop();
            legacyAnimations[i].enabled = false;
        }

        baseCenter = ComputeVisualCenter();
        baseOffsetFromCenter = transform.position - baseCenter;
        baseRotation = transform.rotation;
        phaseOffset = (baseCenter.x * 0.7f) + (baseCenter.z * 1.3f);
        initialized = true;
    }

    void Awake()
    {
        Initialize();
    }

    void Update()
    {
        if (!initialized)
        {
            return;
        }

        float t = Time.time;
        Quaternion spin = Quaternion.AngleAxis(t * spinSpeed, Vector3.up);
        float bobY = Mathf.Sin(t * bobSpeed + phaseOffset) * bobAmplitude;

        transform.rotation = spin * baseRotation;
        transform.position = baseCenter + Vector3.up * bobY + (spin * baseOffsetFromCenter);
    }

    private Vector3 ComputeVisualCenter()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return transform.position;
        }

        Bounds combined = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combined.Encapsulate(renderers[i].bounds);
        }
        return combined.center;
    }
}
