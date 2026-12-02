using UnityEngine;

namespace NpcBaseModule
{
    public interface IDialogueCameraFocus
    {
        void Focus(Transform target);
        void Focus(Vector3 targetPosition);
        void Clear();
    }
}
