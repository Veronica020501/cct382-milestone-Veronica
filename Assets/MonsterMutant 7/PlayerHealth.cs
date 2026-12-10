using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 100;
    public int currentHealth;

    [Header("UI (assign ONE: Fill Image or Health Slider)")]
    [Tooltip("The 'Fill' image. Works with Sliced, Simple or Filled image types.")]
    public Image fillImage;
    [Tooltip("Optional: use this instead if your health bar is a Slider.")]
    public Slider healthSlider;
    [Tooltip("Optional full-screen red image with alpha 0.")]
    public Image damageFlash;
    public float barSmoothSpeed = 8f;
    public bool colorByHealth = true;

    [Header("Damage Rules")]
    public float invulnerableTime = 0.4f;

    [Header("Events")]
    public UnityEvent onDeath;

    public bool IsDead { get; private set; }

    private float displayedFill = 1f;
    private float lastHitTime = -999f;
    private RectTransform fillRect;
    private Coroutine flashRoutine;

    void Awake()
    {
        currentHealth = maxHealth;
        displayedFill = 1f;

        // Prepare a non-Filled (e.g. Sliced) image so it can shrink by moving its right anchor.
        if (healthSlider == null && fillImage != null && fillImage.type != Image.Type.Filled)
        {
            fillRect = fillImage.rectTransform;
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
        }
    }

    void Update()
    {
        float target = (float)currentHealth / maxHealth;
        displayedFill = Mathf.Lerp(displayedFill, target, barSmoothSpeed * Time.deltaTime);

        ApplyBar(displayedFill);
    }

    private void ApplyBar(float fill)
    {
        if (healthSlider != null)
        {
            healthSlider.value = fill;
        }
        else if (fillImage != null)
        {
            if (fillImage.type == Image.Type.Filled)
            {
                fillImage.fillAmount = fill;
            }
            else if (fillRect != null)
            {
                fillRect.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);
                fillRect.offsetMax = Vector2.zero; // keep right edge locked to the anchor
            }
        }

        if (colorByHealth && fillImage != null)
        {
            fillImage.color = Color.Lerp(Color.red, Color.green, fill);
        }
    }

    // Called by the enemy through SendMessage("TakeDamage", amount)
    public void TakeDamage(int amount)
    {
        if (IsDead) return;
        if (Time.time < lastHitTime + invulnerableTime) return;

        lastHitTime = Time.time;
        currentHealth = Mathf.Max(currentHealth - amount, 0);

        if (damageFlash != null)
        {
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashRoutine());
        }

        if (currentHealth <= 0) Die();
    }

    public void Heal(int amount)
    {
        if (IsDead) return;
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
    }

    public void RestartLevel()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    private void Die()
    {
        IsDead = true;
        Debug.Log("Player died");
        onDeath?.Invoke();
    }

    private IEnumerator FlashRoutine()
    {
        Color c = damageFlash.color;
        c.a = 0.4f;
        damageFlash.color = c;

        while (c.a > 0f)
        {
            c.a = Mathf.MoveTowards(c.a, 0f, Time.deltaTime * 1.5f);
            damageFlash.color = c;
            yield return null;
        }
    }
}