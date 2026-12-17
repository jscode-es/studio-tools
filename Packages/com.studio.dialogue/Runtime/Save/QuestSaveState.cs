using Studio.Runtime.Save;
using UnityEngine;

namespace Studio.Runtime.Dialogue
{
    /// <summary>
    /// Saves the quest log and the story flags with the Studio Save System. It only exists when the Save System
    /// (com.studio.save) is installed. Put it next to a Saveable on the same object as the Quest Manager.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(QuestManager), typeof(Saveable))]
    [AddComponentMenu("Studio/Dialogue/Quest Save State")]
    public sealed class QuestSaveState : SaveableState<QuestLogSnapshot>
    {
        protected override QuestLogSnapshot Capture()
        {
            return GetComponent<QuestManager>().Log.ToSnapshot();
        }

        protected override void Restore(QuestLogSnapshot state)
        {
            var dropped = GetComponent<QuestManager>().RestoreLog(state);
            if (dropped > 0)
            {
                Debug.LogWarning("Quests: " + dropped + " quest(s) or objective(s) of the save no longer exist and were dropped.", this);
            }
        }
    }
}
