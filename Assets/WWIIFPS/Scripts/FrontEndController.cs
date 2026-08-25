using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace WWIIFPS
{
    public sealed class FrontEndController : MonoBehaviour
    {
        private enum FrontEndScreen
        {
            StudioSplash,
            Title,
            Briefing,
            Controls
        }

        private FrontEndScreen currentScreen = FrontEndScreen.StudioSplash;
        private FrontEndScreen controlsReturnScreen = FrontEndScreen.Title;
        private Texture2D background;
        private Font displayFont;
        private Font bodyFont;
        private float splashStartedAt;
        private float fadeAlpha = 1f;
        private float uiScale = 1f;
        private float canvasWidth;
        private float canvasHeight;
        private bool isLoading;

        private GUIStyle gameTitleStyle;
        private GUIStyle subtitleStyle;
        private GUIStyle headingStyle;
        private GUIStyle bodyStyle;
        private GUIStyle buttonStyle;
        private GUIStyle smallCapsStyle;
        private GUIStyle controlsStyle;
        private GUIStyle controlsSectionStyle;
        private AudioSource menuAmbience;

        private void Awake()
        {
            background = Resources.Load<Texture2D>("UI/ashes-before-dawn-splash");
            displayFont = Resources.Load<Font>("Fonts/Oswald");
            bodyFont = Resources.Load<Font>("Fonts/SourceSans3");
            splashStartedAt = Time.unscaledTime;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            menuAmbience = gameObject.AddComponent<AudioSource>();
            menuAmbience.clip = ProceduralCombatAudio.PredawnWind;
            menuAmbience.loop = true;
            menuAmbience.playOnAwake = false;
            menuAmbience.spatialBlend = 0f;
            menuAmbience.volume = 0.085f;
            menuAmbience.Play();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (currentScreen == FrontEndScreen.Controls && keyboard != null &&
                (keyboard.escapeKey.wasPressedThisFrame || keyboard.cKey.wasPressedThisFrame))
            {
                currentScreen = controlsReturnScreen;
            }
            else if ((currentScreen == FrontEndScreen.Title || currentScreen == FrontEndScreen.Briefing) &&
                     keyboard != null && keyboard.cKey.wasPressedThisFrame)
            {
                controlsReturnScreen = currentScreen;
                currentScreen = FrontEndScreen.Controls;
            }

            else if (currentScreen == FrontEndScreen.StudioSplash &&
                (Time.unscaledTime - splashStartedAt > 3.2f ||
                 keyboard != null && keyboard.anyKey.wasPressedThisFrame))
            {
                currentScreen = FrontEndScreen.Title;
            }
            else if (currentScreen == FrontEndScreen.Title && keyboard != null &&
                     (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
            {
                currentScreen = FrontEndScreen.Briefing;
            }
            else if (currentScreen == FrontEndScreen.Briefing && keyboard != null &&
                     keyboard.escapeKey.wasPressedThisFrame)
            {
                currentScreen = FrontEndScreen.Title;
            }
            else if (currentScreen == FrontEndScreen.Briefing && keyboard != null && !isLoading &&
                     (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
            {
                StartCoroutine(LoadMission());
            }

            if (!isLoading && fadeAlpha > 0f)
            {
                fadeAlpha = Mathf.MoveTowards(fadeAlpha, 0f, Time.unscaledDeltaTime * 0.9f);
            }
        }

        private void OnGUI()
        {
            uiScale = Mathf.Max(0.5f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
            canvasWidth = Screen.width / uiScale;
            canvasHeight = Screen.height / uiScale;

            EnsureStyles();
            DrawBackground();

            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(uiScale, uiScale, 1f));

            switch (currentScreen)
            {
                case FrontEndScreen.StudioSplash:
                    DrawStudioSplash();
                    break;
                case FrontEndScreen.Title:
                    DrawTitleScreen();
                    break;
                case FrontEndScreen.Briefing:
                    DrawBriefing();
                    break;
                case FrontEndScreen.Controls:
                    DrawControls();
                    break;
            }

            if (fadeAlpha > 0f)
            {
                DrawTint(new Rect(0f, 0f, canvasWidth, canvasHeight), Color.black, fadeAlpha);
            }

            GUI.matrix = previousMatrix;
        }

        private void DrawBackground()
        {
            if (background != null)
            {
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), background,
                    ScaleMode.ScaleAndCrop, true);
            }
            else
            {
                DrawTint(new Rect(0f, 0f, Screen.width, Screen.height),
                    new Color(0.04f, 0.07f, 0.10f), 1f);
            }

            DrawTint(new Rect(0f, 0f, Screen.width, Screen.height),
                new Color(0.015f, 0.025f, 0.04f), 0.28f);
        }

        private void DrawStudioSplash()
        {
            DrawTint(new Rect(0f, 0f, canvasWidth, canvasHeight), Color.black, 0.76f);
            float elapsed = Time.unscaledTime - splashStartedAt;
            float alpha = Mathf.Clamp01(Mathf.Min(elapsed * 1.4f, (3.2f - elapsed) * 1.4f));
            Color oldColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(new Rect(0f, canvasHeight * 0.40f, canvasWidth, 70f),
                "EMBERLINE INTERACTIVE", gameTitleStyle);
            GUI.Label(new Rect(0f, canvasHeight * 0.40f + 72f, canvasWidth, 28f),
                "P R E S E N T S", smallCapsStyle);
            GUI.color = oldColor;
        }

        private void DrawTitleScreen()
        {
            float margin = Mathf.Max(54f, canvasWidth * 0.06f);
            float titleY = canvasHeight * 0.20f;

            GUI.Label(new Rect(margin, titleY, canvasWidth - margin * 2f, 92f),
                "ASHES BEFORE DAWN", gameTitleStyle);
            GUI.Label(new Rect(margin + 4f, titleY + 92f, 520f, 32f),
                "A STORY FROM THE ITALIAN FRONT", smallCapsStyle);
            GUI.Label(new Rect(margin + 4f, titleY + 132f, 470f, 58f),
                "Central Italy, 1944. Save what the retreat intends to erase.", subtitleStyle);

            float menuY = canvasHeight * 0.60f;
            if (GUI.Button(new Rect(margin, menuY, 300f, 48f), "NEW CAMPAIGN", buttonStyle))
            {
                currentScreen = FrontEndScreen.Briefing;
            }

            GUI.enabled = false;
            GUI.Button(new Rect(margin, menuY + 58f, 300f, 48f), "MISSION SELECT — LOCKED", buttonStyle);
            GUI.enabled = true;

            if (GUI.Button(new Rect(margin, menuY + 116f, 300f, 48f), "CONTROLS", buttonStyle))
            {
                controlsReturnScreen = FrontEndScreen.Title;
                currentScreen = FrontEndScreen.Controls;
            }

            if (GUI.Button(new Rect(margin, menuY + 174f, 300f, 48f), "QUIT", buttonStyle))
            {
                Application.Quit();
            }

            GUI.Label(new Rect(margin, canvasHeight - 52f, 620f, 26f),
                "A FICTIONAL STORY INSPIRED BY THE PEOPLE AND EQUIPMENT OF 1944", smallCapsStyle);
        }

        private void DrawBriefing()
        {
            DrawTint(new Rect(0f, 0f, canvasWidth, canvasHeight),
                new Color(0.01f, 0.02f, 0.03f), 0.70f);

            float margin = Mathf.Max(54f, canvasWidth * 0.07f);
            float panelWidth = Mathf.Min(760f, canvasWidth - margin * 2f);
            Rect panel = new Rect(margin, canvasHeight * 0.10f, panelWidth, canvasHeight * 0.80f);
            DrawPanel(panel, new Color(0.035f, 0.05f, 0.06f, 0.92f));

            float x = panel.x + 38f;
            float y = panel.y + 30f;
            GUI.Label(new Rect(x, y, panel.width - 76f, 28f), "LEVEL 1", smallCapsStyle);
            GUI.Label(new Rect(x, y + 30f, panel.width - 76f, 54f), "THE SILENT BELL", headingStyle);
            GUI.Label(new Rect(x, y + 90f, panel.width - 76f, 28f),
                "SAN CELESTE, CENTRAL ITALY  •  18 MARCH 1944  •  04:40 HOURS", smallCapsStyle);

            string briefing =
                "The church bell tower above San Celeste is directing artillery onto the only road " +
                "the Allied column can use at dawn. Lucia Bianchi will guide you through the olive " +
                "grove and into the village. Silence the field radio, recover the partisan PIAT, " +
                "and clear the square before the advance begins.";
            GUI.Label(new Rect(x, y + 132f, panel.width - 76f, 112f), briefing, bodyStyle);

            GUI.Label(new Rect(x, y + 260f, panel.width - 76f, 28f), "PRIMARY OBJECTIVES", smallCapsStyle);
            GUI.Label(new Rect(x, y + 292f, panel.width - 76f, 136f),
                "01   INFILTRATE THE SOUTH GATE\n" +
                "02   DISABLE THE ARTILLERY RADIO\n" +
                "03   RECOVER THE PARTISAN PIAT\n" +
                "04   SUPPORT BRIAR ROSE IN THE VILLAGE SQUARE", bodyStyle);

            GUI.Label(new Rect(x, panel.yMax - 116f, panel.width - 76f, 32f),
                "Havildar Arjun Rao  •  8th Indian Division reconnaissance detachment", subtitleStyle);

            if (GUI.Button(new Rect(panel.xMax - 274f, panel.yMax - 72f, 236f, 46f),
                    isLoading ? "DEPLOYING..." : "BEGIN MISSION", buttonStyle) && !isLoading)
            {
                StartCoroutine(LoadMission());
            }

            if (GUI.Button(new Rect(panel.x + 38f, panel.yMax - 72f, 132f, 46f), "BACK", buttonStyle))
            {
                currentScreen = FrontEndScreen.Title;
            }

            if (GUI.Button(new Rect(panel.x + 180f, panel.yMax - 72f, 156f, 46f), "CONTROLS", buttonStyle))
            {
                controlsReturnScreen = FrontEndScreen.Briefing;
                currentScreen = FrontEndScreen.Controls;
            }
        }

        private void DrawControls()
        {
            DrawTint(new Rect(0f, 0f, canvasWidth, canvasHeight),
                new Color(0.01f, 0.02f, 0.03f), 0.58f);

            float panelWidth = Mathf.Min(900f, canvasWidth - 100f);
            float panelHeight = Mathf.Min(570f, canvasHeight - 82f);
            Rect panel = new Rect((canvasWidth - panelWidth) * 0.5f,
                (canvasHeight - panelHeight) * 0.5f, panelWidth, panelHeight);
            DrawPanel(panel, new Color(0.30f, 0.32f, 0.29f, 0.98f));

            float x = panel.x + 42f;
            float y = panel.y + 26f;
            GUI.Label(new Rect(x, y, panel.width - 84f, 28f), "FIELD MANUAL", smallCapsStyle);
            GUI.Label(new Rect(x, y + 28f, panel.width - 84f, 54f), "CONTROLS", headingStyle);

            float columnWidth = (panel.width - 112f) * 0.5f;
            float leftX = x;
            float rightX = x + columnWidth + 28f;
            float listY = y + 105f;
            GUI.Label(new Rect(leftX, listY, columnWidth, 28f), "MOVEMENT", controlsSectionStyle);
            GUI.Label(new Rect(leftX, listY + 34f, columnWidth, 210f),
                "W  A  S  D     Move\n" +
                "MOUSE          Look and aim\n" +
                "LEFT SHIFT     Sprint\n" +
                "SPACE          Vault / jump\n" +
                "ESC            Release or recapture cursor", controlsStyle);

            GUI.Label(new Rect(rightX, listY, columnWidth, 28f), "COMBAT & MISSION", controlsSectionStyle);
            GUI.Label(new Rect(rightX, listY + 34f, columnWidth, 238f),
                "LEFT MOUSE     Fire\n" +
                "R              Reload Lee-Enfield\n" +
                "1              Select Lee-Enfield\n" +
                "2              Select PIAT after recovery\n" +
                "E              Interact with mission objects\n" +
                "F1             Show controls during play", controlsStyle);

            GUI.Label(new Rect(x, panel.yMax - 186f, panel.width - 84f, 28f),
                "SHERMAN III", controlsSectionStyle);
            GUI.Label(new Rect(x, panel.yMax - 158f, panel.width - 84f, 84f),
                "E  Enter / dismount   •   W / S  Forward / reverse   •   A / D  Steer or neutral pivot\n" +
                "SPACE  Brake   •   MOUSE  Aim turret   •   LMB  Fire   •   RMB  Sight zoom\n" +
                "R  Recenter   •   C  Camera   •   ESC  Release cursor   •   A / D stay the same in reverse",
                controlsStyle);
            if (GUI.Button(new Rect(x, panel.yMax - 68f, 170f, 44f), "BACK", buttonStyle))
            {
                currentScreen = controlsReturnScreen;
            }
        }

        private IEnumerator LoadMission()
        {
            isLoading = true;
            while (fadeAlpha < 1f)
            {
                fadeAlpha = Mathf.MoveTowards(fadeAlpha, 1f, Time.unscaledDeltaTime * 1.4f);
                if (menuAmbience != null) menuAmbience.volume = 0.085f * (1f - fadeAlpha);
                yield return null;
            }

            SceneManager.LoadScene("Level1_SilentBell");
        }

        private void EnsureStyles()
        {
            if (gameTitleStyle != null)
            {
                return;
            }

            gameTitleStyle = new GUIStyle(GUI.skin.label)
            {
                font = displayFont,
                fontSize = 56,
                fontStyle = FontStyle.Bold,
                wordWrap = false,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.94f, 0.91f, 0.82f) }
            };

            subtitleStyle = new GUIStyle(GUI.skin.label)
            {
                font = bodyFont,
                fontSize = 19,
                wordWrap = true,
                normal = { textColor = new Color(0.76f, 0.80f, 0.78f) }
            };

            headingStyle = new GUIStyle(gameTitleStyle)
            {
                fontSize = 42,
                alignment = TextAnchor.MiddleLeft
            };

            bodyStyle = new GUIStyle(subtitleStyle)
            {
                fontSize = 19,
                normal = { textColor = new Color(0.88f, 0.88f, 0.84f) }
            };

            smallCapsStyle = new GUIStyle(GUI.skin.label)
            {
                font = displayFont,
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.70f, 0.66f, 0.53f) }
            };

            controlsStyle = new GUIStyle(bodyStyle)
            {
                font = bodyFont,
                fontSize = 20,
                alignment = TextAnchor.UpperLeft,
                normal = { textColor = new Color(0.005f, 0.008f, 0.006f) }
            };
            controlsSectionStyle = new GUIStyle(smallCapsStyle)
            {
                fontSize = 16,
                normal = { textColor = new Color(0.035f, 0.045f, 0.038f) }
            };

            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                font = displayFont,
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(22, 10, 8, 8),
                normal = { textColor = new Color(0.93f, 0.91f, 0.84f) },
                hover = { textColor = Color.white },
                active = { textColor = new Color(0.95f, 0.74f, 0.26f) }
            };
            buttonStyle.normal.background = SolidTexture(new Color(0.035f, 0.052f, 0.054f, 0.96f));
            buttonStyle.hover.background = SolidTexture(new Color(0.10f, 0.13f, 0.12f, 0.98f));
            buttonStyle.active.background = SolidTexture(new Color(0.22f, 0.17f, 0.075f, 0.98f));
        }

        private static Texture2D SolidTexture(Color color)
        {
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private static void DrawPanel(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static void DrawTint(Rect rect, Color color, float alpha)
        {
            Color old = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, alpha);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
