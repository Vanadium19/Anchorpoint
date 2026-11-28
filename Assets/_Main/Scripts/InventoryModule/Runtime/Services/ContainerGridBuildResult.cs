using System.Collections.Generic;
using UnityEngine;

namespace InventoryModule
{
    public sealed class ContainerGridBuildResult
    {
        public List<AbstractGrid> Grids { get; } = new();

        public GridTable PrimaryGrid { get; set; }

        public RectTransform HeightReference { get; set; }
    }
}
