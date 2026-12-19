using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Tells the player "your shot landed": a hitmarker that flashes around the crosshair
// (red on a kill) and a damage number (orange and bigger for a headshot) that floats up from the hit point and fades out.
// Gun.cs calls ShowHit() every time a bullet (or shotgun pellet) damages something.
public class HitFeedback : MonoBehaviour
{
    public Camera playerCamera;
    public CanvasGroup hitmarker;          // the 4 little lines around the crosshair; alpha 0 = hidden
    public TMP_Text damageNumberTemplate;  // hidden text that is copied for every new number
    public float hitmarkerTime = 0.25f;    // seconds the hitmarker takes to fade out
    public float numberLifetime = 0.8f;    // seconds a damage number stays on screen

    // One floating number: the text on screen, the point in the 3D world it belongs to, and its age.
    class DamageNumber
    {
        public TMP_Text text;
        public Vector3 worldPosition;
        public Vector2 screenOffset; // random nudge in pixels so quick hits don't stack on one spot
        public float age;
        public float size;           // 1 = normal, bigger for headshots
    }

    readonly List<DamageNumber> numbers = new List<DamageNumber>();

    void Start()
    {
        hitmarker.alpha = 0f;
        damageNumberTemplate.gameObject.SetActive(false);
    }

    public void ShowHit(Vector3 hitPoint, float damage, bool killed, bool headshot)
    {
        // Hitmarker: show it fully and make it a bit bigger; Update() fades and shrinks it back.
        Color color = killed ? new Color(1f, 0.2f, 0.15f) : Color.white;
        hitmarker.alpha = 1f;
        hitmarker.transform.localScale = Vector3.one * (killed ? 1.6f : 1.3f);
        foreach (var line in hitmarker.GetComponentsInChildren<UnityEngine.UI.Image>()) line.color = color;

        // Damage number: copy the template and remember where in the world it was hit.
        TMP_Text text = Instantiate(damageNumberTemplate, damageNumberTemplate.transform.parent);
        text.gameObject.SetActive(true);
        text.text = Mathf.RoundToInt(damage).ToString();
        if (killed) text.color = new Color(1f, 0.25f, 0.2f);        // red: that hit killed it
        else if (headshot) text.color = new Color(1f, 0.55f, 0.1f); // orange: headshot
        else text.color = new Color(1f, 0.9f, 0.4f);                // yellow: normal hit
        numbers.Add(new DamageNumber
        {
            text = text,
            worldPosition = hitPoint,
            screenOffset = new Vector2(Random.Range(-50f, 50f), Random.Range(30f, 60f)), // up and to the side of the crosshair
            size = headshot ? 1.5f : 1f,
        });
    }

    void Update()
    {
        // Fade the hitmarker out and shrink it back to normal size.
        hitmarker.alpha = Mathf.Max(hitmarker.alpha - Time.deltaTime / hitmarkerTime, 0f);
        hitmarker.transform.localScale = Vector3.Lerp(hitmarker.transform.localScale, Vector3.one, 15f * Time.deltaTime);

        // Go backwards through the list so removing an item doesn't skip the next one.
        for (int i = numbers.Count - 1; i >= 0; i--)
        {
            DamageNumber n = numbers[i];
            n.age += Time.deltaTime;
            n.worldPosition += Vector3.up * 0.8f * Time.deltaTime; // float upwards in the world

            // Convert the 3D world point to a 2D screen point. z < 0 means it is behind the camera.
            Vector3 screen = playerCamera.WorldToScreenPoint(n.worldPosition);
            n.text.enabled = screen.z > 0f;
            n.text.transform.position = screen + (Vector3)n.screenOffset;

            float life = n.age / numberLifetime;               // 0 = just spawned, 1 = done
            n.text.alpha = 1f - life * life;                   // stays clear at first, then fades quickly
            n.text.transform.localScale = Vector3.one * n.size * (1f + 0.4f * (1f - life)); // pops in big, settles

            if (life >= 1f)
            {
                Destroy(n.text.gameObject);
                numbers.RemoveAt(i);
            }
        }
    }
}
