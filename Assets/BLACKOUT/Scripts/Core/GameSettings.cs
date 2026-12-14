using UnityEngine;

namespace Blackout.Core
{
    // 환경 설정은 게임 진행 기록과 별개로 유지한다. 적용 전까지는 저장소를 변경하지 않는다
    public sealed class GameSettings
    {
        private const string SensitivityKey = "Blackout.Settings.Sensitivity";
        private const string VolumeKey = "Blackout.Settings.Volume";

        public const float MinSensitivity = 0.1f;
        public const float MaxSensitivity = 3f;
        public const float DefaultSensitivity = 1f;
        public const float DefaultVolume = 1f;

        // 감도는 플레이어 프리팹의 기본 회전량에 곱하는 배율이고 음량은 0~1이다
        public float Sensitivity { get; }
        public float Volume { get; }

        public GameSettings(float sensitivity, float volume)
        {
            Sensitivity = float.IsNaN(sensitivity)
                ? DefaultSensitivity
                : Mathf.Clamp(sensitivity, MinSensitivity, MaxSensitivity);
            Volume = float.IsNaN(volume) ? DefaultVolume : Mathf.Clamp01(volume);
        }

        // 저장된 값도 새로 입력한 값과 같은 범위로 제한한다
        internal static GameSettings Load()
        {
            float sensitivity = PlayerPrefs.GetFloat(SensitivityKey, DefaultSensitivity);
            float volume = PlayerPrefs.GetFloat(VolumeKey, DefaultVolume);
            return new GameSettings(sensitivity, volume);
        }

        // 슬라이더를 움직일 때마다 디스크에 쓰지 않고 적용을 확정할 때 한 번만 기록한다
        internal void Save()
        {
            PlayerPrefs.SetFloat(SensitivityKey, Sensitivity);
            PlayerPrefs.SetFloat(VolumeKey, Volume);
            PlayerPrefs.Save();
        }
    }
}
