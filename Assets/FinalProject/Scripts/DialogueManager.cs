using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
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

        [Header("Stage Progression")]
        [SerializeField]
        private string nextSceneName;

        [SerializeField]
        private string continueButtonText = "Continue";

        private DialogueNode currentNode;
        private string activeNpcName;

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

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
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
            if (!IsDialogueActive || currentNode == null || currentNode.nextNodes == null)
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

            RenderNode(node);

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
            if (dialogueRoot != null)
            {
                dialogueRoot.SetActive(false);
            }

            currentNode = null;
            IsDialogueActive = false;
        }

        private void GameOver()
        {
            if (dialogueRoot != null)
            {
                dialogueRoot.SetActive(false);
            }

            if (gameOverRoot != null)
            {
                gameOverRoot.SetActive(true);
            }

            currentNode = null;
            IsDialogueActive = true;
        }

        private void NextStage()
        {
            if (dialogueRoot != null)
            {
                dialogueRoot.SetActive(false);
            }

            currentNode = null;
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
                return;
            }

            if (winPanel != null)
            {
                winPanel.SetActive(true);
            }

            Debug.Log("Stage Clear! Reached final stage.");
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
