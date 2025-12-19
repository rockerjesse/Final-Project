using UnityEngine;
using UnityEngine.UI;

public class PlayerDamageVignette : MonoBehaviour
{
    [Header("Sprites by HP (max=5)")]
    public Sprite hp4Sprite; // 4/5
    public Sprite hp3Sprite; // 3/5
    public Sprite hp2Sprite; // 2/5
    public Sprite hp1Sprite; // 1/5
    public Sprite hp0Sprite; // 0/5 (FULL BLACKOUT)

    [Header("Fade")]
    public float fadeSeconds = 0.25f;

    private Image front; // currently visible image
    private Image back;  // next image for crossfade

    private bool isFading;
    private float fadeT;
    private float fadeInv;
    private Sprite currentSprite;

    private void Awake()
    {
        front = GetComponent<Image>();
        if (front == null)
        {
            Debug.LogWarning("[PlayerDamageVignette] No Image found on this GameObject.");
            enabled = false;
            return;
        }

        back = FindExistingBackImage(front);
        if (back == null)
            back = CreateBackImage(front);

        front.raycastTarget = false;
        back.raycastTarget = false;

        SetAlpha(front, 0f);
        SetAlpha(back, 0f);

        fadeInv = (fadeSeconds <= 0.0001f) ? 99999f : (1f / fadeSeconds);

        var cg = GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.alpha = 1f;
            cg.blocksRaycasts = false;
            cg.interactable = false;
        }
    }

    public void SetHealth(int hp, int maxHp)
    {
        Sprite desired = SpriteForHp(hp);
        if (desired == currentSprite) return;
        CrossFadeTo(desired);
    }

    public void OnDamage() { }

    public void OnDeath()
    {
        // Death = full blackout
        if (hp0Sprite == null)
            Debug.LogWarning("[PlayerDamageVignette] hp0Sprite is not assigned (death blackout won't show).");

        CrossFadeTo(hp0Sprite);
    }

    private Sprite SpriteForHp(int hp)
    {
        if (hp >= 5) return null;     // clear at full
        if (hp == 4) return hp4Sprite;
        if (hp == 3) return hp3Sprite;
        if (hp == 2) return hp2Sprite;
        if (hp == 1) return hp1Sprite;
        return hp0Sprite;             // hp <= 0 => blackout
    }

    private void CrossFadeTo(Sprite desired)
    {
        currentSprite = desired;

        back.sprite = desired;

        front.enabled = true;
        back.enabled = true;

        SetAlpha(back, 0f);

        float frontStart = (front.sprite == null) ? 0f : 1f;
        SetAlpha(front, frontStart);

        isFading = true;
        fadeT = 0f;
    }

    private void Update()
    {
        if (!isFading) return;

        fadeT += Time.deltaTime;
        float t = Mathf.Clamp01(fadeT * fadeInv);

        float backAlpha = (back.sprite == null) ? 0f : t;
        float frontAlpha = (front.sprite == null) ? 0f : (1f - t);

        SetAlpha(back, backAlpha);
        SetAlpha(front, frontAlpha);

        if (t >= 1f)
        {
            var tmp = front;
            front = back;
            back = tmp;

            SetAlpha(back, 0f);
            back.sprite = null;

            if (front.sprite == null)
            {
                SetAlpha(front, 0f);
                front.enabled = false;
            }

            isFading = false;
        }
    }

    private Image FindExistingBackImage(Image frontImage)
    {
        var images = GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i] != null && images[i] != frontImage)
                return images[i];
        }
        return null;
    }

    private Image CreateBackImage(Image frontImage)
    {
        GameObject child = new GameObject("VignetteFadeB", typeof(RectTransform), typeof(Image));
        child.transform.SetParent(transform, false);
        child.transform.SetAsLastSibling();

        RectTransform rt = child.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;

        Image img = child.GetComponent<Image>();
        img.material = frontImage.material;
        img.type = frontImage.type;
        img.preserveAspect = frontImage.preserveAspect;

        return img;
    }

    private void SetAlpha(Image img, float a)
    {
        if (img == null) return;
        Color c = img.color;
        c.a = a;
        img.color = c;
    }
}
