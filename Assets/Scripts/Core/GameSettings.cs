using UnityEngine;

namespace ArcherGame.Core
{
    /// <summary>Пользовательские настройки (PlayerPrefs). Переключатель крови нужен для рейтинга в Google Play.</summary>
    public static class GameSettings
    {
        const string BloodKey = "archer.blood";
        static int _blood = -1;

        public static bool BloodEnabled
        {
            get
            {
                if (_blood < 0) _blood = PlayerPrefs.GetInt(BloodKey, 1);
                return _blood == 1;
            }
            set
            {
                _blood = value ? 1 : 0;
                PlayerPrefs.SetInt(BloodKey, _blood);
                PlayerPrefs.Save();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _blood = -1; }
    }
}
