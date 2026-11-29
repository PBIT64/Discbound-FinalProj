using System.Collections.Generic;
using UnityEngine;

namespace FinalProject
{
    [CreateAssetMenu(fileName = "NewDialogueNode", menuName = "FinalProject/Dialogue Node")]
    public class DialogueNode : ScriptableObject
    {
        public const int MaxChoices = 2;

        [Header("Visuals & Speaker")]
        [SerializeField]
        private string speakerName;

        [SerializeField]
        private Sprite characterSprite;

        [SerializeField]
        private Sprite backgroundSprite;

        public string SpeakerName => speakerName;
        public Sprite CharacterSprite => characterSprite;
        public Sprite BackgroundSprite => backgroundSprite;

        [Header("Choice & Dialogue Text")]
        public string choiceText;

        [TextArea(3, 6)]
        public string npcText;

        [Header("Outcome")]
        public bool isGameOver;
        public bool isStageClear;

        [Header("Next Branches (Max 2 Choices)")]
        public List<DialogueNode> nextNodes = new List<DialogueNode>();

        private void OnValidate()
        {
            if (nextNodes != null && nextNodes.Count > MaxChoices)
            {
                nextNodes.RemoveRange(MaxChoices, nextNodes.Count - MaxChoices);
            }
        }
    }
}
