using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FinalProject
{
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        [Header("UI Roots")]
        [SerializeField]
        private GameObject dialogueRoot;

        [SerializeField]
        private GameObject gameOverRoot;

        [SerializeField]
        private GameObject winPanel;

        [Header("Dialogue UI Elements")]
        [SerializeField]
        private Image stageBandImage;

        [SerializeField]
        private Image characterPortraitImage;

        [SerializeField]
        private TMP_Text speakerNameText;

        [SerializeField]
        private TMP_Text dialogueBodyText;

        [SerializeField]
        private Button[] choiceButtons = new Button[2];

        [SerializeField]
        private TMP_Text[] choiceLabels = new TMP_Text[2];

        [Header("Game Over UI Elements")]
        [SerializeField]
        private Button retryButton;

        [SerializeField]
        private TMP_Text gameOverTitleText;

        [SerializeField]
        private TMP_Text gameOverDescriptionText;

        [SerializeField]
        private Outline retryButtonOutline;

        [SerializeField]
        private TMP_Text retryButtonLabel;

        [Header("Stage Progression")]
        [SerializeField]
        private string nextSceneName;

        [SerializeField]
        private string continueButtonText = "Continue";

        [Header("Typewriter")]
        [SerializeField]
        private float charsPerSecond = 40f;

        [Header("Choice Hover Style")]
        [SerializeField]
        private Color normalOutlineColor = new Color(0.35f, 0.27f, 0.30f, 1f);

        [SerializeField]
        private Color hoverOutlineColor = new Color(0.85f, 0.29f, 0.33f, 1f);

        [SerializeField]
        private Color normalLabelColor = new Color(0.75f, 0.73f, 0.78f, 1f);

        [SerializeField]
        private Color hoverLabelColor = Color.white;

        private DialogueNode currentNode;
        private string activeNpcName;
        private Coroutine typingCoroutine;
        private bool isTyping;
        private int typingStartFrame;
        private DialogueNode pendingChoiceNode;
        private Outline[] choiceOutlines;

        private string defaultGameOverTitle;
        private Color defaultGameOverTitleColor;
        private Color defaultGameOverDescriptionColor;
        private Color defaultRetryOutlineColor;
        private string defaultRetryLabelText;
        private Color defaultRetryLabelColor;

        public bool IsDialogueActive { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            CacheEndScreenDefaults();
            SetupChoiceHoverEvents();

            if (dialogueRoot != null)
            {
                dialogueRoot.SetActive(false);
            }

            if (gameOverRoot != null)
            {
                gameOverRoot.SetActive(false);
            }

            if (retryButton != null)
            {
                retryButton.onClick.RemoveAllListeners();
                retryButton.onClick.AddListener(ReloadCurrentScene);
            }
        }

        private void CacheEndScreenDefaults()
        {
            if (gameOverTitleText != null)
            {
                defaultGameOverTitle = gameOverTitleText.text;
                defaultGameOverTitleColor = gameOverTitleText.color;
            }

            if (gameOverDescriptionText != null)
            {
                defaultGameOverDescriptionColor = gameOverDescriptionText.color;
            }

            if (retryButtonOutline != null)
            {
                defaultRetryOutlineColor = retryButtonOutline.effectColor;
            }

            if (retryButtonLabel != null)
            {
                defaultRetryLabelText = retryButtonLabel.text;
                defaultRetryLabelColor = retryButtonLabel.color;
            }
        }

        private void SetupChoiceHoverEvents()
        {
            if (choiceButtons == null)
            {
                return;
            }

            choiceOutlines = new Outline[choiceButtons.Length];
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                Button btn = choiceButtons[i];
                if (btn == null)
                {
                    continue;
                }

                choiceOutlines[i] = btn.GetComponent<Outline>();

                EventTrigger trigger = btn.GetComponent<EventTrigger>();
                if (trigger == null)
                {
                    trigger = btn.gameObject.AddComponent<EventTrigger>();
                }
                if (trigger.triggers == null)
                {
                    trigger.triggers = new List<EventTrigger.Entry>();
                }

                int index = i;

                EventTrigger.Entry enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enterEntry.callback.AddListener(_ => SetChoiceHoverVisual(index, true));
                trigger.triggers.Add(enterEntry);

                EventTrigger.Entry exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                exitEntry.callback.AddListener(_ => SetChoiceHoverVisual(index, false));
                trigger.triggers.Add(exitEntry);

                SetChoiceHoverVisual(i, false);
            }
        }

        private void SetChoiceHoverVisual(int index, bool isHovered)
        {
            if (choiceOutlines != null && index >= 0 && index < choiceOutlines.Length && choiceOutlines[index] != null)
            {
                choiceOutlines[index].effectColor = isHovered ? hoverOutlineColor : normalOutlineColor;
                choiceOutlines[index].effectDistance = isHovered ? new Vector2(3f, -3f) : new Vector2(2f, -2f);
            }

            if (choiceLabels != null && index >= 0 && index < choiceLabels.Length && choiceLabels[index] != null)
            {
                choiceLabels[index].color = isHovered ? hoverLabelColor : normalLabelColor;
            }
        }

        private void OnDestroy()
        {
            StopTyping();

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!IsDialogueActive || !isTyping || Time.frameCount <= typingStartFrame)
            {
                return;
            }

            if (IsAnySkipInputPressed())
            {
                CompleteTyping();
            }
        }

        private static bool IsAnySkipInputPressed()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            {
                return true;
            }

            if (Mouse.current != null &&
                (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame))
            {
                return true;
            }

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                return true;
            }

            return false;
        }

        public void StartDialogue(string npcName, DialogueNode root)
        {
            if (root == null)
            {
                Debug.LogWarning("DialogueManager.StartDialogue called with a null root node.");
                return;
            }

            activeNpcName = npcName ?? string.Empty;
            currentNode = root;
            IsDialogueActive = true;

            if (gameOverRoot != null)
            {
                gameOverRoot.SetActive(false);
            }

            if (dialogueRoot != null)
            {
                dialogueRoot.SetActive(true);
            }

            CheckOutcome(currentNode);
        }

        public void SelectChoice(int index)
        {
            if (isTyping || !IsDialogueActive || currentNode == null || currentNode.nextNodes == null)
            {
                return;
            }

            if (index < 0 || index >= currentNode.nextNodes.Count)
            {
                return;
            }

            DialogueNode nextNode = currentNode.nextNodes[index];
            if (nextNode == null)
            {
                return;
            }

            currentNode = nextNode;
            CheckOutcome(currentNode);
        }

        private void CheckOutcome(DialogueNode node)
        {
            if (node == null)
            {
                EndDialogue();
                return;
            }

            if (node.isGameOver)
            {
                GameOver();
                return;
            }

            StopTyping();
            RenderNode(node);
            StartTyping(node);
        }

        private void ShowChoicesForNode(DialogueNode node)
        {
            if (node.isStageClear)
            {
                BindSingleContinueButton(NextStage);
                return;
            }

            List<int> validChoiceIndices = CollectValidChoiceIndices(node);
            if (validChoiceIndices.Count == 0)
            {
                BindSingleContinueButton(EndDialogue);
                return;
            }

            BindChoiceButtons(node, validChoiceIndices);
        }

        private void StartTyping(DialogueNode node)
        {
            HideAllChoiceButtons();
            pendingChoiceNode = node;

            if (dialogueBodyText == null || charsPerSecond <= 0f)
            {
                CompleteTyping();
                return;
            }

            dialogueBodyText.ForceMeshUpdate();
            int totalChars = dialogueBodyText.textInfo.characterCount;
            if (totalChars <= 0)
            {
                CompleteTyping();
                return;
            }

            dialogueBodyText.maxVisibleCharacters = 0;
            isTyping = true;
            typingStartFrame = Time.frameCount;
            typingCoroutine = StartCoroutine(TypeTextRoutine(totalChars));
        }

        private IEnumerator TypeTextRoutine(int totalChars)
        {
            float visible = 0f;
            while (visible < totalChars)
            {
                yield return null;
                visible += charsPerSecond * Time.unscaledDeltaTime;
                if (dialogueBodyText != null)
                {
                    dialogueBodyText.maxVisibleCharacters = Mathf.Min(totalChars, Mathf.FloorToInt(visible));
                }
            }

            CompleteTyping();
        }

        private void CompleteTyping()
        {
            DialogueNode nodeToShow = pendingChoiceNode;
            StopTyping();

            if (dialogueBodyText != null)
            {
                dialogueBodyText.maxVisibleCharacters = int.MaxValue;
            }

            if (nodeToShow != null && IsDialogueActive)
            {
                ShowChoicesForNode(nodeToShow);
            }
        }

        private void StopTyping()
        {
            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
            }

            isTyping = false;
            pendingChoiceNode = null;
        }

        private void HideAllChoiceButtons()
        {
            ClearAllChoiceListeners();

            if (choiceButtons == null)
            {
                return;
            }

            for (int i = 0; i < choiceButtons.Length; i++)
            {
                SetChoiceHoverVisual(i, false);
                if (choiceButtons[i] != null)
                {
                    choiceButtons[i].gameObject.SetActive(false);
                }
            }
        }

        private void RenderNode(DialogueNode node)
        {
            if (speakerNameText != null)
            {
                string resolvedSpeaker = !string.IsNullOrWhiteSpace(node.SpeakerName)
                    ? node.SpeakerName
                    : activeNpcName;
                speakerNameText.text = resolvedSpeaker ?? string.Empty;
            }

            if (dialogueBodyText != null)
            {
                dialogueBodyText.text = node.npcText ?? string.Empty;
            }

            if (characterPortraitImage != null && node.CharacterSprite != null)
            {
                characterPortraitImage.sprite = node.CharacterSprite;
            }

            if (stageBandImage != null && node.BackgroundSprite != null)
            {
                stageBandImage.sprite = node.BackgroundSprite;
            }
        }

        private List<int> CollectValidChoiceIndices(DialogueNode node)
        {
            List<int> validIndices = new List<int>();
            if (node.nextNodes == null || choiceButtons == null || choiceButtons.Length == 0)
            {
                return validIndices;
            }

            for (int i = 0; i < node.nextNodes.Count && validIndices.Count < choiceButtons.Length; i++)
            {
                if (node.nextNodes[i] != null)
                {
                    validIndices.Add(i);
                }
            }

            return validIndices;
        }

        private void BindSingleContinueButton(UnityAction onClickAction)
        {
            ClearAllChoiceListeners();

            if (choiceButtons == null || choiceButtons.Length == 0)
            {
                return;
            }

            string label = string.IsNullOrWhiteSpace(continueButtonText) ? "Continue" : continueButtonText;

            for (int i = 0; i < choiceButtons.Length; i++)
            {
                SetChoiceHoverVisual(i, false);
                Button btn = choiceButtons[i];
                if (btn == null)
                {
                    continue;
                }

                if (i == 0)
                {
                    btn.gameObject.SetActive(true);
                    SetChoiceLabel(0, label);
                    if (onClickAction != null)
                    {
                        btn.onClick.AddListener(onClickAction);
                    }
                }
                else
                {
                    btn.gameObject.SetActive(false);
                }
            }
        }

        private void BindChoiceButtons(DialogueNode node, List<int> validChoiceIndices)
        {
            ClearAllChoiceListeners();

            if (choiceButtons == null)
            {
                return;
            }

            for (int i = 0; i < choiceButtons.Length; i++)
            {
                SetChoiceHoverVisual(i, false);
                Button btn = choiceButtons[i];
                if (btn == null)
                {
                    continue;
                }

                if (i < validChoiceIndices.Count)
                {
                    int branchIndex = validChoiceIndices[i];
                    DialogueNode optionNode = node.nextNodes[branchIndex];

                    btn.gameObject.SetActive(true);
                    SetChoiceLabel(i, optionNode.choiceText ?? string.Empty);
                    btn.onClick.AddListener(() => SelectChoice(branchIndex));
                }
                else
                {
                    btn.gameObject.SetActive(false);
                }
            }
        }

        private void ClearAllChoiceListeners()
        {
            if (choiceButtons == null)
            {
                return;
            }

            for (int i = 0; i < choiceButtons.Length; i++)
            {
                if (choiceButtons[i] != null)
                {
                    choiceButtons[i].onClick.RemoveAllListeners();
                }
            }
        }

        private void SetChoiceLabel(int index, string text)
        {
            if (choiceLabels == null || index < 0 || index >= choiceLabels.Length)
            {
                return;
            }

            if (choiceLabels[index] != null)
            {
                choiceLabels[index].text = text ?? string.Empty;
            }
        }

        private void EndDialogue()
        {
            StopTyping();

            if (dialogueRoot != null)
            {
                dialogueRoot.SetActive(false);
            }

            currentNode = null;
            IsDialogueActive = false;
        }

        public void TriggerGameOver()
        {
            GameOver();
        }

        private void GameOver()
        {
            StopTyping();

            if (dialogueRoot != null)
            {
                dialogueRoot.SetActive(false);
            }

            if (gameOverRoot != null)
            {
                ApplyEndScreenTheme(false);
                gameOverRoot.SetActive(true);
            }

            currentNode = null;
            IsDialogueActive = true;
        }

        private void NextStage()
        {
            StopTyping();

            if (dialogueRoot != null)
            {
                dialogueRoot.SetActive(false);
            }

            currentNode = null;
            IsDialogueActive = true;

            if (gameOverRoot != null)
            {
                ApplyEndScreenTheme(true);
                gameOverRoot.SetActive(true);
                return;
            }

            if (HasNextStageScene())
            {
                LoadNextStageScene();
                return;
            }

            IsDialogueActive = false;

            if (winPanel != null)
            {
                winPanel.SetActive(true);
            }

            Debug.Log("Stage Clear! Reached final stage.");
        }

        private void ApplyEndScreenTheme(bool isStageClear)
        {
            if (gameOverTitleText != null)
            {
                gameOverTitleText.text = isStageClear ? "Stage Cleared" : defaultGameOverTitle;
                gameOverTitleText.color = isStageClear ? Color.white : defaultGameOverTitleColor;
            }

            if (gameOverDescriptionText != null)
            {
                gameOverDescriptionText.gameObject.SetActive(!isStageClear);
                if (!isStageClear)
                {
                    gameOverDescriptionText.color = defaultGameOverDescriptionColor;
                }
            }

            if (retryButtonOutline != null)
            {
                retryButtonOutline.effectColor = isStageClear ? Color.white : defaultRetryOutlineColor;
            }

            if (retryButtonLabel != null)
            {
                retryButtonLabel.color = isStageClear ? Color.white : defaultRetryLabelColor;
                if (isStageClear)
                {
                    retryButtonLabel.text = HasNextStageScene() ? "NEXT STAGE" : "PLAY AGAIN";
                }
                else
                {
                    retryButtonLabel.text = defaultRetryLabelText;
                }
            }

            if (retryButton != null)
            {
                retryButton.onClick.RemoveAllListeners();
                if (isStageClear && HasNextStageScene())
                {
                    retryButton.onClick.AddListener(LoadNextStageScene);
                }
                else
                {
                    retryButton.onClick.AddListener(ReloadCurrentScene);
                }
            }
        }

        private bool HasNextStageScene()
        {
            if (!string.IsNullOrWhiteSpace(nextSceneName))
            {
                return true;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            int nextBuildIndex = activeScene.buildIndex + 1;
            return activeScene.buildIndex >= 0 && nextBuildIndex < SceneManager.sceneCountInBuildSettings;
        }

        private void LoadNextStageScene()
        {
            IsDialogueActive = false;

            if (!string.IsNullOrWhiteSpace(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
                return;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            int nextBuildIndex = activeScene.buildIndex + 1;
            if (activeScene.buildIndex >= 0 && nextBuildIndex < SceneManager.sceneCountInBuildSettings)
            {
                SceneManager.LoadScene(nextBuildIndex);
            }
        }

        private void ReloadCurrentScene()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.buildIndex >= 0)
            {
                SceneManager.LoadScene(activeScene.buildIndex);
            }
            else if (!string.IsNullOrEmpty(activeScene.name))
            {
                SceneManager.LoadScene(activeScene.name);
            }
        }
    }
}
