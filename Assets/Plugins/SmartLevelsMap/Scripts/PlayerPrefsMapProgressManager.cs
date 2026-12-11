
using UnityEngine;

namespace Assets.Plugins.SmartLevelsMap.Scripts
{
    public class PlayerPrefsMapProgressManager : IMapProgressManager
    {
        private string GetLevelKey(int number)
        {
            return string.Format("Level.{0:000}.StarsCount", number);
        }

        public int LoadLevelStarsCount(int level)
        {
            return PlayerPrefs.GetInt(GetLevelKey(level), 0);
        }

        public void SaveLevelStarsCount(int level, int starsCount)
        {
            PlayerPrefs.SetInt(GetLevelKey(level), starsCount);
        }

        public static bool IsCompleted(int level)
        {
            return PlayerPrefs.GetInt($"Level.{level:000}.Completed") == 1
                || PlayerPrefs.GetInt($"Level.{level:000}.StarsCount") > 0;
        }

        public static void MarkCompleted(int level)
        {
            PlayerPrefs.SetInt($"Level.{level:000}.Completed", 1);
            PlayerPrefs.Save();
        }

        public void ClearLevelProgress(int level)
        {
            PlayerPrefs.DeleteKey(GetLevelKey(level));
            PlayerPrefs.DeleteKey($"Level.{level:000}.Completed");
        }
    }
}
