using UnityEngine;
using Phase = Blackout.Enemies.TowerGuardian.Phase;

namespace Blackout.Enemies
{
    // 공격 판정과 같은 진행률로 자세를 읽어 일시정지와 냉각 중단 시점이 어긋나지 않게 한다
    public sealed class GuardianMotion : MonoBehaviour
    {
        [SerializeField] private GameObject model;
        [SerializeField] private Transform spine;
        [SerializeField] private AnimationClip idle;
        [SerializeField] private AnimationClip walk;
        [SerializeField] private AnimationClip aim;
        [SerializeField] private AnimationClip recoil;
        [SerializeField] private AnimationClip raise;
        [SerializeField] private AnimationClip recover;
        [SerializeField] private AnimationClip overheat;
        [SerializeField] private AnimationClip cool;
        [SerializeField] private AnimationClip collapse;

        private const float StrideLength = 3.2f;
        private const float BlendTime = 0.12f;
        private float _stride;
        private float _blend;
        private AnimationClip _current;
        private Joint[] _joints;

        // 걷기 파일은 손가락 끝과 보조 관절까지 움직인다. 다른 동작에 그 자세를 남기지 않는다
        private struct Joint
        {
            public Transform Bone;
            public Vector3 Origin;
            public Quaternion Rest;
            public Vector3 FromPosition;
            public Quaternion FromRotation;
        }

        internal void Initialize(Transform equipment)
        {
            Transform[] bones = model.GetComponentsInChildren<Transform>();
            _joints = new Joint[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                _joints[i] = new Joint
                {
                    Bone = bones[i],
                    Origin = bones[i].localPosition,
                    Rest = bones[i].localRotation
                };
            }

            // 발사구와 등 장치는 상체에 부착하되 애니메이션 초기화 대상에서는 제외한다
            equipment.SetParent(spine, true);
        }

        internal void Step(float distance)
        {
            _stride = Mathf.Repeat(_stride + distance / StrideLength, 1f);
        }

        internal void Pose(Phase state, float progress, bool moving, float hit)
        {
            AnimationClip clip = state switch
            {
                Phase.Advance when moving => walk,
                Phase.Aim => aim,
                Phase.Recoil => recoil,
                Phase.Raise => raise,
                Phase.Recover => recover,
                Phase.Overheat => overheat,
                Phase.Opening or Phase.Exposed or Phase.Closing => cool,
                Phase.Collapse or Phase.Dead => collapse,
                _ => idle
            };

            if (clip == walk)
                progress = _stride;
            else if (clip == idle)
                progress = state == Phase.Standby ? 0f : Mathf.Repeat(Time.time / idle.length, 1f);
            else if (state == Phase.Exposed || state == Phase.Dead)
                progress = 1f;
            else if (state == Phase.Closing)
                progress = 1f - progress;

            Sample(clip, progress);
            if (hit > 0f)
                spine.rotation = Quaternion.AngleAxis(-6f * hit, transform.right) * spine.rotation;
        }

        private void Sample(AnimationClip clip, float progress)
        {
            bool changed = _current != clip;
            if (changed)
            {
                _current = clip;
                _blend = 0f;
            }

            for (int i = 0; i < _joints.Length; i++)
            {
                ref Joint joint = ref _joints[i];
                if (changed)
                {
                    joint.FromPosition = joint.Bone.localPosition;
                    joint.FromRotation = joint.Bone.localRotation;
                }
                joint.Bone.SetLocalPositionAndRotation(joint.Origin, joint.Rest);
            }

            clip.SampleAnimation(model, progress * clip.length);
            _blend = Mathf.Min(1f, _blend + Time.deltaTime / BlendTime);
            if (_blend >= 1f)
                return;

            foreach (Joint joint in _joints)
            {
                Transform bone = joint.Bone;
                bone.SetLocalPositionAndRotation(
                    Vector3.Lerp(joint.FromPosition, bone.localPosition, _blend),
                    Quaternion.Slerp(joint.FromRotation, bone.localRotation, _blend));
            }
        }
    }
}
