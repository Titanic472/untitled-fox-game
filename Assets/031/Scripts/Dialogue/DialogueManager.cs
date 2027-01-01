using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Game031
{
    // Position the prompt after CameraFollow and CameraShake.
    [DefaultExecutionOrder(200)]
    public sealed class DialogueManager : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float charactersPerSecond = 32f;
        [SerializeField] private DialogueSpeaker defaultSpeaker;

        private readonly Dictionary<DialogueTrigger, Collider2D> offers = new();
        private GameManager game;
        private DialogueLine[] lines;
        private int lineIndex, pageEnd, openedFrame;
        private float visible, portraitTime;
        private DialogueSpeaker speaker;
        private DreamCaption caption;

        [Header("UI (obiekty z prefaba GameSystems)")]
        [SerializeField] private RectTransform canvas;
        [SerializeField] private RectTransform window;
        [SerializeField] private RectTransform prompt;
        [SerializeField] private TextMeshProUGUI body;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI hint;
        [SerializeField] private Image portrait;

        private void Awake()
        {
            game = GetComponent<GameManager>();
            if (!canvas || !window || !prompt || !body || !title || !hint || !portrait)
            {
                Debug.LogError("DialogueManager: brak referencji do UI w prefabie GameSystems.", this);
                enabled = false;
                return;
            }
            window.gameObject.SetActive(false);
            prompt.gameObject.SetActive(false);
            portrait.enabled = false;
        }

        internal void Offer(DialogueTrigger trigger, Collider2D area) => offers[trigger] = area;
        internal void Withdraw(DialogueTrigger trigger) => offers.Remove(trigger);

        internal void Play(DialogueLine[] dialogue)
        {
            if (!enabled || dialogue == null || dialogue.Length == 0 || SceneTravel.Loading ||
                game.currentGameState != GameManager.GameState.GAME) return;

            lines = dialogue;
            lineIndex = 0;
            openedFrame = Time.frameCount;
            game.BeginDialogue();
            prompt.gameObject.SetActive(false);
            ShowLine();
        }

        private void ShowLine()
        {
            DialogueLine line = lines[lineIndex];
            string text = (line.text ?? "").Replace('ę', 'e').Replace('ą', 'a').Trim();
            bool narration = text.Length > 2 && text[0] == '*' && text[text.Length - 1] == '*';
            window.gameObject.SetActive(!narration);
            if (narration)
            {
                caption ??= new DreamCaption(canvas, body.font);
                caption.Show(text.Trim('*').Trim());
                return;
            }

            DialogueSpeaker next = line.speaker ? line.speaker : defaultSpeaker;
            if (next != speaker)
            {
                speaker = next;
                portraitTime = 0f;
                title.text = speaker ? speaker.displayName : "";
                bool hidden = speaker && speaker.blackSquare;
                portrait.enabled = hidden || (speaker && speaker.frames != null && speaker.frames.Length > 0);
                portrait.color = hidden ? Color.black : Color.white;
                if (hidden) portrait.sprite = null;
                UpdatePortrait();
            }

            body.pageToDisplay = 1;
            body.maxVisibleCharacters = int.MaxValue;
            body.text = text;
            body.ForceMeshUpdate();
            ShowPage(1);
        }

        private void ShowPage(int page)
        {
            body.pageToDisplay = page;
            var info = body.textInfo;
            visible = pageEnd = 0;
            if (info.characterCount > 0)
            {
                var range = info.pageInfo[page - 1];
                visible = range.firstCharacterIndex;
                pageEnd = range.lastCharacterIndex + 1;
            }
            body.maxVisibleCharacters = (int)visible;
            UpdateHint();
        }

        private void UpdateHint()
        {
            bool last = lineIndex == lines.Length - 1 && body.pageToDisplay >= body.textInfo.pageCount;
            hint.text = visible < pageEnd ? "" :
                last ? "SPACJA  •  Zamknij" : "SPACJA  •  Dalej";
        }

        private void UpdatePortrait()
        {
            if (!portrait.enabled || !speaker || speaker.blackSquare) return;
            int index = Mathf.FloorToInt(portraitTime * speaker.framesPerSecond) % speaker.frames.Length;
            Sprite frame = speaker.frames[index];
            if (portrait.sprite != frame) portrait.sprite = frame;
        }

        // Consume Space after the player's Update, including on the closing frame.
        private void LateUpdate()
        {
            if (game.currentGameState != GameManager.GameState.DIALOGUE)
            {
                if (lines != null) Hide();
                UpdatePrompt();
                return;
            }
            if (lines == null || openedFrame == Time.frameCount) return;

            bool advance = Input.GetKeyDown(KeyCode.Space);
            if (caption != null && caption.Visible)
            {
                if (caption.Tick(advance)) NextLine();
                return;
            }

            portraitTime += Time.unscaledDeltaTime;
            UpdatePortrait();
            if (visible < pageEnd)
            {
                visible = advance ? pageEnd : Mathf.Min(pageEnd, visible + charactersPerSecond * Time.unscaledDeltaTime);
                body.maxVisibleCharacters = (int)visible;
                if (visible >= pageEnd) UpdateHint();
                return;
            }
            if (!advance) return;

            if (body.pageToDisplay < body.textInfo.pageCount)
                ShowPage(body.pageToDisplay + 1);
            else NextLine();
        }

        private void NextLine()
        {
            if (++lineIndex < lines.Length)
                ShowLine();
            else
            {
                Hide();
                game.InGame();
            }
        }

        private void Hide()
        {
            lines = null;
            speaker = null;
            caption?.Hide();
            if (window) window.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            offers.Clear();
            if (prompt) prompt.gameObject.SetActive(false);
            if (lines == null) return;
            Hide();
            if (game && game.currentGameState == GameManager.GameState.DIALOGUE) game.InGame();
        }

        private void UpdatePrompt()
        {
            if (game.currentGameState == GameManager.GameState.GAME && !SceneTravel.Loading)
            {
                foreach (var pair in offers)
                {
                    if (!pair.Key || !pair.Value || !pair.Value.enabled) continue;
                    Camera view = Camera.main;
                    if (!view) break;
                    Bounds bounds = pair.Value.bounds;
                    Vector3 anchor = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
                    anchor += (Vector3)pair.Key.PromptOffset;
                    if (view.TryGetComponent(out PixelPerfectCamera pixels) && pixels.isActiveAndEnabled)
                    {
                        // URP updates the snapped view matrix only when rendering starts.
                        // Compensate for the previous frame's camera origin in WorldToScreenPoint.
                        Vector3 previousOrigin = view.cameraToWorldMatrix.MultiplyPoint3x4(Vector3.zero);
                        Vector3 renderOrigin = pixels.RoundToPixel(view.transform.position);
                        anchor.x += previousOrigin.x - renderOrigin.x;
                        anchor.y += previousOrigin.y - renderOrigin.y;
                    }
                    Vector3 screen = view.WorldToScreenPoint(anchor);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen, null, out Vector2 point);
                    prompt.anchoredPosition = point + Vector2.up * 36f;
                    prompt.gameObject.SetActive(true);
                    if (Input.GetKeyDown(KeyCode.E)) pair.Key.StartDialogue();
                    return;
                }
            }
            prompt.gameObject.SetActive(false);
        }
    }
}
