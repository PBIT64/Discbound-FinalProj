using UnityEngine;

namespace FinalProject
{
    public class NPC : InteractableObject
    {
        [SerializeField]
        private string npcName;

        [SerializeField]
        private DialogueNode rootNode;

        public override bool Interact(Player player, Vector2Int dir)
        {
            if (DialogueManager.Instance == null)
            {
                Debug.LogWarning($"{name}: DialogueManager.Instance is null.");
                return false;
            }

            if (rootNode == null)
            {
                Debug.LogWarning($"{name}: rootNode is not assigned.");
                return false;
            }

            DialogueManager.Instance.StartDialogue(npcName, rootNode);
            return false;
        }
    }
}
