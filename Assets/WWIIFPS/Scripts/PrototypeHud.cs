using UnityEngine;

namespace WWIIFPS
{
    public sealed class PrototypeHud : MonoBehaviour
    {
        [SerializeField] private Rifle rifle;
        [SerializeField] private PlayerVitals playerVitals;
        [SerializeField] private bool showTrainingInstructions = true;

        private GUIStyle informationStyle;
        private GUIStyle crosshairStyle;
        private GUIStyle titleStyle;
        private GUIStyle centeredInformationStyle;
        private GUIStyle hitConfirmationStyle;
        private Font displayFont;
        private Font bodyFont;
        private float uiScale = 1f;
        private float canvasWidth;
        private float canvasHeight;

        public static int TargetsDestroyed { get; set; }

        public void Configure(Rifle playerRifle)
        {
            rifle = playerRifle;
        }

        public void Configure(Rifle playerRifle, PlayerVitals vitals, bool showInstructions)
        {
            rifle = playerRifle;
            playerVitals = vitals;
            showTrainingInstructions = showInstructions;
        }

        private void Awake()
        {
            TargetsDestroyed = 0;
            displayFont = Resources.Load<Font>("Fonts/Oswald");
            bodyFont = Resources.Load<Font>("Fonts/SourceSans3");
        }

        private void OnGUI()
        {
            uiScale = Mathf.Max(0.5f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
            canvasWidth = Screen.width / uiScale;
            canvasHeight = Screen.height / uiScale;

            EnsureStyles();
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(uiScale, uiScale, 1f));

            // The mission director owns the fatal-state presentation.  Suppressing the
            // gameplay HUD here prevents reticles, ammunition and the cursor reminder from
            // bleeding through its full-screen restart card.
            if (playerVitals != null && playerVitals.IsDead)
            {
                GUI.matrix = previousMatrix;
                return;
            }

            if (playerVitals != null)
            {
                float damageAge = Time.time - playerVitals.LastDamageTime;
                if (damageAge < 0.30f)
                {
                    Color old = GUI.color;
                    float alpha = (1f - damageAge / 0.30f) * 0.22f;
                    GUI.color = new Color(0.48f, 0.025f, 0.012f, alpha);
                    GUI.DrawTexture(new Rect(0f, 0f, canvasWidth, canvasHeight), Texture2D.whiteTexture);
                    GUI.color = old;
                }
            }

            if (showTrainingInstructions)
            {
                DrawPanel(new Rect(18f, 18f, 310f, 112f), new Color(0.015f, 0.025f, 0.028f, 0.88f));
                GUI.Label(new Rect(32f, 26f, 280f, 28f), "WWII FPS — TRAINING GROUND", titleStyle);
                GUI.Label(new Rect(32f, 58f, 280f, 64f),
                    "WASD move   •   Shift sprint   •   Space jump\nLeft click fire   •   R reload   •   Esc release mouse",
                    informationStyle);
            }

            string ammunition = rifle == null
                ? "WEAPON  -- / --"
                : rifle.IsReloading
                    ? "RELOADING..."
                    : $"{rifle.WeaponName}  {rifle.Ammunition} / {rifle.MagazineSize}";

            Rect weaponPanel = new Rect(canvasWidth - 258f, canvasHeight - 86f, 238f, 64f);
            DrawPanel(weaponPanel, new Color(0.015f, 0.025f, 0.028f, 0.90f));
            DrawPanel(new Rect(weaponPanel.x, weaponPanel.y, weaponPanel.width, 2f),
                new Color(0.58f, 0.49f, 0.29f, 0.95f));
            GUI.Label(new Rect(canvasWidth - 244f, canvasHeight - 78f, 210f, 24f), ammunition, titleStyle);

            string secondaryLine = showTrainingInstructions
                ? $"Targets: {TargetsDestroyed}"
                : playerVitals != null
                    ? $"HEALTH  {Mathf.CeilToInt(playerVitals.Health)}" +
                      (rifle != null && rifle.HasPiat ? "   •   1 Rifle / 2 PIAT" : string.Empty)
                    : string.Empty;
            GUI.Label(new Rect(canvasWidth - 244f, canvasHeight - 50f, 210f, 20f),
                secondaryLine, informationStyle);
            if (playerVitals != null)
            {
                float health = Mathf.Clamp01(playerVitals.Health / playerVitals.MaximumHealth);
                Color healthColor = health > 0.55f
                    ? new Color(0.62f, 0.67f, 0.48f, 0.95f)
                    : health > 0.28f
                        ? new Color(0.86f, 0.57f, 0.20f, 0.96f)
                        : new Color(0.73f, 0.12f, 0.07f, 0.98f);
                DrawPanel(new Rect(weaponPanel.x + 14f, weaponPanel.y + 58f,
                    (weaponPanel.width - 28f) * health, 3f), healthColor);
            }

            DrawReticle(canvasWidth * 0.5f, canvasHeight * 0.5f,
                new Color(0.96f, 0.95f, 0.88f, 0.82f));
            DrawCombatFeedback(canvasWidth * 0.5f, canvasHeight * 0.5f);

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                Rect cursorNotice = new Rect(canvasWidth * 0.5f - 190f, canvasHeight * 0.5f + 48f, 380f, 42f);
                DrawPanel(cursorNotice, new Color(0.015f, 0.025f, 0.028f, 0.90f));
                GUI.Label(cursorNotice, "CLICK THE GAME WINDOW TO RESUME", centeredInformationStyle);
            }

