using System;
using Player.Abilities;

namespace GameLogic
{
    public interface IGameProgressSave
    {
        event Action<GameSaveData> OnGameLoaded;

        GameSaveData CurrentSave { get; }

        bool HasSave();

        void DeleteSaveData();

        void MarkEnemyKilled(string id);

        void MarkItemPurchased(string itemId);

        void UpdateAbilityData(AbilityManager abilities);
    }
}
