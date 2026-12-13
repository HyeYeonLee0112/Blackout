using System.Collections.Generic;
using Blackout.Core;
using Blackout.Debugging;
using UnityEditor;
using UnityEngine;

namespace Blackout.EditorTools
{
    // 프리셋을 편집할 때 화물역에 연결된 시작 지점 목록을 보여준다
    [CustomEditor(typeof(TestPreset))]
    public sealed class TestPresetEditor : Editor
    {
        private GameManager _manager;

        // Inspector가 열리면 현재 연결을 읽고 지점 추가와 이름 변경을 감지한다
        private void OnEnable()
        {
            RefreshRoot();
            EditorApplication.hierarchyChanged += RefreshRoot;
            Undo.undoRedoPerformed += RefreshRoot;
        }

        // Inspector가 닫히면 에디터 이벤트 구독을 해제한다
        private void OnDisable()
        {
            EditorApplication.hierarchyChanged -= RefreshRoot;
            Undo.undoRedoPerformed -= RefreshRoot;
        }

        // 저장된 지점이 사라져도 다른 지점이 자동 선택되지 않도록 기존 이름을 유지한다
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            SerializedProperty point = serializedObject.FindProperty("spawnPointName");
            DrawSpawnPoint(point);
            DrawPropertiesExcluding(serializedObject, "m_Script", point.name);
            serializedObject.ApplyModifiedProperties();
        }

        // Hierarchy가 바뀌면 지점 부모를 제공하는 GameManager를 다시 확인한다
        private void RefreshRoot()
        {
            _manager = Object.FindFirstObjectByType<GameManager>();
            Repaint();
        }

        // point에 선택한 직계 자식 이름을 저장하고 누락되거나 중복된 이름은 경고한다
        private void DrawSpawnPoint(SerializedProperty point)
        {
            if (_manager == null || _manager.SpawnPointsRoot == null)
            {
                EditorGUILayout.HelpBox("GameManager의 시작 지점 부모에 SpawnPoints를 연결하세요.", MessageType.Warning);
                return;
            }

            var names = new List<string> { string.Empty };
            foreach (Transform child in _manager.SpawnPointsRoot)
            {
                if (!string.IsNullOrWhiteSpace(child.name))
                {
                    names.Add(child.name);
                }
            }

            int index = names.IndexOf(point.stringValue);
            string[] labels = names.ToArray();
            labels[0] = "선택 안 함";
            EditorGUI.BeginChangeCheck();
            int selected = EditorGUILayout.Popup("시작 지점", index, labels);
            if (EditorGUI.EndChangeCheck())
            {
                point.stringValue = names[selected];
            }

            if (names.Count == 1)
            {
                EditorGUILayout.HelpBox("SpawnPoints 바로 아래에 빈 오브젝트를 추가하세요.", MessageType.Info);
            }
            else if (!names.Contains(point.stringValue))
            {
                EditorGUILayout.HelpBox($"시작 지점 '{point.stringValue}'을 찾을 수 없습니다. 지점을 다시 선택하세요.", MessageType.Warning);
            }
            else if (names.IndexOf(point.stringValue) != names.LastIndexOf(point.stringValue))
            {
                EditorGUILayout.HelpBox("같은 이름의 지점이 여러 개입니다. 서로 다른 이름을 지정하세요.", MessageType.Warning);
            }
        }
    }
}
