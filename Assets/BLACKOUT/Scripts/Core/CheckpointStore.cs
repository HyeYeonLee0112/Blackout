using System;
using System.IO;
using UnityEngine;

namespace Blackout.Core
{
    // 사용자별로 마지막 안전 지점 하나만 보관한다. 저장 형식이 바뀌면 버전을 올린다
    internal static class CheckpointStore
    {
        private const string Version = "BLACKOUT-1";
        private static string FilePath => Path.Combine(Application.persistentDataPath, "checkpoint.sav");

        // 새 파일을 모두 쓴 다음 교체해 저장 도중 중단돼도 이전 기록을 보존한다
        internal static bool Save(StationCheckpoint.Snapshot snapshot)
        {
            string path = FilePath;
            string temporary = path + ".tmp";
            try
            {
                string json = JsonUtility.ToJson(snapshot);
                File.WriteAllLines(temporary, new[] { Version, Hash128.Compute(json).ToString(), json });
                if (File.Exists(path))
                    File.Replace(temporary, path, null);
                else
                    File.Move(temporary, path);
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"체크포인트 파일을 저장하지 못했습니다. {error.Message}");
                return false;
            }
        }

        // 손상되거나 다른 버전의 파일은 덮어쓰지 않고 이어하기에서만 제외한다
        internal static StationCheckpoint.Snapshot Load()
        {
            if (!File.Exists(FilePath))
                return null;

            try
            {
                string[] lines = File.ReadAllLines(FilePath);
                if (lines.Length != 3 || lines[0] != Version || Hash128.Compute(lines[2]).ToString() != lines[1])
                    return null;

                return JsonUtility.FromJson<StationCheckpoint.Snapshot>(lines[2]);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException
                || error is ArgumentException)
            {
                Debug.LogWarning($"체크포인트 파일을 읽지 못했습니다. {error.Message}");
                return null;
            }
        }
    }
}