            GUI.matrix = previousMatrix;
        }

        private void DrawCombatFeedback(float centerX, float centerY)
        {
            if (rifle != null)
            {
                float hitAge = Time.time - rifle.LastHitConfirmationTime;
                if (hitAge < 0.24f)
                {
                    float alpha = 1f - hitAge / 0.24f;
                    Color marker = rifle.LastHitWasKill
                        ? new Color(1f, 0.66f, 0.20f, alpha)
                        : new Color(0.96f, 0.95f, 0.88f, alpha * 0.90f);
                    DrawHitMarker(centerX, centerY, marker);
                }

                if (rifle.LastHitWasKill && hitAge < 1.40f)
                {
                    Color old = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1.40f - hitAge) * 1.6f));
                    GUI.Label(new Rect(centerX - 90f, centerY + 30f, 180f, 24f),
                        "ENEMY DOWN", hitConfirmationStyle);
                    GUI.color = old;
                }
            }

            if (playerVitals == null)
            {
                return;
            }

            float damageAge = Time.time - playerVitals.LastDamageTime;
            if (damageAge >= 0.85f)
            {
                return;
            }

            Vector3 localSource = transform.InverseTransformDirection(
                playerVitals.LastDamageSourceDirection);
            float alphaDamage = Mathf.Clamp01(1f - damageAge / 0.85f);
            Color cue = new Color(0.78f, 0.10f, 0.045f, alphaDamage * 0.92f);
            if (Mathf.Abs(localSource.x) > Mathf.Abs(localSource.z))
            {
                float side = Mathf.Sign(localSource.x);
                float x = centerX + side * 106f;
                DrawPanel(new Rect(x - 2f, centerY - 24f, 4f, 48f), cue);
                DrawPanel(new Rect(side > 0f ? x - 13f : x,
                    centerY - 2f, 13f, 4f), cue);
            }
            else
            {
                float y = centerY - Mathf.Sign(localSource.z) * 86f;
                DrawPanel(new Rect(centerX - 28f, y - 2f, 56f, 4f), cue);
            }
        }

        private static void DrawHitMarker(float x, float y, Color color)
        {
            Color old = GUI.color;
            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.color = color;
            GUIUtility.RotateAroundPivot(45f, new Vector2(x, y));
            GUI.DrawTexture(new Rect(x - 15f, y - 1f, 8f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x + 7f, y - 1f, 8f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - 1f, y - 15f, 2f, 8f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - 1f, y + 7f, 2f, 8f), Texture2D.whiteTexture);
            GUI.matrix = oldMatrix;
            GUI.color = old;
        }

        private void EnsureStyles()
        {
            if (informationStyle != null)
            {
                return;
            }

            informationStyle = new GUIStyle(GUI.skin.label)
            {
                font = bodyFont,
                fontSize = 15,
                normal = { textColor = Color.white }
            };

            titleStyle = new GUIStyle(informationStyle)
            {
                font = displayFont,
                fontSize = 17,
                fontStyle = FontStyle.Bold
            };

            centeredInformationStyle = new GUIStyle(titleStyle)
            {
                alignment = TextAnchor.MiddleCenter
            };

            hitConfirmationStyle = new GUIStyle(centeredInformationStyle)
            {
                font = displayFont,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.75f, 0.30f) }
            };

            crosshairStyle = new GUIStyle(GUI.skin.label)
            {
                font = bodyFont,
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
        }

        private static void DrawReticle(float x, float y, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(x - 13f, y - 0.5f, 7f, 1f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x + 6f, y - 0.5f, 7f, 1f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - 0.5f, y - 13f, 1f, 7f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - 0.5f, y + 6f, 1f, 7f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - 1f, y - 1f, 2f, 2f), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static void DrawPanel(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
