using UnityEngine;

public class CrosshairRecoil : MonoBehaviour
{
    [Header("How big the pop is")]
    public float recoilScale = 1.4f;   // 1.0 = no change, 1.4 = 40% bigger

    [Header("How fast it returns to normal")]
    public float returnSpeed = 10f;

    private RectTransform rect;
    private Vector3 baseScale;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        baseScale = rect.localScale;
    }

    private void Update()
    {
        // Always move back toward baseScale
        rect.localScale = Vector3.Lerp(
            rect.localScale,
            baseScale,
            Time.deltaTime * returnSpeed
        );
    }

    // Called when the gun fires
    public void DoRecoil()
    {
        // Instant pop to a bigger scale
        rect.localScale = baseScale * recoilScale;
    }
}
