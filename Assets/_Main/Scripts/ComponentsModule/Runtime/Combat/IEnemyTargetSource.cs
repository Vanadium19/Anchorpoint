using System.Collections.Generic;
using UnityEngine;

namespace ComponentsModule
{
    public interface IEnemyTargetSource
    {
        IReadOnlyList<Transform> Targets { get; }
    }
}
